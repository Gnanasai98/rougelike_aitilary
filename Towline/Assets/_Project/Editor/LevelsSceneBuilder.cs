using System.IO;
using System.Linq;
using Towline.Accuracy;
using Towline.Combat;
using Towline.Core;
using Towline.Deployment;
using Towline.Flow;
using Towline.Levels;
using Towline.Persistence;
using Towline.Sandbox;
using Towline.Suspension;
using Towline.Towing;
using Towline.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Towline.EditorTools
{
    /// <summary>
    /// Creates the scene with the three hand-made levels. It starts from a copy of the sandbox scene file, so the unit,
    /// camera, light and controls match, and only ever reads the sandbox itself.
    /// </summary>
    public static class LevelsSceneBuilder
    {
        private const string SourcePath = BuilderAssets.Root + "/Scenes/Sandbox.unity";
        private const string ScenePath = BuilderAssets.Root + "/Scenes/Levels.unity";
        private const float CameraYaw = 20f;

        [MenuItem("Towline/Build Levels Scene (overwrites the level layouts)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            File.Copy(SourcePath, ScenePath, true);
            AssetDatabase.ImportAsset(ScenePath);
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Object.DestroyImmediate(Root(scene, "World"));
            LevelPieces.Forget();
            Connect(scene, LevelAreaBuilder.Build(CameraYaw));

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild();
            LandscapeGameView.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log("Towline: levels scene built.");
        }

        [MenuItem("Towline/Open Levels Scene")]
        private static void Open()
        {
            Open(ScenePath);
        }

        [MenuItem("Towline/Open Sandbox Scene")]
        private static void OpenSandbox()
        {
            Open(SourcePath);
        }

        private static void Open(string path)
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }
        }

        private static void Connect(Scene scene, LevelAreaComponent[] areas)
        {
            GameObject unit = Root(scene, "PlayerUnit");
            VehicleComponent vehicle = unit.GetComponentInChildren<VehicleComponent>();
            TowingComponent trailer = unit.GetComponentInChildren<TowingComponent>();
            HealthComponent armour = unit.GetComponent<HealthComponent>();
            WeaponComponent antiAir = trailer.GetComponent<WeaponComponent>();
            CameraFollowComponent followCamera = Root(scene, "Main Camera").GetComponent<CameraFollowComponent>();
            BuilderAssets.Wire(followCamera, "yaw", CameraYaw);

            GameObject systems = Root(scene, "Sandbox");
            systems.name = "Levels";
            Object.DestroyImmediate(systems.GetComponent<GameFlowComponent>());
            Object.DestroyImmediate(systems.GetComponent<SandboxController>());
            Object.DestroyImmediate(systems.GetComponent<SandboxBootstrapComponent>());
            Object.DestroyImmediate(systems.GetComponentInChildren<TargetFactoryComponent>().gameObject);

            LevelEnemyFactoryComponent enemies = new GameObject("Enemies").AddComponent<LevelEnemyFactoryComponent>();
            enemies.transform.SetParent(systems.transform, false);
            BuilderAssets.Wire(enemies, "enemies", LevelEnemyBuilder.Build(), "player", vehicle.transform,
                "bomber", BuilderAssets.Config<BomberConfig>("Levels", "BomberConfig"));

            LevelPickupsComponent pickups = new GameObject("Pickups").AddComponent<LevelPickupsComponent>();
            pickups.transform.SetParent(systems.transform, false);
            BuilderAssets.Wire(pickups, "coin", LevelEnemyBuilder.Pickup("Coin"), "diamond", LevelEnemyBuilder.Pickup("Diamond"),
                "player", vehicle.transform);

            LevelControllerComponent controller = systems.AddComponent<LevelControllerComponent>();
            BuilderAssets.Wire(controller, "areas", areas.Cast<Object>().ToArray(), "enemies", enemies,
                "pickups", pickups, "vehicle", vehicle, "trailer", trailer, "unit", armour, "antiAirGun", antiAir, "followCamera", followCamera);
            Bootstrap(systems, vehicle.gameObject, trailer.gameObject);
            Paint(unit);
            LevelScreensBuilder.Build(Root(scene, "HUD").transform, armour, controller, enemies, pickups);
        }

        private static void Bootstrap(GameObject systems, GameObject vehicle, GameObject trailer)
        {
            BuilderAssets.Wire(systems.AddComponent<LevelBootstrapComponent>(),
                "persistence", systems.AddComponent<PersistenceManagerComponent>(),
                "levels", LevelContent.Build(),
                "upgrades", LevelUpgradeContent.Build(),
                "vehicleConfig", BuilderAssets.Config<VehicleConfig>("Vehicle", "VehicleConfig"),
                "towingConfig", BuilderAssets.Config<TowingConfig>("Towing", "TowingConfig"),
                "accuracyConfig", BuilderAssets.Config<AccuracyConfig>("Levels", "LevelAccuracyConfig", config =>
                {
                    // The spread visibly closes after planting instead of snapping shut.
                    config.idleAccuracy = 0.6f;
                    config.deployedRampSeconds = 0.9f;
                }),
                "deploymentConfig", BuilderAssets.Config<DeploymentConfig>("Levels", "LevelDeploymentConfig", config =>
                {
                    // Planting is a decision here, slower than in the sandbox.
                    config.deploySeconds = 1.35f;
                    config.undeploySeconds = 0.7f;
                }),
                "antiAirConfig", BuilderAssets.Config<WeaponConfig>("Combat", "AntiAirGun"),
                "cannonConfig", BuilderAssets.Config<WeaponConfig>("Combat", "GroundCannon"),
                "accuracyComponent", trailer.GetComponent<AccuracyComponent>(),
                "deploymentComponent", trailer.GetComponent<DeploymentComponent>(),
                "antiAirGun", trailer.GetComponent<WeaponComponent>(),
                "groundCannon", vehicle.GetComponent<WeaponComponent>(),
                "vehicleSuspension", vehicle.GetComponent<SuspensionComponent>(),
                "trailerSuspension", trailer.GetComponent<SuspensionComponent>(),
                "projectiles", systems.GetComponentInChildren<ProjectilePoolComponent>(),
                "effects", systems.GetComponentInChildren<EffectsComponent>());
        }

        private static void Paint(GameObject unit)
        {
            BuilderAssets.Wire(unit.AddComponent<PaintSchemeComponent>(),
                "standard", new Object[]
                {
                    BuilderAssets.Painted("Tractor"), BuilderAssets.Painted("Trailer"), BuilderAssets.PaintedOverlay("Trailer")
                },
                "desert", new Object[]
                {
                    BuilderAssets.Painted("Tractor_Desert"), BuilderAssets.Painted("Trailer_Desert"),
                    BuilderAssets.PaintedOverlay("Trailer_Desert")
                },
                "renderers", unit.GetComponentsInChildren<MeshRenderer>(true).Cast<Object>().ToArray());
        }

        /// <summary>The sandbox keeps its place as the first scene of the build.</summary>
        private static void AddToBuild()
        {
            if (EditorBuildSettings.scenes.All(item => item.path != ScenePath))
            {
                EditorBuildSettings.scenes = EditorBuildSettings.scenes
                    .Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
            }
        }

        private static GameObject Root(Scene scene, string name)
        {
            return scene.GetRootGameObjects().Single(item => item.name == name);
        }
    }
}
