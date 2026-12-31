using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;
namespace ClassicStudy
{
    public static partial class Sailwatch
    {
        const string HouseholdYards="02 Settlements/01 Oathfire/Household yards/";
        const string PlotFile="ArtSource/Sailwatch/Plots.csv";

        // Use the complete, playable examples. World scale is never a function of
        // plot dimensions, camera angle or the rotated renderer bounds.
        static Transform HouseStandard(bool tall)
        {
            string path=tall?"Council hall/HouseTwoStory":"Apprentices/HouseTest";
            return GameObject.Find(HouseholdYards+path).transform;
        }

        static void RecordPlacement(Transform t)
        {
            if(PrefabUtility.IsPartOfPrefabInstance(t))
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }

        sealed class Plot
        {
            public readonly string label;
            public readonly bool tall;
            public readonly Vector3 site;
            public readonly Quaternion facing;
            public readonly Transform house,source;

            public Plot(string line,Transform[] buildings)
            {
                string[] row=line.Split(',');
                label=row[0];
                tall=row[1]=="HouseTwoStory";
                float Read(int i)=>float.Parse(row[i],System.Globalization.CultureInfo.InvariantCulture);
                site=new Vector3(Read(2),Read(5),Read(3));
                facing=Quaternion.Euler(0,Read(4),0);
                source=HouseStandard(tall);
                house=buildings.Single(t=>t.name==label || (t.name==row[1] &&
                    Vector2.Distance(new(t.position.x,t.position.z),new(site.x,site.z))<8));
            }

            public void Seat()
            {
                var reference=source.position;
                float embed=reference.y-Ground(reference.x,reference.z).y;
                house.SetPositionAndRotation(site+Vector3.up*embed,facing);
                if(house.parent.lossyScale!=Vector3.one) throw new InvalidOperationException(label+" scaled parent");
                house.localScale=source.lossyScale;
                RecordPlacement(house);
                // The original scene used a single proxy across the entire room.
                if(house.TryGetComponent<BoxCollider>(out var proxy)) Object.DestroyImmediate(proxy);
                foreach(var standard in source.GetComponentsInChildren<MeshCollider>())
                {
                    var part=house.Find(AnimationUtility.CalculateTransformPath(standard.transform,source));
                    if(!part || !part.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh!=standard.sharedMesh)
                        throw new InvalidDataException(label+" mesh mismatch: "+standard.name);
                    if(!part.TryGetComponent<MeshCollider>(out var c)) c=part.gameObject.AddComponent<MeshCollider>();
                    EditorUtility.CopySerialized(standard,c);
                }
            }

            public float Verge(float x,float z)
            {
                var p=Quaternion.Inverse(facing)*(new Vector3(x,site.y,z)-site);
                float dx=Max(-p.x-8.7f,p.x-6.9f);
                float dz=Abs(p.z)-6.9f;
                float door=tall?Max(Abs(p.x-2.64f)-2.8f,Abs(p.z-7)-2.75f)
                               :Max(Abs(p.z)-2.6f,Abs(p.x+8)-2.5f);
                return Min(Max(dx,dz),door);
            }
        }

        static Plot[] Plots()
        {
            var buildings=town.Cast<Transform>().SelectMany(t=>t.Cast<Transform>())
                .Concat(GameObject.Find("03 Sailwatch").transform.Cast<Transform>()).ToArray();
            var list=File.ReadLines(PlotFile).Skip(1).Where(l=>l.Length>0).Select(l=>new Plot(l,buildings)).ToArray();
            if(list.Select(p=>p.house).Distinct().Count()!=20)throw new InvalidDataException(PlotFile);
            return list;
        }

