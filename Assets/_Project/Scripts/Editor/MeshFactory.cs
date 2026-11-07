using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace Aula0.EditorTools
{
    /// <summary>
    /// Genera cajas con pivote en la base y UV0 en metros (una repetición de textura por metro), de modo que
    /// una textura de 512 px/m conserva la misma densidad en cualquier tamaño. Guarda cada malla como asset
    /// con UV2 de lightmap y las reutiliza por tamaño.
    /// </summary>
    public static class MeshFactory
    {
        const string Folder = EdUtil.Root + "/Art/Models/Blockout";
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        public static Mesh Box(float w, float h, float d, float metersU = 1f, float metersV = 1f)
        {
            string key = string.Format(CultureInfo.InvariantCulture, "Box_{0:0.###}x{1:0.###}x{2:0.###}_uv{3:0.###}x{4:0.###}", w, h, d, metersU, metersV).Replace('.', 'p');
            if (cache.TryGetValue(key, out var cached) && cached != null) return cached;

            EdUtil.EnsureFolder(Folder);
            string path = Folder + "/" + key + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) { cache[key] = existing; return existing; }

            var mesh = Build(w, h, d, metersU, metersV);
            mesh.name = key;
            AssetDatabase.CreateAsset(mesh, path);
            cache[key] = mesh;
            return mesh;
        }

        static Mesh Build(float w, float h, float d, float mu, float mv)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float hx = w * 0.5f, hz = d * 0.5f;
            // Cada cara: origen, borde "derecha" u y borde "arriba" v vistos desde fuera. Normal = cross(v, u) (sistema zurdo de Unity).
            AddFace(verts, norms, uvs, tris, new Vector3(hx, 0, hz), new Vector3(-w, 0, 0), new Vector3(0, h, 0), mu, mv);   // +Z
            AddFace(verts, norms, uvs, tris, new Vector3(-hx, 0, -hz), new Vector3(w, 0, 0), new Vector3(0, h, 0), mu, mv);   // -Z
            AddFace(verts, norms, uvs, tris, new Vector3(hx, 0, -hz), new Vector3(0, 0, d), new Vector3(0, h, 0), mu, mv);    // +X
            AddFace(verts, norms, uvs, tris, new Vector3(-hx, 0, hz), new Vector3(0, 0, -d), new Vector3(0, h, 0), mu, mv);   // -X
            AddFace(verts, norms, uvs, tris, new Vector3(-hx, h, -hz), new Vector3(w, 0, 0), new Vector3(0, 0, d), mu, mv);   // +Y
            AddFace(verts, norms, uvs, tris, new Vector3(-hx, 0, hz), new Vector3(w, 0, 0), new Vector3(0, 0, -d), mu, mv);   // -Y

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            Unwrapping.GenerateSecondaryUVSet(mesh);
            return mesh;
        }

        static void AddFace(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, Vector3 o, Vector3 u, Vector3 v, float mu, float mv)
        {
            int i = verts.Count;
            Vector3 n = Vector3.Cross(v, u).normalized;
            verts.Add(o);         // bl
            verts.Add(o + v);     // tl
            verts.Add(o + u + v); // tr
            verts.Add(o + u);     // br
            for (int k = 0; k < 4; k++) norms.Add(n);
            float lu = u.magnitude / mu, lv = v.magnitude / mv;
            uvs.Add(new Vector2(0, 0));
            uvs.Add(new Vector2(0, lv));
            uvs.Add(new Vector2(lu, lv));
            uvs.Add(new Vector2(lu, 0));
            tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
    }
}
