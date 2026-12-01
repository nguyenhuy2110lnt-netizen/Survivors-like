using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class MenuButtonHover : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [Range(1.1f, 1.15f)]
    [SerializeField] private float hoverScale = 1.12f;
    [Range(0.9f, 1.1f)]
    [SerializeField] private float pressedScale = 1.04f;
    [Range(0f, 0.04f)]
    [SerializeField] private float bounceOvershoot = 0.02f;
    [SerializeField] private float scaleInDuration = 0.08f;
    [SerializeField] private float scaleSettleDuration = 0.1f;
    [SerializeField] private float scaleOutDuration = 0.12f;

    private Vector3 originalScale;
    private bool pointerIsOver;
    private bool pointerIsDown;
    private Coroutine scaleAnimation;

    private void Awake()
    {
        originalScale = transform.localScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerIsOver = true;
        AnimateToCurrentState(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerIsOver = false;
        pointerIsDown = false;
        AnimateToCurrentState(false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pointerIsDown = true;
        AnimateToCurrentState(false);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pointerIsDown = false;
        AnimateToCurrentState(false);
    }

    private void AnimateToCurrentState(bool bounce)
    {
        if (scaleAnimation != null)
            StopCoroutine(scaleAnimation);

        Vector3 targetScale = GetTargetScale();
        scaleAnimation = StartCoroutine(AnimateScale(targetScale, bounce));
    }

    private Vector3 GetTargetScale()
    {
        if (!pointerIsOver)
            return originalScale;

        return originalScale * (pointerIsDown ? pressedScale : hoverScale);
    }

    private IEnumerator AnimateScale(Vector3 targetScale, bool bounce)
    {
        if (bounce && pointerIsOver && !pointerIsDown)
        {
            float overshoot = Mathf.Min(hoverScale + bounceOvershoot, 1.15f);
            yield return TweenScale(transform.localScale, originalScale * overshoot, scaleInDuration);
        }

        float settleDuration = pointerIsOver ? scaleSettleDuration : scaleOutDuration;
        yield return TweenScale(transform.localScale, targetScale, settleDuration);
        scaleAnimation = null;
    }

    private IEnumerator TweenScale(Vector3 from, Vector3 to, float duration)
    {
        if (duration <= 0f)
        {
            transform.localScale = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float easedProgress = progress * progress * (3f - 2f * progress);
            transform.localScale = Vector3.LerpUnclamped(from, to, easedProgress);
            yield return null;
        }

        transform.localScale = to;
    }
}
