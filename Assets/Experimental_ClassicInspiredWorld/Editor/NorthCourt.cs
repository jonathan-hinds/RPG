using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using RPGClone.Characters;
using RPGClone.Multiplayer;
using RPGClone.Vendors;
using RPGClone.World;
using RPGClone.Quests;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace ClassicStudy {
public static partial class Atlas {
    static void MemorialBanks(Terrain terrain){
        const int ix=1364,iz=315;
        var h=ground.GetHeights(ix,iz,35,25);
        float Bank(float x,float z){
            float Rise(float a,float b,float w,float d,float height){
                float u=(x-a)/w,v=(z-b)/d;
                float f=Clamp01(1-u*u-v*v);
                return f*f*height;
            }
            return Rise(2093,500,3.5f,5.7f,1.08f)+Rise(2086,505.9f,7.6f,3.3f,.81f)
                +Rise(2079,504.2f,3.7f,2.5f,.39f)+Rise(2052,490,5,6,.58f)
                +Rise(2088,488,4,4.5f,.54f);
        }
        for(int j=0;j<25;j++)for(int i=0;i<35;i++)
            h[j,i]+=Bank((ix+i)*1.5f,(iz+j)*1.5f)/ground.size.y;
        ground.SetHeights(ix,iz,h);
        float pitch=ground.size.x/ground.detailWidth;
        int sx=(int)(2046/pitch),sz=(int)(473/pitch);
        for(int k=0;k<3;k++){
            var layer=ground.GetDetailLayer(sx,sz,19,14,k);
            for(int j=0;j<14;j++)for(int i=0;i<19;i++){
                float x=(i+sx+.5f)*pitch,z=(j+sz+.5f)*pitch;
                if(GateSites.Any(p=>Abs(x-p.x)<5.4f&&Abs(z-p.y)<8.9f)
                    || (Abs(x-2085)<6.1f&&Abs(z-498)<6.1f)
                    || (x>2070&&x<2080&&Abs(z-Min(498,x-1580))<3.5f)){
                    layer[j,i]=0;
                }else if(Bank(x,z)>.12f && (k==0||k==1+(i+j)%2))
                    layer[j,i]=Max(layer[j,i],k==0?14:3);
            }
            ground.SetDetailLayer(sx,sz,k,layer);
        }
        terrain.Flush();
        EditorUtility.SetDirty(ground);
        AssetDatabase.SaveAssetIfDirty(ground);
    }

    static void SaveActor(GameObject go){
        Record(go);
        if(!PrefabUtility.IsPartOfPrefabInstance(go))return;
        foreach(var c in go.GetComponents<Component>())
            PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        var anim=go.GetComponentInChildren<Animator>(true);
        if(anim)Record(anim.gameObject);
    }
    static void PlaceVendors(Terrain terrain){
        foreach(var v in All<MMOVendorNpc>()){
            var site=MMOPatrolWorld.VendorSite(v.VendorId);
            if(site==default)continue;
            MMOPatrolWorld.PlaceTradeNpc(v.transform,terrain,site);
            SaveActor(v.gameObject);
        }
    }

    [MenuItem(Menu+"Oathfire/Align shops and trainers")]
    static void AlignShops(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        if(scene.isDirty)throw new InvalidOperationException("Save current edits first.");
        var terrain=All<Terrain>().Single();
        var world=All<MMOPatrolWorld>().Single();
        var so=new SerializedObject(world);
        var residents=so.FindProperty("residents");
        void Workplace(byte id,Vector3 site){
            var match=Enumerable.Range(0,residents.arraySize).Select(i=>residents.GetArrayElementAtIndex(i))
                .Single(e=>e.FindPropertyRelative("id").intValue==id);
            var t=(Transform)match.FindPropertyRelative("visual").objectReferenceValue;
            MMOPatrolWorld.PlaceTradeNpc(t,terrain,site);
            SaveActor(t.gameObject);
        }
        foreach(var entry in MMOPatrolWorld.OathfireTrainers())Workplace(entry.person.Id,entry.site);
        Workplace(MMOPatrolWorld.OathfireWeapons().Id,MMOPatrolWorld.VendorSite("oathfire_weapon_merchant"));
        PlaceVendors(terrain);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
    }

    static void PlaceResidents(Terrain terrain,MMORealmContent content){
        var root=new GameObject("Highland patrols");
        var world=root.AddComponent<MMOPatrolWorld>();
        var entries=new List<MMOPatrolWorld.Resident>();
        var model=Resources.Load<GameObject>("RPGClone/HighlandWalker");
        void Add(MMOHighlandPatrols.Walker w,Vector3 site){
            var go=(GameObject)PrefabUtility.InstantiatePrefab(model,root.transform);
            MMOPatrolWorld.ConfigureVisual(go,w,content);
            var t=go.transform;
            if(w.Route!=null){
                var v=w.Route.Sample(0,out var facing);
                t.SetPositionAndRotation(Ground(v.x,v.y),Quaternion.LookRotation(new Vector3(facing.x,0,facing.y)));
            }else{
                MMOPatrolWorld.PlaceTradeNpc(t,terrain,site);
                if(site==MMOPatrolWorld.OathfireBankerLocation)t.rotation=Quaternion.Euler(0,-100,0);
            }
            SaveActor(go);
            entries.Add(new MMOPatrolWorld.Resident{id=w.Id,visual=t});
        }
        foreach(var entry in MMOPatrolWorld.OathfireTrainers())Add(entry.person,entry.site);
        Add(MMOPatrolWorld.OathfireBanker(),MMOPatrolWorld.OathfireBankerLocation);
        Add(MMOPatrolWorld.OathfireWeapons(),MMOPatrolWorld.VendorSite("oathfire_weapon_merchant"));
        foreach(var w in MMOHighlandPatrols.Create()){
            var p=w.Route.Sample(0,out _);
            if(Abs(p.x-2070)<55 && Abs(p.y-450)<50)Add(w,default);
        }
        PlaceVendors(terrain);
        var mail=(GameObject)PrefabUtility.InstantiatePrefab(Resources.Load<GameObject>("RPGClone/Cinderpost"),root.transform);
        mail.name="Oathfire Mailbox";
        var post=MMOPatrolWorld.OathfireMailboxLocation;
        mail.transform.SetPositionAndRotation(Ground(post.x,post.z),Quaternion.Euler(0,-100,0));
        Record(mail);
        var data=new SerializedObject(world);
        data.FindProperty("oathfirePost").objectReferenceValue=mail.transform;
        var residents=data.FindProperty("residents");
        residents.arraySize=entries.Count;
        for(int i=0;i<entries.Count;i++){
            var item=residents.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("id").intValue=entries[i].id;
            item.FindPropertyRelative("visual").objectReferenceValue=entries[i].visual;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem(Menu+"Oathfire/Install north watch and residents")]
    static void InstallNorthWatch(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        var town=GameObject.Find(CourtRoot).transform;
        var roofs=GameObject.Find("10 Watch roofs/Lookouts").transform;
        var lamps=town.Find(CourtGroup).Cast<Transform>().Where(t=>t.name=="Watch light").ToArray();
        var sites=GateSites.Select(p=>new{
            point=p,
            platform=town.Cast<Transform>().Single(t=>t.name.Contains("Ropebound_Timber_Plat") &&
                Abs(t.position.x-p.x)<.25f && Abs(t.position.z-p.y)<.25f),
            roof=roofs.Cast<Transform>().Single(t=>t.name.Contains("Spiked_Timber_Canopy") &&
                Abs(t.position.x-p.x)<.25f && Abs(t.position.z-p.y)<.25f)
        }).ToArray();
        if(scene.isDirty||lamps.Length!=2||All<MMOGraveyard>().Any()||All<MMOPatrolWorld>().Any())
            throw new InvalidOperationException($"Expected clean first pass, found {lamps.Length} watch lights.");
        var terrain=All<Terrain>().Single();
        ground=terrain.terrainData;
        var content=Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
        BuildNorthWatch();
        var watch=AssetDatabase.LoadAssetAtPath<GameObject>(NorthWatch);
        foreach(var site in sites){
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(watch,town);
            obj.name=site.point.x<2070?"West watch":"East watch";
            obj.transform.SetPositionAndRotation(Ground(site.point.x,site.point.y),Quaternion.identity);
            Record(obj);
        }
        PlaceResidents(terrain,content);
        var yard=MMOGraveyard.Create(MMODeathWalk.Oathfire);
        yard.enabled=false;
        yard.CreateHealer(content);
        GateMason.BuildBell(yard.transform);
        foreach(var site in sites){
            Object.DestroyImmediate(site.platform.gameObject);
            Object.DestroyImmediate(site.roof.gameObject);
        }
        foreach(var lamp in lamps)Object.DestroyImmediate(lamp.gameObject);
        foreach(var b in town.Cast<Transform>().Where(t=>t.name.Contains("Barbed_Timber_Barrica") &&
                Abs(t.position.z-488)<.1f && Abs(Abs(t.position.x-2070)-17)<.1f)){
            b.position+=Vector3.right*Sign(b.position.x-2070)*1.55f;
            Record(b.gameObject);
        }
        ImportCourt();
        MemorialBanks(terrain);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
        Debug.Log("Installed Oathfire watch and residents");
    }

    [MenuItem(Menu+"Oathfire/Station Korga on west watch")]
    static void StationKorga(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        if(scene.isDirty)throw new InvalidOperationException("Save current edits first.");
        var tower=GameObject.Find(CourtRoot+"/West watch").transform;
        var chief=All<MMOQuestNpc>().Single(t=>t.NpcId=="warchief_korga");
        chief.transform.SetPositionAndRotation(tower.TransformPoint(new Vector3(-.24f,Gallery,4.28f)),Quaternion.Euler(0,47,0));
        var settings=new SerializedObject(chief);
        settings.FindProperty("snapToGroundOnStart").boolValue=false;
        settings.ApplyModifiedPropertiesWithoutUndo();
        Record(chief.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
    }

    [MenuItem(Menu+"Oathfire/Review north watch")]
    static void ReviewNorthWatch(){
        CheckScene();
        ground=All<Terrain>().Single().terrainData;
        const string dir=Work+"Hub/";
        Directory.CreateDirectory(dir);
        using var log=new StreamWriter(dir+"north.txt");
        Physics.SyncTransforms();
        int failures=0;
        void Check(bool ok,string test){
            if(!ok)failures++;
            log.WriteLine((ok?"PASS ":"FAIL ")+test);
        }
        void PathTo(Vector3 a,Vector3 b,string name){
            var path=new NavMeshPath();
            bool Route(Vector3 from,Vector3 to)=>NavMesh.SamplePosition(from,out var u,.65f,NavMesh.AllAreas)
                && NavMesh.SamplePosition(to,out var v,.65f,NavMesh.AllAreas)
                && NavMesh.CalculatePath(u.position,v.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
            Check(Route(a,b)&&Route(b,a),name+" both ways, "+path.status);
        }
        var cc=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/PlayerCapsule.prefab").GetComponent<CharacterController>();
        var actor=EditorUtility.CreateGameObjectWithHideFlags("Tower walk",HideFlags.HideAndDontSave,typeof(CharacterController));
        var agent=actor.GetComponent<CharacterController>();
        agent.enabled=false;
        agent.height=cc.height;agent.radius=cc.radius;agent.center=cc.center;agent.slopeLimit=cc.slopeLimit;
        agent.stepOffset=cc.stepOffset;agent.skinWidth=cc.skinWidth;agent.minMoveDistance=0;
        void Walk(Vector3[] route){
            foreach(int sign in new[]{1,-1}){
                var stops=sign==1?route:route.Reverse().ToArray();
                actor.transform.position=stops[0]+Vector3.up*.05f;agent.enabled=true;Physics.SyncTransforms();
                float worst=0;
                foreach(var target in stops.Skip(1)){
                    for(int j=0;j<300;j++){
                        var dx=Vector3.ProjectOnPlane(target-actor.transform.position,Vector3.up);
                        if(dx.magnitude<.047f)break;
                        agent.Move(Vector3.ClampMagnitude(dx,.08f)-Vector3.up*.065f);
                    }
                    float gap=Vector3.Distance(target,actor.transform.position);
                    if(gap>.25f)log.WriteLine($"Blocked toward {target} at {actor.transform.position}");
                    worst=Max(worst,gap);
                }
                Check(worst<.25f,$"Controller direction {sign} maximum error {worst:F3} m");
                agent.enabled=false;
            }
        }
        var chief=All<MMOQuestNpc>().Single(t=>t.NpcId=="warchief_korga");
        try{
            foreach(var name in new[]{"West watch","East watch"}){
                var tower=GameObject.Find(CourtRoot+"/"+name).transform;
                var meshes=tower.GetComponentsInChildren<MeshFilter>().Select(f=>f.sharedMesh.triangles.Length/3).ToArray();
                int boxes=tower.GetComponentsInChildren<Collider>().Length;
                Check(meshes[0]<=5322 && meshes[1]<=2530 && boxes<=39,$"{name} {meshes[0]} / {meshes[1]} triangles, {boxes} colliders");
                var route=new Vector3[]{
                    new(-StairLane,0,-8),new(-StairLane,0,-HalfRun),new(-StairLane,HalfRise,HalfRun),
                    new(-StairLane,HalfRise,4.15f),new(StairLane,HalfRise,4.15f),new(StairLane,HalfRise,HalfRun),
                    new(StairLane,Gallery,-HalfRun),new(StairLane,Gallery,-4.16f),
                    new(-StairLane,Gallery,-4.16f),new(-StairLane,Gallery,3.05f)
                }.Select(p=>tower.TransformPoint(p)).ToArray();
                Walk(route);
                PathTo(Ground(2070,465),route.Last(),name+" from court");
                if(name=="West watch"){
                    var talk=route.Last();
                    var target=chief.transform.position;
                    Check(Vector3.Distance(talk,target)<chief.InteractionDistance && chief.OfferedQuests.Count>0
                        && Physics.Linecast(talk+Vector3.up*1.55f,target+Vector3.up*1.23f,out var hit,~0,QueryTriggerInteraction.Collide)
                        && hit.collider.GetComponentInParent<MMOQuestNpc>()==chief,
                        $"Korga {target}, visible at {Vector3.Distance(talk,target):F2} m, {chief.OfferedQuests.Count} offers");
                }
            }
            var site=MMODeathWalk.Oathfire;
            var life=MMODeathWalk.Fallen(Ground(2070,456),0);
            Check(life.TryChange("death.release",life.revision,life.corpse,out var spawn) && spawn==site.Arrival && life.CanTalk(spawn),
                "Release and healer range "+spawn);
            Walk(new[]{Ground(spawn.x,spawn.z),Ground(2077,498),Ground(2073,494),Ground(2070,490),Ground(2070,475)});
            PathTo(spawn,Ground(2070,456),"Release to town");
            PathTo(spawn,Ground(2069,516),"Release to open road");
        }finally{Object.DestroyImmediate(actor);}
        var residents=new SerializedObject(All<MMOPatrolWorld>().Single()).FindProperty("residents");
        var set=new HashSet<int>();
        for(int i=0;i<residents.arraySize;i++){
            var resident=residents.GetArrayElementAtIndex(i);
            var body=(Transform)resident.FindPropertyRelative("visual").objectReferenceValue;
            Check(set.Add(resident.FindPropertyRelative("id").intValue) && body && body.gameObject.activeInHierarchy &&
                body.GetComponentsInChildren<Renderer>().Any(r=>r.enabled),body.name+" "+body.position);
        }
        Check(GameObject.Find("Spirit Healer") && GameObject.Find("Oathfire Mailbox"),"Healer and mailbox active");
        log.WriteLine($"Failures {failures}");
        var go=EditorUtility.CreateGameObjectWithHideFlags("Watch lens",HideFlags.HideAndDontSave,typeof(Camera));
        var c=go.GetComponent<Camera>();c.enabled=false;c.farClipPlane=850;c.nearClipPlane=.09f;c.fieldOfView=61;
        try{
            void View(string name,float x,float z,float y,float yaw,float pitch){
                c.transform.SetPositionAndRotation(new Vector3(x,49.39f+y,z),Quaternion.Euler(pitch,yaw,0));
                Shot(c,dir+name,1440,810);
            }
            View("north",2070,462,3.2f,0,-8);
            View("watch",2068,467,3.8f,-32,-10);
            View("burial",2070,494,3,74,-1);
            View("release",2076,498,2.9f,90,1);
            View("road",2061,511,6.7f,145,3);
            View("gallery",2056.2f,483.2f,8.5f,21,3);
            View("chief",2060.8f,488.9f,8.3f,257,7);
            View("stair",2056.35f,478.8f,1.87f,0,-12);
            View("forge-shop",2096,437.25f,2.6f,124,6);
            View("cloth-shop",2037,457.5f,2.6f,-53,6);
            View("knife",2073,450,3,43,6);
            View("cook",2067,448,3,-47,7);
            View("traders",2059,452,3,-63,7);
            View("north-plan",2095,521,27,212,34);
        }finally{Object.DestroyImmediate(go);}
    }
}}