        static void FitLots(Plot[] plots)
        {
            var d=terrain.terrainData;
            int x0=West/3*2,z0=South/3*2;
            const int n=170;
            var h=d.GetHeights(x0,z0,n,n);
            for(int j=0;j<n;j++)
            for(int i=0;i<n;i++)
            {
                float x=(x0+i)*1.5f,z=(z0+j)*1.5f;
                float prior=h[j,i]*d.size.y;
                float nearest=7,height=prior;
                foreach(var plot in plots)
                {
                    float gap=plot.Verge(x,z);
                    if(gap>=nearest)continue;
                    nearest=gap;
                    height=plot.site.y;
                }
                float grade=Lerp(height,prior,Ease(0,7,nearest));
                void Landing(float cx,float cz,float rx,float rz,float y,float feather)
                {
                    float gap=Max(Abs(x-cx)-rx,Abs(z-cz)-rz);
                    grade=Lerp(grade,y,Ease(feather,0,gap));
                }
                // An uninterrupted climb between the wheelwrights' lower
                // thresholds and the millers' loading aprons.
                float rise=6.16f+.42f*Ease(1872,1885,x)-1.15f*Ease(1889,1902,x)-1.11f*Ease(1907,1921,x);
                float lane=103.89f+rise*Clamp01((z-2368)/10.5f);
                float weight=Ease(1859,1867,x)*Ease(1914,1903,x)*Ease(2366,2369,z)*Ease(2381,2378,z);
                grade=Lerp(grade,lane,weight);
                // A shallow service apron behind the public counter and a
                // descending delivery lane along the newly exposed west flank.
                Landing(1920,2336,6,2.8f,106.37f,3.5f);
                Landing(1909,2344,2.6f,5.5f,106.15f,5.5f);
                // Keep the cart awning, public hearth and watch stair toes level.
                Landing(1941,2371,6.5f,6,105.42f,5);
                Landing(1936,2388,4,4,107.04f,4);
                Landing(1897,2376,2.7f,2.25f,106.95f,3);
                Landing(1903,2282,6,4,103.93f,4);
                Landing(2033,2310,6,4,103.89f,3);
                Landing(2021,2364,6,4,108.24f,3);
                Landing(1934,2337,6.2f,5.8f,106.37f,3);
                Landing(1916,2292,5.2f,6,103.89f,3);
                Landing(1944,2267,6,5,106.61f,3);
                // Keep the lane west of the stillhouse clear for the handcart.
                // The bin has a high landing and the stillhouse faces downhill.
                float strip=Ease(1982,1987,x)*Ease(2008,2003,x)*Ease(2378,2381,z)*Ease(2392,2389,z);
                grade=Lerp(grade,Lerp(103.89f,107.34f,Clamp01((z-2381)/5.5f)),strip);
                h[j,i]=grade/d.size.y;
            }
            d.SetHeights(x0,z0,h);
            terrain.Flush();
        }

