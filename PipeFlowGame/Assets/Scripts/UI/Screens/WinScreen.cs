using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PipeFlow.App;

namespace PipeFlow.UI
{
    /// <summary>
    /// Level-complete modal. Shows stars earned (passed in as an int via
    /// OnBeforeShow) and offers Next / Replay / Menu. Real star-pop animation,
    /// coin fly, and the "tree grows" beat come in the art/juice milestone.
    /// </summary>
    public class WinScreen : UIScreen
    {
        [SerializeField] private GameFlow gameFlow;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text starsText;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button menuButton;

        protected override void Awake()
        {
            base.Awake();
            if (nextButton != null) nextButton.onClick.AddListener(() => gameFlow.OnNextPressed());
            if (replayButton != null) replayButton.onClick.AddListener(() => gameFlow.OnReplayPressed());
            if (menuButton != null) menuButton.onClick.AddListener(() => gameFlow.OnBackToLevelSelect());
        }

        public override void OnBeforeShow(object args)
        {
            int stars = args is int s ? Mathf.Clamp(s, 0, 3) : 0;
            if (starsText != null)
                starsText.text = new string('★', stars) + new string('☆', 3 - stars);
            if (titleText != null)
                titleText.text = "Level Complete!";
        }
    }
}
