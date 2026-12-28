using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Towline.Core;
using Towline.Flow;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Towline.EditorTools
{
    /// <summary>Finds or creates the materials, tuning assets and model instances used by the scene builder.</summary>
    internal static class BuilderAssets
    {
        public const string Root = "Assets/_Project";

        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        public static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Tuning assets are created once and never overwritten, so Inspector changes survive a rebuild.</summary>
        public static T Config<T>(string feature, string name, System.Action<T> setup = null) where T : ScriptableObject
        {
            // Found by name first, so an asset that was moved to another folder keeps being used.
            foreach (string guid in AssetDatabase.FindAssets($"{name} t:{typeof(T).Name}", new[] { Root }))
            {
                T moved = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (moved != null && moved.name == name)
                {
                    return moved;
                }
            }

            string folder = $"{Root}/Features/{feature}/ScriptableObjects";
            Folder(folder);
            string path = $"{folder}/{name}.asset";
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                setup?.Invoke(asset);
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        /// <summary>Matte material named after a Palette field, matching the material names in the Blender file.</summary>
        public static Material Lit(string paletteName)
        {
            return GetMaterial(paletteName, "Universal Render Pipeline/Simple Lit", material =>
            {
                material.SetColor("_BaseColor", PaletteColor(paletteName));
                material.SetFloat("_Smoothness", 0f);
                material.SetColor("_SpecColor", Color.black);
                material.enableInstancing = true;
            });
        }

        /// <summary>Matte material carrying a model's hand-painted texture, one texture per model.</summary>
        public static Material Painted(string modelName)
        {
            Texture2D texture = Texture(modelName);
            return texture == null ? null : GetMaterial("Painted" + modelName, "Universal Render Pipeline/Simple Lit", material =>
            {
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Smoothness", 0f);
                material.SetColor("_SpecColor", Color.black);
                material.enableInstancing = true;
            });
        }

        /// <summary>Animated sea that finds the coastline by itself from the depth of the ground.</summary>
        public static Material Sea()
        {
            return GetMaterial("Sea", "Towline/Sea", material =>
                material.SetTexture("_Pattern", Texture("WaterPattern", false)));
        }

        /// <summary>Shared by every terrain piece. The piece's vertex colours choose grass, sand, dirt or rock.</summary>
        public static Material Terrain()
        {
            return GetMaterial("Terrain", "Towline/Terrain", material =>
            {
                foreach (string ground in new[] { "Grass", "Sand", "Dirt", "Rock" })
                {
                    material.SetTexture("_" + ground, Texture("Terrain_" + ground));
                }

                material.SetTexture("_Noise", Texture("Terrain_Noise", false));
            });
        }

        /// <summary>
        /// Material for one particle picture from Art/Textures. Glow 1 only adds light; onTop shows through everything.
        /// Pull sorts it that many metres nearer, so big puffs are not sliced by the ground.
        /// </summary>
        public static Material Effect(
            string picture, float boost = 1f, float glow = 0f, bool onTop = false, float pull = 0f, float core = 0f)
        {
            return GetMaterial("Effect" + picture + (onTop ? "OnTop" : ""), "Towline/Effect", material =>
            {
                material.SetTexture("_MainTex", Texture(picture, true, TextureWrapMode.Clamp));
                material.SetFloat("_Boost", boost);
                material.SetFloat("_Glow", glow);
                material.SetFloat("_Pull", pull);
                material.SetFloat("_Core", core);
                material.SetFloat("_ZTest", (float)(onTop ? CompareFunction.Always : CompareFunction.LessEqual));
            });
        }

        /// <summary>The model's painting, drawn over everything else with a bright outline.</summary>
        public static Material PaintedOverlay(string modelName)
        {
            return GetMaterial("Overlay" + modelName, "Towline/Painted Overlay", material =>
                material.SetTexture("_BaseMap", Texture(modelName)));
        }

        private static Texture2D Texture(string name, bool color = true, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            string path = $"{Root}/Art/Textures/{name}.png";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                return null;
            }

            if (importer.sRGBTexture != color || importer.wrapMode != wrap || importer.maxTextureSize != 4096)
            {
                importer.sRGBTexture = color;
                importer.wrapMode = wrap;
                importer.maxTextureSize = 4096;
                importer.anisoLevel = 4;
                importer.alphaIsTransparency = importer.DoesSourceTextureHaveAlpha();
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static Material Unlit(string paletteName)
        {
            return GetMaterial("Unlit" + paletteName, "Universal Render Pipeline/Unlit", material =>
                material.SetColor("_BaseColor", PaletteColor(paletteName)));
        }

        /// <summary>Hot shell tip, bright enough to bloom.</summary>
        public static Material ShellTip()
        {
            return GetMaterial("ShellTip", "Universal Render Pipeline/Unlit", material =>
                material.SetColor("_BaseColor", new Color(4f, 2.9f, 1.3f)));
        }

        public static Material Particle()
        {
            Texture2D puff = PuffTexture();
            return GetMaterial("Particle", "Sprites/Default", material => material.mainTexture = puff);
        }

        public static GameObject Model(string name, Transform parent, Vector3 position, float yaw = 0f, float scale = 1f)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Art/Models/{name}.fbx");
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * source.transform.localRotation;
            instance.transform.localScale = source.transform.localScale * scale;

            Material painted = Painted(name);
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = painted != null ? painted : materials[i].name == "Terrain" ? Terrain() : Lit(materials[i].name);
                }

                renderer.sharedMaterials = materials;
            }

            return instance;
        }

        /// <summary>Wraps a model part in an unrotated pivot at its origin, so turrets and legs turn cleanly.</summary>
        public static Transform Pivot(Transform part, Transform parent, Quaternion rotation)
        {
            Transform pivot = new GameObject(part.name + "Pivot").transform;
            pivot.SetParent(parent, false);
            pivot.SetPositionAndRotation(part.position, rotation);
            part.SetParent(pivot, true);
            return pivot;
        }

        public static Transform Find(GameObject root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>())
            {
                if (child.name == name)
                {
                    return child;
                }
            }

            throw new System.InvalidOperationException($"{root.name} has no part called {name}.");
        }

        /// <summary>Sets private serialized fields as (name, value) pairs, as dragging references in would.</summary>
        public static void Wire(Object target, params object[] pairs)
        {
            SerializedObject serialized = new SerializedObject(target);
            for (int i = 0; i < pairs.Length; i += 2)
            {
                string name = (string)pairs[i];
                SerializedProperty property = serialized.FindProperty(name)
                    ?? throw new System.InvalidOperationException($"{target.GetType().Name} has no field {name}.");
                Assign(property, pairs[i + 1]);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static GameObject SavePrefab(GameObject instance, string feature)
        {
            string folder = $"{Root}/Features/{feature}/Prefabs";
            Folder(folder);
            return PrefabUtility.SaveAsPrefabAsset(instance, $"{folder}/{instance.name}.prefab");
        }

        public static Color PaletteColor(string name)
        {
            FieldInfo field = typeof(Palette).GetField(name, BindingFlags.Public | BindingFlags.Static)
                ?? throw new System.InvalidOperationException($"Palette has no colour called {name}.");
            return (Color)field.GetValue(null);
        }

        private static void Assign(SerializedProperty property, object value)
        {
            switch (value)
            {
                case Object reference:
                    property.objectReferenceValue = reference;
                    break;
                case bool flag:
                    property.boolValue = flag;
                    break;
                case float number:
                    property.floatValue = number;
                    break;
                case System.Enum choice:
                    property.intValue = System.Convert.ToInt32(choice);
                    break;
                case Vector3 vector:
                    property.vector3Value = vector;
                    break;
                case GameState[] states:
                    property.arraySize = states.Length;
                    for (int i = 0; i < states.Length; i++)
                    {
                        property.GetArrayElementAtIndex(i).intValue = (int)states[i];
                    }

                    break;
                case System.Array items:
                    property.arraySize = items.Length;
                    for (int i = 0; i < items.Length; i++)
                    {
                        property.GetArrayElementAtIndex(i).objectReferenceValue = (Object)items.GetValue(i);
                    }

                    break;
                default:
                    throw new System.ArgumentException($"Cannot assign {value} to {property.propertyPath}.");
            }
        }

        private static Material GetMaterial(string name, string shader, System.Action<Material> setup)
        {
            if (Materials.TryGetValue(name, out Material cached) && cached != null)
            {
                return cached;
            }

            string folder = $"{Root}/Art/Materials";
            Folder(folder);
            string path = $"{folder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                setup(material);
                AssetDatabase.CreateAsset(material, path);
            }

            Materials[name] = material;
            return material;
        }

        /// <summary>Hard-edged round blob: reads as a cartoon puff instead of soft realistic smoke.</summary>
        private static Texture2D PuffTexture()
        {
            string path = $"{Root}/Art/Puff.png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
            {
                const int size = 64;
                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float radius = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((0.96f - radius) * 8f)));
                    }
                }

                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>A picture from Art/UI. Border is the part of each edge that keeps its shape when stretched.</summary>
        public static Sprite UiSprite(string name, float border = 0f)
        {
            string path = $"{Root}/Art/UI/{name}.png";
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Vector4 wanted = Vector4.one * border;
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != wanted)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = wanted;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static Font UiFont()
        {
            return AssetDatabase.LoadAssetAtPath<Font>($"{Root}/Art/Fonts/Inter-Black.otf");
        }

        public static Sprite PuffSprite()
        {
            PuffTexture();
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Art/Puff.png");
        }
    }
}
