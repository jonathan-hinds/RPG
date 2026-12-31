using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace ClassicStudy
{
    public static partial class Sailwatch
    {
        static void DressYards(Transform parent,Transform north)
        {
            // Replace the six spaced markers on the west approach with one
            // descending seam. Pick up the same bedding angle at wall returns.
            foreach (var marker in north.Cast<Transform>().Where(t=>t.name.Contains("shelf") && t.position.x<1850).ToArray())
                Object.DestroyImmediate(marker.gameObject);
            var ledges=Group(parent,"Ironstone returns");
            int index=0;
            void Ledge(float x,float z,float length,float height,float width,float yaw)
            {
                var t=Shelf(ledges,Ground(x,z),new Vector3(length/2.78f,height/1.02f,width/2.08f),yaw,height>.52f);
                t.name="Bedded ironstone";
                var mesh=Read<Mesh>(Art+"Shelf "+(index++%6)+".asset");
                t.GetComponent<MeshFilter>().sharedMesh=mesh;
                if (t.TryGetComponent<MeshCollider>(out var c)) c.sharedMesh=mesh;
                t.rotation=Quaternion.Euler(4*Sin(index*2),yaw,5*Cos(index));
            }
            Ledge(1850,2370,16,4.2f,10,54);
            Ledge(1846,2363,12,3.1f,7,71);
            Ledge(1852,2360,9,1.9f,5,32);
            Ledge(1844,2356,8,1.4f,5,65);
            Ledge(1848,2354,4,.66f,3,26);
            Ledge(1843,2352,3,.42f,2,53);
            Ledge(1849,2322,12,3.2f,8,-54);
            Ledge(1855,2326,9,1.67f,6,-36);
            Ledge(1858,2329,4,.68f,3,-25);
            Ledge(1863,2262,16,4.7f,9,-20);
            Ledge(1872,2265,10,2.2f,6,-9);
            Ledge(1894,2274,9,1.82f,5,12);
            Ledge(1891,2277,5,.66f,3,21);
            Ledge(1913,2256,8,1.6f,5,34);
            Ledge(1917,2253,4,.62f,3,24);
            Ledge(1946,2250,8,1.68f,5,-14);
            Ledge(1941,2250,5,1.03f,3,7);
            Ledge(1937,2250,3,.46f,2,-19);
            Ledge(1935,2251,1.9f,.28f,1.3f,-23);
            Ledge(1956,2244,11,2.2f,6,11);
            Ledge(1963,2244,6,.91f,3,-7);
            Ledge(2001,2240,14,3.4f,8,12);
            Ledge(2042,2311,11,2.6f,7,-31);
            Ledge(2048,2315,7,1.3f,4,-18);
            Ledge(2053,2316,4,.5f,2,-26);
            Ledge(2057,2353,10,2.6f,6,58);
            Ledge(2054,2347,6,1.25f,4,35);
            Ledge(2051,2344,3,.42f,2,24);
            Ledge(2050,2373,19,5.1f,10,36);
            Ledge(2038,2379,13,3.6f,7,25);
            Ledge(2029,2371,10,2,6,39);
            Ledge(2026,2368,5,.83f,3,20);
            Ledge(2010,2394,11,2.7f,6,28);
            Ledge(2006,2390,6,1.04f,4,41);
            Ledge(1966,2406,10,2.25f,6,-17);
            Ledge(1960,2403,5,.84f,3,-35);
            Ledge(1936,2399,8,2,5,-7);
            Ledge(1940,2397,5,.92f,3,24);
            Ledge(1941,2394,2.7f,.41f,2,21);
            Ledge(1904,2380,5,.69f,3,-24);
            Ledge(1907,2381,3,.32f,2,-8);
            Ledge(1896,2327,6,.98f,4,18);
            Ledge(1892,2329,4,.39f,2,10);
            Ledge(2004,2379,8,1.35f,5,28);
            Ledge(2000,2380,4,.44f,2,17);

            var yards=Group(parent,"Millers and carriers");
            // Break the identical crate/barrel pairs. Move only loose stock.
            void Stock(string key,float x,float z,float targetX,float targetZ,float yaw)
            {
                var t=north.Cast<Transform>().Single(o=>o.name==key &&
                    Abs(o.position.x-x)<.25f && Abs(o.position.z-z)<.25f);
                t.Rotate(Vector3.up,yaw,Space.World);
                var b=BoundsOf(t);
                t.position+=Ground(targetX,targetZ)-new Vector3(b.center.x,b.min.y+.06f,b.center.z);
            }
            Stock("Wooden_Barrel",1881.48f,2366.49f,1882.4f,2363.6f,14);
            Stock("Wooden_Barrel",1897.48f,2366.49f,1898.9f,2377.6f,36);
            Stock("Wooden_Barrel",1887.48f,2288.49f,1871,2287,-34);
            Stock("Wooden_Bucket",1904,2383,1895.2f,2376.4f,19);
            Stock("Wooden_Barrel",1919,2383,1927,2384,-12);
            void Fuel(float x,float z,float yaw,float scale)
            {
                var fuel=Kit(yards,"Furnace/KilnFuel",x,z,yaw);
                fuel.localScale*=scale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(fuel);
            }
            Fuel(1896.9f,2378.35f,11,.72f);
            Fuel(1911.3f,2306.6f,93,1);
            Fuel(1948.3f,2327.1f,-34,.49f);
            var rail=town.Find("Sailmakers and curing racks/HitchRail");
            var fabric=town.Find("Sailmakers and curing racks/DyedLengths");
            fabric.position=rail.TransformPoint(new Vector3(-1.25f,1.54f,0));
            PrefabUtility.RecordPrefabInstancePropertyModifications(fabric);
            Court(yards,"DyedLengths",rail.TransformPoint(new Vector3(1.25f,1.54f,0)),-8,.69f,true);
            var crate=town.Find("Sailmakers and curing racks").Cast<Transform>()
                .Single(t=>t.name=="Rustic_Wooden_Crate" && t.position.x>2000);
            Court(yards,"ClothStock",new Vector3(2010,BoundsOf(crate).max.y,2332),-23,.89f,true);

            // Let the contrast of the madder stripes identify the public counter.
            // The smith and the weigh clerk work under plain cloth.
            foreach (var roof in town.GetComponentsInChildren<Transform>().Where(t=>t.name=="DrapersRoof" &&
                (t.position.z<2270 || t.position.x<1920)))
            {
                var r=roof.GetComponentInChildren<MeshRenderer>();
                var dye=Read<Material>(Art+"Oathfire/Awning "+(roof.position.x<1920?"Madder":"Woad")+".mat");
                r.sharedMaterials=r.sharedMaterials.Select(m=>m.name=="Awning Linen"?dye:m).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            Grain(yards);
            Shade(parent);
            MarkExchange(parent);
        }

        // Fold the town's dyed linen over the actual handrail. A smaller version
        // marks the grain store facing the north road, visible above the yard.
        static void MarkExchange(Transform parent)
        {
            var mesh=PlainBanner();
            void Hang(Transform house)
            {
                var rail=house.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Balcony front handrail");
                var cloth=Group(parent,"Exchange colours");
                cloth.SetPositionAndRotation(rail.bounds.center,house.rotation);
                cloth.localScale=Vector3.one*house.lossyScale.x;
                cloth.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                cloth.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{
                    Read<Material>(Art+"Oathfire/Madder.mat"),Read<Material>(Art+"Oathfire/Linen.mat")};
            }
            Hang(GameObject.Find("03 Sailwatch").transform.Cast<Transform>()
                .Single(t=>t.name=="HouseTwoStory" && t.position.x<1950));
            Hang(town.Find("Granaries and rear courts/East grain bin"));
        }

        static Mesh PlainBanner()
        {
            const string path=Art+"Sailwatch measure.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                var vertices=new List<Vector3>();
                var uv=new List<Vector2>();
                var red=new List<int>();
                var trim=new List<int>();
                void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool light)
                {
                    int n=vertices.Count;
                    foreach (var v in new[]{a,b,c,d})
                    {
                        vertices.Add(v);
                        uv.Add(new Vector2(v.x*.65f,v.y*.65f));
                    }
                    (light?trim:red).AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                }
                Vector3 Fold(float x,float y)
                {
                    float pleat=.052f*Sin(6*x+.32f*y)+.036f*Cos(11*x);
                    return new Vector3(x,-y,.215f+Ease(0,1.8f,y)*(.12f+pleat));
                }
                // Coordinates are in metres on the unscaled balcony.
                for (int i=-12;i<12;i++)
                {
                    float l=i*.11f,r=(i+1)*.11f;
                    bool border=i==-11 || i==10;
                    Quad(new(l,.16f,-.18f),new(r,.16f,-.18f),new(r,-.46f,-.18f),new(l,-.46f,-.18f),border);
                    Quad(Fold(l,-.16f),Fold(r,-.16f),new(r,.16f,-.18f),new(l,.16f,-.18f),border);
                    float Drop(float x,int j) => j switch {
                        0=>-.16f, 1=>.22f, 2=>.33f, 3=>1.05f, 4=>1.72f, 5=>2.24f,
                        6=>3.02f-.51f*Abs(x), 7=>3.16f-.51f*Abs(x), _=>3.28f-.51f*Abs(x)
                    };
                    for (int j=0;j<8;j++)
                        Quad(Fold(l,Drop(l,j+1)),Fold(r,Drop(r,j+1)),Fold(r,Drop(r,j)),Fold(l,Drop(l,j)),
                            border || (i>=-10 && i<10 && (j==1 || j==6)));
                }
                mesh=new Mesh();
                mesh.name="Bound madder cloth";
                mesh.subMeshCount=2;
                mesh.SetVertices(vertices);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(red,0);
                mesh.SetTriangles(trim,1);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,path);
            }
            return mesh;
        }

        static void Shade(Transform parent)
        {
            var d=terrain.terrainData;
            var source=GameObject.Find("03 Sailwatch/scenictree_Optimized").transform;
            var prefab=PrefabUtility.GetCorrespondingObjectFromSource(source.gameObject);
            var original=source.Find("Trunk");
            var group=parent.Find("Sheltered verges");
            if (!group) group=Group(parent,"Sheltered verges");
            float cell=d.size.x/d.detailWidth;
            void Copse(float x,float z,float radius)
            {
                int u=FloorToInt(x/cell),v=FloorToInt(z/cell);
                for (int layer=0;layer<3;layer++)
                {
                    var a=d.GetDetailLayer(u-2,v-2,5,5,layer);
                    for (int j=0;j<5;j++)
                    for (int i=0;i<5;i++)
                    {
                        float dx=(u+i-1.5f)*cell-x,dz=(v+j-1.5f)*cell-z;
                        if (dx*dx+dz*dz>radius*radius) continue;
                        float value=PerlinNoise((u+i)*.53f,(v+j)*.81f);
                        if (layer==0) a[j,i]=Max(a[j,i],RoundToInt(4+10*value));
                        else if (value>.42f && layer==(value>.61f?2:1)) a[j,i]=Max(a[j,i],3);
                    }
                    d.SetDetailLayer(u-2,v-2,layer,a);
                }
            }
            int used=0;
            void Tree(float x,float z,float yaw)
            {
                var t=used<group.childCount ? group.GetChild(used)
                    : ((GameObject)PrefabUtility.InstantiatePrefab(prefab,group)).transform;
                used++;
                t.localScale=source.localScale;
                t.rotation=Quaternion.Euler(0,yaw,0);
                var trunk=t.Find("Trunk");
                if (!trunk) trunk=Object.Instantiate(original,t,false);
                trunk.name="Trunk";
                t.position+=Ground(x,z)-trunk.position;
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                Copse(x,z,4.3f);
            }
            Tree(1916,2370,104);  // behind the exchange, above the hearth
            Tree(1864,2324,212);  // break the return as the west road turns
            Tree(1956,2251,312);  // above the tally shelter
            Tree(1903,2301,75);   // between the gatehouse and smithy
            Tree(1968,2344,169);  // north of the water carriers
            Tree(2049,2339,232);  // frame the approach below the sail loft
            Copse(1899,2368,3.6f);
            Copse(1940,2249.8f,2.9f);
            Copse(1941,2396,3.4f);
            Copse(1915,2256,3.2f);
            Copse(1928,2343,2.7f);
            Copse(1965,2356,3.1f);
            Copse(1850,2356,4.8f);
            Copse(1886,2385,2.8f);
            Copse(1982,2347,3);
            Copse(2019,2310,3);
            Copse(2037,2315,3.7f);
            Copse(1975,2279,3.6f);
            EditorUtility.SetDirty(d);
            terrain.Flush();
        }

        // Tied sacks with a flattened foot, folded mouth and a dyed tally band.
        // Share one small mesh and the existing woven cloth materials across yards.
        static void Grain(Transform yards)
        {
            const string path=Art+"Sailwatch rye.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                var rings=new (float y,float radius)[] {
                    (0,0),(0,.31f),(.08f,.42f),(.32f,.47f),(.72f,.42f),(.79f,.41f),
                    (.92f,.34f),(1.07f,.105f),(1.13f,.105f),(1.25f,.21f),(1.22f,0)
                };
                var verts=new List<Vector3>();
                var uv=new List<Vector2>();
                var cloth=new List<int>();
                var dye=new List<int>();
                const int sides=20;
                for (int j=0;j<rings.Length;j++)
                for (int i=0;i<=sides;i++)
                {
                    float a=2*PI*i/sides;
                    var (y,r)=rings[j];
                    r*=1+.048f*Sin(3*a+y)+(.025f+.17f*Ease(.8f,1.2f,y))*Cos(8*a);
                    verts.Add(new Vector3(r*Cos(a)+.078f*y*y,y+(j==9?.037f*Sin(a*5):0),.81f*r*Sin(a)));
                    uv.Add(new Vector2(i*2f/sides,y));
                    if (j==0 || i==0) continue;
                    int q=verts.Count-1,p=q-sides-1;
                    var tris=j==5 || j==8?dye:cloth;
                    if (j>1) tris.AddRange(new[]{p-1,q-1,p});
                    if (j<rings.Length-1) tris.AddRange(new[]{p,q-1,q});
                }
                mesh=new Mesh { name="Sealed rye",subMeshCount=2 };
                mesh.SetVertices(verts);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(cloth,0);
                mesh.SetTriangles(dye,1);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,path);
            }
            var linen=Read<Material>(Art+"Oathfire/Linen.mat");
            var madder=Read<Material>(Art+"Oathfire/Madder.mat");
            void Load(float x,float z,float yaw,float scale)
            {
                var t=Group(yards,"Tied rye");
                t.SetPositionAndRotation(Ground(x,z)-Vector3.up*.03f,Quaternion.Euler(0,yaw,0));
                t.localScale=Vector3.one*scale;
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{linen,madder};
            }
            Load(1976.5f,2384,35,1.18f);
            Load(1977.4f,2384.5f,-18,1.12f);
            Load(1976.65f,2385.1f,73,1.02f);
            Load(1940.1f,2369.3f,42,1.09f);
            Load(1939.1f,2369.45f,-16,.95f);
            Load(1940,2322.9f,-26,.96f);
            Load(1940.75f,2323.55f,13,1.07f);
            Load(1957.1f,2335.1f,103,1.02f);
            Load(1957.05f,2336.12f,32,.88f);
            Load(1985,2252.6f,47,1.05f);
            Load(1918.8f,2384.25f,28,.95f);
        }
    }
}
