using System;

namespace PipeFlow.Save
{
    /// <summary>
    /// Pure lives/hearts logic over <see cref="LivesState"/>. Never persists a running
    /// countdown — it recomputes regenerated lives from elapsed UTC time. Times are Unix
    /// seconds (UTC) so timezone changes don't grant/steal lives. We clamp a backward
    /// clock but deliberately do NOT fight a forward clock (Candy Crush doesn't either).
    /// </summary>
    public static class LivesSystem
    {
        public static long NowUtc() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        /// <summary>Recomputes the current life count from elapsed time. Call on load/resume.</summary>
        public static void Refresh(LivesState s, long nowUtc)
        {
            if (s == null) return;
            if (s.max <= 0) s.max = 5;

            if (s.count >= s.max)
            {
                s.lastLifeLostUtc = 0; // full — timer stopped
                return;
            }
            if (s.lastLifeLostUtc <= 0)
            {
                s.lastLifeLostUtc = nowUtc; // not full but no timer — start one
                return;
            }
            if (nowUtc < s.lastLifeLostUtc)
            {
                s.lastLifeLostUtc = nowUtc; // clock moved backward — clamp, grant nothing
                return;
            }
            if (s.regenIntervalSec <= 0) return;

            long elapsed = nowUtc - s.lastLifeLostUtc;
            long regen = elapsed / s.regenIntervalSec;
            if (regen <= 0) return;

            int newCount = (int)Math.Min(s.max, s.count + regen);
            int gained = newCount - s.count;
            s.count = newCount;

            if (s.count >= s.max) s.lastLifeLostUtc = 0;
            else s.lastLifeLostUtc += (long)gained * s.regenIntervalSec; // keep the remainder
        }

        public static bool HasLife(LivesState s, long nowUtc)
        {
            if (s == null) return true;
            if (s.unlimitedUntilUtc > nowUtc) return true;
            Refresh(s, nowUtc);
            return s.count > 0;
        }

        /// <summary>Spends one life (on level fail). Free while unlimited-lives is active.</summary>
        public static void SpendLife(LivesState s, long nowUtc)
        {
            if (s == null) return;
            if (s.unlimitedUntilUtc > nowUtc) return;

            Refresh(s, nowUtc);
            if (s.count <= 0) return;

            bool wasFull = s.count >= s.max;
            s.count--;
            if (wasFull) s.lastLifeLostUtc = nowUtc; // full → not full: start the regen timer
        }

        public static void AddLives(LivesState s, int amount, long nowUtc)
        {
            if (s == null || amount <= 0) return;
            Refresh(s, nowUtc);
            s.count = (int)Math.Min(s.max, s.count + amount);
            if (s.count >= s.max) s.lastLifeLostUtc = 0;
        }

        /// <summary>Seconds until the next life regenerates (0 if full).</summary>
        public static long SecondsToNextLife(LivesState s, long nowUtc)
        {
            if (s == null || s.count >= s.max) return 0;
            long anchor = s.lastLifeLostUtc <= 0 ? nowUtc : s.lastLifeLostUtc;
            long remain = anchor + s.regenIntervalSec - nowUtc;
            return remain > 0 ? remain : 0;
        }
    }
}
