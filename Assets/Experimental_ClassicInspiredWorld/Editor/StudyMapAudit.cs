using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using RPGClone.UI;
using RPGClone.World;

namespace ClassicStudy {
public static partial class Atlas {
    [MenuItem("Tools/RPG Clone/Dedicated/Sync realm build scenes")]
    static void SyncWorld(){
        var current=EditorBuildSettings.scenes;
        var selected=MMORealmConfiguration.WorldScenePath;
        if(!File.Exists(selected) || current.Count(s=>s.path==Target || s.path==Source)!=1)
            throw new InvalidOperationException("Review build settings before changing the world slot.");
        EditorBuildSettings.scenes=current.Select(s=>s.path==Target || s.path==Source ?
            new EditorBuildSettingsScene(selected,true) : s).ToArray();
    }

    [MenuItem(Menu+"Validate quest maps")]
    static void MapAudit(){
        CheckScene();
        Directory.CreateDirectory(Work);
        using var log=new StreamWriter(Work+"maps.txt");
        var hud=All<MMOMapHudPresenter>().Single();
        var fields=new SerializedObject(hud);
        var zone=((MMOZoneService)fields.FindProperty("zoneService").objectReferenceValue).CurrentZone;
        var player=(Transform)fields.FindProperty("player").objectReferenceValue;
        var quests=((MMOQuestLog)fields.FindProperty("questLog").objectReferenceValue).QuestCatalog.Quests;
        var b=zone.WorldBounds;
        float zoom=fields.FindProperty("minimapZoom").floatValue;
        log.WriteLine($"{zone.DisplayName} bounds {b}, player {player.position}, zoom {zoom}, quests {quests.Count}");
        const BindingFlags stat=BindingFlags.NonPublic|BindingFlags.Static;
        const BindingFlags inst=BindingFlags.NonPublic|BindingFlags.Instance;
        var provider=typeof(MMOQuestMapMarkerProvider);
        var sources=provider.GetNestedType("SceneQuestMarkerSources",BindingFlags.NonPublic).GetMethod("Capture").Invoke(null,null);
        var add=provider.GetMethod("AddObjectiveMarkers",stat);
        var turn=provider.GetMethod("AddNpcMarker",stat);
        var view=typeof(MMOMapHudPresenter);
        var map=view.GetMethod("WorldToLargeMapPosition",stat,null,new[]{typeof(Bounds),typeof(Vector3)},null);
        var mini=view.GetMethod("WorldToMinimapPosition",inst);
        int checkedCount=0,failures=0;
        var markers=new List<MMOMapMarkerData>();
        void Verify(string name){
            int local=markers.Count(m=>m.WorldPosition.x>=1600 && m.WorldPosition.x<2600 && m.WorldPosition.z>=320 && m.WorldPosition.z<865);
            log.WriteLine($"{name}: {local} in starting valley of {markers.Count} "+string.Join(", ",markers.Select(m=>m.MarkerType).Distinct()));
            if(local==0)failures++;
            foreach(var marker in markers){
                var p=marker.WorldPosition;
                var pos=(Vector2)map.Invoke(null,new object[]{b,p});
                var small=(Vector2)mini.Invoke(hud,new object[]{p,95f,false});
                var delta=p-player.position;
                var expected=Vector2.ClampMagnitude(new Vector2(delta.x,delta.z)*95f/zoom,85f);
                if(!b.Contains(p) || (pos-(zone.WorldToNormalized(p)-Vector2.one*.5f)*720).magnitude>.01f ||
                   (small-expected).magnitude>.01f || !float.IsFinite(small.x+small.y+pos.x+pos.y)){
                    failures++;log.WriteLine($"Invalid {marker.MarkerId} {p}");
                }
                checkedCount++;
            }
            markers.Clear();
        }
        foreach(var q in quests){
            for(int i=0;i<q.Objectives.Count;i++){
                add.Invoke(null,new object[]{markers,sources,q,q.Objectives[i],i});
                Verify(q.QuestId+" objective "+i);
            }
            turn.Invoke(null,new object[]{markers,sources,q.TurnedInToNpcId,q.QuestId,q.DisplayName,"Turn in",MMOMapMarkerType.QuestTurnIn,Color.yellow});
            Verify(q.QuestId+" turn-in");
        }
        log.WriteLine($"Projections on both maps {checkedCount}, failures {failures}");
        var saved=RenderTexture.active;
        bool fog=RenderSettings.fog;
        foreach(var size in new[]{512,1024}){
            var go=EditorUtility.CreateGameObjectWithHideFlags("Map inspection",HideFlags.HideAndDontSave,typeof(Camera));
            var rt=RenderTexture.GetTemporary(size,size,24);
            var tex=new Texture2D(size,size,TextureFormat.RGB24,false);
            try{
                var c=go.GetComponent<Camera>();
                c.enabled=false;c.orthographic=true;c.farClipPlane=1600;c.useOcclusionCulling=false;
                c.allowHDR=false;c.allowMSAA=false;c.targetTexture=rt;
                var center=size==512?player.position:b.center;
                c.orthographicSize=size==512?zoom:zone.MapHalfSize;
                c.transform.SetPositionAndRotation(new Vector3(center.x,b.max.y+260,center.z),Quaternion.Euler(90,0,0));
                view.GetMethod("RenderMap",stat).Invoke(null,new object[]{c});
                RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,size,size),0,0);tex.Apply();
                File.WriteAllBytes(Work+"map"+size+".png",tex.EncodeToPNG());
                c.targetTexture=null;
            }finally{
                RenderTexture.active=saved;
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(tex);RenderTexture.ReleaseTemporary(rt);
            }
        }
        log.WriteLine($"Fog restored {RenderSettings.fog==fog}, scene dirty {SceneManager.GetActiveScene().isDirty}");
    }
}
}