        static void AdjustCourts(Plot[] plots)
        {
            var original=GameObject.Find("03 Sailwatch").transform;
            var banks=town.Find(Banks);
            Walls(town,town.Find("Curtain walls"));
            var loading=banks.Find("Millers and carriers");
            var existing=town.Cast<Transform>().Where(t=>t!=banks&&t.name!="Curtain walls")
                .SelectMany(t=>t.Cast<Transform>()).Concat(loading.Cast<Transform>())
                .Concat(original.Cast<Transform>().Where(t=>t.gameObject.activeSelf))
                .Concat(banks.Find("Ironstone returns").Cast<Transform>())
                .Where(t=>!plots.Any(p=>p.house==t) && t.name!="Stair threshold" && t.name!="North Watch")
                .ToArray();
            var feet=existing.Select(t=>(t,p:BoundsOf(t).center)).Where(o=>o.p.x>1820 && o.p.x<2080)
                .Select(o=>(o.t,o.p,y:Ground(o.p.x,o.p.z).y)).ToArray();
            FitLots(plots);
            foreach(var plot in plots) plot.Seat();
            foreach(var (t,p,y) in feet)
            {
                if(t.name=="DrapersRoof")t.localScale=Vector3.one;
                float shift=Ground(p.x,p.z).y-y;
                if(Abs(shift)>.003f)t.position+=Vector3.up*shift;
                RecordPlacement(t);
            }
            // Rehang the same two lengths of cloth from the corrected rails.
            foreach(var flag in banks.Cast<Transform>().Where(t=>t.name=="Exchange colours"))
            {
                var h=plots.Single(p=>p.label==(flag.position.x<1950?"Exchange":"East grain bin")).house;
                var rail=h.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Balcony front handrail");
                flag.SetPositionAndRotation(rail.bounds.center,h.rotation);
                flag.localScale=Vector3.one;
            }
            foreach(Transform t in banks.Find("Sheltered verges").Cast<Transform>()
                .Concat(original.Cast<Transform>().Where(t=>t.name=="scenictree_Optimized")))
            {
                var p=t.Find("Trunk").position;
                t.position+=Ground(p.x,p.z)-p;
                RecordPlacement(t);
            }

            void Relocate(string name,float x,float z,float tx,float tz,float yaw)
            {
                var o=feet.Single(a=>a.t.name.Contains(name)&&Abs(a.p.x-x)<.39f&&Abs(a.p.z-z)<.39f);
                var t=o.t;
                t.Rotate(Vector3.up,yaw,Space.World);
                var box=BoundsOf(t);
                t.position+=Ground(tx,tz)-new Vector3(box.center.x,box.min.y+.04f,box.center.z);
                RecordPlacement(t);
            }
            // Give the wainwrights a continuous service lane between their doors.
            Relocate("Crate",1880,2366,1883.8f,2366.5f,16);
            Relocate("Barrel",1882.4f,2363.6f,1885.2f,2366.7f,0);
            Relocate("Crate",1896,2366,1898.5f,2366,18);
            Relocate("Barrel",1869.5f,2288.5f,1872.2f,2289,10);
            Relocate("Crate",1868,2288,1870.8f,2290.6f,10);
            Relocate("Barrel",1871,2287,1872.5f,2290.5f,0);
            Relocate("Crate",1886,2288,1887.2f,2292.2f,0);
            Relocate("Bucket",1874,2383,1874.6f,2381,0);
            Relocate("Barrel",1889,2383,1890.6f,2381.8f,0);
            Relocate("Barrel",1927,2384,1927.2f,2381,0);
            Relocate("Tied rye",1918.8f,2384.25f,1926,2381.1f,0);
            // The stillhouse rail and bucket sit outside the new south wall.
            Relocate("HitchRail",1993,2368,1990.3f,2360,0);
            Relocate("Bucket",1995,2367,1991.9f,2359,0);
            Relocate("SlipJars",1997,2366,1999,2360,0);
            // Fold the old diagonal paddock fence around the yard. Keep the
            // unloaded end of the wagon beside the open approach to the loft.
            var fence=original.Cast<Transform>().Where(t=>t.name=="StoneFence")
                .OrderBy(t=>BoundsOf(t).center.z).ToArray();
            for(int i=0;i<fence.Length;i++)
            {
                var t=fence[i];
                var p=BoundsOf(t).center;
                if(p.x<1999 || p.x>2030) continue;
                float k=Round((p.z-2273)/5);
                t.Rotate(Vector3.up,18,Space.World);
                var b=BoundsOf(t);
                t.position+=Ground(2008+5.7f*k,2270+3.5f*k)-new Vector3(b.center.x,b.min.y+.12f,b.center.z);
                RecordPlacement(t);
            }
            // The house has given back a cart-width behind the counter.
            // Park the empty cart along its west flank, clear of the porch.
            Relocate("Rustic_Wooden_Cart",1990,2332,1911.4f,2341.7f,-92);
            Relocate("Crate",1987,2332,1914.6f,2339.4f,24);
            Relocate("Barrel",1987,2334,1913.3f,2338.5f,0);
            FinishYards(plots);
        }

