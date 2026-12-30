using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using RPGClone.Enemies;
using RPGClone.Quests;
using static UnityEngine.Mathf;

namespace ClassicStudy {
public static partial class Atlas {
    // Along and across are metres from the start and centreline of each road.
    // Facing is measured from the road tangent. Wide pieces lie along the verge.
    readonly struct TrailPiece {
        internal readonly string key;
        internal readonly float at,offset,turn,scale;
        internal TrailPiece(string key,float at,float offset,float turn,float scale){
            this.key=key;this.at=at;this.offset=offset;this.turn=turn;this.scale=scale;
        }
    }
    static void LayTrails(Action<int,string,TrailPiece[]> group){
        TrailPiece P(string key,float at,float side,float turn,float scale=1)=>new(key,at,side,turn,scale);
        void Stop(int road,string label,params TrailPiece[] parts)=>group(road,label,parts);

        // The drag by the tree is loaded. Follow the trail of skins to the market.
        Stop(0,"Scraped skins",P("StretchingFrame",39,-8,-41,1.13f),P("Offcuts",35,-6,28),P("Bucket",42,-6,79,1.1f));
        Stop(0,"The second kill",P("Carcass",70,8,112,1.05f),P("Skull",77,7,-54,.67f),P("Quills",66,6,62,.9f));
        Stop(0,"Market edge",P("Meat",84,-8,-42,1.12f),P("Crate",81,-7,23));
        // A 20 m climb. Keep rigs on the benches, deep-set rib ends on the slope.
        Stop(1,"Unloaded",P("SpearRest",34,9,54,.93f),P("Crate",29,7,42),P("Barrel",28,8.6f,12));
        Stop(1,"Torn rail",P("BrokenReturn",51,-7,-50,1.12f),P("Offcuts",46,-5,22,1.23f));
        Stop(1,"Gate crest",P("RibLash",82,8,64,.86f),P("Quills",93,7,45,.81f));

        // The open western saddle. An empty drag, a dismantled animal, a defended bend.
        Stop(2,"Returned weapons",P("SpearRest",37,-8,-56,1.12f),P("Pikes",34,-6,12),P("Offcuts",41,-6,75));
        Stop(2,"Ribs by the wash",P("Carcass",64,9,67,1.17f),P("Meat",69,7,118),P("Offcuts",58,6,14,1.44f));
        Stop(2,"Abandoned breastwork",P("Thornwork",93,-9,-71),P("Fence",99,-7,-79,1.27f),P("Quills",90,-6,38,.83f));
        Stop(2,"Spare shafts",P("SpearRest",106,7,49,.8f),P("Pikes",103,6,67,1.23f));

        // First Orders to the hill. Split supplies at the fork, then the remains of a raid.
        Stop(3,"Outbound spears",P("SpearRest",47,10,53),P("Drag",42,9,-11),P("Quills",52,8,77,.94f));
        Stop(3,"Raiders cover",P("BrokenReturn",71,-10,-113,1.18f),P("Fence",76,-9,-75,1.29f));
        Stop(3,"The spill",P("Skull",102,11,63,.91f),P("EmptyDrag",96,9,35),P("Offcuts",106,8,92),P("Crate",92,8,32,1.1f));
        Stop(3,"Sorting the load",P("StretchingFrame",149,-10,-61,1.08f),P("Meat",155,-9,-103),P("Bucket",151,-8,21,1.16f));
        Stop(3,"Hill return",P("RibLash",166,10,116,.69f),P("Quills",162,8,15,.75f));

        // Keep the ridge line open. These tusks hold the outside of the haul uphill.
        Stop(4,"Packing hides",P("StretchingFrame",41,-12,-49),P("Crate",48,-9,12),P("Barrel",49,-10,18,.95f));
        Stop(4,"Stone shoulder",P("RibLash",65,10,76,.85f),P("BrokenReturn",71,10,99,.95f));
        Stop(4,"Old kill",P("Skull",90,-10,-54,.78f),P("Offcuts",85,-8,43,1.37f));
        Stop(4,"Ledger picket",P("SpearRest",106,10,55,.96f),P("Pikes",103,8,33,1.24f));

        // The long, exposed approach to Horn Sentries.
        Stop(5,"Stripping the spine",P("Carcass",47,-10,-66),P("Quills",52,-9,78,.86f),P("Bucket",44,-8,93,1.1f));
        Stop(5,"A half load",P("Drag",80,9,-31,1.04f),P("Meat",85,11,79,1.14f),P("Barrel",87,9,23));
        Stop(5,"The broken line",P("BrokenReturn",108,-9,-53,1.04f),P("Pikes",105,-8,47,1.12f),P("Fence",114,-11,-118,1.29f));
        Stop(5,"The horns",P("RibLash",141,11,63,1.05f),P("Skull",146,10,106,.68f),P("Offcuts",149,8,-25,1.45f));
        Stop(5,"Outer watch",P("Quills",163,-10,32,1.04f),P("Fence",158,-8,-64,1.39f));

        // Redoubt cut, eastern woodland. Keep the bend between the trees visible.
        Stop(6,"The back way",P("Fence",48,7,62,1.27f),P("Quills",53,7,38,.9f));
        Stop(6,"Woodland kill",P("Skull",80,-9,-64,.83f),P("Offcuts",86,-6,71));
        Stop(6,"Hunter tools",P("SpearRest",117,7,44,.97f),P("EmptyDrag",122,8,-15),P("Pikes",115,5.7f,51));
        Stop(6,"A snapped breastwork",P("BrokenReturn",154,-7,-57),P("Offcuts",149,-6,-18));
        Stop(6,"Uphill cut",P("RibLash",192,8,64,.76f),P("Quills",198,6,-5,.72f));
        Stop(6,"Exposed ribs",P("Carcass",249,-9,-73,1.12f),P("Offcuts",255,-6,81,1.15f));
        Stop(6,"Last haul",P("Meat",277,8,103),P("Crate",281,6,40,1.12f));
        Stop(6,"Hidden return",P("Thornwork",300,-8,-106,.94f),P("Pikes",296,-6,88,1.26f));

        // Western side of the loop. More gaps on the open high ground.
        Stop(7,"Leaving cover",P("RibLash",48,-7,-62,.8f),P("Quills",53,-6,5,.83f));
        Stop(7,"A lost load",P("Drag",84,7,23,.93f),P("Crate",88,6,-12,1.22f));
        Stop(7,"The hollow",P("StretchingFrame",119,-8,-54,1.11f),P("Offcuts",116,-6,32),P("Meat",125,-8,-107));
        Stop(7,"Ridge lookout",P("BrokenReturn",185,8,62),P("SpearRest",191,7,53,.91f));
        Stop(7,"Old spine",P("Spine",222,-10,-46,.52f),P("Offcuts",229,-6,18,1.36f));
        Stop(7,"Haul back",P("EmptyDrag",251,7,-23),P("Quills",246,6,34,1.08f));
        Stop(7,"Culling ground",P("Carcass",321,-8,-96,1.08f),P("Skull",327,-7,-52,.62f));
        Stop(7,"On the descent",P("Fence",363,7,121,1.42f),P("Pikes",360,6,3,1.16f));
        Stop(7,"Spare points",P("SpearRest",388,-7,-35),P("Barrel",391,-6,57),P("Quills",394,-9,96,.76f));
        Stop(7,"Horn approach",P("RibLash",426,8,117,.72f),P("BrokenReturn",420,8,49,.95f));
        Stop(8,"Vault turn",P("Thornwork",39,-8,-69,.89f),P("Quills",43,-7,38,.87f),P("Pikes",36,-6,8));
    }

