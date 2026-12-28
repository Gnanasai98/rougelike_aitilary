using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Towline.EditorTools
{
    /// <summary>
    /// Stores normals averaged across hard edges in the trailer's fourth UV set, so its outline has no gaps at corners.
    /// </summary>
    public sealed class OutlineNormalsImporter : AssetPostprocessor
    {
        private const string OutlinedModel = "/Art/Models/Trailer.fbx";
        private const int UvSet = 3;

        private void OnPostprocessModel(GameObject model)
        {
            if (!assetPath.EndsWith(OutlinedModel))
            {
                return;
            }

            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
            {
                AddSmoothNormals(filter.sharedMesh);
            }
        }

        private static void AddSmoothNormals(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Dictionary<Vector3Int, Vector3> sums = new Dictionary<Vector3Int, Vector3>();
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3Int corner = Corner(mesh, vertices[i]);
                sums.TryGetValue(corner, out Vector3 sum);
                sums[corner] = sum + normals[i];
            }

            List<Vector3> smooth = new List<Vector3>(vertices.Length);
            foreach (Vector3 vertex in vertices)
            {
                smooth.Add(sums[Corner(mesh, vertex)].normalized);
            }

            mesh.SetUVs(UvSet, smooth);
        }

        // Vertices closer than a ten-thousandth of the model count as one corner, whatever units the file uses.
        private static Vector3Int Corner(Mesh mesh, Vector3 vertex)
        {
            return Vector3Int.RoundToInt(vertex * (10000f / Mathf.Max(mesh.bounds.size.magnitude, 1e-6f)));
        }
    }
}
