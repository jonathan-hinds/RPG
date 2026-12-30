using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;
namespace ClassicStudy
{
    public static partial class Atlas
    {
        static Transform HollowTown() => SceneManager.GetActiveScene().GetRootGameObjects().Single(g => g.name == "11 Cinderhook Hollow").transform;
        [MenuItem("Tools/Classic Study/Cinderhook/Measure materials")]
        static void MeasureHollowMaterials()
        {
            CheckScene(); ground = All<Terrain>().Single().terrainData;
            using var w = new StreamWriter("Library/Basin.txt");
            var town = HollowTown();
            foreach (var l in ground.terrainLayers) w.WriteLine($"layer {l.name} {l.tileSize} {l.diffuseTexture.width} {AssetDatabase.GetAssetPath(l.diffuseTexture)}");
            foreach (var root in town.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("House") || new[] { "SignalWatch", "Bunkhouse", "Curtain", "Tollgate", "Spillway", "Smokery", "CustomsRuin", "Breach", "DryingShed", "FallenPier" }.Contains(t.name)).GroupBy(t => t.name).Select(g => g.First()))
            {
                var log = new Dictionary<Material, List<(float density, float area, float stretch)>>();
                foreach (var f in root.GetComponentsInChildren<MeshFilter>().Where(f => f.name != "Distance"))
                {
                    var mr = f.GetComponent<MeshRenderer>(); var mesh = f.sharedMesh; if (!mr || !mesh) continue;
                    var uv = mesh.uv; var v = mesh.vertices.Select(f.transform.TransformPoint).ToArray(); if (uv.Length == 0) continue;
                    for (int j = 0; j < mesh.subMeshCount; j++)
                    {
                        var mat = mr.sharedMaterials[j]; if (!mat || !mat.mainTexture) continue;
                        if (!log.ContainsKey(mat)) log.Add(mat, new());
                        var tris = mesh.GetTriangles(j);
                        var scale = Vector2.Scale(new Vector2(mat.mainTexture.width, mat.mainTexture.height), mat.mainTextureScale);
                        for (int k = 0; k < tris.Length; k += 3)
                        {
                            int a = tris[k], b = tris[k + 1], c = tris[k + 2];
                            Vector3 x = v[b] - v[a], y = v[c] - v[a];
                            Vector2 u = Vector2.Scale(uv[b] - uv[a], scale), t = Vector2.Scale(uv[c] - uv[a], scale);
                            float area = Vector3.Cross(x, y).magnitude * .5f; if (area < .003f) continue;
                            float det = Mathf.Abs(u.x * t.y - u.y * t.x) / (2 * area); if (det < 1) continue;
                            // Project onto an orthonormal tangent basis. The singular values of the UV
                            // Jacobian give the principal texel densities including shear.
                            var col1 = u / x.magnitude; var col2 = (t - col1 * Vector3.Dot(x.normalized, y)) * x.magnitude / (2 * area);
                            float sum = col1.sqrMagnitude + col2.sqrMagnitude;
                            log[mat].Add((Mathf.Sqrt(det), area, (sum + Mathf.Sqrt(Mathf.Max(0, sum * sum - 4 * det * det))) / (2 * det)));
                        }
                    }
                }
                foreach (var entry in log)
                {
                    var data = entry.Value; float total = data.Sum(a => a.area); if (total < 1) continue;
                    float Percentile(Func<(float density, float area, float stretch), float> key, float f) { float n = 0; foreach (var row in data.OrderBy(key)) { n += row.area; if (n >= total * f) return key(row); } return 0; }
                    var m = entry.Key; w.WriteLine($"tex {root.name} {m.name} area {total:F1} p10 {Percentile(a => a.density, .1f):F0} median {Percentile(a => a.density, .5f):F0} p90 {Percentile(a => a.density, .9f):F0} stretch90 {Percentile(a => a.stretch, .9f):F1} {m.mainTexture.width}x{m.mainTexture.height} {AssetDatabase.GetAssetPath(m.mainTexture)}");
                }
            }
        }

    }
}
