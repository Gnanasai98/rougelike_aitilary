using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>Switches the Game tab to 1920x1080 so the editor shows the same landscape picture as a phone.</summary>
    public static class LandscapeGameView
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const int Width = 1920;
        private const int Height = 1080;

        [MenuItem("Towline/Use Landscape Game View")]
        public static void Apply()
        {
            // Unity has no public API for the Game tab's size, so this reads its internal size list.
            try
            {
                Assembly editor = typeof(Editor).Assembly;
                Type sizesType = editor.GetType("UnityEditor.GameViewSizes");
                object sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
                object group = sizesType.GetProperty("currentGroup", Any).GetValue(sizes);
                Type groupType = group.GetType();
                int index = Find(group, groupType);
                if (index < 0)
                {
                    Type kind = editor.GetType("UnityEditor.GameViewSizeType");
                    object size = Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),
                        Enum.Parse(kind, "FixedResolution"), Width, Height, "Landscape");
                    groupType.GetMethod("AddCustomSize", Any).Invoke(group, new[] { size });
                    index = Find(group, groupType);
                }

                Type viewType = editor.GetType("UnityEditor.GameView");
                EditorWindow view = EditorWindow.GetWindow(viewType, false, null, false);
                viewType.GetMethod("SizeSelectionCallback", Any).Invoke(view, new object[] { index, null });
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Towline: set the Game tab to 1920x1080 by hand. " + exception.Message);
            }
        }

        private static int Find(object group, Type groupType)
        {
            int count = (int)groupType.GetMethod("GetTotalCount", Any).Invoke(group, null);
            for (int i = 0; i < count; i++)
            {
                object size = groupType.GetMethod("GetGameViewSize", Any).Invoke(group, new object[] { i });
                Type type = size.GetType();
                if ((int)type.GetProperty("width", Any).GetValue(size) == Width &&
                    (int)type.GetProperty("height", Any).GetValue(size) == Height)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
