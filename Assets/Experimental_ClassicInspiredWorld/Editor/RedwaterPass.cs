using System;
using System.IO;
using System.Linq;
using RPGClone.Characters;
using RPGClone.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace ClassicStudy
{
    public static partial class Atlas
    {
        // Include the near ends of the Dry Falls and Orchard roads, but stop before
        // the next clusters. The Ash cut and Rune foothills belong to Oathfire.
        private static bool InRedwaterRegion(Vector3 p) =>
            p.x < 1600 && p.z > 790 && p.z < 1855;

        [MenuItem(Menu + "Redwater/Validate encounters")]
        public static void ValidateRedwaterEncounters()
        {
            CheckScene();
            var scene = SceneManager.GetActiveScene();
            var all = All<MMOEnemyController>().ToArray();
            var enemies = all.Where(e => InRedwaterRegion(e.transform.position)).ToArray();
            if (scene.rootCount == 0 || enemies.Length == 0 ||
                all.Select(e => e.SpawnId).Distinct().Count() != all.Length)
                throw new InvalidOperationException("Check the world scene and enemy spawn IDs.");

            var terrain = All<Terrain>().Single();
            var town = new Vector3(1060, 0, 1120);
            town.y = terrain.SampleHeight(town) + terrain.transform.position.y;
            if (!NavMesh.SamplePosition(town, out var start, 2, NavMesh.AllAreas))
                throw new InvalidOperationException("Redwater crossroads is off the NavMesh.");

            Directory.CreateDirectory(Work);
            var file = Work + "RedwaterEncounters.tsv";
            using var report = new StreamWriter(file);
            report.WriteLine("Area\tSpawn ID\tEnemy\tLevel\tHP\tXP\tX\tZ\tRoute from Redwater (m)");
            var path = new NavMeshPath();
            foreach (var enemy in enemies.OrderBy(e => e.transform.parent.name).ThenBy(e => e.name))
            {
                var p = enemy.transform.position;
                var def = enemy.Definition;
                // The realm hydrates health from the profile at spawn. Scene previews can predate tuning.
                var identity = enemy.GetComponent<MMOCharacterIdentity>();
                if (!def || !def.CharacterProfile || !identity || identity.Profile != def.CharacterProfile ||
                    identity.Level != def.Level || def.CharacterProfile.MaxHealth <= 0 ||
                    def.Level < 7 || def.Level > 10 || def.ExperienceReward <= 0)
                    throw new InvalidOperationException($"Check Redwater profile on {enemy.name} at {p}.");

                if (!NavMesh.SamplePosition(p, out var end, 1.5f, NavMesh.AllAreas) ||
                    !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete)
                    throw new InvalidOperationException($"No complete route to {enemy.name} at {p}.");

                var corners = path.corners;
                float distance = corners.Zip(corners.Skip(1), Vector3.Distance).Sum();
                report.WriteLine(FormattableString.Invariant(
                    $"{enemy.transform.parent.name}\t{enemy.SpawnId}\t{def.name}\t{def.Level}\t{def.CharacterProfile.MaxHealth}\t{def.ExperienceReward}\t{p.x:F1}\t{p.z:F1}\t{distance:F1}"));
            }
            Debug.Log($"Validated {enemies.Length} Redwater encounters. Routes saved to {file}");
        }
    }
}
