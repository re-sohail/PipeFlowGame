using System;
using UnityEngine;

namespace PipeFlow.App
{
    /// <summary>
    /// Offline/online awareness. The GAME itself is fully offline — local-file save,
    /// device-clock lives, and no network calls anywhere — so nothing here is needed to
    /// launch, play, or save. This exists only so OPTIONAL online features (rewarded ads,
    /// cloud sync) can degrade gracefully instead of hanging or blocking play when there's
    /// no connection.
    ///
    /// Note: Application.internetReachability reports whether a network route exists, not
    /// whether the internet is actually reachable (e.g. Wi-Fi with no upstream). Treat
    /// IsOnline as a hint — the source of truth is a request actually succeeding.
    /// </summary>
    public class ConnectivityService : MonoBehaviour
    {
        [SerializeField] private float pollIntervalSec = 1f;

        public bool IsOnline => Application.internetReachability != NetworkReachability.NotReachable;

        /// <summary>Fires when connectivity changes (true = online).</summary>
        public event Action<bool> OnlineChanged;

        private bool lastKnown;
        private float timer;

        private void Awake() => lastKnown = IsOnline;

        private void Update()
        {
            timer += Time.unscaledDeltaTime;
            if (timer < pollIntervalSec) return;
            timer = 0f;

            bool now = IsOnline;
            if (now != lastKnown)
            {
                lastKnown = now;
                OnlineChanged?.Invoke(now);
            }
        }
    }
}
