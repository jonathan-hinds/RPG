using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using RPGClone.Characters;
using RPGClone.Crafting;
using RPGClone.Enemies;
using RPGClone.Inventory;
using RPGClone.Loot;
using RPGClone.Quests;
using RPGClone.Trainers;
using RPGClone.Vendors;
using Object = UnityEngine.Object;

namespace ClassicStudy
{
    public static partial class Sailwatch
    {
        const string ScenePath = "Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity";
        const string Work = "Library/Sailwatch/";
        const string Config = "Assets/_Project/Configs/";
        static Terrain terrain;
        static Scene Start()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty || SceneManager.sceneCount != 1 || EditorApplication.isPlaying)
                throw new InvalidOperationException("Open the saved Highlands alone in Edit Mode.");
            terrain = All<Terrain>().Single();
            Directory.CreateDirectory(Work);
            Physics.SyncTransforms();
            return scene;
        }
        static T[] All<T>() where T:Component => SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
        static Vector3 Ground(float x,float z)
        {
            var p = new Vector3(x,0,z);
            p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            return p;
        }
        static T Read<T>(string path) where T:Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new Exception(path);
        static Bounds BoundsOf(Transform t)
        {
            var b = new Bounds();
            foreach(var renderer in t.GetComponentsInChildren<MeshRenderer>())
                if (b.size == Vector3.zero) b=renderer.bounds; else b.Encapsulate(renderer.bounds);
            return b;
        }
        [MenuItem("Tools/Classic Study/Sailwatch/Survey")]
        public static void Survey()
        {
            Start();
            using var w = new StreamWriter(Work+"sites.txt");
            foreach(Transform t in GameObject.Find("03 Sailwatch").transform)
                w.WriteLine($"{t.name} pos {t.position:F1} yaw {t.eulerAngles.y:F1} size {BoundsOf(t)}");
            foreach(var t in All<MMOClassTrainerNpc>()) w.WriteLine($"{t.name} {t.TrainerId} {t.Offers.Count}");
            foreach(var v in All<MMOVendorNpc>()) w.WriteLine($"{v.name} {v.VendorId} {string.Join(" ",v.Stock.Select(i=>i.Item?.ItemId))}");
            foreach(var e in All<MMOEnemyController>().GroupBy(e=>e.Definition.PopulationId).Select(g=>g.First()))
                w.WriteLine($"{e.Definition.PopulationId} {e.name} {e.GetComponent<MMOCharacterEquipment>()?.GetEquippedItem(MMOEquipmentSlotType.MainHand)?.ItemId}");
            foreach(var t in All<Transform>().Where(t=>t.name is "HouseTest" or "HouseTwoStory" or "HouseTest3" or "StoneFence" or "CrossroadsTradingHall" or "WayfarersLodge" or "House" or "Bunkhouse" or "Smokery" or "DryingShed").GroupBy(t=>t.name).Select(g=>g.First()))
                w.WriteLine($"Source {t.name} {BoundsOf(t)} {PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t)}");
            Shot("over",1960,2310,90,0,120,120);
        }
        static void Shot(string name,float x,float z,float pitch,float yaw,float distance,float ortho=0)
        {
            var c = new GameObject("Survey").AddComponent<Camera>();
            var buffer = RenderTexture.GetTemporary(1320,960,24);
            var old = RenderTexture.active;
            var tex = new Texture2D(1320,960,TextureFormat.RGB24,false);
            bool fog = RenderSettings.fog;
            try
            {
                RenderSettings.fog=false;
                c.transform.rotation=Quaternion.Euler(pitch,yaw,0);
                c.transform.position=Ground(x,z)+Vector3.up*2-c.transform.forward*distance;
                c.orthographic=ortho>0; c.orthographicSize=Mathf.Max(1,ortho);
                c.targetTexture=buffer; c.Render(); RenderTexture.active=buffer;
                tex.ReadPixels(new Rect(0,0,1320,960),0,0); tex.Apply();
                File.WriteAllBytes(Work+name+".jpg",tex.EncodeToJPG(90));
            }
            finally
            {
                RenderSettings.fog=fog; RenderTexture.active=old; c.targetTexture=null;
                RenderTexture.ReleaseTemporary(buffer); Object.DestroyImmediate(tex); Object.DestroyImmediate(c.gameObject);
            }
        }
    }
}
