using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>Takes an aerial picture of each level for its card on the home screen.</summary>
    internal static class LevelPictureBuilder
    {
        private const int Width = 1014;
        private const int Height = 480;
        private const float Pitch = 58f;
        private const float Distance = 300f;

        public static string NameOf(LevelLayout layout)
        {
            return "Picture_" + layout.Name;
        }

        public static void Save(LevelLayout layout, float cameraYaw)
        {
            Vector2 low = layout.Borders.Select(line => line.Loop.points.Aggregate(Vector2.Min)).Aggregate(Vector2.Min);
            Vector2 high = layout.Borders.Select(line => line.Loop.points.Aggregate(Vector2.Max)).Aggregate(Vector2.Max);
            Vector3 middle = new Vector3(low.x + high.x, 0f, low.y + high.y) * 0.5f;
            GameObject holder = new GameObject("LevelPicture");
            Camera camera = holder.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max((high.y - low.y) * 0.5f, (high.x - low.x) * 0.5f * Height / Width) * 0.86f;
            camera.farClipPlane = Distance * 2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Core.Palette.Water;
            Quaternion rotation = Quaternion.Euler(Pitch, cameraYaw * 0.5f, 0f);
            holder.transform.SetPositionAndRotation(middle - rotation * Vector3.forward * Distance, rotation);

            RenderTexture target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.Render();
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            Texture2D picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0);
            picture.Apply();
            RenderTexture.active = before;
            string path = $"{BuilderAssets.Root}/Art/UI/{NameOf(layout)}.png";
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.DestroyImmediate(holder);
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(target);
            AssetDatabase.ImportAsset(path);
        }
    }
}
