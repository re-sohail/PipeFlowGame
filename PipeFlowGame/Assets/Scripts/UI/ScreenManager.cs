using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PipeFlow.UI
{
    /// <summary>
    /// Owns which UI screen is visible. Models a single "base" screen (Splash,
    /// MainMenu, LevelSelect, GameplayHud) plus at most one "modal" overlay on top
    /// (Win, Lose). It only knows about UI — GameFlow decides *when* to switch.
    /// Screens are discovered in the scene at Awake; leave their GameObjects active
    /// (visibility is CanvasGroup-driven), otherwise they won't be found.
    /// </summary>
    public class ScreenManager : MonoBehaviour
    {
        [SerializeField] private float transitionDuration = 0.25f;

        private readonly Dictionary<ScreenId, UIScreen> screens = new();

        private UIScreen baseScreen;
        private UIScreen modalScreen;

        public UIScreen Current => modalScreen != null ? modalScreen : baseScreen;
        public event Action<ScreenId> ScreenShown;

        private void Awake()
        {
            var found = FindObjectsByType<UIScreen>(FindObjectsInactive.Include);
            foreach (var s in found)
            {
                if (!screens.ContainsKey(s.Id)) screens.Add(s.Id, s);
                else Debug.LogWarning($"[ScreenManager] Duplicate screen id {s.Id} on {s.name}");
                s.SetVisible(false, instant: true);
            }
        }

        public bool TryGet(ScreenId id, out UIScreen screen) => screens.TryGetValue(id, out screen);

        /// <summary>Show a screen. asModal=true layers it over the current base (Win/Lose); false switches the base.</summary>
        public Coroutine Show(ScreenId id, bool asModal = false, object args = null)
        {
            return StartCoroutine(ShowRoutine(id, asModal, args));
        }

        private IEnumerator ShowRoutine(ScreenId id, bool asModal, object args)
        {
            if (!screens.TryGetValue(id, out var target))
            {
                Debug.LogWarning($"[ScreenManager] No screen registered for {id}");
                yield break;
            }

            target.OnBeforeShow(args);

            if (asModal)
            {
                modalScreen = target;
                yield return ScreenTransition.FadeIn(target.Group, transitionDuration);
            }
            else
            {
                // Switching base dismisses any open modal instantly.
                if (modalScreen != null)
                {
                    var m = modalScreen;
                    modalScreen = null;
                    m.SetVisible(false, instant: true);
                    m.OnAfterHide();
                }

                var prev = baseScreen;
                baseScreen = target;

                if (prev != null && prev != target)
                {
                    yield return ScreenTransition.CrossFade(prev.Group, target.Group, transitionDuration);
                    prev.SetVisible(false, instant: true);
                    prev.OnAfterHide();
                }
                else
                {
                    yield return ScreenTransition.FadeIn(target.Group, transitionDuration);
                }
            }

            target.SetVisible(true, instant: true);
            ScreenShown?.Invoke(id);
        }

        /// <summary>Dismiss the current modal (if any), returning to the base screen.</summary>
        public Coroutine HideModal()
        {
            return StartCoroutine(HideModalRoutine());
        }

        private IEnumerator HideModalRoutine()
        {
            if (modalScreen == null) yield break;

            var m = modalScreen;
            modalScreen = null;
            yield return ScreenTransition.FadeOut(m.Group, transitionDuration);
            m.SetVisible(false, instant: true);
            m.OnAfterHide();
        }
    }
}
