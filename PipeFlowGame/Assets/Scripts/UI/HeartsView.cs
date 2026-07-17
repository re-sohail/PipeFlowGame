using UnityEngine;
using TMPro;
using PipeFlow.Save;

namespace PipeFlow.UI
{
    /// <summary>
    /// A reusable hearts display: current life count (e.g. "4/5") plus a countdown to the
    /// next life while not full. Drop it on any menu/HUD. Reacts to SaveManager.LivesChanged
    /// and ticks the countdown once per second (cheap, only while not full).
    /// </summary>
    public class HeartsView : MonoBehaviour
    {
        [SerializeField] private SaveManager saveManager;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private TMP_Text timerText;

        private float tick;

        private void OnEnable()
        {
            if (saveManager != null) saveManager.LivesChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (saveManager != null) saveManager.LivesChanged -= Refresh;
        }

        private void Update()
        {
            if (saveManager?.Lives == null) return;
            if (saveManager.Lives.count >= saveManager.Lives.max) return; // full — nothing to tick

            tick += Time.unscaledDeltaTime;
            if (tick >= 1f)
            {
                tick = 0f;
                RefreshTimer();
            }
        }

        private void Refresh()
        {
            var lives = saveManager?.Lives;
            if (lives == null) return;
            if (countText != null) countText.SetText($"{lives.count}/{lives.max}");
            RefreshTimer();
        }

        private void RefreshTimer()
        {
            if (timerText == null || saveManager?.Lives == null) return;

            var lives = saveManager.Lives;
            if (lives.count >= lives.max)
            {
                timerText.SetText(string.Empty);
                return;
            }

            long secs = saveManager.SecondsToNextLife();
            long m = secs / 60;
            long s = secs % 60;
            timerText.SetText($"{m:00}:{s:00}");

            // Crossed the regen boundary — pull the real (possibly incremented) count.
            if (secs <= 0) Refresh();
        }
    }
}
