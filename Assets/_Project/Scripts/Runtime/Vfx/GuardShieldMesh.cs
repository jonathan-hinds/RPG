using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace RPGClone.Vfx
{
    // Build once. Each face keeps its hard normal. Both sides are detailed for the chase camera.
    internal static class GuardShieldMesh
    {
        static Mesh tower, round;

        public static Mesh Get(bool bash)
        {
            if (bash) return round ? round : round = Forge(true);
            return tower ? tower : tower = Forge(false);
        }

        static Mesh Forge(bool bash)
        {
            var vertices = new List<Vector3>();
            var facets = new List<int>();
            var trim = new List<Vector2>();
            var contour = new List<Vector3>();
            if (bash)
                for (int i=0; i<48; i++)
                {
                    float a = PI*i/24;
                    contour.Add(new Vector3(Cos(a), Sin(a), 0)*.5f);
                }
            else
                contour.AddRange(new Vector3[] {
                    new(0,.54f), new(-.21f,.46f), new(-.31f,.48f), new(-.38f,.36f),
                    new(-.35f,.28f), new(-.32f,-.25f), new(-.25f,-.38f), new(0,-.56f),
                    new(.25f,-.38f), new(.32f,-.25f), new(.35f,.28f), new(.38f,.36f),
                    new(.31f,.48f), new(.21f,.46f) });

            // A constant sector id per triangle keeps each plate and its stud rigid
            // during assembly and fracture. The central boss travels independently.
            int sector = -1;
            void Tri(Vector3 a, Vector3 b, Vector3 c, float metal, bool flip)
            {
                int at = vertices.Count;
                vertices.Add(a); vertices.Add(flip ? c : b); vertices.Add(flip ? b : c);
                for(int j=0;j<3;j++) { facets.Add(at+j); trim.Add(new Vector2(metal,sector)); }
            }
            // A shallow dish for the buckler and a pronounced vertical ridge on the tower.
            Vector3 Bow(Vector3 p, float depth) =>
                p + forward * (depth - (bash ? .32f*p.sqrMagnitude : .29f*Abs(p.x)));
            foreach (int side in new[]{1,-1})
            {
                bool flip = side < 0;
                void Ring(List<Vector3> path, float inner, float outer, float a, float b, float metal)
                {
                    for(int i=0;i<path.Count;i++)
                    {
                        sector = bash && path == contour ? i/4 : -1;
                        var u = path[i]; var v = path[(i+1)%path.Count];
                        var p = Bow(u*inner,side*a); var q = Bow(u*outer,side*b);
                        var r = Bow(v*outer,side*b); var s = Bow(v*inner,side*a);
                        Tri(p,q,r,metal,flip);
                        if (inner>0) Tri(p,r,s,metal,flip);
                    }
                }
                Ring(contour,0,.72f,.045f,.035f,0);
                Ring(contour,.72f,.75f,.035f,.041f,3);
                Ring(contour,.75f,.82f,.041f,.026f,0);
                Ring(contour,.82f,.86f,.026f,.059f,1);
                Ring(contour,.86f,.96f,.059f,.059f,bash ? 2 : 1);
                Ring(contour,.96f,1,.059f,.032f,1);
                Ring(contour,1,1,.032f,0,0);
                if (bash)
                {
                    // Give the open sections real walls before they meet.
                    for(int i=0;i<48;i+=4)
                    {
                        sector = i/4;
                        void Wall(int j, bool reverse)
                        {
                            Vector3 u=contour[j%48];
                            var a=Bow(zero,.045f*side); var b=Bow(u,.032f*side);
                            var c=Bow(u,0); var d=Bow(zero,0);
                            Tri(a,b,c,4,reverse); Tri(a,c,d,4,reverse);
                        }
                        Wall(i,flip); Wall(i+4,!flip);
                    }
                }
                var boss = new List<Vector3>();
                int n = bash ? 16 : 4;
                for(int i=0;i<n;i++)
                {
                    float a = i*2*PI/n;
                    boss.Add(new Vector3(.16f*Cos(a),(bash ? .16f : .26f)*Sin(a),0));
                }
                Ring(boss,0,.58f,.18f,.102f,bash ? 2 : 3);
                Ring(boss,.58f,.64f,.102f,.087f,1);
                Ring(boss,.64f,.76f,.087f,.084f,0);
                Ring(boss,.76f,.86f,.084f,.105f,1);
                Ring(boss,.86f,1,.105f,.045f,bash ? 2 : 1);
                for (int i=bash ? 2 : 0;i<contour.Count;i+=bash ? 4 : 1)
                {
                    if (bash) sector=i/4;
                    var p = contour[i]*.91f;
                    if (!bash && Abs(p.y-.25f)<.03f) continue;
                    for(int j=0;j<8;j++)
                    {
                        Vector3 Stud(int k) => Bow(p+.019f*new Vector3(Cos(k*PI/4),Sin(k*PI/4)),side*.058f);
                        Tri(Bow(p,side*.08f),Stud(j),Stud(j+1),bash ? 1 : 2,flip);
                    }
                }
            }
            var mesh = new Mesh { name = bash ? "Reprisal • bronze boss" : "Brace • ridged tower" };
            mesh.SetVertices(vertices); mesh.SetUVs(0,trim); mesh.SetTriangles(facets,0);
            mesh.RecalculateNormals();
            if (bash) mesh.bounds = new Bounds(zero,one*4);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
