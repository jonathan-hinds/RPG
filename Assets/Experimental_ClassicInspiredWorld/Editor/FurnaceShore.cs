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
    [MenuItem("Tools/Classic Study/Furnace/Grade bank exits")]
    static void ShoreKilns(){
        CheckScene();var scene=SceneManager.GetActiveScene();var town=KilnTown();
        var land=All<Terrain>().Single();ground=land.terrainData;
        var water=town.GetComponentInChildren<MMOWaterBody>();
        if(scene.isDirty||!town.Find("09 Bank work"))throw new InvalidOperationException("Requires saved bank work");
        // Fit each exit to this pool's actual shoreline, preserving the surrounding road grade.
        foreach(int dir in new[]{-1,1}){
            const int n=17,m=40,ix=306;int iz=dir<0?832:911;
            var a=ground.GetHeights(ix,iz,n,m);
            for(int i=0;i<n;i++){
                float x=(ix+i)*1.5f,dx=x-471;
                if(Abs(dx)>=10)continue;
                float shore=0;
                for(float run=0;run<=60;run+=.1f)
                    if(water.Fraction(new Vector3(dx,0,run*dir))<1)shore=run;
                if(shore<25)continue;
                float top=Ground(x,1336+dir*76).y;
                for(int j=0;j<m;j++){
                    float d=((iz+j)*1.5f-1336)*dir;
                    float ramp=53+(d-shore)*(top-53)/(76-shore);
                    float weight=Falloff(10,3,Abs(dx))*Falloff(-7,-2,d-shore)*Falloff(85,76,d);
                    a[j,i]=Lerp(a[j,i],ramp/400,weight);
                }
            }
            ground.SetHeights(ix,iz,a);
        }
        land.Flush();int side=1;int count=0;
        foreach(var t in water.GetComponentsInChildren<Transform>().Where(t=>t.name=="Ochre ledge")){
            var p=t.position;float dx=p.x-471;
            if(Abs(dx)>10||Abs(p.z-1336)<29)continue;
            if(Abs(dx)<5.4f){
                p.x=471+(6+count%4*1.2f)*side;side*=-1;count++;
            }
            t.position=Ground(p.x,p.z)-Vector3.up*(.21f*t.localScale.y);Record(t.gameObject);
        }
        EditorUtility.SetDirty(ground);AssetDatabase.SaveAssetIfDirty(ground);EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Bank save failed");Bake();
    }
}}
