using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Recreates the DoorInteractionPrompt prefab through Unity's prefab APIs.
/// This is a one-shot repair for a prefab whose legacy root fileID confuses
/// Unity's PrefabImporter. The existing asset GUID and Door data reference are
/// preserved, and the original files are backed up before any write occurs.
/// </summary>
public static class RepairDoorInteractionPromptPrefab
{
    private const string PrefabPath = "Assets/Prefabs/Buildings/DoorInteractionPrompt.prefab";
    private const string DoorDataSearch = "t:BuildingData";
    private const string PromptGuid = "9f0107888cd74fb7bcc139f7179ad677";
    private const string PixelFontGuid = "922590c934f612b4c83bd619d32b17ea";
    private const string AutoRepairCompletedKey = "SurvivorsLike.DoorInteractionPromptPrefabRepair.Completed.v1";
    private const string AutoRepairAttemptedKey = "SurvivorsLike.DoorInteractionPromptPrefabRepair.Attempted.v1";

    [MenuItem("Tools/Buildings/Repair Door Interaction Prompt Prefab")]
    public static void Repair()
    {
        RepairNow(true);
    }

    [InitializeOnLoadMethod]
    private static void QueueAutomaticRepair()
    {
        if (EditorPrefs.GetBool(AutoRepairCompletedKey) || SessionState.GetBool(AutoRepairAttemptedKey, false))
            return;

        EditorApplication.delayCall += RunAutomaticRepair;
    }

    private static void RunAutomaticRepair()
    {
        if (EditorPrefs.GetBool(AutoRepairCompletedKey) || SessionState.GetBool(AutoRepairAttemptedKey, false))
            return;

        SessionState.SetBool(AutoRepairAttemptedKey, true);
        RepairNow(false);
    }

    private static bool RepairNow(bool showDialog)
    {
        string absolutePrefabPath = ToAbsolutePath(PrefabPath);
        string absoluteMetaPath = absolutePrefabPath + ".meta";
        if (!File.Exists(absolutePrefabPath) || !File.Exists(absoluteMetaPath))
        {
            Debug.LogError($"Door prompt repair stopped: prefab or .meta is missing at {PrefabPath}.");
            return false;
        }

        string originalGuid = AssetDatabase.AssetPathToGUID(PrefabPath);
        if (!string.Equals(originalGuid, PromptGuid, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError($"Door prompt repair stopped: expected GUID {PromptGuid}, found {originalGuid}. No files were changed.");
            return false;
        }

        string fontPath = AssetDatabase.GUIDToAssetPath(PixelFontGuid);
        TMP_FontAsset pixelFont = string.IsNullOrEmpty(fontPath)
            ? null
            : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
        if (pixelFont == null)
        {
            Debug.LogError($"Door prompt repair stopped: the configured TMP font GUID {PixelFontGuid} could not be loaded. No files were changed.");
            return false;
        }

        List<string> doorDataPaths = FindReferencingDoorData();
        if (doorDataPaths.Count == 0)
        {
            Debug.LogError("Door prompt repair stopped: no BuildingData asset references the existing prefab GUID. No files were changed.");
            return false;
        }

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string backupDirectory = Path.Combine(projectRoot, "Temp", "DoorInteractionPromptRepair_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(backupDirectory);
        CopyToBackup(absolutePrefabPath, backupDirectory, PrefabPath);
        CopyToBackup(absoluteMetaPath, backupDirectory, PrefabPath + ".meta");
        foreach (string dataPath in doorDataPaths)
        {
            string dataAbsolutePath = ToAbsolutePath(dataPath);
            CopyToBackup(dataAbsolutePath, backupDirectory, dataPath);
            if (File.Exists(dataAbsolutePath + ".meta"))
                CopyToBackup(dataAbsolutePath + ".meta", backupDirectory, dataPath + ".meta");
        }

        GameObject root = null;
        try
        {
            // This component builds its prompt visuals at runtime, so the prefab
            // intentionally contains only the root and the configured script.
            root = new GameObject("DoorInteractionPrompt");
            root.transform.localPosition = new Vector3(0f, 0.72f, -0.05f);
            DoorInteractionPrompt prompt = root.AddComponent<DoorInteractionPrompt>();
            ConfigurePrompt(prompt, pixelFont);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saveSucceeded);
            if (!saveSucceeded)
                throw new InvalidOperationException("PrefabUtility.SaveAsPrefabAsset reported failure.");

            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh();

            string repairedGuid = AssetDatabase.AssetPathToGUID(PrefabPath);
            if (!string.Equals(originalGuid, repairedGuid, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"The prefab GUID changed from {originalGuid} to {repairedGuid}.");

            GameObject savedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            DoorInteractionPrompt savedPrompt = savedPrefab != null
                ? savedPrefab.GetComponent<DoorInteractionPrompt>()
                : null;
            if (savedPrompt == null || PrefabUtility.GetPrefabAssetType(savedPrefab) == PrefabAssetType.NotAPrefab)
                throw new InvalidOperationException("Unity did not reload the saved prefab with its DoorInteractionPrompt component.");

            int reboundCount = RebindDoorDataReferences(savedPrompt, doorDataPaths);
            AssetDatabase.SaveAssets();
            EditorPrefs.SetBool(AutoRepairCompletedKey, true);

            Debug.Log($"DoorInteractionPrompt prefab was rewritten through PrefabUtility. GUID preserved ({repairedGuid}); " +
                      $"rebound {reboundCount} BuildingData reference(s). Original files are backed up at: {backupDirectory}");
            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Door Prompt Prefab Repair",
                    "Unity saved a fresh prefab through PrefabUtility and preserved its asset GUID. " +
                    "The importer has been refreshed and Door BuildingData references have been rebound. " +
                    "Select and open the prefab to confirm the PPtr error is gone.",
                    "OK");
            }
            return true;
        }
        catch (Exception exception)
        {
            // Restore all exact source bytes if any validation step fails.
            RestoreFromBackup(backupDirectory, PrefabPath, absolutePrefabPath);
            RestoreFromBackup(backupDirectory, PrefabPath + ".meta", absoluteMetaPath);
            foreach (string dataPath in doorDataPaths)
            {
                string dataAbsolutePath = ToAbsolutePath(dataPath);
                RestoreFromBackup(backupDirectory, dataPath, dataAbsolutePath);
                RestoreFromBackup(backupDirectory, dataPath + ".meta", dataAbsolutePath + ".meta");
            }
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh();
            Debug.LogError($"Door prompt repair failed; original files were restored from {backupDirectory}. Details: {exception}");
            return false;
        }
        finally
        {
            if (root != null)
                UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void ConfigurePrompt(DoorInteractionPrompt prompt, TMP_FontAsset pixelFont)
    {
        SerializedObject serializedPrompt = new SerializedObject(prompt);
        SetObject(serializedPrompt, "pixelFont", pixelFont);
        SetVector3(serializedPrompt, "localOffset", new Vector3(0f, 0.72f, -0.05f));
        SetFloat(serializedPrompt, "bobAmplitude", 0.05f);
        SetFloat(serializedPrompt, "bobDuration", 1f);
        SetFloat(serializedPrompt, "keycapWidth", 0.22f);
        SetFloat(serializedPrompt, "keycapHeight", 0.25f);
        SetFloat(serializedPrompt, "actionLabelWidth", 0.55f);
        SetFloat(serializedPrompt, "fontSize", 3.2f);
        SetColor(serializedPrompt, "keycapBorderColor", new Color(0.91f, 0.69f, 0.28f, 1f));
        SetColor(serializedPrompt, "keycapBackgroundColor", new Color(0.19f, 0.13f, 0.09f, 1f));
        SetColor(serializedPrompt, "textColor", new Color(1f, 0.95f, 0.78f, 1f));
        SetColor(serializedPrompt, "textOutlineColor", new Color(0.16f, 0.1f, 0.06f, 1f));
        SetString(serializedPrompt, "sortingLayerName", "Objects");
        SetInt(serializedPrompt, "sortingOrder", 80);
        serializedPrompt.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(prompt);
    }

    private static List<string> FindReferencingDoorData()
    {
        var results = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets(DoorDataSearch))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                continue;

            string absolutePath = ToAbsolutePath(path);
            if (!File.Exists(absolutePath))
                continue;

            string yaml = File.ReadAllText(absolutePath);
            if (yaml.IndexOf(PromptGuid, StringComparison.OrdinalIgnoreCase) >= 0)
                results.Add(path);
        }
        return results;
    }

