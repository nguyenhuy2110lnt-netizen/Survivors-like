using UnityEngine;

public class SwordSlash : MonoBehaviour
{
    private static readonly int[] SlashStateHashes =
    {
        Animator.StringToHash("Base Layer.SwordSlash1"),
        Animator.StringToHash("Base Layer.SwordSlash2"),
        Animator.StringToHash("Base Layer.SwordSlash3"),
        Animator.StringToHash("Base Layer.SwordSlash4")
    };

    [SerializeField, Range(0, 3)] private int stageIndex;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer visual;

    private SwordSlashGroup attackGroup;
    private float elapsed;
    private float failSafeDuration;
    private int activeStateHash;
    private bool isPlaying;
    private bool damageEventRaised;

    public int StageIndex => stageIndex;
    public bool IsPlaying => isPlaying;

    private void Awake()
    {
        CacheComponents();
    }

    public bool BeginSlash(SwordSlashGroup group, float playbackSpeed)
    {
        CacheComponents();
        if (group == null || !isActiveAndEnabled || animator == null ||
            stageIndex < 0 || stageIndex >= SlashStateHashes.Length)
        {
            return false;
        }

        attackGroup = group;
        activeStateHash = SlashStateHashes[stageIndex];
        elapsed = 0f;
        damageEventRaised = false;
        isPlaying = true;

        animator.speed = Mathf.Max(0.1f, playbackSpeed);
        animator.Play(activeStateHash, 0, 0f);
        animator.Update(0f);

        AnimatorStateInfo startedState = animator.GetCurrentAnimatorStateInfo(0);
        if (startedState.fullPathHash != activeStateHash)
        {
            Finish(false);
            return false;
        }

        // Normal completion uses normalizedTime; this duration is only a
        // recovery path if the Animator is interrupted or misconfigured.
        float clipDuration = startedState.length / Mathf.Max(0.1f, animator.speed);
        failSafeDuration = Mathf.Max(1f, clipDuration + 1f);
        return true;
    }

    // Each existing slash clip calls this at its own impact frame.
    public void ApplySlashDamage()
    {
        if (!isPlaying || damageEventRaised || attackGroup == null)
            return;

        damageEventRaised = true;
        GameSfxPlayer.PlaySwordSlash();
        attackGroup.ApplyImpact(this);
    }

    public void Cancel()
    {
        isPlaying = false;
        attackGroup = null;
        if (animator != null)
            animator.speed = 1f;
    }

    private void Update()
    {
        if (!isPlaying)
            return;

        if (attackGroup == null || animator == null || !animator.isActiveAndEnabled ||
            !animator.gameObject.activeInHierarchy)
        {
            Finish(false);
            return;
        }

        elapsed += Time.deltaTime;
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (!animator.IsInTransition(0) && state.fullPathHash != activeStateHash)
        {
            Finish(false);
            return;
        }

        if (!animator.IsInTransition(0) && state.fullPathHash == activeStateHash &&
            state.normalizedTime >= 1f)
        {
            Finish(true);
            return;
        }

        if (elapsed >= failSafeDuration)
            Finish(false);
    }

    private void Finish(bool completedNormally)
    {
        if (!isPlaying)
            return;

        isPlaying = false;
        if (animator != null)
            animator.speed = 1f;

        SwordSlashGroup finishedGroup = attackGroup;
        attackGroup = null;
        if (finishedGroup != null)
            finishedGroup.HandleSlashFinished(this, completedNormally);
    }

    private void CacheComponents()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (visual == null)
            visual = GetComponent<SpriteRenderer>();
    }

    private void OnDisable()
    {
        if (isPlaying)
            Finish(false);
        else
            Cancel();
    }
}
