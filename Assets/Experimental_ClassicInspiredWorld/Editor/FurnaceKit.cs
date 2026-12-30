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
using RPGClone.Enemies;
using RPGClone.EditorTools;
using RPGClone.Water;
using RPGClone.Quests;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;
namespace ClassicStudy {
public static partial class Atlas {
    const string Kilns=Folder+"Furnace/";
    const string PlaceName="12 The Furnace";
    static readonly string[] Pieces={"MotherKiln","RibGate","Stavewall","Breach","Roundhouse","DryingCourt","QuenchSpan","RibLash","SleepingHide","KilnFuel","SlipJars","MoldRack","Heelstones"};
    static readonly string[] Drafts={"BellKiln","PitKiln"};
    static bool BindDistance(GameObject g,string key){
        var farAsset=AssetDatabase.LoadAssetAtPath<GameObject>(Kilns+key+"Far.fbx");
        if(!farAsset)return false;
        var farSource=farAsset.GetComponentInChildren<MeshRenderer>();
        var t=g.transform.Find("Distance");
        if(!t){
            t=new GameObject("Distance",typeof(MeshFilter),typeof(MeshRenderer)).transform;
            t.SetParent(g.transform,false);
        }
        var far=t.GetComponent<MeshRenderer>();
        t.GetComponent<MeshFilter>().sharedMesh=farSource.GetComponent<MeshFilter>().sharedMesh;
        var palette=farSource.sharedMaterials.Select(m=>AssetDatabase.LoadAssetAtPath<Material>(Kilns+m.name+".mat")).ToArray();
        if(palette.Any(m=>!m))throw new InvalidOperationException(key+" missing distance material");
        far.sharedMaterials=palette;
        var group=g.GetComponent<LODGroup>();
        var levels=group.GetLODs();
        float transition=key is "SlipJars" or "SleepingHide" or "KilnFuel" or "MoldRack" ? .112f : .205f;
        group.SetLODs(new[]{new LOD(transition,new Renderer[]{g.GetComponent<MeshRenderer>()}),
            new LOD(levels.Last().screenRelativeTransitionHeight,new Renderer[]{far})});
        group.RecalculateBounds();
        return true;
    }

    static void SetDraft(GameObject g,string kind,bool save){
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Kilns+kind+".fbx").GetComponentInChildren<MeshRenderer>();
        var filter=g.GetComponent<MeshFilter>();
        var renderer=g.GetComponent<MeshRenderer>();
        var mesh=source.GetComponent<MeshFilter>().sharedMesh;
        var palette=source.sharedMaterials.Select(m=>AssetDatabase.LoadAssetAtPath<Material>(Kilns+m.name+".mat")).ToArray();
        if(!mesh||palette.Length!=mesh.subMeshCount||palette.Any(m=>!m))throw new InvalidOperationException(kind);
        var smoke=g.transform.Find("Kiln draft");
        var pos=kind=="PitKiln"?new Vector3(-.24f,8.88f,-.25f):
            kind=="BellKiln"?new Vector3(.61f,10.62f,-.25f):new Vector3(-.54f,11.27f,-.25f);
        filter.sharedMesh=mesh;renderer.sharedMaterials=palette;smoke.localPosition=pos;
        var lod=g.GetComponent<LODGroup>();lod.RecalculateBounds();
        if(!BindDistance(g,kind))throw new InvalidOperationException("Missing distance model "+kind);
        if(save){
            var far=g.transform.Find("Distance");
            PrefabUtility.RecordPrefabInstancePropertyModifications(far.GetComponent<MeshFilter>());
            PrefabUtility.RecordPrefabInstancePropertyModifications(far.GetComponent<MeshRenderer>());
        }
        if(save)foreach(var obj in new Object[]{filter,renderer,smoke,lod})
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
    }