    static readonly Dictionary<string,string> Scavenge=new(){
        {"Skull","Bones/BonesSkill"},{"Spine","Bones/BonesSpine"},{"Bucket","Bucket"},{"Meat","MeatRack"},
        {"Barrel","Barrel"},{"Crate","Crate"},{"Pikes","PikeBarrel"},{"Fence","Barricade"}
    };
    static GameObject TrailSource(string key){
        string path;
        if(Scavenge.TryGetValue(key,out string dir))
            path=Directory.GetFiles("Assets/Misc/"+dir,"*.fbx").Single().Replace('\\','/');
        else path=(key=="RibLash"?Kilns:CampArt)+key+".prefab";
        var obj=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(!obj)throw new FileNotFoundException(path);
        return obj;
    }
    static float TrailRadius(string key)=>key switch{
        "Carcass"=>3.56f,"Spine"=>7.8f,"Thornwork"=>3.2f,"Skull"=>3.47f,
        "Meat"=>1.76f,"RibLash"=>1.98f,"SpearRest"=>2.1f,"StretchingFrame"=>2.3f,
        "BrokenReturn" or "Fence"=>2.13f,"Drag" or "EmptyDrag"=>2.52f,"Offcuts"=>1.32f,
        "Crate"=>1.1f,"Quills"=>.91f,_=>.62f
    };
    // Find a small patch close to the intended place. Never shift into the lane
    // to solve a conflict with a tree, a home, or a previously placed prop.
    static bool FindTrailSeat(int r,TrailPiece a,List<(Vector3 p,float radius)> busy,
        out Vector3 point,out Quaternion rotation,out float shift){
        float cost=float.PositiveInfinity;
        point=default;rotation=default;shift=0;
        float size=TrailRadius(a.key)*a.scale;
        bool standing=a.key is "Quills" or "RibLash" or "StretchingFrame" or "SpearRest" or "BrokenReturn" or "Thornwork";
        for(int offset=-7;offset<=7;offset++)for(int side=-2;side<=4;side++){
            float across=Abs(a.offset)+side;
            if(across-size<(r is 3 or 4 or 5?5.45f:3.65f))continue;
            float d=a.at+offset;
            var p=RoadPoint(r,d,Sign(a.offset)*across);
            float baseCost=Abs(offset)+Abs(side)*1.32f;
            if(baseCost>=cost||busy.Any(b=>(p-b.p).sqrMagnitude<Sqr(b.radius+size)))continue;
            var forward=RoadPoint(r,d+2)-RoadPoint(r,d-2);forward.y=0;
            var up=ground.GetInterpolatedNormal(p.x/3072,p.z/3072);
            float slope=Vector3.Angle(up,Vector3.up);
            if(slope>(standing?34:25))continue;
            var q=Quaternion.LookRotation(forward)*Quaternion.Euler(0,a.turn,0);
            var fit=Quaternion.FromToRotation(Vector3.up,up);
            if(standing)fit=Quaternion.Slerp(Quaternion.identity,fit,.66f);
            q=fit*q;
            float high=0,low=0;
            for(int k=0;k<8;k++){
                float angle=k*PI*.25f;
                var u=new Vector3(Cos(angle),0,Sin(angle));
                if(a.key is "Drag" or "EmptyDrag" or "Spine")u.x*=.45f;
                else if(a.key!="Carcass")u.z*=.45f;
                var sample=p+q*u*size;
                float gap=sample.y-Ground(sample.x,sample.z).y;
                high=Max(high,gap);low=Min(low,gap);
            }
            if(high-low>(standing?.94f:.48f))continue;
            float rank=baseCost+(standing?.05f:.15f)*slope+8*(high-low);
            if(rank>=cost)continue;
            var hits=Physics.OverlapSphere(p+Vector3.up,Max(1.24f,size*.92f),-1,QueryTriggerInteraction.Ignore);
            if(hits.Any(c=>!(c is TerrainCollider)))continue;
            cost=rank;rotation=q;point=p;shift=high;
        }
        return !float.IsInfinity(cost);
    }
    // Re-aim upright parts from the placement list, leaving their footprints,
    // the low cargo and terrain-aligned remains in the same locations.
    [MenuItem(CampMenu+"Align roadside racks")]
    static void AimRacks(){
        CheckScene();ground=All<Terrain>().Single().terrainData;
        var root=GameObject.Find(RoadArt).transform;
        LayTrails((r,label,parts)=>{
            var group=root.Find(Journeys[r]+"/"+label);
            if(!group)throw new InvalidDataException(label);
            foreach(var part in parts){
                if(part.key is not ("SpearRest" or "BrokenReturn" or "Quills" or "StretchingFrame"))continue;
                var t=group.Find(part.key);
                if(!t)continue;
                var p=t.position;
                var normal=ground.GetInterpolatedNormal(p.x/3072,p.z/3072);
                var d=RoadPoint(r,part.at+2)-RoadPoint(r,part.at-2);d.y=0;
                Undo.RecordObject(t,"Align rack");
                t.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(Vector3.up,normal),.66f)
                    *Quaternion.LookRotation(d)*Quaternion.Euler(0,part.turn,0);
                Record(t.gameObject);
            }
        });
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        PhotographTrails();
    }
    [MenuItem(CampMenu+"Place road groups")]
    static void TrailLayout(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();ground=All<Terrain>().Single().terrainData;
        if(scene.isDirty||EditorUtility.IsDirty(ground)||!CampGroup(0).Find(Dressed))throw new InvalidOperationException("Open the saved camps first.");
        foreach(string key in new[]{"SpearRest","Carcass","BrokenReturn"})new Hidework().Build(key);
        var current=GameObject.Find(RoadArt);
        if(current)throw new InvalidOperationException("The road groups already exist.");
        var busy=All<MMOEnemyController>().Select(e=>(e.transform.position,7.85f))
            .Concat(All<MMOQuestWorldInteractable>().Select(t=>(t.transform.position,6f))).ToList();
        for(int i=0;i<10;i++)foreach(Transform t in CampGroup(i).Find(Dressed))
            if(t.name is "Quills" or "Offcuts" or "EmptyDrag" or "Drag")busy.Add((t.position,TrailRadius(t.name)*t.lossyScale.x));
        var root=new GameObject(RoadArt).transform;
        var routes=Journeys.Select(label=>{var g=new GameObject(label).transform;g.SetParent(root,false);return g;}).ToArray();
        Directory.CreateDirectory(RoadWork);
        using var log=new StreamWriter(RoadWork+"Locations.txt");
        Physics.SyncTransforms();
        LayTrails((r,label,parts)=>{
            var cluster=new GameObject(label).transform;
            cluster.SetParent(routes[r],false);
            cluster.position=RoadPoint(r,parts[0].at,parts[0].offset);
            log.WriteLine($"{r} {label} ({parts[0].at} m)");
            foreach(var a in parts){
                if(!FindTrailSeat(r,a,busy,out var p,out var q,out float high)){
                    log.WriteLine($"  Skipped {a.key}");continue;
                }
                var model=TrailSource(a.key);
                var g=(GameObject)PrefabUtility.InstantiatePrefab(model,cluster);
                var t=g.transform;t.localScale*=a.scale;
                t.SetPositionAndRotation(p,q*model.transform.rotation);
                if(Scavenge.ContainsKey(a.key)){
                    t.rotation=model.transform.rotation;
                    var b=BoundsOf(g);
                    var delta=b.center-t.position-Vector3.up*b.extents.y;
                    t.SetPositionAndRotation(p-q*delta,q*model.transform.rotation);
                    foreach(var f in g.GetComponentsInChildren<MeshFilter>())
                        if(f.sharedMesh&&!f.GetComponent<Collider>())f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
                }
                float sink=a.key switch{"RibLash" or "Quills" or "Thornwork" or "SpearRest" or "BrokenReturn" or "StretchingFrame"=>.015f,
                    "Skull" or "Spine"=>.21f+high,_=>.052f+high};
                t.position-=Vector3.up*sink;
                Record(g);
                busy.Add((p,TrailRadius(a.key)*a.scale));
                log.WriteLine($"  {a.key} {p:F2}");
            }
        });
        EditorSceneManager.MarkSceneDirty(scene);Physics.SyncTransforms();
        PhotographTrails();
    }

