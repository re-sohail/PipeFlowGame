using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PipeFlow.App;
using PipeFlow.Save;

namespace PipeFlow.UI
{
    /// <summary>Title screen: Play button plus a coin display. Forwards taps to GameFlow.</summary>
    public class MainMenuScreen : UIScreen
    {
        [SerializeField] private GameFlow gameFlow;
        [SerializeField] private SaveManager saveManager;
        [SerializeField] private Button playButton;
        [SerializeField] private TMP_Text coinsText;

        protected override void Awake()
        {
            base.Awake();
            if (playButton != null) playButton.onClick.AddListener(OnPlay);
        }

        public override void OnBeforeShow(object args)
        {
            RefreshCoins();
        }

        private void OnPlay()
        {
            if (gameFlow != null) gameFlow.OnPlayPressed();
        }

        private void RefreshCoins()
        {
            if (coinsText != null && saveManager != null)
                coinsText.text = saveManager.Coins.ToString();
        }
    }
}
