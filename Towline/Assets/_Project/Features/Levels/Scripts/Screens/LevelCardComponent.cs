using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    /// <summary>
    /// One level on the home screen: its picture, name, goal, bonus, the upgrades it takes and the best grade. A closed
    /// level shows a lock, which breaks open in front of the player once the level before it is won.
    /// </summary>
    public sealed class LevelCardComponent : MonoBehaviour
    {
        private const float ClosedAlpha = 0.4f;
        private const float WaitSeconds = 0.9f;
        private const float RattleSeconds = 0.8f;
        private const float FallSeconds = 0.55f;
        private static readonly Color Enough = new Color(0.18f, 0.5f, 0.13f);
        private static readonly Color ClosedPicture = new Color(0.42f, 0.47f, 0.52f);

        [SerializeField] private int level;
        [SerializeField] private Button playButton;
        [SerializeField] private Image picture;
        [SerializeField] private Text titleText;
        [SerializeField] private Text goalText;
        [SerializeField] private Text upgradesText;
        [SerializeField] private Text gradeText;
        [SerializeField] private GameObject bonus;
        [SerializeField] private Text bonusCoinsText;
        [SerializeField] private Text bonusDiamondsText;
        [SerializeField] private GameObject bossSign;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private GameObject lockSign;
        [SerializeField] private RectTransform padlock;
        [SerializeField] private CanvasGroup padlockGroup;
        [SerializeField] private UiConfettiComponent confetti;

        private LevelFlowService _flow;
        private LevelProgressService _progress;
        private LevelShopService _shop;
        private LevelScreenComponent _screen;
        private Vector2 _padlockPlace;
        private float _opening = -1f;

        private void Start()
        {
            _flow = ServiceLocator.Get<LevelFlowService>();
            _progress = ServiceLocator.Get<LevelProgressService>();
            _shop = ServiceLocator.Get<LevelShopService>();
            _screen = GetComponentInParent<LevelScreenComponent>();
            _padlockPlace = padlock.anchoredPosition;
            _progress.Changed += Show;
            _flow.StateChanged += OnStateChanged;
            playButton.onClick.AddListener(() => _flow.Play(level));
            Show();
            OnStateChanged(_flow.State);
        }

        private void Update()
        {
            if (_opening < 0f || _screen.SecondsShown < WaitSeconds)
            {
                return;
            }

            float before = _opening;
            _opening += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (_opening < RattleSeconds)
            {
                float strength = _opening / RattleSeconds;
                padlock.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_opening * 55f) * 16f * strength);
                padlock.localScale = Vector3.one * (1f + 0.35f * strength);
                return;
            }

            if (before < RattleSeconds)
            {
                confetti.Play();
                lockSign.SetActive(false);
                playButton.gameObject.SetActive(true);
                playButton.GetComponent<UiPressComponent>().Pop();
            }

            float fall = Mathf.Clamp01((_opening - RattleSeconds) / FallSeconds);
            padlock.anchoredPosition = _padlockPlace + new Vector2(60f * fall, 90f * Ease.Hop(fall) - 260f * fall * fall);
            padlock.localRotation = Quaternion.Euler(0f, 0f, -140f * fall);
            padlockGroup.alpha = 1f - fall * fall;
            content.alpha = Mathf.Lerp(ClosedAlpha, 1f, fall);
            picture.color = Color.Lerp(ClosedPicture, Color.white, fall);
            if (fall >= 1f)
            {
                _opening = -1f;
                Show();
            }
        }

        private void OnStateChanged(LevelState state)
        {
            if (state != LevelState.Home || !_progress.TryCelebrateOpening(level))
            {
                return;
            }

            _opening = 0f;
            ShowLock(true);
        }

        private void Show()
        {
            LevelConfig config = _flow.Levels[level];
            bool won = _progress.IsWon(level);
            int steps = _shop.StepsOwned;
            titleText.text = config.title;
            goalText.text = config.goal;
            gradeText.text = won ? _progress.GradeOf(level).ToString() : "";
            bossSign.SetActive(config.hasBoss && !won);
            bonus.SetActive(!won);
            bonusCoinsText.text = config.winCoins.ToString();
            bonusDiamondsText.text = config.winDiamonds.ToString();
            upgradesText.text = $"UPGRADES: {steps}, GOOD WITH {config.recommendedSteps}";
            upgradesText.color = steps >= config.recommendedSteps ? Enough : Palette.Danger;
            if (_opening < 0f)
            {
                ShowLock(!_progress.IsOpen(level));
            }
        }

        private void ShowLock(bool closed)
        {
            content.alpha = closed ? ClosedAlpha : 1f;
            picture.color = closed ? ClosedPicture : Color.white;
            lockSign.SetActive(closed);
            playButton.gameObject.SetActive(!closed);
            padlock.gameObject.SetActive(closed);
            padlock.anchoredPosition = _padlockPlace;
            padlock.localRotation = Quaternion.identity;
            padlock.localScale = Vector3.one;
            padlockGroup.alpha = 1f;
        }
    }
}
