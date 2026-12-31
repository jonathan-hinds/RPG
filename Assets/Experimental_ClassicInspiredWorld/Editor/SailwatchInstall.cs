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
        const string District="Sailwatch - Grain Exchange";
        public static void Preview()=>Author(false);
        public static void Install()=>Author(true);
        static partial void Populate();

        // Preserve all home and resident identities when refreshing the authored scenery.
        public static void Restyle()
        {
            var scene=Start();
            Existing();
            LoadAssets();
            try
            {
                foreach(var t in town.Cast<Transform>().Where(t=>!t.GetComponent<MonoBehaviour>()).ToArray())
                    Object.DestroyImmediate(t.gameObject);
                foreach(var t in field.Cast<Transform>().Where(t=>!t.GetComponent<MMOQuestNpc>()).ToArray())
                    Object.DestroyImmediate(t.gameObject);
                Wards();
                Expeditions();
                Campaign();
                foreach(var vendor in town.GetComponentsInChildren<MMOVendorNpc>())
                    foreach(var row in vendor.Stock.Where(row=>row.Item.ItemId is "sw_rye" or "sw_water"))
                        row.Configure(row.Item,1,20);
                SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Save failed");
            }
            finally
            {
                if(EditorSceneManager.OpenScene(ScenePath).rootCount==0)throw new Exception("Empty scene");
            }
        }
        static void Author(bool save)
        {
            var scene=Start();
            if(GameObject.Find(District))throw new InvalidOperationException("Sailwatch already installed");
            safe.Clear();
            occupied.Clear();
            LoadAssets();
            try
            {
                var root=Group(null,District);
                town=Group(root,"Town");
                homes=Group(root,"Homes");
                field=Group(root,"Expeditions");
                Wards();
                Expeditions();
                Campaign();
                People();
                Populate();
                File.WriteAllLines(Work+"positions.txt",root.GetComponentsInChildren<Transform>()
                    .Where(t=>t.parent==town||t.parent==field||t.parent==homes).Select(t=>t.name+" "+t.position));
                if(save){
                    SaveAssets();
                    EditorSceneManager.MarkSceneDirty(scene);
                    if(!EditorSceneManager.SaveScene(scene))throw new IOException("Save failed");
                }
            }
            finally
            {
                var reopened=EditorSceneManager.OpenScene(ScenePath);
                if(reopened.rootCount==0)throw new Exception("Empty scene");
            }
        }
    }
}
