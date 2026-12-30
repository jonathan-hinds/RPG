using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using Unity.AI.Navigation;
using RPGClone.Characters;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace ClassicStudy {
public static partial class Atlas {
    const string WatchShots="Library/Bristlebacks/Lookout/";
    [MenuItem(CampMenu+"Test standalone lookout")]
    static void ReviewLookout(){
        CheckScene();
        var world=SceneManager.GetActiveScene();
        if(world.isDirty)throw new InvalidOperationException("Save pending edits before opening the test scene.");
        var surface=All<NavMeshSurface>().Single();
        var settings=surface.GetBuildSettings();
        var cam=All<Camera>().Single(c=>c.name=="Main Camera");
        ground=All<Terrain>().Single().terrainData;
        var enemy=All<NavMeshAgent>().First(a=>a.name.StartsWith("Bristleback_"));
        var player=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/PlayerCapsule.prefab");
        var cc=player.GetComponent<CharacterController>();
        Directory.CreateDirectory(WatchShots);
        using var log=new StreamWriter(WatchShots+"Checks.txt"){AutoFlush=true};
        var test=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        var compiling=ShaderUtil.allowAsyncCompilation;
        try{
            SceneManager.SetActiveScene(test);
            ShaderUtil.allowAsyncCompilation=false;
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(WatchAsset);
            var tower=(GameObject)PrefabUtility.InstantiatePrefab(model,test);
            var root=tower.transform;
            Vector3 offset=new Vector3(4000,10,4000);
            root.position=offset;
            var floor=new GameObject("Test floor",typeof(BoxCollider));
            floor.transform.position=offset-Vector3.up*.5f;
            floor.GetComponent<BoxCollider>().size=new Vector3(50,1,50);
            var box=tower.GetComponentsInChildren<BoxCollider>();
            log.WriteLine($"Lookout, local metres. {box.Length} solid boxes. Bounds {BoundsOf(tower).size:F2}");
            log.WriteLine($"Player radius {cc.radius} height {cc.height} step {cc.stepOffset} slope {cc.slopeLimit}. {enemy.name} radius {enemy.radius} height {enemy.height}.");
            log.WriteLine($"Highlands agent {settings.agentTypeID}, radius {settings.agentRadius}, height {settings.agentHeight}, voxel {settings.voxelSize}, min region {settings.minRegionArea}, climb {settings.agentClimb}.");
            var filters=tower.GetComponentsInChildren<MeshFilter>();
            foreach(var f in filters)log.WriteLine($"{f.sharedMesh.name}  {f.sharedMesh.triangles.Length/3} triangles");
            var levels=root.GetComponent<LODGroup>().GetLODs();
            for(int i=0;i<levels.Length;i++){
                string group=i==0?"Near":"Distance";
                var meshes=levels[i].renderers.Select(r=>r.GetComponent<MeshFilter>().sharedMesh).ToArray();
                log.WriteLine($"{group} {meshes.Sum(m=>m.triangles.Length/3)} triangles, {meshes.Sum(m=>m.vertexCount)} vertices, {meshes.Sum(m=>m.subMeshCount)} submeshes");
            }
            int errors=0;
            void Check(bool accepted,string label){
                if(!accepted){log.WriteLine("FAIL "+label);errors++;}
            }
            var rails=box.Where(b=>b.name=="Watch rail").ToArray();
            Check(rails.Length==4&&rails.All(b=>b.transform.localPosition.y>=Watch),"Four upper perimeter rails");
            foreach(var level in levels){
                var gallery=level.renderers.Single(r=>r.name=="Gallery").GetComponent<MeshFilter>().sharedMesh;
                var spars=level.renderers.Single(r=>r.name=="Spars").GetComponent<MeshFilter>().sharedMesh;
                Check(gallery.bounds.max.y>Watch+1&&spars.bounds.max.y>Watch+7,"Missing upper rail or ridge bones");
            }
            var path=new List<Vector3>{new Vector3(-8,0,-4.38f),new Vector3(-Lane,0,-4.38f),Foot(0)};
            for(int i=0;i<3;i++){
                Vector3 tip=Foot(i)+Climb(i);
                float z=i==1?-TurnZ:TurnZ;
                path.Add(tip);path.Add(new Vector3(tip.x,tip.y,z));
                path.Add(new Vector3(-tip.x,tip.y,z));
                if(i<2)path.Add(Foot(i+1));
            }
            path.Add(new Vector3(Lane,Watch,-TurnZ));path.Add(new Vector3(-Lane,Watch,-TurnZ));
            var agent=new GameObject("Player controller",typeof(CharacterController)).GetComponent<CharacterController>();
            agent.height=cc.height;agent.radius=cc.radius;agent.center=cc.center;agent.slopeLimit=cc.slopeLimit;
            agent.stepOffset=cc.stepOffset;agent.skinWidth=cc.skinWidth;agent.minMoveDistance=0;
            Vector3 At(Vector3 v)=>root.TransformPoint(v);
            foreach(float yaw in new[]{0f,17f,33f,45f,72f,90f}){
                root.rotation=Quaternion.Euler(0,yaw,0);
                Physics.SyncTransforms();
                var sources=new List<NavMeshBuildSource>();
                foreach(var b in box.Append(floor.GetComponent<BoxCollider>())){
                    sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=b.size,
                        transform=b.transform.localToWorldMatrix*Matrix4x4.Translate(b.center),area=0});
                }
                var tile=UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(settings,sources,new Bounds(offset+Vector3.up*10,new Vector3(50,32,50)),Vector3.zero,Quaternion.identity);
                if(!tile)throw new InvalidOperationException("Empty test NavMesh");
                var handle=NavMesh.AddNavMeshData(tile);
                try{
                    int passes=0;
                    var points=new List<Vector3>();
                    foreach(var stop in path){
                        bool found=NavMesh.SamplePosition(At(stop),out var hit,1.08f,NavMesh.AllAreas);
                        Check(found,$"No nav near {stop} at {yaw}");
                        if(found)points.Add(hit.position);
                    }
                    if(points.Count!=path.Count)continue;
                    float longest=0;
                    foreach(int sign in new[]{1,-1}){
                        var nav=new NavMeshPath();
                        for(int j=1;j<points.Count;j++){
                            var p=points[j-1];var q=points[j];
                            if(sign<0)(p,q)=(q,p);
                            if(NavMesh.CalculatePath(p,q,NavMesh.AllAreas,nav)&&nav.status==NavMeshPathStatus.PathComplete)passes++;
                            else Check(false,$"{yaw} leg {j} direction {sign}");
                        }
                        var a=points.First();var b=points.Last();
                        if(sign<0)(a,b)=(b,a);
                        bool complete=NavMesh.CalculatePath(a,b,NavMesh.AllAreas,nav)&&nav.status==NavMeshPathStatus.PathComplete;
                        Check(complete,$"{yaw} full route direction {sign}");
                        if(complete){
                            var corners=nav.corners;
                            float length=corners.Zip(corners.Skip(1),Vector3.Distance).Sum();
                            longest=Max(longest,length);
                            Check(length>3*Climb(0).magnitude+6*Lane,$"Short route {length}");
                        }
                    }
                    log.WriteLine($"Yaw {yaw,2}   legs {passes}/{2*(points.Count-1)}   full route {longest:F1} m");
                }finally{handle.Remove();Object.DestroyImmediate(tile);}
            }
            root.rotation=Quaternion.identity;Physics.SyncTransforms();
            agent.enabled=false;
            foreach(var shape in new[]{(cc.radius,cc.height,"Player"),(enemy.radius,enemy.height,"Bristleback")}){
                int samples=0,blocked=0;
                for(int j=1;j<path.Count;j++){
                    int n=CeilToInt(Vector3.Distance(path[j],path[j-1])/.1f);
                    for(int k=0;k<=n;k++){
                        var p=Vector3.Lerp(path[j-1],path[j],(float)k/n);
                        var up=Vector3.up;
                        // A vertical capsule resting on an incline sits slightly above the contact plane.
                        var hits=Physics.OverlapCapsule(At(p)+up*(shape.radius+.105f),At(p)+up*(shape.height-shape.radius+.105f),
                            shape.radius,~0,QueryTriggerInteraction.Ignore);
                        if(hits.Length>0&&blocked++<4)log.WriteLine($"Obstruction {p} {hits[0].name}");
                        samples++;
                    }
                }
                log.WriteLine($"{shape.Item3} {samples} capsule positions, {blocked} blocked");
                Check(blocked==0,shape.Item3+" clearance");
            }
            foreach(int sign in new[]{1,-1}){
                var route=sign>0?path:path.AsEnumerable().Reverse().ToList();
                agent.transform.position=At(route[0])+Vector3.up*.05f;agent.enabled=true;Physics.SyncTransforms();
                float worst=0;
                foreach(var stop in route.Skip(1)){
                    var target=At(stop);
                    for(int j=0;j<280;j++){
                        var dx=Vector3.ProjectOnPlane(target-agent.transform.position,Vector3.up);
                        if(dx.magnitude<.047f)break;
                        agent.Move(Vector3.ClampMagnitude(dx,.08f)-Vector3.up*.065f);
                    }
                    worst=Max(worst,Vector3.Distance(target,agent.transform.position));
                }
                log.WriteLine($"Player {(sign>0?"ascent":"descent")} maximum waypoint error {worst:F3} m");
                Check(worst<.25f,"Controller movement");
                agent.enabled=false;
            }
            Object.DestroyImmediate(floor);
            Object.DestroyImmediate(agent.gameObject);
            MeasureSurfaces(filters,log);
            WatchPictures(tower,cam,player,log);
            log.WriteLine("Failures "+errors);
        }finally{
            ShaderUtil.allowAsyncCompilation=compiling;
            SceneManager.SetActiveScene(world);
            EditorSceneManager.CloseScene(test,true);
        }
        log.WriteLine($"Highlands roots {world.rootCount}, dirty {world.isDirty}.");
    }
    static void WatchPictures(GameObject tower,Camera cam,GameObject player,TextWriter log){
        var g=new GameObject("Lookout camera",typeof(Camera));
        var marker=new GameObject("Scale visual");
        var c=g.GetComponent<Camera>();c.CopyFrom(cam);c.enabled=false;
        var data=g.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        EditorUtility.CopySerialized(cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(),data);
        c.nearClipPlane=.1f;
        var archetype=AssetDatabase.LoadAssetAtPath<MMOCharacterArchetypeDefinition>("Assets/_Project/Configs/Archetypes/Orc_Warrior.asset");
            var catalog=AssetDatabase.LoadAssetAtPath<MMOCharacterAppearanceCatalog>("Assets/Resources/RPGClone/Character_Appearance_Catalog.asset");
        var root=tower.transform;
        void Site(float x,float z,float heading){
            root.SetPositionAndRotation(Ground(x,z),Quaternion.Euler(0,heading,0));
            log.WriteLine($"Backdrop origin {root.position} yaw {heading}");
        }
        GameObject Stand(Vector3 position,float yaw){
            var p=root.TransformPoint(position);
            if(position.y==0)p=Ground(p.x,p.z);
            marker.transform.SetPositionAndRotation(p,root.rotation*Quaternion.Euler(0,yaw,0));
            var actor=RPGClone.CharacterSelection.MMOCharacterPreviewActor.Create(player,marker.transform,archetype.Race,
                    archetype.CharacterClass,archetype.StartingEquipment,catalog,catalog.DefaultHairstyleId,scaleMultiplier:1);
                actor.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                var model=actor.transform.Find("Character Visual");
                var clip=AssetDatabase.LoadAllAssetsAtPath("Assets/Player/Models/Idle.fbx").OfType<AnimationClip>().First(a=>!a.name.StartsWith("__"));
                clip.SampleAnimation(model.gameObject,.3f);
                foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())skin.updateWhenOffscreen=true;
            actor.transform.SetParent(null,true);
            return actor;
        }
        void View(string label,Vector3 position,float yaw,Vector3 eye,Vector3 aim,float fov,int width,int height){
            var actor=Stand(position,yaw);
            c.fieldOfView=fov;
            c.transform.SetPositionAndRotation(root.TransformPoint(eye),root.rotation*Quaternion.LookRotation(aim-eye));
            Shot(c,WatchShots+label,width,height);
            Object.DestroyImmediate(actor);
        }
        // Two unscaled copies of the same character on the ground and deck.
        Site(1677,554,335);
        var guard=Stand(new Vector3(-.74f,Watch,-6.41f),195);
        View("Steppe",new Vector3(-2.1f,0,-7.79f),14,new Vector3(-18,3.36f,-33),new Vector3(0,10.08f,0),42,1710,2000);
        View("SteppeFront",new Vector3(.74f,0,-6.7f),-28,new Vector3(-5,2.33f,-37),new Vector3(0,9.82f,0),41,1420,2000);
        View("SteppeQuarter",new Vector3(-.18f,0,-7.62f),-8,new Vector3(-10,2.9f,-36),new Vector3(0,9.77f,0),41,1490,2000);
        View("Rails",new Vector3(1.32f,Watch,-5.48f),212,new Vector3(-6.7f,Watch+2.74f,-14.36f),new Vector3(-.43f,Watch+1.29f,-6.04f),43,1700,1000);
        Object.DestroyImmediate(guard);
        View("Approach",new Vector3(-5.66f,0,-4.33f),85,new Vector3(-11.6f,2.88f,-4.31f),new Vector3(-1.64f,1.71f,-2.38f),59,1600,1000);
        View("Turn",new Vector3(-Lane,Lift,4.32f),90,new Vector3(-5.16f,Lift+2.85f,2.56f),new Vector3(.55f,Lift+1.08f,4.13f),63,1600,1000);
        View("Watch",new Vector3(1.36f,Watch,1.46f),180,new Vector3(-1.44f,Watch+2.81f,5.29f),new Vector3(1.25f,Watch+1.13f,-1),68,1600,1000);
        View("Overlook",new Vector3(.38f,Watch,-5.96f),177,new Vector3(1.76f,Watch+2.43f,-.2f),new Vector3(.15f,Watch+1.14f,-5.1f),64,1600,1000);
    }
}}
