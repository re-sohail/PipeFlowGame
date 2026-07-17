using UnityEngine;

namespace PipeFlow.UI
{
    /// <summary>
    /// Full-screen black fade used to hide the hard cut when the grid is torn down
    /// and rebuilt between levels. Sits on the top-most overlay canvas. Blocks
    /// input while raised so no taps leak through during a rebuild.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class CurtainOverlay : MonoBehaviour
    {
        [SerializeField] private float duration = 0.25f;

        private CanvasGroup group;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        public Coroutine FadeToBlack() => StartCoroutine(ScreenTransition.FadeIn(group, duration));

        public Coroutine FadeFromBlack() => StartCoroutine(ScreenTransition.FadeOut(group, duration));
    }
}
