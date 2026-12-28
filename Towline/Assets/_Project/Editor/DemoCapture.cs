using System.Collections;
using System.IO;
using System.Linq;
using Towline.Combat;
using Towline.Core;
using Towline.Flow;
using Towline.Sandbox;
using Towline.Screens;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Towline.EditorTools
{
    /// <summary>Drives and fires by itself while saving pictures to Logs/Demo. Press Play first.</summary>
    public static class DemoCapture
    {
        private const string BestScoreKey = "round.bestScore";

        private static IEnumerator _run;
        private static float _wait;
        private static int _best;
        private static bool _firing;
        private static WeaponComponent _gun;

        [MenuItem("Towline/Record Demo Pictures")]
        private static void Begin()
        {
            Directory.CreateDirectory("Logs/Demo");
            Application.runInBackground = true; // Keeps going while another window is in front.
            _run = Run();
            _wait = 0f;
            _firing = false;
            _gun = Object.FindObjectsOfType<WeaponComponent>().Single(item => item.Weapon.Config.usesAccuracySystem);
            _best = PlayerPrefs.GetInt(BestScoreKey, 0);
            EditorApplication.update += Step;
        }

        private static void Step()
        {
            if (!EditorApplication.isPlaying || _run == null)
            {
                EditorApplication.update -= Step;
                return;
            }

            if (_firing)
            {
                PointAtNearestEnemy();
            }

            if (Time.unscaledTime < _wait)
            {
                return;
            }

            if (_run.MoveNext())
            {
                _wait = Time.unscaledTime + (float)_run.Current;
                return;
            }

            EditorApplication.update -= Step;
            PlayerPrefs.SetInt(BestScoreKey, _best); // The recording's score is nobody's record.
            EditorApplication.isPlaying = false;
        }

        private static IEnumerator Run()
        {
            IPlayerInputService input = ServiceLocator.Get<IPlayerInputService>();
            GameFlowService flow = ServiceLocator.Get<GameFlowService>();
            SandboxController sandbox = Object.FindObjectOfType<SandboxController>();
            if (flow.State == GameState.Splash)
            {
                Shot("00-splash");
                yield return 0.3f;
                flow.GoHome();
            }

            yield return 4f;
            Shot("01-home");
            yield return 0.3f;
            SettingsScreenComponent settings = Object.FindObjectOfType<SettingsScreenComponent>();
            settings.Open();
            yield return 0.3f;
            Shot("01-settings");
            yield return 0.3f;
            settings.GetComponentsInChildren<Button>().Single(item => item.name.Contains("Close")).onClick.Invoke();
            flow.Play();
            yield return 2.2f;
            Shot("02-start");
            yield return 0.2f;
            flow.Pause();
            yield return 0.4f;
            Shot("02-pause");
            yield return 0.3f;
            flow.Resume();

            // West up the ramp and over the hill, then back into town and over the stone bridge.
            input.SetTouchMove(new Vector2(-1f, -1f));
            yield return 5f;
            Shot("03-ramp");
            yield return 2.5f;
            Shot("04-hill");
            input.SetTouchMove(new Vector2(1f, 1f));
            _firing = true;
            for (int i = 0; i < 12; i++)
            {
                yield return 1.5f;
                Shot("05-town-" + i);
            }

            input.SetTouchMove(Vector2.zero);
            for (int i = 0; i < 2; i++)
            {
                sandbox.Spawn(SandboxTargetType.MovingTank);
                sandbox.Spawn(SandboxTargetType.MovingPlane);
            }

            yield return 2f;
            for (int i = 0; i < 9; i++)
            {
                yield return 0.7f;
                Shot("06-fight-" + i);
            }

            _firing = false;
            input.SetTouchAim(Vector2.zero, false);
            Object.FindObjectsOfType<HealthComponent>().Single(item => item.IsPlayer).ApplyDamage(10000f);
            yield return 2.2f;
            Shot("07-result");
            yield return 0.5f;

            // And once more to the other ending.
            flow.Play();
            yield return 1f;
            ServiceLocator.Get<RoundService>().Tick(1000f);
            yield return 2.2f;
            Shot("08-extracted");
            yield return 0.5f;
        }

        private static void PointAtNearestEnemy()
        {
            ITarget nearest = ServiceLocator.Get<ITargetRegistryService>().Targets.Where(item => item.IsArmed)
                .OrderBy(item => Vector3.Distance(item.Position, _gun.Origin)).FirstOrDefault();
            Camera camera = Camera.main;
            if (nearest != null && camera != null)
            {
                Vector3 way = camera.WorldToScreenPoint(nearest.Position) - camera.WorldToScreenPoint(_gun.Origin);
                ServiceLocator.Get<IPlayerInputService>().SetTouchAim(((Vector2)way).normalized, true);
            }
        }

        private static void Shot(string name)
        {
            ScreenCapture.CaptureScreenshot($"Logs/Demo/{name}.png");
        }
    }
}
