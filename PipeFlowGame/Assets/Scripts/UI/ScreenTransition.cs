using System.Collections;
using UnityEngine;

namespace PipeFlow.UI
{
    /// <summary>
    /// Lightweight CanvasGroup fades used by ScreenManager and CurtainOverlay.
    /// Deliberately dependency-free (no tween library) so screen-flow timing never
    /// hinges on a third-party package; PrimeTween is added later purely for juice.
    /// Uses unscaled time so transitions run even if the game is paused.
    /// </summary>
    public static class ScreenTransition
    {
        public static IEnumerator FadeIn(CanvasGroup g, float duration)
        {
            yield return Fade(g, g.alpha, 1f, duration, interactableAtEnd: true);
        }

        public static IEnumerator FadeOut(CanvasGroup g, float duration)
        {
            yield return Fade(g, g.alpha, 0f, duration, interactableAtEnd: false);
        }

        public static IEnumerator CrossFade(CanvasGroup from, CanvasGroup to, float duration)
        {
            to.alpha = 0f;
            to.blocksRaycasts = true;
            to.interactable = false;
            from.interactable = false;

            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = duration <= 0f ? 1f : Mathf.Clamp01(t / duration);
                to.alpha = k;
                from.alpha = 1f - k;
                yield return null;
            }

            to.alpha = 1f;
            to.interactable = true;
            to.blocksRaycasts = true;

            from.alpha = 0f;
            from.interactable = false;
            from.blocksRaycasts = false;
        }

        private static IEnumerator Fade(CanvasGroup g, float start, float end, float duration, bool interactableAtEnd)
        {
            g.blocksRaycasts = true;
            g.interactable = false;

            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = duration <= 0f ? 1f : Mathf.Clamp01(t / duration);
                g.alpha = Mathf.Lerp(start, end, k);
                yield return null;
            }

            g.alpha = end;
            g.interactable = interactableAtEnd;
            g.blocksRaycasts = end > 0.01f;
        }
    }
}