    private static int RebindDoorDataReferences(DoorInteractionPrompt prompt, List<string> dataPaths)
    {
        int reboundCount = 0;
        foreach (string path in dataPaths)
        {
            BuildingData data = AssetDatabase.LoadAssetAtPath<BuildingData>(path);
            if (data == null)
                throw new InvalidOperationException($"Could not load referencing BuildingData asset: {path}.");

            var serializedData = new SerializedObject(data);
            SerializedProperty reference = serializedData.FindProperty("doorInteractionPromptPrefab");
            if (reference == null)
                throw new InvalidOperationException($"The expected doorInteractionPromptPrefab field was not found in {path}.");

            reference.objectReferenceValue = prompt;
            serializedData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            reboundCount++;
        }
        return reboundCount;
    }

    private static void SetObject(SerializedObject target, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty property = RequireProperty(target, propertyName);
        property.objectReferenceValue = value;
    }

    private static void SetVector3(SerializedObject target, string propertyName, Vector3 value)
    {
        SerializedProperty property = RequireProperty(target, propertyName);
        property.vector3Value = value;
    }

    private static void SetFloat(SerializedObject target, string propertyName, float value)
    {
        SerializedProperty property = RequireProperty(target, propertyName);
        property.floatValue = value;
    }

    private static void SetInt(SerializedObject target, string propertyName, int value)
    {
        SerializedProperty property = RequireProperty(target, propertyName);
        property.intValue = value;
    }

    private static void SetString(SerializedObject target, string propertyName, string value)
    {
        SerializedProperty property = RequireProperty(target, propertyName);
        property.stringValue = value;
    }

    private static void SetColor(SerializedObject target, string propertyName, Color value)
    {
        SerializedProperty property = RequireProperty(target, propertyName);
        property.colorValue = value;
    }

    private static SerializedProperty RequireProperty(SerializedObject target, string propertyName)
    {
        SerializedProperty property = target.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException($"DoorInteractionPrompt is missing serialized field '{propertyName}'.");
        return property;
    }

    private static string ToAbsolutePath(string projectRelativePath)
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        return Path.Combine(projectRoot, projectRelativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    private static void CopyToBackup(string sourcePath, string backupDirectory, string relativePath)
    {
        string backupPath = Path.Combine(backupDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(backupPath));
        File.Copy(sourcePath, backupPath, true);
    }

    private static void RestoreFromBackup(string backupDirectory, string relativePath, string destinationPath)
    {
        string backupPath = Path.Combine(backupDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(backupPath))
            return;

        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath));
        File.Copy(backupPath, destinationPath, true);
    }
}