    // Soften the isolated footprints in the terrain's native four-layer paint.
    // Keep the bright through road. Short pale scuffs lead off it into the
    // darker area between the feet. Leave scrub on the outside of the bend.
    static void TrailSoil(Transform group,int road){
        if(group.childCount==0)return;
        float x=group.position.x,z=group.position.z;
        var props=group.Cast<Transform>().Select(t=>new Vector2(t.position.x,t.position.z)).ToArray();
        Vector2 hub=props.Aggregate(Vector2.zero,(a,b)=>a+b)/props.Length;
        Vector2 track=default;
        float best=float.PositiveInfinity;
        for(int i=1;i<Bends[road].Length;i++){
            var a=Bends[road][i-1];var d=Bends[road][i]-a;
            var p=a+d*Clamp01(Vector2.Dot(hub-a,d)/d.sqrMagnitude);
            if((hub-p).sqrMagnitude<best){best=(hub-p).sqrMagnitude;track=p;}
        }
        var axis=hub-track;
        float cell=ground.size.x/ground.alphamapWidth;
        int cx=RoundToInt(x/cell)-12,cz=RoundToInt(z/cell)-12;
        var paint=ground.GetAlphamaps(cx,cz,24,24);
        for(int j=0;j<24;j++)for(int i=0;i<24;i++){
            var p=new Vector2((i+cx+.5f)*cell,(j+cz+.5f)*cell);
            float noise=PerlinNoise(.4f*p.x,.4f*p.y);
            float worn=props.Min(v=>(p-v).magnitude);
            float tread=Clamp01(Vector2.Dot(p-track,axis)/Max(.01f,axis.sqrMagnitude));
            float side=(p-track-tread*axis).magnitude;
            float weight=Max(1-worn/(3.45f+noise),(.95f-side/(1.8f+noise))*SmoothStep(0,1,tread*2));
            if(weight<=0)continue;
            float soil=SmoothStep(0,1,(worn-.65f)/1.95f)*.72f;
            float stone=(1-soil)*(.19f+.5f*noise);
            float mask=Clamp01(weight*1.35f);
            paint[j,i,0]*=1-mask;
            paint[j,i,1]=Lerp(paint[j,i,1],1-soil-stone,mask);
            paint[j,i,2]=Lerp(paint[j,i,2],stone,mask);
            paint[j,i,3]=Lerp(paint[j,i,3],soil,mask);
        }
        ground.SetAlphamaps(cx,cz,paint);
        cell=ground.size.x/ground.detailWidth;
        cx=RoundToInt(x/cell)-6;cz=RoundToInt(z/cell)-6;
        for(int layer=0;layer<3;layer++){
            var detail=ground.GetDetailLayer(cx,cz,12,12,layer);
            for(int j=0;j<12;j++)for(int i=0;i<12;i++){
                var p=new Vector2((i+cx+.5f)*cell,(j+cz+.5f)*cell);
                float d=props.Min(v=>Vector2.Distance(p,v));
                if(d<(layer==0?1.82f:2.68f))detail[j,i]=0;
                else if(layer==0&&d<4.65f&&Vector2.Dot(p-hub,axis)>0){
                    int grass=RoundToInt(10*PerlinNoise(.3f*p.x,.3f*p.y));
                    detail[j,i]=Max(detail[j,i],grass);
                }
            }
            ground.SetDetailLayer(cx,cz,layer,detail);
        }
    }
    // Keep the exit through the old thicket sighted on the first hide frame.
    [MenuItem(CampMenu+"Clear Hide Thieves exit")]
    static void ClearHideExit(){
        CheckScene();
        var land=All<Terrain>().Single();ground=land.terrainData;
        VerifyStarterCover(land);
        if(!GameObject.Find(RoadArt)||AssetDatabase.GetAssetPath(ground)!=Folder+"Highland.asset")
            throw new InvalidDataException();
        var start=RoadPoint(0,18);var end=RoadPoint(0,32,-1.4f);
        var a=new Vector2(start.x,start.z);
        var axis=new Vector2(end.x,end.z)-a;
        float cell=ground.size.x/ground.detailWidth;
        int n=CeilToInt(13/cell);
        int x=RoundToInt((a.x+.5f*axis.x)/cell)-n,z=RoundToInt((a.y+.5f*axis.y)/cell)-n;
        for(int layer=1;layer<=2;layer++){
            var map=ground.GetDetailLayer(x,z,2*n,2*n,layer);
            for(int j=0;j<2*n;j++)for(int i=0;i<2*n;i++){
                var d=new Vector2((x+i+.5f)*cell,(z+j+.5f)*cell)-a;
                float t=Clamp01(Vector2.Dot(d,axis)/axis.sqrMagnitude);
                if((d-t*axis).magnitude<3.8f)map[j,i]=0;
            }
            ground.SetDetailLayer(x,z,layer,map);
        }
        land.Flush();VerifyStarterCover(land);EditorUtility.SetDirty(ground);
        AssetDatabase.SaveAssetIfDirty(ground);
    }
    [MenuItem(CampMenu+"Paint road edges")]
    static void FinishTrails(){
        CheckScene();var land=All<Terrain>().Single();ground=land.terrainData;
        var root=GameObject.Find(RoadArt).transform;
        if(root.childCount!=Bends.Length||ground.alphamapLayers!=4||AssetDatabase.GetAssetPath(ground)!=Folder+"Highland.asset")
            throw new InvalidDataException();
        VerifyStarterCover(land);
        foreach(Transform route in root)foreach(Transform group in route)TrailSoil(group,route.GetSiblingIndex());
        ground.SetBaseMapDirty();ground.alphamapTextures[0].Apply(true);
        EditorUtility.SetDirty(ground.alphamapTextures[0]);EditorUtility.SetDirty(ground);
        land.Flush();VerifyStarterCover(land);PhotographTrails();
    }
    [MenuItem(CampMenu+"Check saved roads")]
    static void CheckSavedTrails(){
        CheckScene();
        if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save the scene first.");
        EditorSceneManager.OpenScene(Target);
        CampRoutes();PhotographTrails();
    }
}}

