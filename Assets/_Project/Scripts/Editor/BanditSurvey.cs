using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using System.Linq;
using UnityEditor;
using System.IO;
public static class BanditSurvey {
[MenuItem("Tools/Bandit Survey")]
public static void Run(){
var s=SceneManager.GetActiveScene();
using var log=new StreamWriter("Library/bandit.txt");
log.WriteLine($"{s.path} roots {s.rootCount} dirty {s.isDirty} playing {EditorApplication.isPlaying}");
var t=Terrain.activeTerrain;
var all=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
using var map=new StreamWriter("Library/campmap.txt");
for (int z=120;z<=960;z+=4)
for(int x=1440;x<=2760;x+=4){
var pos=new Vector3(x,0,z);pos.y=t.SampleHeight(pos);
map.WriteLine($"{x} {z} {pos.y:F2} {(NavMesh.SamplePosition(pos,out var hh,1,-1)?1:0)} {t.terrainData.GetSteepness(x/3072f,z/3072f):F1}");}
using var loc=new StreamWriter("Library/campobjects.txt");
foreach(var a in all){
var pos=a.position;
if(pos.z<1000&&pos.x>1400&&(PrefabUtility.IsOutermostPrefabInstanceRoot(a.gameObject)||a.GetComponent<RPGClone.Enemies.MMOEnemyController>()||a.GetComponent<RPGClone.Quests.MMOQuestWorldInteractable>()))
loc.WriteLine($"{pos.x:F2} {pos.z:F2} {pos.y:F2} {a.parent?.name}/{a.name}");}
var groups=all.Where(tr=>PrefabUtility.IsOutermostPrefabInstanceRoot(tr.gameObject)).GroupBy(tr=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(tr.gameObject));
foreach(var g in groups){
var a=g.First();log.WriteLine($"{g.Key} x{g.Count()} {a.name} {a.position} {a.eulerAngles} {a.localScale}");
}
foreach(var a in all){
var p=a.position;
if((p.x>=1330&&p.x<=1610&&p.z>=420&&p.z<=720&&(a.parent==null||!PrefabUtility.IsPartOfPrefabInstance(a.parent.gameObject)))||a.name.StartsWith("House")&&p.z<500)
log.WriteLine($"{a.parent?.name}/{a.name} {p:F2} {a.eulerAngles} {a.localScale}");
}
for(int z=750;z>=350;z-=10){
log.Write(z+" ");
for(int x=1250;x<=1650;x+=10){
var p=new Vector3(x,0,z);p.y=t.SampleHeight(p);
log.Write(NavMesh.SamplePosition(p,out var h,1,-1)?p.y.ToString("000")+" ":" -- ");
}log.WriteLine();}
log.WriteLine(string.Join(",",t.terrainData.terrainLayers.Select(l=>l.name)));
}
}

