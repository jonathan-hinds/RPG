using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using RPGClone.Enemies;
using RPGClone.Quests;
using static UnityEngine.Mathf;

namespace ClassicStudy {
public static partial class Atlas {
    const string Dressed="Hides and footings";
    static Transform CampGroup(int i) => i<10 ? GameObject.Find(Camps[i].name).transform :
        All<Transform>().Single(t=>t.name=="Invaders "+(i-9)&&t.Cast<Transform>().Any(child=>child.name.StartsWith("Meshy_AI_")));

    // Coordinates are relative to the approach, with positive Z into the camp.
    // Radius and rise apply to the earth, not the stone exposed at the crest.
    static readonly (float x,float z,float rx,float rz,float lift,float ledge)[][] CampBanks={
        new[]{(-6f,23f,12f,8f,1.32f,1.7f),(22f,6f,7f,5f,.48f,0f)},
        new[]{(-22f,23f,11f,10f,1.83f,2.6f),(16f,19f,10f,8f,.76f,0f),(-25f,4f,6f,4f,.41f,0f)},
        new[]{(23f,8f,10f,11f,2.1f,3.45f),(12f,24f,13f,9f,.81f,0f),(-24f,6f,7f,5f,.55f,1.45f)},
        new[]{(-3f,22f,12f,7f,1.15f,1.53f),(19f,7f,8f,5f,.44f,0f)},
        new[]{(-24f,21f,10f,12f,2.36f,3.65f),(-16f,29f,12f,7f,1.46f,2.6f),(16f,14f,9f,10f,.9f,1.9f)},
        new[]{(-26f,13f,8f,13f,1.05f,0f),(5f,26f,14f,8f,1.25f,2.1f),(22f,4f,7f,4f,.38f,0f)},
        new[]{(14f,21f,11f,10f,1.48f,2f),(-5f,20f,9f,6f,.7f,0f)},
        new[]{(-22f,23f,11f,10f,1.64f,2.5f),(20f,9f,9f,10f,1.21f,1.85f),(-26f,5f,6f,5f,.48f,0f)},
        new[]{(15f,23f,12f,10f,2.2f,3.45f),(22f,14f,9f,10f,1.45f,2.3f),(-24f,10f,9f,11f,1.3f,2.1f)},
        new[]{(19f,5f,10f,6f,.57f,0f),(6f,24f,11f,7f,.88f,0f)},
        new[]{(8f,8f,7f,6f,.48f,0f)},new[]{(-7f,7f,7f,6f,.58f,0f)},
        new[]{(-10f,10f,9f,6f,.62f,0f)},new[]{(7f,8f,7f,6f,.6f,0f)},
        Array.Empty<(float,float,float,float,float,float)>()
    };
    static float BankAt(int i,float x,float z,out float shelf){
        float amount=0;shelf=0;
        foreach(var b in CampBanks[i]){
            float v=Clamp01(1-Sqr((x-b.x)/b.rx)-Sqr((z-b.z)/b.rz));
            amount+=v*v*b.lift;
            shelf=Max(shelf,v*(b.ledge>0?1:.36f));
        }
        return amount;
    }
    static void GradePickets(int i,Vector3[] protectedPoints){
        var site=Camps[i];const int n=62;
        float step=ground.heightmapScale.x;
        int x0=RoundToInt(site.x/step)-n/2,z0=RoundToInt(site.z/step)-n/2;
        var h=ground.GetHeights(x0,z0,n,n);
        var points=protectedPoints.Where(p=>Abs(p.x-site.x)<54&&Abs(p.z-site.z)<54).ToArray();
        for(int j=0;j<n;j++)for(int k=0;k<n;k++){
            float x=(x0+k)*step,z=(z0+j)*step;
            var q=InCamp(i,new Vector3(x,0,z));
            float rise=BankAt(i,q.x,q.z,out _);
            if(rise<=0)continue;
            float clear=1;
            foreach(var p in points)clear=Min(clear,SmoothStep(0,1,(Sqrt(Sqr(p.x-x)+Sqr(p.z-z))-2.6f)/4));
            // Preserve flat thresholds and the four post sockets of the large structures.
            if(i<10){
                clear*=SmoothStep(0,1,(Vector2.Distance(new Vector2(q.x,q.z),new Vector2(6,17))-5.75f)/3.2f);
                if(!SmallCamp(i)){
                    clear*=SmoothStep(0,1,(Vector2.Distance(new Vector2(q.x,q.z),new Vector2(-9,24))-6.1f)/3.3f);
                    clear*=SmoothStep(0,1,(Vector2.Distance(new Vector2(q.x,q.z),new Vector2(-18,15))-5.45f)/3.5f);
                }
                if(Abs(q.x)>11&&q.z<10)rise*=.09f+.91f*SmoothStep(0,1,(Abs(q.x)-23)/5);
            }else clear*=SmoothStep(0,1,(Sqrt(Sqr(q.x)+Sqr(q.z-4))-5.9f)/3);
            h[j,k]+=rise*clear*(.76f+.46f*PerlinNoise(x*.21f,z*.21f))/ground.size.y;
        }
        ground.SetHeightsDelayLOD(x0,z0,h);
    }
    static bool SmallCamp(int i)=>i is 0 or 3 or 6 or 9;
    static void DressCamp(int i,Transform camp){
        var root=new GameObject(Dressed).transform;root.SetParent(camp,false);
        var s=Camps[i];
        void Item(string key,Vector3 p,float yaw,float scale=1){
            bool shared=key is "RibLash" or "Heelstones" or "SleepingHide";
            var model=AssetDatabase.LoadAssetAtPath<GameObject>((shared?Kilns:CampArt)+key+".prefab");
            var a=(GameObject)PrefabUtility.InstantiatePrefab(model,root);
            a.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
            a.transform.localScale=Vector3.one*scale;Record(a);
        }
        void Put(string key,float x,float z,float yaw,float scale=1,float up=0)=>
            Item(key,CampPoint(i,x,z)+Vector3.up*up,s.yaw+yaw,scale);
        void Rock(float x,float z,float radius,float length,float yaw,float height,int n){
            var a=new GameObject("Exposed ochre",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));
            var m=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Shelf "+(n%6)+".asset");
            a.GetComponent<MeshFilter>().sharedMesh=m;a.GetComponent<MeshCollider>().sharedMesh=m;
            a.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Ochre shelf.mat");
            var t=a.transform;t.SetParent(root,false);
            t.SetPositionAndRotation(CampPoint(i,x,z)-Vector3.up*.35f,Quaternion.Euler(0,s.yaw+yaw,0));
            t.localScale=new Vector3(radius,height+.35f,length);
        }
        int l=0;
        foreach(var b in CampBanks[i]){
            if(b.ledge<=0)continue;
            float r=b.ledge,sign=Sign(b.x);
            if(i==5||i==7&&b.x>0)r*=.64f;
            Rock(b.x,b.z+(i==7&&b.x>0?2:0),r*1.43f,r*.91f,sign*(18+i*7),r*.74f,i+l);
            Rock(b.x+sign*.87f*r,b.z-r*.72f+(i==7&&b.x>0?2:0),r*.96f,r*.76f,sign*32,r*.36f,i+l+2);
            l++;
        }
        // Short moves within the same court break up the repeated row of stores.
        void Shift(string key,float x,float z,float yaw){
            var a=camp.Cast<Transform>().First(t=>t.name.Contains(key));
            var p=CampPoint(i,x,z);
            a.rotation=Quaternion.Euler(0,s.yaw+yaw,0)*Quaternion.Euler(-90,0,0);
            var b=BoundsOf(a.gameObject);
            a.position+=p-b.center+Vector3.up*(b.extents.y-.07f);Record(a.gameObject);
        }
        // Turn the exposed returns up the slope behind the sentries.
        // The outer ends stay clear of the five-metre patrol circle.
        if(i==6||i==7){
            foreach(Transform rail in camp){
                if(!rail.name.Contains("Barbed_Timber"))continue;
                float x=InCamp(i,BoundsOf(rail.gameObject).center).x;
                if(x<0)continue;
                bool outer=x>18;
                var p=CampPoint(i,outer?21:15,i==6?(outer?6.9f:9.1f):(outer?8.4f:8.9f));
                rail.rotation=Quaternion.Euler(0,s.yaw+(i==6?(outer?27:14):(outer?-7:12)),0)*Quaternion.Euler(-90,0,0);
                var b=BoundsOf(rail.gameObject);
                rail.position+=p-b.center+Vector3.up*(b.extents.y-.14f);Record(rail.gameObject);
            }
        }
        if(i<10)switch(i){
            case 0: Shift("Wooden_Barrel",-2.4f,18.1f,-26);Shift("Charcuterie",9,12.2f,29);break;
            case 1: Shift("Charcuterie",8.7f,11.8f,17);Shift("Campfire",1.2f,10.6f,33);break;
            case 2: Shift("Charcuterie",6.5f,12,9);Shift("Barrel_of_Spears",-2,13,15);break;
            case 3: Shift("Charcuterie",8.8f,16,97);Shift("Campfire",1.4f,9.8f,-28);break;
            case 4: Shift("Charcuterie",6,16.5f,-24);Shift("Barrel_of_Spears",9.8f,10,12);break;
            case 5: Shift("Charcuterie",9,14,60);Shift("Campfire",-1,9.7f,-25);break;
            case 6: Shift("Wooden_Barrel",-3,14,6);Shift("Charcuterie",9,11.5f,34);break;
            case 7: Shift("Charcuterie",8.4f,13,62);Shift("Campfire",.1f,10.7f,47);break;
            case 8: Shift("Charcuterie",6.9f,16,31);Shift("Wooden_Barrel",-3,14,6);break;
            case 9: Shift("Charcuterie",6.7f,12,13);Shift("Campfire",1,9.6f,-14);break;
        }
        // Hang the leather from an existing beam. Keep the walking gap below it.
        void Hang(Transform t,string key,int side){
            float yaw=t.eulerAngles.y+(i>=10?180:0)+(side==0?0:90*side);
            float scale=t.localScale.x/130f;
            var b=BoundsOf(t.gameObject);
            var pos=b.center-Vector3.up*b.extents.y+Quaternion.Euler(0,yaw,0)*Vector3.forward*(side==0?3.32f:4.03f)*scale;
            Item(key,pos,yaw,scale);
        }
        var tents=camp.Cast<Transform>().Where(t=>t.name.Contains("Spiked_Timber_Canopy")).OrderBy(t=>t.localScale.x).ToArray();
        if(i<14){
            int side=i switch{3=>1,7=>-1,10=>-1,12=>1,_=>0};
            Hang(tents[0],side==0?(i is 0 or 1 or 4 or 8 or 13?"Pelt":"Warhide"):"Flank",side);
            if(i is 0 or 6 or 8)Hang(tents[0],"Flank",1);
            if(tents.Length>1)Hang(tents[1],i is 1 or 7?"Warhide":"Pelt",0);
        }
        // Each stop has a different job. Keep the centre open for the guards.
        switch(i){
            case 0: Put("SleepingHide",5,17,86,1.08f);Put("SleepingHide",8,16,-16,.86f);Put("Quills",-3.3f,19,6,.77f);break;
            case 1: Put("RibLash",12.5f,14,-32,.78f);Put("SleepingHide",8,14,62);Put("Quills",-13,20,21,.92f);break;
            case 2: Put("RibLash",14,6.7f,17,1.07f);Put("RibLash",-19.4f,7.7f,151,.77f);break;
            case 3: Put("SleepingHide",4.4f,17,6);Put("SleepingHide",7.2f,18,72,.85f);break;
            case 4: Put("Quills",17,6,14,1.16f);Put("Quills",-21,6.5f,-26);Put("Quills",-12,21,85,.83f);break;
            case 5: Put("Quills",-14,16,55,1.12f);Put("SleepingHide",-9,23,-13);break;
            case 6: Put("RibLash",12,18,34,.82f);Put("SleepingHide",6,17,29);break;
            case 7: Put("RibLash",14,9.6f,-24,1.02f);Put("Quills",-23,5,-31,.8f);break;
            case 8: Put("SleepingHide",-8,25,102);Put("Quills",20,5,24,.66f);break;
            case 9: Put("Quills",-2.2f,17.7f,12,.91f);Put("SleepingHide",4,17,37);break;
            case 10: Put("Quills",-9,6,-25,.84f);break;
            case 11: Put("SleepingHide",.8f,4,30,.9f);break;
            case 12: Put("Quills",-9,9,23,.83f);break;
            case 13: Put("SleepingHide",.5f,4,79,.8f);break;
            case 14: Item("RibLash",Ground(2487,732),-38,.87f);Item("Quills",Ground(2491,710),81,.95f);break;
        }
        // Entrances face the existing work space. Bed orientation follows the ridge.
        void Bed(float x,float z,float yaw,bool low=false){
            Put(low?"LeanTo":"Lair",x,z,yaw);
            var p=CampPoint(i,x,z);
            var rot=Quaternion.Euler(0,s.yaw+yaw,0);
            foreach(float off in low?new[]{.52f}:new[]{-1.25f,1.46f}){
                var b=p+rot*new Vector3(off,0,.45f);
                Item("SleepingHide",Ground(b.x,b.z),s.yaw+yaw+off*6,.92f);
            }
        }
        switch(i){
            case 0: Bed(-12.5f,15,-56,true);Put("StretchingFrame",-6,17,-42,.84f);break;
            case 1: Bed(22,15.2f,62);Put("StretchingFrame",14.1f,19,45);Put("StretchingFrame",-2,22,-13,.89f);break;
            case 2: Bed(15.7f,16,44,true);Put("Thornwork",-27,11,-71);break;
            case 3: Bed(-10.6f,13,-55,true);Put("Thornwork",13.9f,16,62,.84f);break;
            case 4: Bed(17,22,74);Put("Thornwork",12.9f,10,46,.86f);break;
            case 5: Bed(18,16,62);Put("Thornwork",-25,17,-89);Put("StretchingFrame",13.8f,22,32,.9f);break;
            case 6: Bed(-12.6f,16,-45);Put("Thornwork",-6,21,-15,.87f);break;
            case 7: Bed(4,27,-2,true);Put("Thornwork",14,16,68,.9f);break;
            case 8: Bed(1.8f,27,17,true);Put("Thornwork",-26,17,-76);break;
            case 9: Bed(16.5f,16,51,true);Put("StretchingFrame",-6,17,-16,.9f);break;
            case 10: Put("StretchingFrame",10,3,28,.87f);break;
            case 11: Put("Thornwork",7,5,62,.83f);break;
            case 12: Put("StretchingFrame",7,3,63,.9f);break;
            case 13: Bed(-12,6,-54,true);break;
            case 14: Item("Thornwork",Ground(2486,729),43,.78f);break;
        }
        if(i<10){
            float end=i%3==0?21:15;
            float z=i==6?6.9f:i==7?8.9f:end==21?4:6;
            Put("Heelstones",end,z,i==6?27:17,1.08f,.045f);
            if(!SmallCamp(i))Put("Heelstones",-20,7,-28,.94f,.044f);
        }
    }

