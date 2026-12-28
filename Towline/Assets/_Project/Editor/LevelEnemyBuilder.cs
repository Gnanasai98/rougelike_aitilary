using System.Linq;
using Towline.Combat;
using Towline.Core;
using Towline.Levels;
using Towline.Sandbox;
using Towline.Suspension;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Towline.EditorTools
{
    /// <summary>
    /// Makes the enemies of the levels. Planes and tanks start as copies of the sandbox's prefabs; the copies are saved
    /// under Features/Levels, so the originals never change.
    /// </summary>
    internal static class LevelEnemyBuilder
    {
        private const string Feature = "Levels";
        private const string PlaneSource = "MovingPlaneTarget";
        private const string TankSource = "MovingTankTarget";
        private static readonly Color EnemyShell = new Color(1f, 0.2f, 0.14f);

        /// <summary>In the order of LevelEnemyKind.</summary>
        public static Object[] Build()
        {
            return new Object[]
            {
                Enemy(LevelEnemyKind.SlowPlane, Copy(PlaneSource, "SlowPlane", 1.1f, new Color(1f, 0.95f, 0.72f)),
                    100f, 1.5f, true, 5, 0, SlowPlane, Gun("SlowPlane", 0.7f, 7f, 38f, 0.8f)),
                Enemy(LevelEnemyKind.Fighter, Copy(PlaneSource, "Fighter", 1f, Color.white),
                    130f, 1f, true, 7, 0, Fighter, Gun("Fighter", 0.8f, 8f, 42f, 0.8f)),
                Enemy(LevelEnemyKind.Strafer, Copy(PlaneSource, "Strafer", 1.2f, new Color(1f, 0.62f, 0.55f)),
                    170f, 1f, true, 12, 0, Strafer, Gun("Strafer", 0.8f, 11f, 48f, 0.9f)),
                Enemy(LevelEnemyKind.Tank, Copy(TankSource, "Tank", 1f, Color.white),
                    360f, 4f, false, 10, 0, Tank, Gun("Tank", 2.5f, 0.4f, 30f, 1.4f)),
                Enemy(LevelEnemyKind.GunTank, Copy(TankSource, "GunTank", 1.05f, new Color(0.95f, 0.85f, 0.6f)),
                    320f, 4f, false, 14, 0, GunTank, Gun("GunTank", 3f, 0.35f, 36f, 1.7f)),
                Enemy(LevelEnemyKind.HeavyTank, Copy(TankSource, "HeavyTank", 1.3f, new Color(0.62f, 0.6f, 0.68f)),
                    1100f, 4f, false, 40, 2, HeavyTank, Gun("HeavyTank", 4f, 0.45f, 30f, 1.8f)),
                Enemy(LevelEnemyKind.ScoutCar, ScoutCar(), 180f, 4f, false, 10, 0, Scout, Gun("ScoutCar", 1.3f, 1.6f, 36f, 0.9f)),
                Enemy(LevelEnemyKind.Bomber, Bomber(), 950f, 0f, true, 200, 5, Fighter, Gun("Fighter", 0.8f, 8f, 42f, 0.8f))
            };
        }

        private static LevelEnemyConfig Enemy(
            LevelEnemyKind kind, GameObject prefab, float health, float warningSeconds, bool airborne, int coins, int diamonds,
            System.Action<SandboxConfig> move, WeaponConfig gun)
        {
            LevelEnemyConfig enemy = BuilderAssets.Config<LevelEnemyConfig>(Feature, "Enemy" + kind, config =>
            {
                config.kind = kind;
                config.health = health;
                config.warningSeconds = warningSeconds;
                config.airborne = airborne;
                config.coins = coins;
                config.diamonds = diamonds;
            });
            BuilderAssets.Wire(enemy, "prefab", prefab, "gun", gun,
                "movement", BuilderAssets.Config(Feature, "Movement" + kind, move));
            return enemy;
        }

        private static void SlowPlane(SandboxConfig move)
        {
            move.planeSpeed = 7.5f;
            move.planeTurnDegreesPerSecond = 60f;
            move.planeBurst = 3;
            move.planeSecondsBetweenBursts = 3.4f;
        }

        private static void Fighter(SandboxConfig move)
        {
            move.planeSpeed = 11f;
        }

        private static void Strafer(SandboxConfig move)
        {
            move.planeSpeed = 15f;
            move.planeTurnDegreesPerSecond = 85f;
            move.planeTurnBackDistance = 34f;
            move.planeFireRange = 38f;
            move.planeBurst = 9;
            move.planeSecondsBetweenBursts = 2.4f;
        }

        private static void Tank(SandboxConfig move)
        {
            move.tankSpeed = 2.4f;
            move.tankStopDistance = 13f;
        }

        private static void GunTank(SandboxConfig move)
        {
            move.tankSpeed = 2.6f;
            move.tankStopDistance = 24f;
            move.tankFireRange = 34f;
        }

        private static void HeavyTank(SandboxConfig move)
        {
            move.tankSpeed = 2.1f;
            move.tankStopDistance = 9f;
            move.tankFireRange = 26f;
        }

        private static void Scout(SandboxConfig move)
        {
            move.tankSpeed = 6f;
            move.tankStopDistance = 9f;
            move.tankFireRange = 24f;
        }

        private static WeaponConfig Gun(string kind, float damage, float shotsPerSecond, float speed, float size)
        {
            return BuilderAssets.Config<WeaponConfig>(Feature, "Gun" + kind, weapon =>
            {
                weapon.damage = damage;
                weapon.shotsPerSecond = shotsPerSecond;
                weapon.projectileSpeed = speed;
                weapon.range = 52f;
                weapon.fixedSpreadDegrees = 3.2f;
                weapon.projectileScale = size;
                weapon.tracerColor = EnemyShell;
                weapon.firedByEnemy = true;
            });
        }

        private static GameObject Copy(string source, string name, float scale, Color tint)
        {
            GameObject enemy = Open(source, name);
            string model = source == PlaneSource ? "Plane" : "Tank";
            enemy.transform.localScale = Vector3.one * scale;
            if (tint != Color.white)
            {
                Material standard = BuilderAssets.Painted(model);
                Material tinted = Tinted(standard, name, tint);
                foreach (Renderer renderer in enemy.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.sharedMaterials = renderer.sharedMaterials
                        .Select(material => material == standard ? tinted : material).ToArray();
                }
            }

            return Save(enemy);
        }

        private static GameObject Open(string source, string name)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"{BuilderAssets.Root}/Features/Sandbox/Prefabs/{source}.prefab");
            GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(enemy, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            enemy.name = "Level" + name;
            enemy.AddComponent<LevelEnemyComponent>();
            enemy.GetComponent<EnemyGunComponent>().enabled = false;
            return enemy;
        }

        private static GameObject Save(GameObject instance)
        {
            GameObject prefab = BuilderAssets.SavePrefab(instance, Feature);
            Object.DestroyImmediate(instance);
            return prefab;
        }

        private static Material Tinted(Material source, string name, Color tint)
        {
            string path = $"{BuilderAssets.Root}/Art/Materials/Level{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(source);
                material.SetColor("_BaseColor", tint);
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        /// <summary>Drives like a tank, on wheels and much faster.</summary>
        private static GameObject ScoutCar()
        {
            GameObject car = Open(TankSource, "ScoutCar");
            Object.DestroyImmediate(car.GetComponent<TrackLinksComponent>());
            Object.DestroyImmediate(car.transform.Find("Tank").gameObject);
            GameObject model = BuilderAssets.Model("ScoutCar", car.transform, Vector3.zero);
            Transform chassis = new GameObject("Chassis").transform;
            chassis.SetParent(model.transform, false);
            chassis.position = Vector3.up * 0.8f;
            BuilderAssets.Find(model, "Body").SetParent(chassis, true);
            Transform turret = BuilderAssets.Pivot(BuilderAssets.Find(model, "Turret"), chassis, Quaternion.identity);
            Object[] wheels = Enumerable.Range(0, 4).Select(i => (Object)BuilderAssets.Pivot(
                BuilderAssets.Find(model, "Wheel" + i), model.transform, Quaternion.identity)).ToArray();
            BuilderAssets.Wire(car.GetComponent<SuspensionComponent>(),
                "chassis", chassis, "wheels", wheels, "wheelRadius", 0.5f);
            BuilderAssets.Wire(car.GetComponent<TargetDummyComponent>(), "turret", turret);
            BuilderAssets.Wire(car.GetComponent<EnemyGunComponent>(), "mount", turret,
                "muzzleOffset", new Vector3(0f, 0.2f, 1.7f));
            BuilderAssets.Wire(car.GetComponent<DamageFeedbackComponent>(), "model", model.transform);
            BoxCollider box = car.GetComponent<BoxCollider>();
            box.center = new Vector3(0f, 1f, 0f);
            box.size = new Vector3(2.3f, 2f, 4.2f);
            return Save(car);
        }

        private static GameObject Bomber()
        {
            GameObject bomber = new GameObject("LevelBomber");
            Rigidbody body = bomber.AddComponent<Rigidbody>();
            body.isKinematic = true;
            GameObject model = BuilderAssets.Model("Bomber", bomber.transform, Vector3.zero);
            BoxCollider hull = bomber.AddComponent<BoxCollider>();
            hull.size = new Vector3(15f, 2.4f, 11f);

            Object[] propellers = { Part(model, "PropellerL"), Part(model, "PropellerR") };
            Object[] doors = { Part(model, "DoorL"), Part(model, "DoorR") };
            GameObject weakSpot = new GameObject("BombBay");
            weakSpot.transform.SetParent(bomber.transform, false);
            BoxCollider bay = weakSpot.AddComponent<BoxCollider>();
            bay.size = new Vector3(7f, 3f, 10f);
            HealthComponent health = weakSpot.AddComponent<HealthComponent>();
            GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glow.name = "OpenGlow";
            Object.DestroyImmediate(glow.GetComponent<Collider>());
            glow.transform.SetParent(bomber.transform, false);
            glow.transform.localPosition = Vector3.down * 1.1f;
            glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            glow.transform.localScale = new Vector3(9f, 12f, 1f);
            Renderer light = glow.GetComponent<Renderer>();
            light.sharedMaterial = BuilderAssets.Effect("Fx_BayGlow", 1.4f, 0.8f, true);
            light.shadowCastingMode = ShadowCastingMode.Off;

            (Transform bar, Transform fill) = CopyHealthBar(weakSpot.transform);
            BuilderAssets.Wire(weakSpot.AddComponent<DamageFeedbackComponent>(),
                "model", model.transform, "bar", bar, "barFill", fill);
            BuilderAssets.Wire(bomber.AddComponent<BomberComponent>(), "health", health, "hull", hull, "weakSpot", bay,
                "propellers", propellers, "doors", doors, "openGlow", glow, "bombPrefab", Bomb());
            return Save(bomber);
        }

        /// <summary>Money on the ground, with a soft light under it so it is found from afar.</summary>
        public static LevelPickupComponent Pickup(string name)
        {
            GameObject pickup = new GameObject("Level" + name);
            GameObject model = BuilderAssets.Model(name, pickup.transform, Vector3.zero);
            GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glow.name = "Glow";
            Object.DestroyImmediate(glow.GetComponent<Collider>());
            glow.transform.SetParent(pickup.transform, false);
            glow.transform.localPosition = Vector3.down * 0.9f;
            glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            glow.transform.localScale = Vector3.one * (name == "Diamond" ? 6f : 3f);
            Renderer light = glow.GetComponent<Renderer>();
            light.sharedMaterial = BuilderAssets.Effect("Fx_Glow" + name, 1f, 0.6f);
            light.shadowCastingMode = ShadowCastingMode.Off;
            BuilderAssets.Wire(pickup.AddComponent<LevelPickupComponent>(), "model", model.transform);
            return Save(pickup).GetComponent<LevelPickupComponent>();
        }

        private static Transform Part(GameObject model, string name)
        {
            return BuilderAssets.Pivot(BuilderAssets.Find(model, name), model.transform, model.transform.rotation);
        }

        private static (Transform bar, Transform fill) CopyHealthBar(Transform parent)
        {
            GameObject plane = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"{BuilderAssets.Root}/Features/Sandbox/Prefabs/{PlaneSource}.prefab");
            Transform bar = Object.Instantiate(plane.transform.Find("HealthBar"), parent);
            bar.name = "HealthBar";
            bar.localPosition = Vector3.up * 3.4f;
            bar.localScale = new Vector3(5f, 0.45f, 1f);
            return (bar, bar.Find("Fill"));
        }

        private static BombComponent Bomb()
        {
            GameObject bomb = new GameObject("LevelBomb");
            GameObject model = BuilderAssets.Model("Bomb", bomb.transform, Vector3.zero);
            GameObject marker = new GameObject("Marker");
            marker.transform.SetParent(bomb.transform, false);
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(marker.transform, false);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Renderer renderer = ring.GetComponent<Renderer>();
            renderer.sharedMaterial = BuilderAssets.Effect("Fx_BombMarker", 1.2f);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            BuilderAssets.Wire(bomb.AddComponent<BombComponent>(), "bomb", model.transform, "marker", marker.transform);
            return Save(bomb).GetComponent<BombComponent>();
        }
    }
}
