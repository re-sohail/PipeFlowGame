using UnityEngine;

namespace PipeFlow.UI
{
    /// <summary>Every full-screen UI surface the game can show.</summary>
    public enum ScreenId
    {
        Splash,
        MainMenu,
        LevelSelect,
        GameplayHud,
        Win,
        Lose,
        OutOfLives   // keep last so existing serialized Id values don't shift
    }

    /// <summary>
    /// Base class for a UI screen. Visibility is driven by a CanvasGroup (alpha +
    /// raycast blocking), never by toggling the GameObject active — so every
    /// screen's Awake/OnEnable runs once at scene load and event subscriptions
    /// stay live. ScreenManager finds all screens in the scene and drives them.
    /// </summary>
    [DisallowMultipleComponent]
    public abstract class UIScreen : MonoBehaviour
    {
        [SerializeField] private ScreenId id;

        public ScreenId Id => id;
        public bool IsShown { get; private set; }

        public CanvasGroup Group { get; private set; }

        protected virtual void Awake()
        {
            CacheGroup();
            SetVisible(false, instant: true);
        }

        private void CacheGroup()
        {
            if (Group != null) return;
            Group = GetComponent<CanvasGroup>();
            if (Group == null) Group = gameObject.AddComponent<CanvasGroup>();
        }

        /// <summary>Called just before this screen begins showing. `args` is screen-specific.</summary>
        public virtual void OnBeforeShow(object args) { }

        /// <summary>Called after this screen has finished hiding.</summary>
        public virtual void OnAfterHide() { }

        public void SetVisible(bool visible, bool instant)
        {
            CacheGroup();
            IsShown = visible;

            if (instant) Group.alpha = visible ? 1f : 0f;
            Group.interactable = visible;
            Group.blocksRaycasts = visible;
        }
    }
}
