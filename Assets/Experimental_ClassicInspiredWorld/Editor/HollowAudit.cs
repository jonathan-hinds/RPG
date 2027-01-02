using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using RPGClone.Quests;
using RPGClone.Enemies;
using RPGClone.Water;

namespace ClassicStudy
{
    public static partial class Atlas
    {
        static Transform[] HollowTrees(Transform town) => All<Transform>()
            .Where(t => t.name == "Trunk" && t.parent &&
                (t.IsChildOf(town) || t.position.x >= 225 && t.position.x <= 552 &&
                 t.position.z >= 736 && t.position.z <= 1040))
            .Select(t => t.parent).Distinct().ToArray();

        [MenuItem("Tools/Classic Study/Cinderhook/Restore full-size grove trees")]
        static void RestoreHollowTrees()
        {
            CheckScene();
            var scene = SceneManager.GetActiveScene();
            if (scene.isDirty || EditorApplication.isPlaying || SceneManager.sceneCount != 1)
                throw new InvalidOperationException("Open the saved Highlands alone in Edit Mode.");
            var trees = HollowTrees(HollowTown()).Where(t => !FullSizeScenic(t)).ToArray();
            if (trees.Length == 0) return;
            foreach (var t in trees)
            {
                var path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
                if (!ScenicGuids.Contains(AssetDatabase.AssetPathToGUID(path)) || t.parent.lossyScale != Vector3.one)
                    throw new InvalidOperationException("Replace this tree with a grove prefab under an unscaled parent: " + t.name);
            }
            // Keep the bark in the same place, even for an off-centre pivot.
            foreach (var tree in trees)
            {
                var trunk = tree.Find("Trunk");
                var position = trunk.position;
                tree.localScale = Vector3.one;
                tree.position += position - trunk.position;
                Record(tree.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save Hollow trees.");
            Debug.Log($"Restored {trees.Length} full-size Scenic Trees in Cinderhook Hollow.");
        }

        [MenuItem("Tools/Classic Study/Cinderhook/Check fort routes")]
        static void AuditKeep()
        {
            CheckScene();
            if (SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Scene has unsaved changes");
            var s = EditorSceneManager.OpenScene(Target); Physics.SyncTransforms();
            using var w = new StreamWriter("Library/HollowAudit.txt");
            int failures = 0;
            var town = s.GetRootGameObjects().Single(g => g.name == "11 Cinderhook Hollow").transform;
            ground = All<Terrain>().Single().terrainData;
            var water = town.GetComponentInChildren<MMOWaterBody>();
            var enemies = town.GetComponentsInChildren<MMOEnemyController>();
            var trees = HollowTrees(town);
            if (trees.Length == 0) throw new InvalidOperationException("No Hollow trees found");
            foreach (var tree in trees)
            {
                bool full = FullSizeScenic(tree);
                if (!full) failures++;
                w.WriteLine($"{(full ? "OK" : "FAIL")} tree {tree.name} {tree.Find("Trunk").position:F1} scale {tree.lossyScale:F2}");
            }
            w.WriteLine($"Roots {s.rootCount}, enemies {enemies.Length}, unique {enemies.Select(e => e.SpawnId).Distinct().Count()}, missing prefabs {All<Transform>().Count(t => PrefabUtility.IsPrefabAssetMissing(t.gameObject))}");
            // Measure on the saved NavMesh. A missing endpoint and a disconnected path are different failures.
            Vector3 home = Ground(1060, 1120);
            float Distance(Vector3 a, Vector3 b, float tolerance, out Vector3 endpoint)
            {
                var path = new NavMeshPath(); endpoint = Vector3.zero;
                if (!NavMesh.SamplePosition(a, out var start, 2, NavMesh.AllAreas) || !NavMesh.SamplePosition(b, out var end, tolerance, NavMesh.AllAreas)) { failures++; return -1; }
                endpoint = end.position;
                if (!NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) { failures++; return -2; }
                var corners = path.corners; float d = 0;
                for (int i = 1; i < corners.Length; i++) d += Vector3.Distance(corners[i - 1], corners[i]);
                return d;
            }
            void Check(string label, Vector3 p, float tolerance = 1.1f)
            {
                float d = Distance(home, p, tolerance, out var hit);
                w.WriteLine($"{label} {p:F2} {(d < 0 ? "FAIL" : "ok")} via {hit:F2}, {d:F1} m");
            }
            var population = All<MMOEnemyController>().ToArray();
            // Test the way in from the street and reserve space around the
            // thresholds for the enlarged trunk colliders.
            foreach (var house in town.GetComponentsInChildren<Transform>().Where(t => t.name is "HouseTest" or "HouseTwoStory"))
            {
                var street = house.name == "HouseTest" ? Ground(438, 963) : Ground(329, 954);
                float length = Distance(street, house.position + Vector3.up, 2, out _);
                var bounds = BoundsOf(house.gameObject);
                float gap = trees.Min(t => {
                    var trunk = t.Find("Trunk").GetComponent<CapsuleCollider>();
                    var p = trunk.bounds.center;
                    p.y = bounds.center.y;
                    return Vector3.Distance(bounds.ClosestPoint(p), p) - trunk.bounds.extents.x;
                });
                if (gap < 0) failures++;
                w.WriteLine($"{(gap >= 0 && length > 0 ? "OK" : "FAIL")} {house.name} street to interior {length:F1} m, nearest trunk beyond building bounds {gap:F1} m");
            }
            if (population.Any(e => string.IsNullOrWhiteSpace(e.SpawnId)) ||
                population.Select(e => e.SpawnId).Distinct().Count() != population.Length)
            {
                failures++;
                w.WriteLine("FAIL missing or duplicate spawn IDs in Highlands");
            }
            // The controller uses 3D range, including through walls. Test the home points
            // against every hostile, with a level 7 arrival as the lower end of the trip.
            foreach (var e in enemies)
            {
                Check(e.name, e.transform.position);
                var p = e.transform.position;
                foreach (var other in population)
                {
                    if (other == e || other.Definition.Disposition != MMOEnemyDisposition.Aggressive) continue;
                    var d = other.Definition;
                    float range = Mathf.Max(1, d.AggroRadius + Mathf.Clamp(d.Level - 7, -4, 4));
                    if (Vector3.Distance(p, other.transform.position) > range) continue;
                    failures++;
                    w.WriteLine($"FAIL {e.name} inside {other.name} acquisition range at level 7");
                }
            }
            foreach (var role in enemies.GroupBy(e => e.Definition.name))
                w.WriteLine($"{role.Key} x{role.Count()}");
            using (var census = new StreamWriter("Library/HighlandHomes.tsv"))
            {
                foreach (var e in population.OrderBy(e => e.SpawnId))
                {
                    var p = e.transform.position;
                    census.WriteLine(FormattableString.Invariant($"{e.SpawnId}\t{e.Definition.name}\t{e.transform.parent.name}\t{p.x:F3}\t{p.y:F3}\t{p.z:F3}"));
                }
            }
            foreach (var e in All<MMOEnemyController>().Where(e => !e.transform.IsChildOf(town) && e.transform.position.x > 225 && e.transform.position.x < 540 && e.transform.position.z > 740 && e.transform.position.z < 1002))
                Check(e.name, e.transform.position, 1.5f);
            // Check each bend independently. A route from town alone can hide a long detour.
            int links = 0;
            float detour = 0;
            foreach (var line in File.ReadLines("Docs/Cinderhook/Lanes.txt"))
            {
                if (line.StartsWith("#") || string.IsNullOrWhiteSpace(line)) continue;
                var coords = line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
                for (int i = 0; i + 3 < coords.Length; i += 2)
                {
                    var p = Ground(coords[i], coords[i + 1]);
                    var next = Ground(coords[i + 2], coords[i + 3]);
                    var ratio = Distance(p, next, 1.5f, out _) / Vector3.Distance(p, next);
                    if (ratio < 0 || ratio > 1.8f)
                    {
                        w.WriteLine($"FAIL road {p} to {next}, ratio {ratio:F2}");
                        if (ratio > 1.8f) failures++;
                    }
                    links++;
                    detour = Mathf.Max(detour, ratio);
                }
            }
            w.WriteLine($"Road segments {links}, largest path to chord ratio {detour:F2}");
            var targets = All<MMOQuestWorldInteractable>().Where(q => new[] { "rw_records", "rw_freight", "rw_book", "rw_proof" }.Contains(q.WorldObjectId)).ToDictionary(q => q.InstanceId);
            foreach (var id in new[] { "d2", "d3", "d4", "g2" })
            {
                var q = AssetDatabase.LoadAssetAtPath<MMOQuestDefinition>("Assets/_Project/Configs/Quests/Redwater/redwater_" + id + ".asset");
                foreach (var target in q.Objectives.SelectMany(o => o.Targets))
                {
                    var t = targets[target.instanceId];
                    if (Vector3.Distance(t.transform.position, target.position) > .02f) { failures++; w.WriteLine("FAIL target mismatch " + t.name); }
                    Check(t.name, t.transform.position, 2.2f);
                }
            }
            // D3 permits any three crates. Test each ordered pair once, then enumerate all triples.
            var crates = targets.Values.Where(t => t.WorldObjectId == "rw_freight").Select(t => t.transform.position).ToArray();
            if (crates.Length != 6 || enemies.Length != 42 || targets.Count != 11 || enemies.Select(e => e.SpawnId).Distinct().Count() != 42)
            {
                failures++;
                w.WriteLine("FAIL unexpected spawn or target count");
            }
            float shortest = float.MaxValue;
            var distances = new float[crates.Length, crates.Length];
            for (int i = 0; i < crates.Length; i++)
                for (int j = 0; j < crates.Length; j++)
                    if (i != j) distances[i, j] = Distance(crates[i], crates[j], 1, out _);
            for (int i = 0; i < crates.Length; i++)
                for (int j = 0; j < crates.Length; j++)
                    for (int k = 0; k < crates.Length; k++)
                    {
                        if (i == j || j == k || i == k) continue;
                        var d1 = distances[i, j];
                        var d2 = distances[j, k];
                        if (d1 >= 0 && d2 >= 0) shortest = Mathf.Min(shortest, d1 + d2);
                    }
            w.WriteLine($"Shortest three-crate centre route {shortest:F1} m");
            foreach (int z in new[] { 910, 942 })
            {
                float y = z == 910 ? 50 : 60;
                var p = new Vector3(401, y, z); Check("Bridge", p);
                w.WriteLine($"Crossing {z} {Distance(p - Vector3.right * 24, p + Vector3.right * 24, 1, out _):F1} m");
            }
            foreach (var t in town.GetComponentsInChildren<LODGroup>().Where(g => g.name == "SignalWatch").Select(g => g.transform))
            {
                var foot = t.TransformPoint(0, 0, 29); var deck = t.TransformPoint(0, 11.45f, 0);
                w.WriteLine($"Stairs {t.position} {Distance(foot, deck, 1, out _):F1} m");
            }
            foreach (var p in new[] { (508, 882), (350, 989), (465, 928), (354, 964), (276, 911), (312, 790), (519, 950), (438, 975), (321, 962), (312, 848), (338, 852), (293, 845), (454, 1012), (427, 1032) }) Check("Route", Ground(p.Item1, p.Item2), 1.6f);
            foreach (var t in town.GetComponentsInChildren<LODGroup>().Where(g => g.name == "Smokery" || g.name == "Bunkhouse" || g.name == "DryingShed").Select(x => x.transform))
            {
                Check(t.name, t.position);
                float u = t.name == "Smokery" ? 6.5f : t.name == "Bunkhouse" ? 7.5f : 5.5f;
                var p = t.position + (t.name == "DryingShed" ? t.right * 3 : Vector3.zero);
                w.WriteLine($"Through {t.position} {Distance(p - t.forward * u, p + t.forward * u, 1.5f, out _):F1} m");
            }
            Vector3 TargetPosition(string key) => targets.Values.Single(t => t.name == key).transform.position;
            foreach (var pair in new[] { ("Toll roll", "Manifest"), ("Manifest", "Crate I"), ("Crate III", "Crate VI"), ("Departure list", "Counterseal"), ("Manifest", "Ration book") })
            {
                w.WriteLine($"{pair} {Distance(TargetPosition(pair.Item1), TargetPosition(pair.Item2), 2.2f, out _):F1} m");
            }
            w.WriteLine($"Gate to roll {Distance(Ground(519, 950), TargetPosition("Toll roll"), 2.2f, out _):F1} m");
            foreach (int sign in new[] { -1, 1 })
            {
                int dry = 0; float worst = 0;
                for (int i = 0; i < 80; i++)
                {
                    var p = Ground(401, 928 + sign * i);
                    if (water.Fraction(water.transform.InverseTransformPoint(p)) < .9f) continue;
                    worst = Mathf.Max(worst, ground.GetSteepness(p.x / 3072, p.z / 3072));
                    if (++dry == 18) Check("Bank exit", p, 2);
                    if (dry == 26) break;
                }
                w.WriteLine($"Bank {sign} max slope {worst:F1}");
            }
            // Offsets are for inspection. Stacked freight and jars on raised platforms have positive offsets.
            using var report = new StreamWriter("Library/Footings.txt");
            foreach (var g in town.GetComponentsInChildren<LODGroup>())
            {
                var t = g.transform; var p = t.position;
                if (t.name == "Spillway" || t.name == "PitchJar") continue;
                var mf = t.Find("Detail")?.GetComponent<MeshFilter>(); if (!mf) continue;
                var m = mf.sharedMesh; float worst = -99, best = 99;
                foreach (var v in m.vertices)
                {
                    if (v.y > .06f) continue;
                    var pt = t.TransformPoint(v);
                    float delta = pt.y - Ground(pt.x, pt.z).y;
                    worst = Mathf.Max(worst, delta); best = Mathf.Min(best, delta);
                }
                report.WriteLine($"{t.name} {p:F1} [{best:F2}, {worst:F2}]");
                if (worst > .09f) { failures++; w.WriteLine($"FAIL unsupported {t.name} {p:F1} {worst:F2} m"); }
            }
            foreach (var g in town.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Meshy") || t.name == "PitchJar" || t.name.StartsWith("House")))
            {
                var b = BoundsOf(g.gameObject);
                var offsets = g.GetComponentsInChildren<MeshFilter>().Where(m => m.name != "Distance")
                    .SelectMany(m => m.sharedMesh.vertices.Select(m.transform.TransformPoint))
                    .Where(v => v.y <= b.min.y + .17f).Select(v => b.min.y - Ground(v.x, v.z).y).ToArray();
                if (offsets.Length == 0) { report.WriteLine($"Review {g.name} {g.position:F1} no base samples"); continue; }
                var max = offsets.Max();
                bool raised = (g.name.Contains("Crate") && Mathf.Abs(max - .93f) < .05f) ||
                    (g.name == "PitchJar" && Mathf.Abs(max - 11.45f) < .1f);
                report.WriteLine($"{g.name} {g.position:F1} base [{offsets.Min():F2}, {max:F2}] {(raised ? "raised" : "")}");
                if (!raised && max > .08f) { failures++; w.WriteLine($"FAIL ground prop {g.name} {g.position:F1} {max:F2} m"); }
            }
            var keep = town.Find("07 Ruins of the toll keep");
            foreach (var g in keep.GetComponentsInChildren<LODGroup>().GroupBy(g => g.name))
            {
                var stats = g.First().GetLODs().Select(l => l.renderers[0].GetComponent<MeshFilter>().sharedMesh).Select(m => $"{Enumerable.Range(0, m.subMeshCount).Sum(i => (long)m.GetIndexCount(i)) / 3} tris/{m.subMeshCount} mats");
                w.WriteLine($"{g.Key} x{g.Count()} {string.Join(" / ", stats)}");
            }
            if (failures > 0) throw new InvalidOperationException($"{failures} route or placement failures. See Library/HollowAudit.txt.");
            Debug.Log("Cinderhook routes checked. See Library/HollowAudit.txt and Library/Footings.txt.");
        }
    }
}
