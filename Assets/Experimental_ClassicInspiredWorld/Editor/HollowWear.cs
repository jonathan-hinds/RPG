using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ClassicStudy
{
    // Bake fine marks separately from the 1.5 m terrain weights. The map contains
    // a linear multiplier only. Lighting, texture scale and slope blending stay live.
    public static partial class Atlas
    {
        [MenuItem(Menu + "Cinderhook/Bake local soil wear")]
        static void BakeHollowWear()
        {
            CheckScene();
            BakeSoil(HollowTown(), false);
        }

        internal static void BakeSoil(Transform town, bool breach)
        {
            var terrain = All<Terrain>().Single();
            var material = terrain.materialTemplate;
            if (AssetDatabase.GetAssetPath(material) != Folder + "Highland.mat" ||
                !material.HasProperty("_WearArea") || (!breach && !town.Find("08 Roadworks and banks")))
                throw new InvalidOperationException("Expected the Highlands terrain and Cinderhook roadworks.");

            const int size = 2048;
            float x0 = breach ? 202 : 240, z0 = breach ? 2376 : 736;
            float extent = breach ? 352 : 320, step = extent / size;
            string path = Folder + (breach ? "Cinderhook/BreachWear.png" : "Cinderhook/SoilWear.png");
            var mask = new float[size * size];
            float Fade(float d, float width) => 1 - SmoothStep(0, 1, Clamp01(d / width));

            // Only visit the bounds of a brush.
            void Stroke(Vector2 a, Vector2 b, float radius, Action<int, float, float, float> visit)
            {
                int Index(float f) => Clamp(FloorToInt(f / step), 0, size - 1);
                int left = Index(Min(a.x, b.x) - radius - x0), right = Index(Max(a.x, b.x) + radius - x0);
                int low = Index(Min(a.y, b.y) - radius - z0), high = Index(Max(a.y, b.y) + radius - z0);
                var axis = b - a;
                float inv = 1 / Max(.0001f, axis.sqrMagnitude);
                for (int j = low; j <= high; j++)
                for (int i = left; i <= right; i++)
                {
                    float x = x0 + (i + .5f) * step, z = z0 + (j + .5f) * step;
                    var delta = new Vector2(x, z) - a;
                    float d = (delta - axis * Clamp01(Vector2.Dot(delta, axis) * inv)).magnitude;
                    if (d > radius) continue;
                    visit(j * size + i, d, x, z);
                }
            }

            // Damp soil, powdered stone and soot extend beyond the actual foot.
            // Use the modules' local axes so each doorway keeps an unbroken dirt strip.
            void Foot(Vector2 a, Vector2 b, float radius, float opacity)
            {
                Stroke(a, b, radius + 2.5f, (k, d, x, z) =>
                {
                    float edge = d - radius + (PerlinNoise(x, z) - .5f) * .34f;
                    mask[k] = Max(mask[k], opacity * (.63f * Fade(edge, .66f) + .37f * Fade(edge, 2.45f)));
                });
            }

            foreach (var group in town.GetComponentsInChildren<LODGroup>())
            {
                var t = group.transform;
                Vector2 At(float x, float z)
                {
                    var p = t.TransformPoint(x, 0, z);
                    return new Vector2(p.x, p.z);
                }
                void Line(float x, float z, float u, float v, float r, float tone = .48f)
                    => Foot(At(x, z), At(u, v), r, tone);

                switch (t.name)
                {
                    case "Curtain":
                        Line(-10, 0, 10, 0, 1.7f);
                        foreach (int x in new[] { -9, -3, 3, 9 }) Line(x, -3, x, 3, .59f, .36f);
                        break;
                    case "Breach":
                        Line(-10, 0, 7, 0, 1.4f, .39f);
                        break;
                    case "Tollgate":
                        foreach (int s in new[] { -1, 1 }) Line(8 * s, -.55f, 8 * s, .55f, 4.1f, .57f);
                        break;
                    case "SignalWatch":
                        foreach (int s in new[] { -1, 1 })
                        {
                            Line(6.5f * s, -6.6f, 6.5f * s, 6.6f, .94f);
                            Line(-6.6f, 6.5f * s, 6.6f, 6.5f * s, .94f);
                            Line(2.8f * s, 6, 2.8f * s, 27, .42f, .36f);
                        }
                        break;
                    case "Bunkhouse":
                    case "Smokery":
                    case "CustomsRuin":
                        bool ruin = t.name == "CustomsRuin";
                        float w = ruin ? 10 : t.name == "Smokery" ? 6.5f : 9.5f;
                        float d = ruin ? 7.2f : t.name == "Smokery" ? 4.5f : 5.5f;
                        foreach (int s in new[] { -1, 1 })
                        {
                            Line(s * w, -d, s * w, d, ruin ? .85f : .61f);
                            foreach (int side in new[] { -1, 1 })
                                Line(s * (ruin ? 4.4f : 2.63f), side * d, s * w, side * d, ruin ? .87f : .58f);
                            if (!ruin) Line(s * 3.74f, d + 3.95f, s * 3.74f, d + 3.95f, .29f);
                        }
                        break;
                    case "DryingShed":
                        foreach (int s in new[] { -1, 1 })
                        {
                            Line(s * 7, -3.24f, s * 7, 3.24f, .59f);
                            Line(0, s * 3.24f, 0, s * 3.24f, .51f);
                        }
                        break;
                }
            }

            var earthworks = breach ? town.Find("06 Earthworks and thresholds") : null;
            foreach (var t in town.GetComponentsInChildren<Transform>())
            {
                var c = new Vector2(t.position.x, t.position.z);
                if (earthworks && t.parent == earthworks &&
                    t.TryGetComponent<MeshCollider>(out var facing) && t.name != "Buried ledge")
                {
                    // Project the hand-built returns along their courses.
                    var run = facing.bounds.center - t.position;
                    Foot(c, c + new Vector2(run.x, run.z) * 2, .55f, .46f);
                }
                else if (t.name == "Buried ledge" || t.name == "Cut bank")
                    Foot(c, c, Min(t.lossyScale.x, t.lossyScale.z) * .77f, .49f);
                else if (t.name == "Trunk") Foot(c, c, 1.72f, .44f);
                else if (t.name.Contains("Campfire_Cauldron")) Foot(c, c, 1.1f, .72f);
                else if (t.name.StartsWith("Meshy") && (t.name.Contains("Crate") || t.name.Contains("Barrel")))
                    Foot(c, c, .53f, .38f);
                else if (t.name.StartsWith("House"))
                {
                    var b = BoundsOf(t.gameObject);
                    var corners = new[] { new Vector2(b.min.x, b.min.z), new Vector2(b.min.x, b.max.z),
                        new Vector2(b.max.x, b.max.z), new Vector2(b.max.x, b.min.z) };
                    for (int i = 0; i < 4; i++) Foot(corners[i], corners[(i + 1) % 4], .16f, .29f);
                }
            }

            // Worn approaches to the toll and the low freight crossing. Let the ruts
            // disappear in patches and die out before the gaps between the two banks.
            void Wheels(params Vector2[] pathPoints)
            {
                // Compute distance to the entire centreline first. Offsetting each
                // segment separately leaves half circles at the joins.
                var distances = new System.Collections.Generic.Dictionary<int, float>();
                var start = pathPoints.First();
                var end = pathPoints.Last();
                var last = start;
                for (int i = 0; i < pathPoints.Length - 1; i++)
                {
                    var a = pathPoints[Max(0, i - 1)];
                    var b = pathPoints[i];
                    var c = pathPoints[i + 1];
                    var d = pathPoints[Min(i + 2, pathPoints.Length - 1)];
                    for (int part = 1; part <= 8; part++)
                    {
                        float u = part / 8f;
                        var next = b + .5f * u * (c - a + u * (2*a - 5*b + 4*c - d + u * (3*(b-c) + d-a)));
                        Stroke(last, next, 1.9f, (k, dist, x, z) =>
                        {
                            if (!distances.TryGetValue(k, out float old) || dist < old) distances[k] = dist;
                        });
                        last = next;
                    }
                }
                foreach (var pair in distances)
                {
                    int k = pair.Key;
                    float x = x0 + (k % size + .5f) * step, z = z0 + (k / size + .5f) * step;
                    var p = new Vector2(x, z);
                    float fade = 1 - Fade(Min(Vector2.Distance(p, start), Vector2.Distance(p, end)), 6);
                    float cut = Abs(pair.Value - .96f + .18f * (PerlinNoise(x * .67f, z * .67f) - .5f));
                    float strength = SmoothStep(.09f, .51f, PerlinNoise(x * .27f, z * .27f));
                    float wear = fade * strength * (.63f * Fade(cut, .31f) + .37f * Fade(cut, .79f));
                    mask[k] = Max(mask[k], wear);
                }
            }
            if (breach)
            {
                Wheels(new(531,2447),new(509,2457),new(495,2465),new(476,2476),new(464,2491),
                    new(447,2504),new(430,2508),new(418,2508),new(397,2500),new(380,2499),new(362,2504));
                Wheels(new(337,2497),new(362,2504),new(368,2515),new(372,2530),new(372,2550));
                Wheels(new(372,2598),new(372,2615),new(367,2630),new(352,2640),new(332,2647),new(316,2641));
                Wheels(new(315,2574),new(338,2574),new(395,2574),new(418,2574),new(443,2569));
                Wheels(new(437,2587),new(439,2604),new(446,2620),new(445,2635),new(423,2644));
            }
            else
            {
                Wheels(new(552,964), new(541,957), new(531,951), new(520,950), new(501,949),
                    new(491,945), new(481,927), new(470,915), new(457,910), new(436,911), new(421,910));
                Wheels(new(380,910), new(368,906), new(354,901), new(341,906), new(332,909), new(314,906));
                Wheels(new(453,909), new(455,899), new(464,893), new(476,892), new(484,894));
            }

            var pixels = new byte[mask.Length];
            for (int k = 0; k < pixels.Length; k++)
            {
                float grain = PerlinNoise(k % size * .71f, k / size * .71f);
                int x = k % size, z = k / size;
                float border = Min(Min(x, size - 1 - x), Min(z, size - 1 - z)) * step;
                float strength = 1 - Fade(border - 1, 6);
                pixels[k] = (byte)RoundToInt(255 * Clamp01(1 - strength * mask[k] * (.72f + grain * .55f)));
            }
            var texture = new Texture2D(size, size, TextureFormat.R8, false, true);
            try
            {
                texture.SetPixelData(pixels, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.SingleChannel;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
            importer.SetTextureSettings(settings);
            importer.sRGBTexture = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            material.SetTexture(breach ? "_BreachWear" : "_WearMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            material.SetVector(breach ? "_BreachArea" : "_WearArea", new Vector4(x0, z0, 1 / extent, 1));
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            terrain.Flush();
        }
    }
}
