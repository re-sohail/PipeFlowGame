using System.Collections;
using UnityEngine;
using PipeFlow.Core;
using PipeFlow.Levels;
using PipeFlow.Save;
using PipeFlow.UI;

namespace PipeFlow.App
{
    /// <summary>
    /// The game-aware orchestrator. Owns level sequencing and wires domain events
    /// (LevelController win/lose) to screen changes. Everything that decides *what
    /// happens next* lives here; ScreenManager only knows *how* to show a screen,
    /// and the puzzle engine stays unaware of menus. Reuses the existing
    /// LevelController.StartLevel(LevelData) — GameFlow just chooses the level.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] private ScreenManager screenManager;
        [SerializeField] private LevelController levelController;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private CameraFramer cameraFramer;
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private SaveManager saveManager;
        [SerializeField] private CurtainOverlay curtain;

        [Header("Tuning")]
        [SerializeField] private int coinsPerWin = 20;
        [SerializeField] private float splashSeconds = 2.5f;

        public int CurrentIndex { get; private set; } = -1;

        private void OnEnable()
        {
            if (levelController != null) levelController.StateChanged += OnLevelStateChanged;
        }

        private void OnDisable()
        {
            if (levelController != null) levelController.StateChanged -= OnLevelStateChanged;
        }

        private IEnumerator Start()
        {
            if (saveManager != null) saveManager.Load();

            screenManager.Show(ScreenId.Splash);
            // Hold on the splash while (in a real build) init work happens, then advance.
            yield return new WaitForSecondsRealtime(splashSeconds);
            screenManager.Show(ScreenId.MainMenu);
        }

        // ---- Navigation entry points (called by screen buttons) ----

        public void OnPlayPressed() => screenManager.Show(ScreenId.LevelSelect);
        public void OnBackToMenu() => screenManager.Show(ScreenId.MainMenu);
        public void OnBackToLevelSelect() => screenManager.Show(ScreenId.LevelSelect);

        public void PlayLevel(int globalIndex) => StartCoroutine(PlayLevelRoutine(globalIndex));

        public void OnReplayPressed() => PlayLevel(CurrentIndex);

        public void OnNextPressed()
        {
            int next = CurrentIndex + 1;
            if (catalog != null && next < catalog.TotalLevels) PlayLevel(next);
            else OnBackToLevelSelect();
        }

        // ---- Level lifecycle ----

        private IEnumerator PlayLevelRoutine(int globalIndex)
        {
            if (saveManager != null && !saveManager.IsUnlocked(globalIndex))
                yield break; // locked — ignore taps on locked nodes

            LevelData level = catalog != null ? catalog.GetLevel(globalIndex) : null;
            if (level == null)
            {
                Debug.LogWarning($"[GameFlow] No level at global index {globalIndex}");
                yield break;
            }

            // Lives gate — like Candy Crush, entering a level costs/needs a life.
            if (saveManager != null && !saveManager.HasLife())
            {
                screenManager.Show(ScreenId.OutOfLives, asModal: true);
                yield break;
            }

            CurrentIndex = globalIndex;
            if (saveManager != null) saveManager.SetCurrentLevel(globalIndex); // resume point

            if (curtain != null) yield return curtain.FadeToBlack();

            gridManager.ClearGrid();
            levelController.StartLevel(level);
            if (cameraFramer != null) cameraFramer.Frame(level.width, level.height);

            screenManager.Show(ScreenId.GameplayHud, asModal: false, args: BuildLevelLabel(globalIndex));

            if (curtain != null) yield return curtain.FadeFromBlack();
        }

        private void OnLevelStateChanged(LevelState state)
        {
            if (state == LevelState.Won)
            {
                StartCoroutine(OnWonRoutine());
            }
            else if (state == LevelState.Lost)
            {
                if (saveManager != null) saveManager.SpendLife(); // failing a level costs a heart
                screenManager.Show(ScreenId.Lose, asModal: true);
            }
        }

        private IEnumerator OnWonRoutine()
        {
            int movesUsed = levelController.MovesUsed;
            int stars = StarRating.Evaluate(movesUsed, levelController.CurrentLevel);

            if (saveManager != null)
            {
                saveManager.SetLevelResult(CurrentIndex, stars, movesUsed);
                saveManager.UnlockNext(CurrentIndex);
                saveManager.AddCoins(coinsPerWin);
                saveManager.RecordWin(movesUsed);
            }

            // Small beat before the modal so the final water-fill reads on screen.
            yield return new WaitForSecondsRealtime(0.4f);
            screenManager.Show(ScreenId.Win, asModal: true, args: stars);
        }

        private string BuildLevelLabel(int globalIndex)
        {
            if (catalog != null && catalog.TryLocate(globalIndex, out _, out int local))
                return $"LEVEL {local + 1}";
            return $"LEVEL {globalIndex + 1}";
        }
    }
}