        static void FinishYards(Plot[] plots)
        {
            var shelter=town.Find("Bonded exchange").Cast<Transform>().Single(t=>t.name=="DrapersRoof" &&
                Abs(t.position.x-1958)<2 && Abs(t.position.z-2334)<1);
            shelter.SetPositionAndRotation(Ground(1958,2334),Quaternion.Euler(0,-25,0));
            RecordPlacement(shelter);
            // The rock used to cover the whole first miller's cottage. Carry
            // it around the outside return, with the same visible silhouette.
            var butte=All<Transform>().Single(t=>t.parent && t.parent.name=="Buttes" &&
                (Vector3.Distance(t.position,new Vector3(1865,104.23f,2378))<1 ||
                (Abs(t.position.x-1840)<.1f && Abs(t.position.z-2401)<.1f)));
            butte.position=Ground(1840,2401);
            RecordPlacement(butte);
            var tree=GameObject.Find("03 Sailwatch").transform.Cast<Transform>().Single(t=>
                t.name=="scenictree_Optimized" && t.position.x>2000 && t.position.x<2015 && t.position.z>2365);
            tree.position+=Ground(2009,2374)-tree.Find("Trunk").position;
            RecordPlacement(tree);
            // Wrap the two stones around the back corner of the stillhouse.
            foreach(Transform rock in town.Find(Banks+"/Ironstone returns"))
            {
                var p=rock.position;
                if(Abs(p.x-2004)<.1f && Abs(p.z-2379)<.1f)
                    rock.position=Ground(2009,2380)-Vector3.up*.32f;
                if(Abs(p.x-2000)<.1f && Abs(p.z-2380)<.1f)
                    rock.position=Ground(2006,2382)-Vector3.up*.17f;
            }
            // Restore sheltered grass on the strips left by the oversized roofs.
            // The loading apron, doors, through routes and workstations stay bare.
            var data=terrain.terrainData;
            var marks=ExchangeData();
            float cell=data.size.x/data.detailWidth;
            int x0=FloorToInt(West/cell),z0=FloorToInt(South/cell),n=CeilToInt(256/cell)+1;
            var grass=data.GetDetailLayer(x0,z0,n,n,0);
            var pockets=new (float x,float z,float rx,float rz)[]{
                (1860,2382,4,7),(1862,2371,4,5),(1878,2382,2.7f,4),
                (1912,2352,4,5),(1926,2357,7,4),(1915,2336,3,2),
                (1989,2346,5,6),(2007,2336,4,2),(1981,2359,4,3),
                (2000,2288,6,2.7f),(1987,2281,4,5),(2006,2267,4,2)
            };
            foreach(var p in pockets)
            for(int i=0;i<n;i++)
            for(int j=0;j<n;j++)
            {
                float x=(i+x0+.5f)*cell,z=(j+z0+.5f)*cell;
                float offset=Pow((x-p.x)/p.rx,2)+Pow((z-p.z)/p.rz,2);
                if(offset>1 || plots.Any(l=>l.Verge(x,z)<.9f))continue;
                int pixel=4*(FloorToInt((z-South)*8)*Pixels+FloorToInt((x-West)*8));
                if(marks[pixel+1]<105 && marks[pixel+2]<12)
                    grass[j,i]=Max(grass[j,i],RoundToInt((1-offset)*(6+10*PerlinNoise(x,z))));
            }
            data.SetDetailLayer(x0,z0,0,grass);
            Physics.SyncTransforms();
        }
        [MenuItem("Tools/Classic Study/Sailwatch/Check building access")]
        public static void CheckBuildingAccess()
        {
            Start();
            Existing();
            using var log=new StreamWriter(Work+"access.txt");
            var plots=Plots();
            bool clear=WalkDoors(log,plots);
            foreach(var part in town.GetComponentsInChildren<Transform>().Where(t=>
                t.name is "DrapersRoof" or "North Watch" || t.parent.name=="Curtain walls"))
            {
                if(part.lossyScale!=Vector3.one)
                    throw new InvalidDataException("Rescaled "+part.name+" at "+part.position);
            }
            foreach(var plot in plots)
            {
                var house=plot.house;
                if(house.lossyScale!=plot.source.lossyScale || house.GetComponent<BoxCollider>() ||
                    house.GetComponentsInChildren<Collider>().Length!=plot.source.GetComponentsInChildren<Collider>().Length)
                    throw new InvalidDataException(plot.label+" no longer matches its working reference.");
                foreach(var c in house.GetComponentsInChildren<MeshCollider>())
                    if(!c.enabled || c.isTrigger || !c.sharedMesh || c.sharedMesh!=c.GetComponent<MeshFilter>().sharedMesh)
                        throw new InvalidDataException(plot.label+" incorrect surface "+c.name);
            }
            if(!clear)throw new InvalidDataException("See "+Work+"access.txt for blocked entrances or rooms.");
            log.WriteLine("All 20 homes passed.");
        }

        const string ViewMenu="Tools/Classic Study/Sailwatch/Inspect/";
        [MenuItem(ViewMenu+"Exchange and loading court")]
        static void ViewExchange()=>InspectPlot(1920,106.37f,2340,23,318,17);
        [MenuItem(ViewMenu+"Millers and wainwrights")]
        static void ViewMillers()=>InspectPlot(1881,107,2376,24,320,20);
        [MenuItem(ViewMenu+"Stillhouse and water carriers")]
        static void ViewStillhouse()=>InspectPlot(1987,103.89f,2354,30,28,25);
        [MenuItem(ViewMenu+"South yard and workshop")]
        static void ViewSouth()=>InspectPlot(1995,103.89f,2267,28,60,24);

        static void InspectPlot(float x,float y,float z,float pitch,float yaw,float extent)
        {
            if(SceneManager.GetActiveScene().path!=ScenePath)
                throw new InvalidOperationException("Open the Highlands scene first.");
            var view=SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            view.LookAt(new Vector3(x,y+2,z),Quaternion.Euler(pitch,yaw,0),extent,false);
        }