    [MenuItem(CampMenu+"Dress original camps")]
    static void DressPickets(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        var land=All<Terrain>().Single();ground=land.terrainData;
        VerifyStarterCover(land);
        var groups=Camps.Select((_,i)=>CampGroup(i)).ToArray();
        if(scene.isDirty||EditorUtility.IsDirty(ground)||groups.Any(t=>t.Find(Dressed))||
           AssetDatabase.GetAssetPath(ground)!=Folder+"Highland.asset"||
           AssetDatabase.GetAssetPath(land.materialTemplate)!=Folder+"Highland.mat"||
           !AssetDatabase.LoadAssetAtPath<GameObject>(CampArt+"LeanTo.prefab"))
            throw new InvalidOperationException("Requires the saved, undressed Highlands and imported hide kit.");
        var guard=All<MMOEnemyController>().Select(e=>e.transform.position)
            .Concat(All<MMOQuestWorldInteractable>().Select(q=>q.transform.position)).ToArray();
        CampRoutes();
        for(int i=0;i<Camps.Length-1;i++)GradePickets(i,guard);
        ground.SyncHeightmap();
        for(int i=0;i<Camps.Length;i++)DressCamp(i,groups[i]);
        CampVerge(groups);BakeCampSoil(land,guard,true);BedFloors(groups);
        VerifyStarterCover(land);EditorUtility.SetDirty(ground);
        EditorSceneManager.MarkSceneDirty(scene);
        CampSurvey();
    }
    [MenuItem(CampMenu+"Rebuild camp structures")]
    static void RefitCamps(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        var land=All<Terrain>().Single();ground=land.terrainData;
        var groups=Camps.Select((_,i)=>CampGroup(i)).ToArray();
        if(scene.isDirty||groups.Any(t=>!t.Find(Dressed))||EditorUtility.IsDirty(ground))
            throw new InvalidOperationException("Requires the saved camps.");
        MakeHides();
        for(int i=0;i<Camps.Length;i++){
            UnityEngine.Object.DestroyImmediate(groups[i].Find(Dressed).gameObject);
            DressCamp(i,groups[i]);
        }
        CampVerge(groups);BakeCampSoil(land,Array.Empty<Vector3>(),false);BedFloors(groups);
        EditorSceneManager.MarkSceneDirty(scene);
        CampSurvey();
    }
    [MenuItem(CampMenu+"Repaint soil")]
    static void RepaintCamps(){
        CheckScene();
        var land=All<Terrain>().Single();ground=land.terrainData;
        BakeCampSoil(land,Array.Empty<Vector3>(),false);
    }
    [MenuItem(CampMenu+"Save and bake")]
    static void SavePickets(){
        CheckScene();
        if(!Camps.Select((_,i)=>CampGroup(i)).All(t=>t.Find(Dressed)))throw new InvalidOperationException();
        var scene=SceneManager.GetActiveScene();
        ground=All<Terrain>().Single().terrainData;
        AssetDatabase.SaveAssetIfDirty(ground);
        if(!EditorSceneManager.SaveScene(scene,Target))throw new IOException("Highlands save failed");
        Bake();
    }
}}