    [MenuItem("Tools/Classic Study/Furnace/Fit fireboxes")]
    static void FitFireboxes(){
        CheckScene();
        var scene=SceneManager.GetActiveScene();
        if(scene.isDirty)throw new InvalidOperationException("Unsaved scene changes");
        var targets=KilnTown().GetComponentsInChildren<MeshFilter>().Where(t=>t.name=="MotherKiln").ToArray();
        if(targets.Length!=6)throw new InvalidOperationException("Check kiln placement count");
        foreach(var t in targets){
            string kind=t.transform.lossyScale.x switch{<.72f=>"PitKiln", <1f=>"BellKiln",_=>"MotherKiln"};
            SetDraft(t.gameObject,kind,true);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path);
    }

    // These smaller swatches describe half the physical width of the structural hides.
    static void ImportFurnaceFinishes(){
        foreach(var key in new[]{"Fleece","Pottery","Lacing","EndWood"}){
            var src=(TextureImporter)AssetImporter.GetAtPath(Kilns+key+".png");
            if(src.maxTextureSize==512&&src.anisoLevel==4&&src.filterMode==FilterMode.Trilinear&&
                src.mipmapEnabled&&src.wrapMode==TextureWrapMode.Repeat)continue;
            src.maxTextureSize=512;src.mipmapEnabled=true;src.anisoLevel=4;
            src.wrapMode=TextureWrapMode.Repeat;src.filterMode=FilterMode.Trilinear;
            src.SaveAndReimport();
        }
    }
    const string HouseFinish="Assets/House/ChatGPT Image Jul 23, 2026, 10_";
    static Material KilnMat(Material src){
        string k=src.name,path=Kilns+k+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader=Shader.Find("Classic Study/Furnace");
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Check Furnace shader");
        string source=k switch {
            "Ash" or "Cutstone"=>Folder+"Cinderhook/Quarry.png",
            "Footing"=>HouseFinish+"09_45 PM.png",
            "Rootbone"=>Kilns+"Bone.png",
            "HideShadow"=>Kilns+"Lacing.png",
            "Ember"=>Kilns+"Footing.png",
            "Slip"=>Kilns+"Pottery.png",
            _=>Kilns+k+".png"
        };
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(source);
        if(!tex)throw new InvalidOperationException(source);
        bool create=!mat;
        if(create)mat=new Material(shader){name=k};
        mat.shader=shader;mat.enableInstancing=true;
        mat.shaderKeywords=Array.Empty<string>();
        if(k=="HideShadow")mat.EnableKeyword("_FURNACE_LASH");
        if(k=="Bone")mat.EnableKeyword("_FURNACE_TOOTH");
        if(k=="Slip")mat.EnableKeyword("_FURNACE_SLIP");
        if(k=="Timber"){
            mat.EnableKeyword("_FURNACE_CUT");
            mat.SetTexture("_DetailAlbedoMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Kilns+"EndWood.png"));
        }
        mat.SetTexture("_BaseMap",tex);
        mat.SetFloat("_Smoothness",k is "Bone" or "Rootbone"?0:.055f);
        mat.SetColor("_BaseColor",k switch{
            "Bone"=>new Color(.78f,.84f,.93f),"Rootbone"=>new Color(.53f,.53f,.55f),
            "Ash"=>new Color(.54f,.52f,.54f),"HideShadow"=>new Color(.82f,.94f,.98f),
            "Rawhide"=>new Color(1,.92f,.84f),"Timber"=>new Color(.88f,.85f,.83f),
            "Slip"=>new Color(1,.96f,.96f),"Fireclay"=>new Color(.76f,.84f,.9f),_=>Color.white});
        mat.SetFloat("_Cull",k is "Rawhide" or "HideShadow" or "Fleece"?0:2);
        mat.SetColor("_EmissionColor",k=="Ember"?new Color(24,3.55f,.37f):Color.black);
        mat.SetFloat("_DetailAlbedoMapScale",k=="Fireclay"?.63f:0);
        if(k=="Fireclay")mat.SetTexture("_DetailAlbedoMap",AssetDatabase.LoadAssetAtPath<Texture2D>(HouseFinish+"32_28 PM.png"));
        if(create)AssetDatabase.CreateAsset(mat,path);
        else{EditorUtility.SetDirty(mat);AssetDatabase.SaveAssetIfDirty(mat);}
        return mat;
    }

    [MenuItem("Tools/Classic Study/Furnace/Refresh finishes")]
    static void RefreshFinishes(){
        ImportFurnaceFinishes();
        var cache=new Dictionary<string,Material>();
        foreach(var key in Pieces){
            var src=AssetDatabase.LoadAssetAtPath<GameObject>(Kilns+key+".fbx").GetComponentInChildren<MeshRenderer>();
            var path=Kilns+key+".prefab";
            var obj=PrefabUtility.LoadPrefabContents(path);
            try{
                var mesh=src.GetComponent<MeshFilter>().sharedMesh;
                var mats=src.sharedMaterials.Select(m=>{
                    if(!cache.ContainsKey(m.name))cache.Add(m.name,KilnMat(m));
                    return cache[m.name];
                }).ToArray();
                if(mats.Length!=mesh.subMeshCount||!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color))
                    throw new InvalidOperationException("Check mesh import "+key);
                var mr=obj.GetComponent<MeshRenderer>();
                if(!BindDistance(obj,key)&&mr.sharedMaterials.SequenceEqual(mats)&&obj.GetComponent<MeshFilter>().sharedMesh==mesh)continue;
                obj.GetComponent<MeshFilter>().sharedMesh=mesh;
                mr.sharedMaterials=mats;
                obj.GetComponent<LODGroup>().RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(obj,path,out bool success);
                if(!success)throw new IOException(path);
            }finally{PrefabUtility.UnloadPrefabContents(obj);}
        }
    }
    static void Flue(GameObject g){
        var smoke=new GameObject("Kiln draft").AddComponent<ParticleSystem>();
        smoke.transform.SetParent(g.transform,false);
        smoke.transform.localPosition=Vector3.up*11.31f;
        smoke.transform.localRotation=Quaternion.Euler(-90,0,0);
        smoke.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=smoke.main;
        main.startColor=new Color(.24f,.17f,.135f,.43f);main.startLifetime=5;
        main.startSpeed=new ParticleSystem.MinMaxCurve(1.9f,2.7f);
        main.startSize=3.8f;main.maxParticles=24;main.prewarm=true;
        main.startRotation=new ParticleSystem.MinMaxCurve(0,PI*2);
        var emission=smoke.emission;emission.rateOverTime=3.3f;
        var shape=smoke.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=8;shape.radius=.63f;
        var wind=smoke.velocityOverLifetime;wind.enabled=true;wind.space=ParticleSystemSimulationSpace.World;wind.x=.79f;
        var fade=smoke.colorOverLifetime;fade.enabled=true;
        var color=new Gradient();color.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.16f),new GradientAlphaKey(0,1)});
        fade.color=color;
        var spread=smoke.sizeOverLifetime;spread.enabled=true;spread.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.54f,1,2.2f));
        var sheet=smoke.textureSheetAnimation;sheet.enabled=true;sheet.numTilesX=2;sheet.numTilesY=2;
        sheet.startFrame=new ParticleSystem.MinMaxCurve(0,.999f);sheet.frameOverTime=0f;
        smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/VFX/FireBlast/Materials/FireBlast_Smoke.mat");
    }
    [MenuItem("Tools/Classic Study/Furnace/Build kit")]
    static void FireKit(){
        ImportFurnaceFinishes();
        Directory.CreateDirectory("Library/Furnace");
        using var w=new StreamWriter("Library/Furnace/kit.txt");
        foreach(string key in Pieces){
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Kilns+key+".fbx");
            var src=source.GetComponentInChildren<MeshRenderer>();
            var g=new GameObject(key,typeof(MeshRenderer),typeof(MeshFilter));
            try{
                var mesh=g.GetComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
                var mr=g.GetComponent<MeshRenderer>();mr.sharedMaterials=src.sharedMaterials.Select(KilnMat).ToArray();
                w.WriteLine($"{key} {mesh.bounds} {string.Join(" ",mr.sharedMaterials.Select(m=>m.name))} {Enumerable.Range(0,mesh.subMeshCount).Sum(i=>mesh.GetIndexCount(i)/3)}");
                var lod=g.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(mesh.bounds.size.y<4?.009f:.017f,new Renderer[]{mr})});lod.RecalculateBounds();
                void Box(float x,float y,float z,float sx,float sy,float sz,float yaw=0){
                    var t=new GameObject("Solid").transform;t.SetParent(g.transform,false);t.localPosition=new Vector3(x,y,z);
                    t.localRotation=Quaternion.Euler(0,yaw,0);t.gameObject.AddComponent<BoxCollider>().size=new Vector3(sx,sy,sz);
                }
                void Cylinder(float x,float z,float r,float y,float h){
                    var c=g.AddComponent<CapsuleCollider>();c.radius=r;c.height=h;c.center=new Vector3(x,y,z);
                }
                switch(key){
                    case "QuenchSpan":
                        Box(0,-.42f,0,44,.86f,6.94f);
                        foreach(int s in new[]{-1,1}){
                            Box(19.3f*s,-9,0,5,17,7);
                            for(int i=0;i<8;i++)if(i!=(s<0?4:2))Box((3.5f-i)*5.21f,.54f,3.19f*s,5.5f,1.21f,.4f);
                            for(int i=1;i<8;i+=2)Box((i-4)*5.21f,-10,3.19f*s,.96f,20,.96f);
                        }break;
                    case "Roundhouse":case "DryingCourt":
                        for(int i=0;i<16;i++){
                            if(i%8==0||i%8==7)continue;
                            float a=(i+.5f)*PI/8;
                            if(key=="Roundhouse"||i==2||i==3||i==10||i==11)
                                Box(-5.84f*Sin(a),1.43f,5.84f*Cos(a),2.46f,5.26f,.87f,-a*Rad2Deg);
                        }
                        for(int i=0;i<8;i++)if(i%4!=0)Cylinder(7.19f*Sin(i*PI/4),7.19f*Cos(i*PI/4),.32f,1.6f,5.6f);
                        foreach(int s in new[]{-1,1})foreach(int t in new[]{-1,1})Cylinder(2.66f*s,6.11f*t,.38f,2,6);
                        Box(0,5.14f,0,11.5f,2.04f,12.9f);break;
                    case "RibGate":foreach(int s in new[]{-1,1})Cylinder(5.8f*s,0,2.16f,2,10);Box(0,7.4f,0,11,3.6f,3.6f);break;
                    case "MotherKiln":
                        Flue(g);
                        Cylinder(0,0,4.44f,1,12);Box(0,.86f,4.24f,4.44f,3.26f,2.1f);
                        var l=new GameObject("Firebox").AddComponent<Light>();l.transform.SetParent(g.transform,false);l.transform.localPosition=new Vector3(0,1.94f,5.21f);
                        l.type=LightType.Point;l.color=new Color(1,.36f,.075f);l.range=7.5f;l.intensity=7;
                        break;
                    case "Stavewall":Box(0,.6f,0,12,5.43f,1.51f);break;
                    case "Breach":Box(0,.06f,0,12,3.18f,1.86f);foreach(int s in new[]{-1,1})Box(4.56f*s,1.54f,0,2.88f,2.32f,1.4f);break;
                    case "MoldRack":Box(0,.57f,0,4,1.82f,1.27f);break;
                    case "KilnFuel":Box(0,.47f,0,3.06f,1.57f,2.28f);break;
                    case "RibLash":Box(0,1.25f,-.4f,2.94f,4.3f,1.2f);break;
                    case "SlipJars":Cylinder(.27f,0,.7f,.36f,2);break;
                }
                BindDistance(g,key);
                PrefabUtility.SaveAsPrefabAsset(g,Kilns+key+".prefab");
            }finally{Object.DestroyImmediate(g);}
        }
    }
}}

