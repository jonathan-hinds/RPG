using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace RPGClone.Vfx
{
    // A single beveled mesh shared by all Challenge casts. The pivot sits in the
    // dot so the long stroke whips through a larger arc than the base.
    internal static class ChallengeMark
    {
        static Mesh geometry;
        static Material enamel;

        internal static MeshRenderer Create(Transform parent)
        {
            if (!enamel)
            {
                var shader = Resources.Load<Shader>("WarriorVoice");
                if (!shader || !shader.isSupported) return null;
                enamel = new Material(shader);
            }
            if (!geometry) geometry = Build();
            var node = new GameObject("Challenge !");
            node.transform.SetParent(parent, false);
            node.AddComponent<MeshFilter>().sharedMesh = geometry;
            var marker = node.AddComponent<MeshRenderer>();
            marker.sharedMaterial = enamel;
            marker.shadowCastingMode = ShadowCastingMode.Off;
            marker.receiveShadows = false;
            marker.lightProbeUsage = LightProbeUsage.Off;
            marker.reflectionProbeUsage = ReflectionProbeUsage.Off;
            marker.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return marker;
        }

        static Mesh Build()
        {
            var points = new List<Vector3>();
            var tint = new List<Color>();
            var faces = new List<int>();
            void Piece(Vector2[] outline, float center, float insetX, float insetY)
            {
                int n = outline.Length;
                int first = points.Count;
                // Clockwise cross sections, from the back lip to the raised scarlet face.
                void Rim(float inset, float z, Color color)
                {
                    foreach (var v in outline)
                    {
                        float x = v.x - Sign(v.x)*insetX*inset;
                        float y = v.y - Sign(v.y-center)*insetY*inset;
                        points.Add(new Vector3(x,y,z));
                        tint.Add(color);
                    }
                }
                Rim(0,.052f,new Color(.035f,.001f,.005f));
                Rim(0,-.012f,new Color(.13f,.001f,.004f));
                Rim(.42f,-.021f,new Color(.22f,.002f,.004f));
                Rim(.45f,-.023f,new Color(.86f,.004f,.009f));
                Rim(1,-.056f,new Color(1.65f,.012f,.015f));
                for (int k=0;k<4;k++)
                    for (int i=0;i<n;i++)
                    {
                        int a=first+k*n+i, b=first+k*n+(i+1)%n;
                        faces.Add(a); faces.Add(b); faces.Add(a+n);
                        faces.Add(b); faces.Add(b+n); faces.Add(a+n);
                    }
                for (int i=1;i<n-1;i++)
                {
                    faces.Add(first+4*n); faces.Add(first+4*n+i); faces.Add(first+4*n+i+1);
                    faces.Add(first); faces.Add(first+i+1); faces.Add(first+i);
                }
            }
            Piece(new Vector2[] {
                new(-.084f,.198f), new(-.166f,.829f), new(-.112f,.894f), new(.112f,.894f),
                new(.166f,.829f), new(.084f,.198f), new(.056f,.168f), new(-.056f,.168f)
            },.51f,.038f,.052f);
            Piece(new Vector2[] {
                new(-.059f,-.113f), new(-.114f,-.052f), new(-.114f,.052f), new(-.059f,.113f),
                new(.059f,.113f), new(.114f,.052f), new(.114f,-.052f), new(.059f,-.113f)
            },0,.031f,.031f);
            var mesh = new Mesh { name = "Challenge • scarlet exclamation" };
            mesh.SetVertices(points);
            mesh.SetColors(tint);
            mesh.SetTriangles(faces,0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