        static bool WalkDoors(TextWriter log,Plot[] plots)
        {
            bool clear=true;
            var player=All<CharacterController>().Single(t=>t.name=="Player");
            var body=EditorUtility.CreateGameObjectWithHideFlags("Sailwatch entry check",HideFlags.HideAndDontSave);
            try
            {
                var controller=body.AddComponent<CharacterController>();
                controller.radius=player.radius;
                controller.height=player.height;
                controller.center=player.center;
                controller.slopeLimit=player.slopeLimit;
                controller.stepOffset=player.stepOffset;
                controller.skinWidth=player.skinWidth;
                body.layer=player.gameObject.layer;
                log.WriteLine($"Controller h={controller.height}, r={controller.radius}, step={controller.stepOffset}, skin={controller.skinWidth}");
                foreach(var plot in plots)
                {
                    var h=plot.house;
                    var p=h.TransformPoint(plot.tall?new Vector3(2.64f,.25f,9.11f):new Vector3(-8.41f,.38f,0));
                    var dir=h.TransformDirection(plot.tall?Vector3.back:Vector3.right);
                    var lateral=Vector3.Cross(Vector3.up,dir);
                    controller.enabled=false;
                    body.transform.position=p+Vector3.up*.16f;
                    controller.enabled=true;
                    Physics.SyncTransforms();
                    for(int i=0;i<8;i++)controller.Move(Vector3.down*.09f);
                    for(int i=0;i<70;i++)controller.Move(dir*.09f-Vector3.up*.03f);
                    var inside=body.transform.position;
                    for(int i=0;i<70;i++)controller.Move(-dir*.09f-Vector3.up*.03f);
                    var outside=body.transform.position;
                    controller.enabled=false;
                    int walls=0;
                    foreach(int side in new[]{-1,1})
                    {
                        var start=p+lateral*(side*2.5f)+Vector3.up*1.95f;
                        if(Physics.RaycastAll(start,dir,5,~0,QueryTriggerInteraction.Ignore)
                            .Any(r=>r.transform.IsChildOf(h)))walls++;
                    }
                    float distance=Vector3.Dot(inside-p,dir);
                    log.WriteLine($"{plot.label} {p:F1} in {distance:F2} back {Vector3.Distance(outside,p):F2} y {inside.y-p.y:F2} walls {walls} scale {h.lossyScale.x:F2} c{h.GetComponentsInChildren<Collider>().Length}");
                    foreach(var hit in Physics.OverlapBox(h.TransformPoint(0,2.35f,0),new Vector3(5.2f,1.5f,5.2f),
                        h.rotation,~0,QueryTriggerInteraction.Ignore))
                        if(!hit.transform.IsChildOf(h) && !(hit is TerrainCollider))
                        {
                            clear=false;
                            log.WriteLine($"Obstruction {plot.label} {hit.transform.parent?.name}/{hit.name} at {hit.transform.position}");
                        }
                    for(int u=-4;u<=4;u+=2)
                    for(int v=-4;v<=4;v+=2)
                    {
                        var point=h.TransformPoint(u,0,v);
                        if(Ground(point.x,point.z).y<inside.y-.15f)continue;
                        clear=false;
                        log.WriteLine($"Terrain in {plot.label} at {point}");
                    }
                    var nav=new NavMeshPath();
                    if(!NavMesh.SamplePosition(Ground(1951,2315),out var a,2,NavMesh.AllAreas)
                        || !NavMesh.SamplePosition(p,out var b,1.2f,NavMesh.AllAreas) ||
                        !NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,nav) ||
                        nav.status!=NavMeshPathStatus.PathComplete)
                    {
                        clear=false;
                        log.WriteLine("Approach failed "+plot.label);
                    }
                    if(distance<6 || Vector3.Distance(outside,p)>.4f || walls<2 || inside.y-p.y<.5f || inside.y-p.y>1.2f)
                    {
                        clear=false;
                        log.WriteLine("Traversal failed "+plot.label);
                        for(int i=0;i<14;i++)
                        {
                            var at=p+dir*i*.5f;
                            var hits=Physics.RaycastAll(at+Vector3.up*1.6f,Vector3.down,3,~0,QueryTriggerInteraction.Ignore)
                                .OrderBy(r=>r.distance).FirstOrDefault();
                            var hit=Physics.OverlapCapsule(at+Vector3.up*1.35f,at+Vector3.up*2.24f,.36f,~0,QueryTriggerInteraction.Ignore);
                            log.WriteLine($"  {i*.5f:F1} floor {hits.collider?.name} {hits.point.y-at.y:F2} hits {string.Join(",",hit.Select(c=>c.name))}");
                        }
                    }
                }
            }
            finally{ Object.DestroyImmediate(body); }
            return clear;
        }
    }
}
