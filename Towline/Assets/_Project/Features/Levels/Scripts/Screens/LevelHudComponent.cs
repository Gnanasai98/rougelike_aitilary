using Towline.Combat;
using Towline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Levels
{
    /// <summary>Armour, wave counter, wave notice and the boss bar during a level.</summary>
    public sealed class LevelHudComponent : MonoBehaviour
    {
        private const float BannerSeconds = 3.4f;
        private const float HintSlide = -700f;
        private const float ShakeDistance = 7f;

        [SerializeField] private HealthComponent unit;
        [SerializeField] private LevelControllerComponent controller;
        [SerializeField] private LevelEnemyFactoryComponent enemies;
        [SerializeField] private Text waveText;
        [SerializeField] private Text leftText;
        [SerializeField] private Image armourFill;
        [SerializeField] private Text armourText;
        [SerializeField] private Text bannerText;
        [SerializeField] private Text bannerHint;
        [SerializeField] private Image damageVignette;
        [SerializeField] private Button pauseButton;
        [Tooltip("Shown on strong and on risky ground.")]
        [SerializeField] private GameObject strongBadge;
        [SerializeField] private Text strongText;
        [SerializeField] private GameObject riskyBadge;
        [SerializeField] private Text riskyText;
        [SerializeField] private RectTransform armourPanel;
        [SerializeField] private GameObject bossPanel;
        [SerializeField] private Image bossFill;
        [SerializeField] private Text bossText;

        private LevelRunService _run;
        private LevelUpgradeService _upgrades;
        private float _shownArmour = 1f;
        private float _bannerLeft;
        private float _hurt;
        private float _shake;
        private float _badge;
        private Vector2 _armourPlace;
        private LevelZoneComponent _zone;
        private int _shownLeft = -1;
        private float _leftJump;

        private void Start()
        {
            LevelFlowService flow = ServiceLocator.Get<LevelFlowService>();
            _run = ServiceLocator.Get<LevelRunService>();
            _upgrades = ServiceLocator.Get<LevelUpgradeService>();
            _run.WaveStarted += OnWaveStarted;
            flow.LevelStarting += level => OnLevelStarting(level, flow.Levels[level]);
            _armourPlace = armourPanel.anchoredPosition;
            unit.Health.Damaged += () => _hurt = _shake = 1f;
            pauseButton.onClick.AddListener(flow.Pause);
        }

        private void Update()
        {
            if (_run.Level == null)
            {
                return;
            }

            waveText.text = $"WAVE {Mathf.Max(1, _run.Wave)}/{_run.WaveCount}";
            ShowEnemiesLeft();
            ShowZone();
            ShowArmour();
            ShowBoss();
            _bannerLeft -= Time.deltaTime;
            float alpha = Mathf.Clamp01(_bannerLeft * 3f) * Mathf.Clamp01((BannerSeconds - _bannerLeft) * 6f);
            bannerText.color = Palette.WithAlpha(Palette.Accent, alpha);
            bannerHint.color = Palette.WithAlpha(Palette.Paper, alpha);
            // The title drops in with a bounce, and the hint slides after it.
            float shown = BannerSeconds - _bannerLeft;
            bannerText.transform.localScale = Vector3.one * Mathf.LerpUnclamped(1.8f, 1f, Ease.OutBack(shown / 0.4f));
            bannerHint.rectTransform.anchoredPosition = new Vector2(
                (1f - Ease.Out((shown - 0.15f) / 0.45f)) * HintSlide, bannerHint.rectTransform.anchoredPosition.y);
        }

        private void ShowEnemiesLeft()
        {
            if (_shownLeft != _run.EnemiesLeft)
            {
                _shownLeft = _run.EnemiesLeft;
                _leftJump = 1f;
            }

            _leftJump = Mathf.MoveTowards(_leftJump, 0f, Time.deltaTime * 4f);
            leftText.text = _shownLeft == 0 ? "CLEAR" : $"{_shownLeft} LEFT";
            leftText.transform.localScale = Vector3.one * (1f + 0.3f * Ease.Hop(_leftJump));
        }

        private void ShowZone()
        {
            if (_zone != controller.Zone)
            {
                _zone = controller.Zone;
                _badge = 0f;
            }

            bool strong = _zone != null && _zone.Kind == LevelZoneKind.Strong;
            bool risky = _zone != null && _zone.Kind == LevelZoneKind.Risky;
            strongBadge.SetActive(strong);
            riskyBadge.SetActive(risky);
            _badge += Time.deltaTime;
            Vector3 scale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, Ease.OutBack(_badge / 0.3f));
            strongBadge.transform.localScale = scale;
            riskyBadge.transform.localScale = scale;
            if (_zone != null)
            {
                (strong ? strongText : riskyText).text = _zone.Notice;
            }
        }

        private void ShowArmour()
        {
            float armour = unit.Health.Fraction;
            _shownArmour = Mathf.MoveTowards(_shownArmour, armour, Time.deltaTime * 1.5f);
            armourFill.rectTransform.anchorMax = new Vector2(_shownArmour, 1f);
            armourFill.color = armour > 0.5f ? Palette.Good : armour > 0.25f ? Palette.Accent : Palette.Danger;
            armourText.text = Mathf.CeilToInt(armour * _upgrades.Armour).ToString();
            _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 3.5f);
            armourPanel.anchoredPosition = _armourPlace + Random.insideUnitCircle * (ShakeDistance * _shake * _shake);
            _hurt = Mathf.MoveTowards(_hurt, armour < 0.25f ? 0.35f : 0f, Time.deltaTime * 2.2f);
            damageVignette.color = Palette.WithAlpha(Palette.Danger, _hurt * 0.3f);
        }

        private void ShowBoss()
        {
            BomberComponent boss = enemies.Boss;
            bool shown = boss != null && boss.IsAlive;
            bossPanel.SetActive(shown);
            if (!shown)
            {
                return;
            }

            bossFill.rectTransform.anchorMax = new Vector2(boss.HealthLeft, 1f);
            bossFill.color = boss.IsBayOpen ? Palette.Accent : boss.IsFurious ? Palette.Danger : Palette.EnemyGrey;
            bossText.text = boss.IsBayOpen
                ? "BOMB BAY OPEN: PLANT AND FIRE"
                : $"{(boss.IsFurious ? "BOMBER FURIOUS" : "BOMBER ARMOURED")}: MOVE. NEXT RUN IN {Mathf.CeilToInt(boss.SecondsToDrop)}";
            bossText.color = boss.IsBayOpen ? Palette.Accent : Palette.Paper;
        }

        private void OnLevelStarting(int level, LevelConfig config)
        {
            _shownArmour = 1f;
            _hurt = 0f;
            ShowBanner($"LEVEL {level + 1}: {config.title}", config.goal);
        }

        private void OnWaveStarted(int wave)
        {
            string hint = _run.Level.waves[wave - 1].hint;
            ShowBanner(wave == _run.WaveCount ? "LAST WAVE" : $"WAVE {wave}", hint);
        }

        private void ShowBanner(string title, string hint)
        {
            bannerText.text = title;
            bannerHint.text = hint;
            _bannerLeft = BannerSeconds;
        }
    }
}
