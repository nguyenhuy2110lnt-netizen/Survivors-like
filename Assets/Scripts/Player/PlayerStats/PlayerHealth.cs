using System;
using UnityEngine;
using UnityEngine.InputSystem;

public interface IPlayerDeathHandler
{
    void StopForPlayerDeath();
}

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private PlayerData playerData;

    public float currentHealth { get; private set; }
    public bool IsDead { get; private set; }
    public event Action Died;
    public event Action HealthChanged;

    private float maxHealth;
    public bool CanHeal => !IsDead && maxHealth > 0f && currentHealth < maxHealth;

    private void Start()
    {
        if (playerData == null)
        {
            Debug.LogError("PlayerHealth is missing PlayerData.", this);
            enabled = false;
            return;
        }

        maxHealth = playerData.maxHealth;
        currentHealth = maxHealth;
        IsDead = false;
        HealthChanged?.Invoke();
        ToolHotbarManager.SetAllInteractionLocked(false);
    }

    public float GetMaxHealth()
    {
        return maxHealth;
    }

    public void IncreaseMaxHealth(float amount, bool healByIncrease)
    {
        if (amount <= 0f)
            return;

        maxHealth += amount;

        if (healByIncrease)
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);

        HealthChanged?.Invoke();
    }

    public bool TryHeal(float amount)
    {
        if (!CanHeal || amount <= 0f)
            return false;

        float restoredAmount = Mathf.Min(amount, maxHealth - currentHealth);
        if (restoredAmount <= 0f)
            return false;

        currentHealth += restoredAmount;
        HealthChanged?.Invoke();
        return true;
    }

    public void TakeDamage(float damage)
    {
        if (IsDead)
            return;

        currentHealth -= damage;

        Debug.Log("Player Health: " + currentHealth);

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            IsDead = true;

            GameSfxPlayer.PlayPlayerDeath();
            Debug.Log("Player Dead");
            StopPlayerGameplay();
            Died?.Invoke();
        }

        HealthChanged?.Invoke();
    }

    public void RestoreAfterReturningToFarm()
    {
        if (maxHealth <= 0f)
        {
            Debug.LogError("PlayerHealth cannot restore the Player before max health is initialized.", this);
            return;
        }

        currentHealth = maxHealth;
        IsDead = false;
        HealthChanged?.Invoke();

        Player player = GetComponent<Player>();
        if (player != null)
        {
            player.SetVelocity(Vector2.zero);
            player.InputHandler?.SetMovementSuppressed(false);
        }

        PlayerInput playerInput = GetComponent<PlayerInput>();
        if (playerInput != null)
            playerInput.ActivateInput();
    }

    public void ResetForNewRun()
    {
        if (playerData == null)
        {
            Debug.LogError("PlayerHealth cannot reset without PlayerData.", this);
            return;
        }

        maxHealth = playerData.maxHealth;
        currentHealth = maxHealth;
        IsDead = false;
        ToolHotbarManager.SetAllInteractionLocked(false);

        Player player = GetComponent<Player>();
        if (player != null)
        {
            player.SetVelocity(Vector2.zero);
            player.InputHandler?.SetMovementSuppressed(false);
        }

        PlayerInput playerInput = GetComponent<PlayerInput>();
        if (playerInput != null)
            playerInput.ActivateInput();

        HealthChanged?.Invoke();
    }

    private void StopPlayerGameplay()
    {
        ToolHotbarManager.SetAllInteractionLocked(true);

        Player player = GetComponent<Player>();
        if (player != null)
        {
            player.SetVelocity(Vector2.zero);
            player.InputHandler?.SetMovementSuppressed(true);

            PlayerUpgradeStats upgrades = player.GetComponent<PlayerUpgradeStats>();
            upgrades?.ClearTemporaryBuffs();

            MonoBehaviour[] gameplayComponents = player.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < gameplayComponents.Length; i++)
            {
                if (gameplayComponents[i] is IPlayerDeathHandler deathHandler)
                    deathHandler.StopForPlayerDeath();
            }
        }

        PlayerInput playerInput = GetComponent<PlayerInput>();
        if (playerInput != null)
            playerInput.DeactivateInput();
    }
}
