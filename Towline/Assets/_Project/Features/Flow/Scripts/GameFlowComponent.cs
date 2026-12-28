using System.Collections;
using Towline.Combat;
using Towline.Core;
using Towline.Sandbox;
using Towline.Settings;
using UnityEngine;

namespace Towline.Flow
{
    /// <summary>Carries out what the flow decides: places the unit, freezes time, moves the camera, ends the round.</summary>
    [DefaultExecutionOrder(-10)]
    public sealed class GameFlowComponent : MonoBehaviour
    {
        private const float WreckSeconds = 1.3f;
        private const float WreckTimeScale = 0.35f;

        [SerializeField] private SandboxController sandbox;
        [SerializeField] private HealthComponent unit;
        [SerializeField] private CameraFollowComponent followCamera;
        [SerializeField] private RoundConfig config;
        [Tooltip("How long the splash screen stays before it opens the home screen.")]
        [SerializeField] private float splashSeconds = 2.6f;

        private GameFlowService _flow;
        private RoundService _round;
        private IPlayerInputService _input;
        private IGameSettingsService _settings;

        private void Start()
        {
            _flow = ServiceLocator.Get<GameFlowService>();
            _round = ServiceLocator.Get<RoundService>();
            _input = ServiceLocator.Get<IPlayerInputService>();
            _settings = ServiceLocator.Get<IGameSettingsService>();
            ServiceLocator.Get<TargetSpawnerService>().Destroyed += _round.ReportKill;
            _round.WaveStarted += OnWaveStarted;
            _flow.RoundStarting += OnRoundStarting;
            _flow.StateChanged += OnStateChanged;
            _settings.Changed += ApplySettings;
            unit.Health.Damaged += OnUnitDamaged;
            unit.Health.Died += OnUnitDied;
            ApplySettings();
            OnStateChanged(_flow.State);
            StartCoroutine(LeaveSplash());
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (_flow.State == GameState.Playing && unit.Health.IsAlive)
            {
                _round.Tick(Time.deltaTime);
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                _flow.Pause();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _flow?.Pause();
            }
        }

        private IEnumerator LeaveSplash()
        {
            yield return new WaitForSecondsRealtime(splashSeconds);
            if (_flow.State == GameState.Splash)
            {
                _flow.GoHome();
            }
        }

        private void OnRoundStarting()
        {
            StopAllCoroutines();
            unit.Health.Restore(config.armour);
            sandbox.ResetSandbox();
        }

        private void OnStateChanged(GameState state)
        {
            Time.timeScale = state == GameState.Paused ? 0f : 1f;
            _input.Enabled = state == GameState.Playing;
            followCamera.IsShowcase = state == GameState.Splash || state == GameState.Home || state == GameState.Result;
            if (state == GameState.Home)
            {
                sandbox.ClearSandbox();
            }
            else if (state == GameState.Result)
            {
                ServiceLocator.Get<TargetSpawnerService>().Clear();
                ServiceLocator.Get<IProjectilePool>().ClearAll();
            }
        }

        private void OnWaveStarted(int wave)
        {
            for (int i = 0; i < config.extraTanksPerWave; i++)
            {
                sandbox.Spawn(SandboxTargetType.MovingTank);
            }

            for (int i = 0; i < config.extraPlanesPerWave; i++)
            {
                sandbox.Spawn(SandboxTargetType.MovingPlane);
            }
        }

        private void OnUnitDamaged()
        {
            followCamera.Shake(0.18f);
        }

        private void OnUnitDied()
        {
            StartCoroutine(Wreck());
        }

        /// <summary>A moment of slow motion on the explosion before the result appears.</summary>
        private IEnumerator Wreck()
        {
            _input.Enabled = false;
            ServiceLocator.Get<IEffects>().Explosion(followCamera.Focus);
            Time.timeScale = WreckTimeScale;
            yield return new WaitForSecondsRealtime(WreckSeconds);
            _round.ReportUnitLost();
        }

        private void ApplySettings()
        {
            followCamera.ShakeEnabled = _settings.ScreenShake;
        }
    }
}
