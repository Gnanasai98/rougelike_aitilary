using System.Collections.Generic;
using System.Linq;
using Towline.Accuracy;
using Towline.Combat;
using Towline.Core;
using Towline.Deployment;
using Towline.Flow;
using Towline.Sandbox;
using Towline.Suspension;
using Towline.Towing;
using Towline.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Towline.EditorTools
{
    /// <summary>
    /// Recreates the player unit, targets, effects, lights and HUD. Tuning assets are kept, and so is the "World"
    /// object, so terrain arranged by hand survives. Only the terrain command replaces that.
    /// </summary>
    public static class SandboxSceneBuilder
    {
        private const string ScenePath = BuilderAssets.Root + "/Scenes/Sandbox.unity";
        private const int IgnoreRaycastLayer = 2;
        private static readonly Color ArtilleryShell = new Color(0.16f, 0.82f, 1f);
        private static readonly Color EnemyShell = new Color(1f, 0.2f, 0.14f);

        [MenuItem("Towline/Rebuild Sandbox Scene (keeps the terrain)")]
        public static void Build()
        {
            Build(false);
        }

        [MenuItem("Towline/Rebuild Terrain And Sandbox (overwrites the terrain)")]
        public static void BuildWithTerrain()
        {
            Build(true);
        }

        private static void Build(bool newTerrain)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            NameLayers();
            BuilderAssets.Folder(BuilderAssets.Root + "/Scenes");
            bool exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
            Scene scene = exists
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            bool hasTerrain = false;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == TerrainBuilder.RootName && !newTerrain)
                {
                    hasTerrain = true;
                    continue;
                }

                Object.DestroyImmediate(root);
            }

            if (!hasTerrain)
            {
                TerrainBuilder.Build();
            }

            BuildLighting();
            Transform unit = new GameObject("PlayerUnit").transform;
            HealthComponent armour = unit.gameObject.AddComponent<HealthComponent>();
            BuilderAssets.Wire(armour, "maximum", 100f, "isPlayer", true);
            GameObject vehicle = BuildVehicle(unit, out WeaponComponent cannon, out Transform hitch);
            GameObject trailer = BuildTrailer(unit, vehicle.transform, hitch, out WeaponComponent antiAir);
            CameraFollowComponent followCamera = BuildCamera(vehicle.transform);
            SandboxController sandbox = BuildSystems(vehicle, trailer, antiAir, cannon, followCamera);
            BuildFlow(sandbox, armour, followCamera);
            SandboxHudBuilder.Build(sandbox, antiAir, cannon, armour);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            LandscapeOnly();
            LandscapeGameView.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log("Towline: sandbox scene built.");
        }

        private static void NameLayers()
        {
            SerializedObject tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tags.FindProperty("layers");
            layers.GetArrayElementAtIndex(Layers.Ground).stringValue = "Ground";
            layers.GetArrayElementAtIndex(Layers.Blocker).stringValue = "Blocker";
            tags.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void LandscapeOnly()
        {
            Object settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0];
            SerializedObject player = new SerializedObject(settings);
            player.FindProperty("defaultScreenOrientation").intValue = (int)UIOrientation.AutoRotation;
            player.FindProperty("allowedAutorotateToLandscapeLeft").boolValue = true;
            player.FindProperty("allowedAutorotateToLandscapeRight").boolValue = true;
            player.FindProperty("allowedAutorotateToPortrait").boolValue = false;
            player.FindProperty("allowedAutorotateToPortraitUpsideDown").boolValue = false;
            player.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        private static void BuildLighting()
        {
            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Palette.Sun;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.transform.rotation = Quaternion.Euler(48f, 5f, 0f);

            RenderSettings.sun = sun;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.SkyAmbient;
            RenderSettings.ambientEquatorColor = Palette.MidAmbient;
            RenderSettings.ambientGroundColor = Palette.GroundAmbient;
            RenderSettings.fog = false;

            string path = BuilderAssets.Root + "/Art/SandboxVolume.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                Override<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
                Bloom bloom = Override<Bloom>(profile);
                bloom.intensity.Override(0.3f);
                bloom.threshold.Override(1.1f);
                Override<Vignette>(profile).intensity.Override(0.2f);
                ColorAdjustments color = Override<ColorAdjustments>(profile);
                color.saturation.Override(-4f);
                color.contrast.Override(6f);
                color.postExposure.Override(0f);
                AssetDatabase.SaveAssets();
            }

            Volume volume = new GameObject("PostProcessing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static T Override<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>();
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static GameObject BuildVehicle(Transform unit, out WeaponComponent cannon, out Transform hitch)
        {
            GameObject vehicle = new GameObject("Vehicle");
            vehicle.transform.SetParent(unit, false);
            GameObject model = BuilderAssets.Model("Tractor", vehicle.transform, Vector3.zero);
            hitch = BuilderAssets.Find(model, "Hitch");

            Transform chassis = Chassis(vehicle.transform, model, "Body", "Exhaust");
            Transform yaw = BuilderAssets.Pivot(BuilderAssets.Find(model, "CannonYaw"), chassis, Quaternion.identity);
            Transform pitch = BuilderAssets.Pivot(BuilderAssets.Find(model, "CannonPitch"), yaw, Quaternion.identity);
            Transform barrel = BuilderAssets.Pivot(BuilderAssets.Find(model, "CannonBarrel"), pitch, Quaternion.identity);
            Transform muzzle = BuilderAssets.Pivot(BuilderAssets.Find(model, "CannonMuzzle"), barrel, Quaternion.identity);
            Transform breech = BuilderAssets.Pivot(BuilderAssets.Find(model, "CannonBreech"), pitch, Quaternion.identity);

            Rigidbody body = vehicle.AddComponent<Rigidbody>();
            body.mass = 50f;
            body.drag = 0f;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints = RigidbodyConstraints.FreezeRotation;

            // Rounded and slippery, so the truck slides past things it clips instead of stopping dead.
            CapsuleCollider collider = vehicle.AddComponent<CapsuleCollider>();
            collider.direction = 2;
            collider.center = new Vector3(0f, 1.4f, 0f);
            collider.radius = 1.4f;
            collider.height = 4.9f;
            collider.sharedMaterial = new PhysicMaterial("Slippery")
            {
                staticFriction = 0f, dynamicFriction = 0f, frictionCombine = PhysicMaterialCombine.Minimum
            };

            ParticleSystem exhaust = Exhaust(BuilderAssets.Find(chassis.gameObject, "Exhaust"));
            BuilderAssets.Wire(vehicle.AddComponent<VehicleComponent>(), "exhaust", exhaust);
            Suspend(vehicle, model, chassis, "VehicleSuspension", 8, 0.42f, null, 1.13f, 2.2f);
            Tracks(vehicle, 2.35f, 1.12f, 1.13f);

            cannon = vehicle.AddComponent<WeaponComponent>();
            BuilderAssets.Wire(cannon, "slot", WeaponComponent.WeaponSlot.Ground, "yawPivot", yaw,
                "pitchPivot", pitch, "muzzles", new Object[] { muzzle }, "barrels", new Object[] { barrel },
                "breech", breech);
            SetLayer(vehicle, IgnoreRaycastLayer);
            return vehicle;
        }

        private static GameObject BuildTrailer(
            Transform unit, Transform vehicle, Transform hitch, out WeaponComponent antiAir)
        {
            GameObject trailer = new GameObject("AntiAirTrailer");
            trailer.transform.SetParent(unit, false);
            GameObject model = BuilderAssets.Model("Trailer", trailer.transform, Vector3.zero);

            Transform chassis = Chassis(trailer.transform, model, "Base");
            Transform yaw = BuilderAssets.Pivot(BuilderAssets.Find(model, "GunYaw"), chassis, Quaternion.identity);
            Transform handWheel = BuilderAssets.Pivot(BuilderAssets.Find(model, "HandWheel"), yaw, Quaternion.identity);
            Transform pitch = BuilderAssets.Pivot(BuilderAssets.Find(model, "GunPitch"), yaw, Quaternion.identity);
            Transform breech = BuilderAssets.Pivot(BuilderAssets.Find(model, "Breech"), pitch, Quaternion.identity);
            List<Object> barrels = new List<Object>();
            List<Object> muzzles = new List<Object>();
            foreach (string side in new[] { "A", "B" })
            {
                Transform barrel = BuilderAssets.Pivot(
                    BuilderAssets.Find(model, "Barrel" + side), pitch, Quaternion.identity);
                barrels.Add(barrel);
                muzzles.Add(BuilderAssets.Pivot(BuilderAssets.Find(model, "Muzzle" + side), barrel, Quaternion.identity));
            }

            foreach (Renderer renderer in yaw.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = BuilderAssets.PaintedOverlay("Trailer");
            }

            List<Object> legs = new List<Object>();
            foreach (string name in new[] { "LegA", "LegB", "LegC", "LegD" })
            {
                Transform leg = BuilderAssets.Find(model, name);
                Vector3 outward = leg.GetComponent<Renderer>().bounds.center - leg.position;
                outward.y = 0f;
                legs.Add(BuilderAssets.Pivot(leg, chassis, Quaternion.LookRotation(outward)));
            }

            BuilderAssets.Wire(trailer.AddComponent<TowingComponent>(), "vehicle", vehicle, "hitch", hitch);
            trailer.AddComponent<AccuracyComponent>();
            BuilderAssets.Wire(trailer.AddComponent<DeploymentComponent>(),
                "legs", legs.ToArray(), "plantDust", PlantDust(trailer.transform));
            Suspend(trailer, model, chassis, "TrailerSuspension", 4, 0.56f, ConfigureTrailerSuspension, 1.08f, 0.9f);

            antiAir = trailer.AddComponent<WeaponComponent>();
            BuilderAssets.Wire(antiAir, "slot", WeaponComponent.WeaponSlot.AntiAir, "yawPivot", yaw,
                "pitchPivot", pitch, "muzzles", muzzles.ToArray(), "barrels", barrels.ToArray(),
                "breech", breech, "handWheel", handWheel);
            SetLayer(trailer, IgnoreRaycastLayer);
            return trailer;
        }

        /// <summary>Moves the parts that lean into one pivot, leaving wheels and tracks on the ground.</summary>
        private static Transform Chassis(Transform unit, GameObject model, params string[] parts)
        {
            Transform chassis = new GameObject("Chassis").transform;
            chassis.SetParent(unit, false);
            chassis.localPosition = Vector3.up * 0.8f;
            foreach (string part in parts)
            {
                BuilderAssets.Find(model, part).SetParent(chassis, true);
            }

            return chassis;
        }

        private static void Suspend(
            GameObject unit, GameObject model, Transform chassis, string configName, int wheelCount, float wheelRadius,
            System.Action<SuspensionConfig> setup, float dustSide, float dustBack)
        {
            Object[] wheels = Enumerable.Range(0, wheelCount)
                .Select(i => (Object)BuilderAssets.Pivot(
                    BuilderAssets.Find(model, "Wheel" + i), model.transform, Quaternion.identity))
                .ToArray();
            Object[] dust =
            {
                DustEmitter(unit.transform, new Vector3(-dustSide, 0.2f, -dustBack)),
                DustEmitter(unit.transform, new Vector3(dustSide, 0.2f, -dustBack))
            };
            BuilderAssets.Wire(unit.AddComponent<SuspensionComponent>(),
                "config", BuilderAssets.Config("Suspension", configName, setup), "chassis", chassis,
                "wheels", wheels, "wheelRadius", wheelRadius, "dust", dust);
        }

        private static void Tracks(GameObject unit, float halfLength, float height, float sideOffset)
        {
            GameObject link = AssetDatabase.LoadAssetAtPath<GameObject>(BuilderAssets.Root + "/Art/Models/TrackLink.fbx");
            BuilderAssets.Wire(unit.AddComponent<TrackLinksComponent>(),
                "link", link.GetComponentInChildren<MeshFilter>().sharedMesh,
                "material", BuilderAssets.Painted("TrackLink"),
                "halfLength", halfLength, "height", height, "sideOffset", sideOffset);
        }

        private static void ConfigureTrailerSuspension(SuspensionConfig suspension)
        {
            suspension.turnLean = 4.5f;
            suspension.accelerationPitch = 2f;
            suspension.bumpHeight = 0.16f;
            suspension.engineShake = 0f;
            suspension.bouncesPerSecond = 2.8f;
            suspension.damping = 0.26f;
            suspension.recoilRock = 80f;
            suspension.dustPerMetre = 1.2f;
        }

        private static void ConfigureEnemySuspension(SuspensionConfig suspension)
        {
            suspension.bumpHeight = 0.12f;
            suspension.dustPerMetre = 3f;
        }

        private static CameraFollowComponent BuildCamera(Transform target)
        {
            GameObject cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            camera.fieldOfView = 34f;
            camera.nearClipPlane = 5f;
            camera.farClipPlane = 300f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Water;
            UniversalAdditionalCameraData extra = camera.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing = true;
            extra.requiresDepthTexture = true; // The sea reads how deep the ground is.

            CameraFollowComponent follow = cameraObject.AddComponent<CameraFollowComponent>();
            BuilderAssets.Wire(follow, "target", target);
            return follow;
        }

        private static SandboxController BuildSystems(
            GameObject vehicle, GameObject trailer, WeaponComponent antiAir, WeaponComponent cannon,
            CameraFollowComponent followCamera)
        {
            GameObject systems = new GameObject("Sandbox");

            EffectsComponent effects = new GameObject("Effects").AddComponent<EffectsComponent>();
            effects.transform.SetParent(systems.transform, false);
            BuilderAssets.Wire(effects,
                "flash", Burst(effects.transform, "Fx_Burst", BuilderAssets.Effect("Fx_Burst", 1.6f, 0f, true), 0f, Pop, 5),
                "glow", Burst(effects.transform, "Fx_Glow", BuilderAssets.Effect("Fx_Glow", 1.3f, 1f, true), 0f, Shrink, 3),
                "blast", Burst(effects.transform, "Fx_BlastSheet", BuilderAssets.Effect("Fx_BlastSheet", 1.35f, 0f, false, 4f), -1.5f, Swell, 2),
                "smoke", Burst(effects.transform, "Fx_PuffSheet", BuilderAssets.Effect("Fx_PuffSheet", 1f, 0f, false, 1.5f), -0.8f, Swell, 0),
                "sparks", Streaks(effects.transform),
                "debris", Burst(effects.transform, "Fx_Chunk", BuilderAssets.Effect("Fx_Chunk"), 18f, Hold, 1),
                "casings", Burst(effects.transform, "Fx_Casing", BuilderAssets.Effect("Fx_Casing", 1.3f, 0f, true), 16f, Hold, 4),
                "rings", Flat(effects.transform, "Fx_Ring", -1, AnimationCurve.EaseInOut(0f, 0.15f, 1f, 1f), 0.3f),
                "scorch", Flat(effects.transform, "Fx_Scorch", -2, AnimationCurve.Constant(0f, 1f, 1f), 0.6f),
                "followCamera", followCamera,
                "config", BuilderAssets.Config<EffectsConfig>("Combat", "EffectsConfig"));

            ProjectilePoolComponent pool = new GameObject("Projectiles").AddComponent<ProjectilePoolComponent>();
            pool.transform.SetParent(systems.transform, false);
            BuilderAssets.Wire(pool, "prefab", BuildProjectile());

            TargetFactoryComponent factory = new GameObject("Targets").AddComponent<TargetFactoryComponent>();
            factory.transform.SetParent(systems.transform, false);
            Object[] targets =
            {
                BuildTarget("GroundTarget", SandboxTargetType.StaticGround, TargetKind.Ground, 60f, 1.5f,
                    new Vector3(0f, 1.4f, 0f), new Vector3(2.6f, 2.8f, 1.2f), 3.3f),
                BuildTarget("Tank", SandboxTargetType.MovingTank, TargetKind.Ground, 120f, 1.1f,
                    new Vector3(0f, 1.1f, 0f), new Vector3(2.9f, 2.2f, 4.3f), 3.2f),
                BuildTarget("Balloon", SandboxTargetType.StaticAir, TargetKind.Air, 50f, 0f,
                    Vector3.zero, new Vector3(2.8f, 2.8f, 4.6f), 2.2f),
                BuildTarget("Plane", SandboxTargetType.MovingPlane, TargetKind.Air, 70f, 0f,
                    Vector3.zero, new Vector3(6.4f, 1.6f, 5f), 2f)
            };
            BuilderAssets.Wire(factory, "prefabs", targets, "player", vehicle.transform);

            SandboxController controller = systems.AddComponent<SandboxController>();
            BuilderAssets.Wire(controller, "vehicle", vehicle.GetComponent<VehicleComponent>(),
                "trailer", trailer.GetComponent<TowingComponent>(), "followCamera", followCamera);

            BuilderAssets.Wire(systems.AddComponent<SandboxBootstrapComponent>(),
                "configs.vehicle", BuilderAssets.Config<VehicleConfig>("Vehicle", "VehicleConfig"),
                "configs.towing", BuilderAssets.Config<TowingConfig>("Towing", "TowingConfig"),
                "configs.accuracy", BuilderAssets.Config<AccuracyConfig>("Accuracy", "AccuracyConfig"),
                "configs.deployment", BuilderAssets.Config<DeploymentConfig>("Deployment", "DeploymentConfig"),
                "configs.antiAirGun", BuilderAssets.Config<WeaponConfig>("Combat", "AntiAirGun", ConfigureAntiAir),
                "configs.groundCannon", BuilderAssets.Config<WeaponConfig>("Combat", "GroundCannon", ConfigureCannon),
                "configs.enemyTankGun", BuilderAssets.Config<WeaponConfig>("Combat", "EnemyTankGun", ConfigureEnemyTank),
                "configs.enemyPlaneGun", BuilderAssets.Config<WeaponConfig>("Combat", "EnemyPlaneGun", ConfigureEnemyPlane),
                "configs.round", BuilderAssets.Config<RoundConfig>("Flow", "RoundConfig"),
                "configs.sandbox", BuilderAssets.Config<SandboxConfig>("Sandbox", "SandboxConfig"),
                "accuracyComponent", trailer.GetComponent<AccuracyComponent>(),
                "deploymentComponent", trailer.GetComponent<DeploymentComponent>(),
                "antiAirGun", antiAir, "groundCannon", cannon,
                "vehicleSuspension", vehicle.GetComponent<SuspensionComponent>(),
                "trailerSuspension", trailer.GetComponent<SuspensionComponent>(),
                "projectiles", pool, "effects", effects, "targetFactory", factory);
            return controller;
        }

        private static void ConfigureAntiAir(WeaponConfig weapon)
        {
            weapon.tracerColor = ArtilleryShell;
            weapon.damage = 9f;
            weapon.shotsPerSecond = 9f;
            weapon.projectileSpeed = 75f;
            weapon.range = 90f;
            weapon.usesAccuracySystem = true;
            weapon.turnDegreesPerSecond = 200f;
            weapon.projectileScale = 1f;
            weapon.recoilDistance = 0.35f;
        }

        private static void ConfigureCannon(WeaponConfig weapon)
        {
            weapon.damage = 40f;
            weapon.shotsPerSecond = 1.4f;
            weapon.projectileSpeed = 55f;
            weapon.range = 60f;
            weapon.fixedSpreadDegrees = 1.2f;
            weapon.turnDegreesPerSecond = 160f;
            weapon.maxPitch = 30f;
            weapon.minPitch = -15f;
            weapon.projectileScale = 1.8f;
            weapon.recoilDistance = 0.5f;
        }

        private static void ConfigureEnemyTank(WeaponConfig weapon)
        {
            weapon.damage = 5f;
            weapon.shotsPerSecond = 0.4f;
            weapon.projectileSpeed = 30f;
            weapon.range = 45f;
            weapon.fixedSpreadDegrees = 3f;
            weapon.projectileScale = 1.4f;
            weapon.tracerColor = EnemyShell;
            weapon.firedByEnemy = true;
        }

        private static void ConfigureEnemyPlane(WeaponConfig weapon)
        {
            weapon.damage = 1.5f;
            weapon.shotsPerSecond = 8f;
            weapon.projectileSpeed = 42f;
            weapon.range = 50f;
            weapon.fixedSpreadDegrees = 3.5f;
            weapon.projectileScale = 0.8f;
            weapon.tracerColor = EnemyShell;
            weapon.firedByEnemy = true;
        }

        private static void BuildFlow(SandboxController sandbox, HealthComponent armour, CameraFollowComponent followCamera)
        {
            BuilderAssets.Wire(sandbox.gameObject.AddComponent<GameFlowComponent>(),
                "sandbox", sandbox, "unit", armour, "followCamera", followCamera,
                "config", BuilderAssets.Config<RoundConfig>("Flow", "RoundConfig"));
        }

        private static ProjectileComponent BuildProjectile()
        {
            GameObject shell = new GameObject("Shell");
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(core.GetComponent<Collider>());
            core.transform.SetParent(shell.transform, false);
            core.transform.localScale = new Vector3(0.42f, 0.42f, 1.3f);
            Renderer renderer = core.GetComponent<Renderer>();
            renderer.sharedMaterial = BuilderAssets.ShellTip();
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            TrailRenderer trail = Trail(shell, BuilderAssets.Effect("Fx_Tracer", 1.7f, 0f, true, 0f, 1f), 0.1f, Color.white, 4);
            GameObject halo = new GameObject("Glow");
            halo.transform.SetParent(shell.transform, false);
            TrailRenderer glow = Trail(
                halo, BuilderAssets.Effect("Fx_TracerGlow", 1f, 1f, true), 0.07f, Palette.WithAlpha(Palette.Accent, 0.75f), 3);
            BuilderAssets.Wire(shell.AddComponent<ProjectileComponent>(), "trail", trail, "glow", glow, "core", renderer);
            return SaveAndRemove(shell, "Combat").GetComponent<ProjectileComponent>();
        }

        private static TrailRenderer Trail(GameObject owner, Material material, float seconds, Color color, int order)
        {
            TrailRenderer trail = owner.AddComponent<TrailRenderer>();
            trail.time = seconds;
            trail.minVertexDistance = 0.2f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0.15f);
            trail.startColor = color;
            trail.endColor = Palette.WithAlpha(color, 0f);
            trail.sharedMaterial = material;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.sortingOrder = order;
            return trail;
        }

        private static TargetDummyComponent BuildTarget(
            string modelName, SandboxTargetType type, TargetKind kind, float health, float centerHeight,
            Vector3 colliderCenter, Vector3 colliderSize, float barHeight)
        {
            GameObject target = new GameObject(type + "Target");
            GameObject model = BuilderAssets.Model(modelName, target.transform, Vector3.zero);
            BoxCollider collider = target.AddComponent<BoxCollider>();
            collider.center = colliderCenter;
            collider.size = colliderSize;
            Rigidbody body = target.AddComponent<Rigidbody>();
            body.isKinematic = true;

            Transform bar = new GameObject("HealthBar").transform;
            bar.SetParent(target.transform, false);
            bar.localPosition = Vector3.up * barHeight;
            bar.localScale = new Vector3(2.4f, 0.32f, 1f);
            BarQuad(bar, "Back", "Ink", new Vector3(1.06f, 1.4f, 1f), 0.01f);
            Transform fill = BarQuad(bar, "Fill", "Good", Vector3.one, -0.01f);

            BuilderAssets.Wire(target.AddComponent<HealthComponent>(), "maximum", health);
            BuilderAssets.Wire(target.AddComponent<DamageFeedbackComponent>(),
                "model", model.transform, "bar", bar, "barFill", fill);

            TargetDummyComponent dummy = target.AddComponent<TargetDummyComponent>();
            BuilderAssets.Wire(dummy, "type", type, "kind", kind, "centerHeight", centerHeight);
            if (type == SandboxTargetType.MovingPlane)
            {
                Transform propeller = BuilderAssets.Pivot(
                    BuilderAssets.Find(model, "Propeller"), model.transform, Quaternion.identity);
                BuilderAssets.Wire(dummy, "spinner", propeller);
                BuilderAssets.Wire(target.AddComponent<EnemyGunComponent>(), "mount", target.transform,
                    "muzzleOffset", new Vector3(0f, -0.2f, 3f), "aimCone", 38f, "aircraft", true);
            }
            else if (type == SandboxTargetType.MovingTank)
            {
                Transform chassis = Chassis(model.transform, model, "Body");
                Transform turret = BuilderAssets.Pivot(BuilderAssets.Find(model, "Turret"), chassis, Quaternion.identity);
                BuilderAssets.Wire(dummy, "turret", turret);
                BuilderAssets.Wire(target.AddComponent<EnemyGunComponent>(), "mount", turret,
                    "muzzleOffset", new Vector3(0f, 0.45f, 2.9f));
                Suspend(target, model, chassis, "EnemySuspension", 8, 0.4f, ConfigureEnemySuspension, 1.15f, 1.9f);
                Tracks(target, 2f, 1.1f, 1.15f);
            }

            return SaveAndRemove(target, "Sandbox").GetComponent<TargetDummyComponent>();
        }

        private static Transform BarQuad(Transform parent, string name, string color, Vector3 scale, float depth)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, 0f, depth);
            quad.transform.localScale = scale;
            Renderer renderer = quad.GetComponent<Renderer>();
            renderer.sharedMaterial = BuilderAssets.Unlit(color);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return quad.transform;
        }

        private static GameObject SaveAndRemove(GameObject instance, string feature)
        {
            GameObject prefab = BuilderAssets.SavePrefab(instance, feature);
            Object.DestroyImmediate(instance);
            return prefab;
        }

        private static AnimationCurve Shrink => AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

        private static AnimationCurve Hold => new AnimationCurve(
            new Keyframe(0f, 1f, 0f, 0f), new Keyframe(0.8f, 1f, 0f, 0f), new Keyframe(1f, 0f));

        /// <summary>Opens fast and keeps growing; the picture itself burns away at the end.</summary>
        private static AnimationCurve Swell => new AnimationCurve(
            new Keyframe(0f, 0.4f, 0f, 5f), new Keyframe(0.25f, 0.9f, 0.9f, 0.9f), new Keyframe(1f, 1.2f, 0.2f, 0f));

        /// <summary>Full size at once, gone just as suddenly.</summary>
        private static AnimationCurve Pop => new AnimationCurve(
            new Keyframe(0f, 0.7f, 0f, 3f), new Keyframe(0.4f, 1f, 0f, 0f), new Keyframe(1f, 0.25f, -2f, 0f));

        /// <summary>A system that only emits when the effects script asks it to.</summary>
        private static ParticleSystem Burst(
            Transform parent, string picture, Material material, float gravity, AnimationCurve size, int order)
        {
            ParticleSystem system = Particles(parent, picture, material, Vector3.zero, size);
            ParticleSystem.MainModule main = system.main;
            main.gravityModifier = gravity / 9.81f;
            main.maxParticles = 600;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            system.GetComponent<ParticleSystemRenderer>().sortingOrder = order;
            return system;
        }

        /// <summary>Sparks that stretch along their flight.</summary>
        private static ParticleSystem Streaks(Transform parent)
        {
            ParticleSystem system = Burst(
                parent, "Fx_Spark", BuilderAssets.Effect("Fx_Spark", 2f, 0.4f, true), 16f, Shrink, 4);
            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.06f;
            renderer.lengthScale = 1.5f;
            return system;
        }

        /// <summary>Pictures that lie on the ground and fade: shock rings and scorch marks.</summary>
        private static ParticleSystem Flat(
            Transform parent, string picture, int order, AnimationCurve size, float fadeFrom)
        {
            ParticleSystem system = Burst(parent, picture, BuilderAssets.Effect(picture), 0f, size, order);
            system.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, fadeFrom), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            return system;
        }

        private static ParticleSystem Exhaust(Transform pipe)
        {
            ParticleSystem system = Particles(pipe, "Fx_PuffSheet", BuilderAssets.Effect("Fx_PuffSheet", 1f, 0f, false, 1.5f), Vector3.zero, Swell);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
            main.startSpeed = 1.5f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
            main.startColor = Palette.WithAlpha(Palette.Smoke, 0.5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.12f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.05f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            return system;
        }

        private static ParticleSystem DustEmitter(Transform parent, Vector3 position)
        {
            ParticleSystem system = Particles(parent, "Fx_PuffSheet", BuilderAssets.Effect("Fx_PuffSheet", 1f, 0f, false, 1.5f), position, Swell);
            system.name = "Dust";
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
            main.startSpeed = 0.8f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.1f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = Palette.WithAlpha(Palette.Beach, 0.8f);
            main.maxParticles = 60;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.7f, 0.1f, 0.4f);
            shape.rotation = new Vector3(-90f, 0f, 0f);
            return system;
        }

        private static ParticleSystem PlantDust(Transform parent)
        {
            ParticleSystem system = Particles(parent, "Fx_PuffSheet", BuilderAssets.Effect("Fx_PuffSheet", 1f, 0f, false, 1.5f), Vector3.up * 0.15f, Swell);
            system.name = "PlantDust";
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = 0.9f;
            main.startSpeed = 4f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startColor = Palette.WithAlpha(Palette.Beach, 0.8f);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.8f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            return system;
        }

        private static ParticleSystem Particles(
            Transform parent, string picture, Material material, Vector3 position, AnimationCurve sizeOverLife)
        {
            ParticleSystem system = new GameObject(picture).AddComponent<ParticleSystem>();
            system.transform.SetParent(parent, false);
            system.transform.localPosition = position;
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, sizeOverLife);
            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            if (picture.EndsWith("Sheet"))
            {
                // Sixteen drawings from first swell to last wisp.
                ParticleSystem.TextureSheetAnimationModule frames = system.textureSheetAnimation;
                frames.enabled = true;
                frames.numTilesX = 4;
                frames.numTilesY = 4;
            }

            renderer.maxParticleSize = 2f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return system;
        }

        private static void SetLayer(GameObject root, int layer)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = layer;
            }
        }
    }
}
