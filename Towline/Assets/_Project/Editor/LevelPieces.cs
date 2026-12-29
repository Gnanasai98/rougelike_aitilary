using System.Collections.Generic;
using System.Linq;
using Towline.Core;
using Towline.Levels;
using UnityEditor;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>Gives out terrain pieces for the levels: the sandbox's own prefabs as they are, and the new ones.</summary>
    internal static class LevelPieces
    {
        public const float DeckHeight = 2.5f;

        private const string Feature = "Levels";
        /// <summary>Small things that vehicles drive over, so that they never stop the player.</summary>
        private static readonly string[] Soft =
        {
            "Bush", "Hay", "Fence", "Cart", "Crates", "Sandbags", "Signpost", "Lamp", "Field"
        };

        private static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>();

        public static void Forget()
        {
            Prefabs.Clear();
        }

        public static GameObject Place(string piece, Transform parent, Vector3 position, float yaw, float scale = 1f)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFor(piece), parent);
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            instance.transform.localScale = Vector3.one * scale;
            if (Soft.Contains(piece))
            {
                Soften(instance);
            }

            return instance;
        }

        private static void Soften(GameObject instance)
        {
            Collider[] colliders = instance.GetComponentsInChildren<Collider>();
            foreach (Collider item in colliders)
            {
                item.isTrigger = true;
            }

            if (colliders.Length > 0)
            {
                instance.AddComponent<CrushableComponent>();
            }
        }

        /// <summary>An invisible wall that only vehicles notice.</summary>
        public static void Wall(Transform parent, string name, Vector3 center, Vector3 size, float yaw = 0f)
        {
            GameObject wall = new GameObject(name) { layer = Layers.Blocker };
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = center;
            wall.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            wall.AddComponent<BoxCollider>().size = size;
        }

        private static GameObject PrefabFor(string piece)
        {
            if (Prefabs.TryGetValue(piece, out GameObject ready))
            {
                return ready;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"{BuilderAssets.Root}/Features/Terrain/Prefabs/{piece}.prefab");
            prefab = prefab != null ? prefab : Create(piece);
            Prefabs[piece] = prefab;
            return prefab;
        }

        private static GameObject Create(string piece)
        {
            GameObject instance = new GameObject(piece);
            GameObject model = BuilderAssets.Model(piece, instance.transform, Vector3.zero);
            switch (piece)
            {
                case "Bridge_Long":
                    Bridge(instance.transform, BuilderAssets.Find(model, "Deck").gameObject);
                    break;
                case "Bridge_Tower":
                    Box(instance, new Vector3(0f, 4f, 0f), new Vector3(3.4f, 14f, 3.4f));
                    break;
                case "Wall_Stone":
                    Box(instance, new Vector3(0f, 0.7f, 0f), new Vector3(4f, 1.4f, 1.2f));
                    break;
                case "Ridge_Hedge":
                    Box(instance, new Vector3(0f, 1.3f, 0f), new Vector3(8f, 2.6f, 2.6f));
                    break;
                case "Gate":
                    Transform arm = BuilderAssets.Pivot(
                        BuilderAssets.Find(model, "Gate_Arm"), instance.transform, Quaternion.identity);
                    BuilderAssets.Wire(instance.AddComponent<LevelGateComponent>(), "arm", arm);
                    break;
                case "Wreck_Truck":
                    Box(instance, new Vector3(0f, 1.1f, 0f), new Vector3(2.4f, 2.2f, 5.4f));
                    break;
            }

            foreach (Transform child in instance.GetComponentsInChildren<Transform>())
            {
                child.gameObject.isStatic = !child.name.StartsWith("Gate_Arm");
            }

            GameObject prefab = BuilderAssets.SavePrefab(instance, Feature);
            Object.DestroyImmediate(instance);
            return prefab;
        }

        private static void Box(GameObject instance, Vector3 center, Vector3 size)
        {
            BoxCollider box = instance.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        /// <summary>The roadway, with a raised bastion on the west side that has a single ramp.</summary>
        private static void Bridge(Transform bridge, GameObject deck)
        {
            deck.layer = Layers.Ground;
            deck.AddComponent<MeshCollider>().sharedMesh = deck.GetComponent<MeshFilter>().sharedMesh;
            const float middle = DeckHeight + 2f;
            Rail(bridge, new Vector3(8.2f, middle, 0f), new Vector3(0.8f, 9f, 100f));
            Rail(bridge, new Vector3(-8.2f, middle, -22.5f), new Vector3(0.8f, 9f, 55f));
            Rail(bridge, new Vector3(-8.2f, middle, 34.5f), new Vector3(0.8f, 9f, 31f));
            Rail(bridge, new Vector3(-20.2f, middle, 12f), new Vector3(0.8f, 9f, 14f));
            foreach (float z in new[] { 4.8f, 19.2f })
            {
                Rail(bridge, new Vector3(-14.2f, middle, z), new Vector3(12f, 9f, 0.8f));
            }

            foreach (float z in new[] { 6.8f, 17.2f })
            {
                Rail(bridge, new Vector3(-4.9f, middle, z), new Vector3(6.6f, 9f, 0.6f));
            }
        }

        private static void Rail(Transform bridge, Vector3 center, Vector3 size)
        {
            Wall(bridge, "Rail", center, size);
        }
    }
}
