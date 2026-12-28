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
        [SerializeField] private GameObject lookoutBadge;
        [SerializeField] private GameObject bossPanel;
        [SerializeField] private Image bossFill;
        [SerializeField] private Text bossText;

        private LevelRunService _run;
        private LevelUpgradeService _upgrades;
        private float _shownArmour = 1f;
        private float _bannerLeft;
        private float _hurt;

        private void Start()
        {
            LevelFlowService flow = ServiceLocator.Get<LevelFlowService>();
            _run = ServiceLocator.Get<LevelRunService>();
            _upgrades = ServiceLocator.Get<LevelUpgradeService>();
            _run.WaveStarted += OnWaveStarted;
            flow.LevelStarting += level => OnLevelStarting(level, flow.Levels[level]);
            unit.Health.Damaged += () => _hurt = 1f;
            pauseButton.onClick.AddListener(flow.Pause);
        }

        private void Update()
        {
            if (_run.Level == null)
            {
                return;
            }

            waveText.text = $"WAVE {Mathf.Max(1, _run.Wave)}/{_run.WaveCount}";
            leftText.text = _run.EnemiesLeft == 0 ? "CLEAR" : $"{_run.EnemiesLeft} LEFT";
            lookoutBadge.SetActive(controller.IsOnLookout);
            ShowArmour();
            ShowBoss();
            _bannerLeft -= Time.deltaTime;
            float alpha = Mathf.Clamp01(_bannerLeft * 3f) * Mathf.Clamp01((BannerSeconds - _bannerLeft) * 6f);
            bannerText.color = Palette.WithAlpha(Palette.Accent, alpha);
            bannerHint.color = Palette.WithAlpha(Palette.Paper, alpha);
        }

        private void ShowArmour()
        {
            float armour = unit.Health.Fraction;
            _shownArmour = Mathf.MoveTowards(_shownArmour, armour, Time.deltaTime * 1.5f);
            armourFill.rectTransform.anchorMax = new Vector2(_shownArmour, 1f);
            armourFill.color = armour > 0.5f ? Palette.Good : armour > 0.25f ? Palette.Accent : Palette.Danger;
            armourText.text = Mathf.CeilToInt(armour * _upgrades.Armour).ToString();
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
