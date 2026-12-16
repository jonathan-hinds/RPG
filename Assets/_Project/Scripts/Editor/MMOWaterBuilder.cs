using System;
using RPGClone.Water;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace RPGClone.EditorTools
{
    public static class MMOWaterBuilder
    {
        public const string Folder = "Assets/_Project/Water/";

        public static Material Material(string name) => AssetDatabase.LoadAssetAtPath<Material>(Folder + name + ".mat");

        [MenuItem("Tools/RPG Clone/Water/Create materials")]
        public static void Prepare()
        {
            foreach (string map in new[] { "Silk", "Eddy", "Spray" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + map + ".png");
                if (!importer.sRGBTexture && !importer.alphaIsTransparency) continue;
                importer.sRGBTexture = false;
                importer.alphaIsTransparency = false;
                importer.SaveAndReimport();
            }

            void Create(string name, string shader, string keyword = null)
            {
                if (Material(name)) return;
                var m = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Folder + shader + ".shader"));
                if (m.HasProperty("_Silk")) m.SetTexture("_Silk", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "Silk.png"));
                if (m.HasProperty("_Eddy")) m.SetTexture("_Eddy", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "Eddy.png"));
                if (shader == "Spray")
                {
                    m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "Spray.png");
                    m.SetFloat("_Ring", name == "Rings" ? 1 : 0);
                }
                if (keyword != null)
                {
                    m.EnableKeyword(keyword);
                    m.SetFloat(keyword == "_IMPACT" ? "_Impact" : "_Cascade", 1);
                }
                if (name == "Cascade") m.renderQueue = 3002;
                if (name == "Coast")
                {
                    m.SetFloat("_Waves", .105f);
                    m.SetVector("_Flow", new Vector4(.044f,.028f,0,0));
                    m.SetColor("_Deep", new Color(.035f,.24f,.38f));
                }
                AssetDatabase.CreateAsset(m, Folder + name + ".mat");
            }
            Create("Pool", "HighlandWater");
            Create("Coast", "HighlandWater");
            Create("Basin", "HighlandWater", "_IMPACT");
            Create("Cascade", "HighlandWater", "_CASCADE");
            Create("Mist", "Spray");
            Create("Rings", "Spray");
            Create("Immersion", "Submerged");
        }

        [MenuItem("Tools/RPG Clone/Water/Build selected empty body")]
        private static void BuildSelection()
        {
            var body = Selection.activeGameObject?.GetComponent<MMOWaterBody>();
            if (!body || body.transform.childCount != 0 || body.halfSize.x < 1 || body.halfSize.y < 1)
                throw new InvalidOperationException("Select an empty, unit-scale MMOWaterBody with a horizontal waterline and positive size.");
            Prepare();
            Build(body, Terrain.activeTerrain, 0, 0, 0);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(body.gameObject.scene);
        }

        public static void Build(MMOWaterBody body, Terrain terrain, float height, float source, float width,
            Func<Mesh, Mesh> saveMesh = null)
        {
            var root = body.transform;
            bool coast = body.outline == MMOWaterBody.Outline.CoastalRectangle;
            Vector2 size = body.halfSize;
            float impact = size.y * .66f;
            body.underwater = Material("Immersion");
            GameObject Child(string name)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                return go;
            }

            // Depth and curvature are static. Only the surface drift and small waves run on the GPU.
            void Sheet(string material, int columns, int rows, Func<float,float,(Vector3,Vector2,Vector2)> vertex)
            {
                int count = (columns + 1) * (rows + 1);
                var positions = new Vector3[count];
                var uv = new Vector2[count];
                var mask = new Vector2[count];
                var indices = new int[columns * rows * 6];
                int k = 0;
                for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= columns; i++)
                {
                    int a = j * (columns + 1) + i;
                    (positions[a], uv[a], mask[a]) = vertex((float)i / columns, (float)j / rows);
                    if (j == rows || i == columns) continue;
                    int b = a + columns + 1;
                    indices[k++] = a; indices[k++] = b; indices[k++] = a + 1;
                    indices[k++] = b; indices[k++] = b + 1; indices[k++] = a + 1;
                }
                var mesh = new Mesh { name = body.name + " " + material, vertices = positions, uv = uv, uv2 = mask, triangles = indices };
                mesh.RecalculateBounds();
                var bounds = mesh.bounds;
                bounds.Expand(1);
                mesh.bounds = bounds;
                if (saveMesh != null) mesh = saveMesh(mesh);
                else AssetDatabase.CreateAsset(mesh, AssetDatabase.GenerateUniqueAssetPath(Folder + mesh.name + ".asset"));
                var go = Child(material);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = Material(material);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            Sheet(coast ? "Coast" : height > 0 ? "Basin" : "Pool", 96, coast ? 96 : 26, (u,v) =>
            {
                float angle = u * 2 * Mathf.PI;
                var p = coast ? new Vector3(2*u-1,0,2*v-1) :
                    new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle)) * (v * 1.055f * body.Radius(angle));
                p.x *= size.x;
                p.z *= size.y;
                float depth = terrain ? body.Level - terrain.transform.position.y - terrain.SampleHeight(root.TransformPoint(p)) : 6;
                var q = new Vector2(p.x, p.z - impact) / Mathf.Max(1, width * 2.15f) + Vector2.one * .5f;
                return (p, q, new Vector2(Mathf.Max(0, depth),0));
            });
            if (height > 0)
            {
                Sheet("Cascade", 36, 48, (u,t) =>
                {
                    float edge = Mathf.Abs(2*u-1);
                    float x = (u-.5f)*width*(1+.16f*t);
                    float y = height - (height+1.1f)*t*t;
                    float z = Mathf.Lerp(source, impact, 1-Mathf.Pow(1-t,2.45f)) + edge*edge*1.5f + Mathf.Sin(u*13)*.25f;
                    float bend = Mathf.Exp(-42*(t-.32f)*(t-.32f));
                    return (new Vector3(x,y,z), new Vector2(u,t), new Vector2(bend,0));
                });
            }

            ParticleSystem Particles(string name, bool ring, bool mist)
            {
                var go = Child(name);
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = mist ? 1.85f : ring ? 1.15f : .68f;
                main.startSize = mist ? 4.7f : ring ? 2.8f : .42f;
                main.startSpeed = mist ? 1.35f : ring ? 0 : 3.8f;
                main.gravityModifier = mist || ring ? 0 : .96f;
                main.startColor = new Color(.87f,.82f,.69f,mist ? .49f : ring ? .53f : .88f);
                main.maxParticles = mist ? 70 : 96;
                main.cullingMode = ParticleSystemCullingMode.Pause;
                var shape = ps.shape;
                shape.enabled = mist;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(width,2,1);
                shape.randomDirectionAmount = .36f;
                go.transform.localRotation = Quaternion.Euler(-90,0,0);
                if (mist) go.transform.localPosition = new Vector3(0,.36f,impact);
                var emission = ps.emission;
                emission.rateOverTime = mist ? 30 : 0;
                var fade = ps.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1) },
                    new[] { new GradientAlphaKey(mist ? 0 : 1,0), new GradientAlphaKey(1,.16f), new GradientAlphaKey(0,1) });
                fade.color = gradient;
                var grow = ps.sizeOverLifetime;
                grow.enabled = ring || mist;
                grow.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .25f, 1, 1));
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                if (ring) renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                renderer.sharedMaterial = Material(ring ? "Rings" : "Mist");
                return ps;
            }
            body.ripples = Particles("Wake", true, false);
            body.spray = Particles("Splash", false, false);
            if (height > 0) Particles("Whitewater", false, true);

            // Bake solid no-walk strips around the shoreline, including the shallow fringe.
            int strips = coast ? 1 : Mathf.Clamp(Mathf.CeilToInt(size.x * .52f),22,80);
            float extent = size.x * (coast ? 1 : 1.17f);
            float stride = 2 * extent / strips;
            for (int i = 0; i < strips; i++)
            {
                float x = -extent + stride * i;
                float min = float.PositiveInfinity, max = float.NegativeInfinity;
                if (coast) { min = -size.y; max = size.y; }
                else for (int j = 0; j <= 720; j++)
                {
                    float angle = j * Mathf.PI / 360;
                    float r = body.Radius(angle);
                    float px = Mathf.Cos(angle) * r * size.x;
                    if (px < x - .25f || px > x + stride + .25f) continue;
                    float z = Mathf.Sin(angle) * r * size.y;
                    min = Mathf.Min(z,min);
                    max = Mathf.Max(z,max);
                }
                if (min > max) continue;
                var volume = Child("Dry navigation boundary").AddComponent<NavMeshModifierVolume>();
                volume.area = 1;
                volume.center = new Vector3(x+stride*.5f, 0, (max+min)*.5f);
                volume.size = new Vector3(stride+1.6f, body.volumeDepth*2+4, max-min+1.6f);
            }
        }
    }
}
