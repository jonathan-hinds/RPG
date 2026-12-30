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
    // Use the same field, lighting and mesh pose for every comparison, including the baseline.
    [MenuItem("Tools/Classic Study/Furnace/Detail studies")]
    static void DetailStudies(){
        CheckScene();
        Directory.CreateDirectory(ReviewPath);
        var source=All<Camera>().Single(x=>x.name=="Main Camera");
        var root=EditorUtility.CreateGameObjectWithHideFlags("Detail lens",HideFlags.HideAndDontSave,typeof(Camera));
        bool allowAsync=ShaderUtil.allowAsyncCompilation;
        try{
            ShaderUtil.allowAsyncCompilation=false;
            var c=root.GetComponent<Camera>();c.CopyFrom(source);c.enabled=false;
            var data=root.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            EditorUtility.CopySerialized(source.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(),data);
            c.clearFlags=CameraClearFlags.SolidColor;c.cullingMask=1<<31;
            c.backgroundColor=new Color(.18f,.182f,.186f);c.orthographic=true;
            c.nearClipPlane=.05f;c.farClipPlane=112;
            var fill=new GameObject("Raking fill").AddComponent<Light>();
            fill.transform.SetParent(root.transform,false);fill.type=LightType.Directional;
            fill.intensity=.78f;fill.transform.localRotation=Quaternion.Euler(25,-34,0);fill.cullingMask=1<<31;
            void Inspect(string key,string label,Vector3 focus,Vector3 side,float height,int level=0){
                var g=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Kilns+(Drafts.Contains(key)?"MotherKiln":key)+".prefab"));
                try{
                    if(Drafts.Contains(key))SetDraft(g,key,false);
                    foreach(var renderer in g.GetComponentsInChildren<MeshRenderer>())renderer.gameObject.layer=31;
                    g.transform.position=Vector3.up*380;
                    g.GetComponent<LODGroup>().ForceLOD(level);
                    c.orthographicSize=height;
                    float distance=label.EndsWith("Inside")?4.4f:45;
                    c.transform.SetPositionAndRotation(g.transform.position+focus+side.normalized*distance,Quaternion.LookRotation(-side));
                    Shot(c,ReviewPath+"Detail"+label,1280,900);
                }finally{Object.DestroyImmediate(g);}
            }
            Inspect("QuenchSpan","Trestle",new Vector3(-5.21f,-0.38f,3.53f),new Vector3(0.29f,0.03f,1f),1.94f);
            Inspect("QuenchSpan","Post",new Vector3(0f,2f,3.19f),new Vector3(0.65f,0.16f,1f),0.84f);
            Inspect("RibLash","Rib",new Vector3(0.06f,1.14f,-0.21f),new Vector3(0.26f,0.29f,1f),1.21f);
            Inspect("RibLash","RibTurn",new Vector3(.09f,.92f,-.39f),new Vector3(-.44f,.37f,1),1.05f);
            Inspect("RibLash","RibBack",new Vector3(.09f,.92f,-.39f),new Vector3(-.14f,.75f,-1),1.18f);
            Inspect("RibLash","RibFar",new Vector3(.09f,1.14f,-.21f),new Vector3(.26f,.29f,1),1.21f,1);
            Inspect("SlipJars","Pots",new Vector3(0f,0.69f,-0.04f),new Vector3(0.34f,0.39f,1f),1.04f);
            Inspect("RibGate","Teeth",new Vector3(0.05f,6.5f,1.68f),new Vector3(0.19f,-0.33f,1f),1.03f);
            Inspect("RibGate","Lashing",new Vector3(5.74f,7.51f,1.49f),new Vector3(0.56f,0.23f,1f),1.93f);
            foreach(int side in new[]{-1,1}){
                var aim=new Vector3(side*5.06f,1.68f,1.95f);
                var view=new Vector3(-side*.53f,.24f,1);
                string key=side<0?"WestSeat":"EastSeat";
                Inspect("RibGate",key,aim,view,1.9f);
                Inspect("RibGate",key+"Far",aim,view,1.9f,1);
                Inspect("RibGate",key+"Inside",aim,new Vector3(-side, .18f,.21f),1.88f);
            }
            Inspect("Stavewall","Spikes",new Vector3(-1.84f,3.25f,0.16f),new Vector3(0.46f,0.21f,1f),1.85f);
            Inspect("Breach","Fracture",new Vector3(3.77f,2.51f,0.56f),new Vector3(0.41f,0.25f,1f),1.79f);
            foreach(int side in new[]{-1,1}){
                string end=side<0?"BreachLeft":"BreachRight";
                var focus=new Vector3(side*5.65f,1.78f,0);
                var view=new Vector3(side,.12f,.23f);
                Inspect("Breach",end,focus,view,2.21f);
                Inspect("Breach",end+"Far",focus,view,2.21f,1);
            }
            Inspect("Roundhouse","Eaves",new Vector3(1.5f,4.01f,7f),new Vector3(0.36f,0.32f,1f),1.48f);
            Inspect("DryingCourt","Joint",new Vector3(2.75f,4.23f,6.12f),new Vector3(0.75f,0.19f,1f),1.83f);
            Inspect("MoldRack","Molds",new Vector3(-0.87f,1.07f,0.42f),new Vector3(-0.38f,0.51f,1f),1.01f);
            Inspect("KilnFuel","Logs",new Vector3(1f,0.82f,0f),new Vector3(1f,0.39f,0.52f),1.24f);
            Inspect("SleepingHide","Seams",new Vector3(0f,0.23f,-0.33f),new Vector3(0.28f,1f,0.48f),1.29f);
            Inspect("Heelstones","Coping",new Vector3(0f,0.01f,0.24f),new Vector3(0.18f,1f,0.42f),1.73f);
            Inspect("MotherKiln","Hearth",new Vector3(0.28f,2.19f,4.04f),new Vector3(0.45f,0.21f,1f),2.28f);
            Inspect("BellKiln","Collar",new Vector3(0.58f,9.36f,0.22f),new Vector3(0.19f,0.45f,1f),2.14f);
            Inspect("PitKiln","Sill",new Vector3(1.4f,1.31f,4f),new Vector3(0.79f,0.36f,1f),1.78f);
        }finally{
            ShaderUtil.allowAsyncCompilation=allowAsync;
            Object.DestroyImmediate(root);
        }
    }
}}
