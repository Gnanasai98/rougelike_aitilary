using Towline.Accuracy;
using Towline.Combat;
using Towline.Core;
using Towline.Flow;
using Towline.Sandbox;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.Debugging
{
    /// <summary>
    /// Test panel. Keys: 1-4 spawn targets, F1-F3 force a stance, F4 back to normal, R reset, Tab show or hide.
    /// </summary>
    public sealed class DebugMenuComponent : MonoBehaviour
    {
        [SerializeField] private SandboxController sandbox;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button toggleButton;
        [SerializeField] private Button[] spawnButtons;
        [Tooltip("Moving, Idle, Deployed, Auto.")]
        [SerializeField] private Button[] stanceButtons;
        [SerializeField] private Button resetButton;
        [SerializeField] private Text statsText;

        private readonly PerformanceMonitorService _performance = new PerformanceMonitorService();
        private IAccuracyService _accuracy;
        private IProjectilePool _projectiles;
        private TargetSpawnerService _spawner;
        private GameFlowService _flow;

        private void Start()
        {
            gameObject.SetActive(Debug.isDebugBuild);
            _accuracy = ServiceLocator.Get<IAccuracyService>();
            _projectiles = ServiceLocator.Get<IProjectilePool>();
            _spawner = ServiceLocator.Get<TargetSpawnerService>();
            _flow = ServiceLocator.Get<GameFlowService>();

            toggleButton.onClick.AddListener(TogglePanel);
            resetButton.onClick.AddListener(sandbox.ResetSandbox);
            for (int i = 0; i < spawnButtons.Length; i++)
            {
                int index = i;
                spawnButtons[i].onClick.AddListener(() => sandbox.Spawn((SandboxTargetType)index));
            }

            for (int i = 0; i < stanceButtons.Length; i++)
            {
                int index = i;
                stanceButtons[i].onClick.AddListener(() => SelectStance(index));
            }
        }

        private void Update()
        {
            _performance.Tick(Time.unscaledDeltaTime);
            if (_flow.State == GameState.Playing)
            {
                ReadHotkeys();
            }

            if (panel.activeSelf)
            {
                statsText.text =
                    $"{_performance.FramesPerSecond:0} fps, worst {_performance.SlowestFrameMilliseconds:0} ms\n" +
                    $"Shells {_projectiles.ActiveCount}   Targets {_spawner.AliveCount}   Kills {_spawner.DestroyedCount}";
                HighlightStance();
            }
        }

        private void ReadHotkeys()
        {
            for (int i = 0; i < spawnButtons.Length; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    sandbox.Spawn((SandboxTargetType)i);
                }
            }

            for (int i = 0; i < stanceButtons.Length; i++)
            {
                if (Input.GetKeyDown(KeyCode.F1 + i))
                {
                    SelectStance(i);
                }
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                sandbox.ResetSandbox();
            }

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                TogglePanel();
            }
        }

        private void TogglePanel()
        {
            panel.SetActive(!panel.activeSelf);
        }

        private void SelectStance(int index)
        {
            _accuracy.ForceStance(index < 3 ? (CombatStance?)index : null);
        }

        private void HighlightStance()
        {
            int active = _accuracy.ForcedStance.HasValue ? (int)_accuracy.ForcedStance.Value : 3;
            for (int i = 0; i < stanceButtons.Length; i++)
            {
                stanceButtons[i].image.color = i == active ? Palette.Accent : Palette.Paper;
            }
        }
    }
}
