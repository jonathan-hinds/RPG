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
        static partial void Populate()
        {
            var previous=All<MMOEnemyController>().Where(e=>e.Definition).ToArray();
            var oldObjects=All<MMOQuestWorldInteractable>().Where(o=>!o.transform.IsChildOf(field)).ToArray();
            safe.AddRange(oldObjects.Select(o=>o.transform.position));
            var removed=new List<MMOEnemyController>();
            var spur=new List<MMOEnemyController>();
            foreach(var e in previous)
            {
                string pop=e.Definition.PopulationId;
                var pos=e.transform.position;
                bool wild=pop is "ridgeback_boar" or "crag_wolf" or "shale_orjin" or "dawnscale_orjin";
                if(pop is "bristleback_scout" or "bristleback_guard" or "orchard_ogre")removed.Add(e);
                else if((pop is "trog_caster" or "ash_general")&&pos.z>2250)spur.Add(e);
                else if(wild&&pos.z>1450&&((pos.x>2050&&pos.x<2650&&pos.z>2090&&pos.z<2660)
                    ||(pos.x>1830&&pos.x<2060&&pos.z>2220&&pos.z<2420)
                    ||safe.Take(safe.Count-oldObjects.Length).Any(p=>(p-pos).magnitude<38)))removed.Add(e);
                else occupied.Add(pos);
            }
            int index=0;
            foreach(var e in spur)
            {
                e.transform.position=Site(606+index%4*31,2160+index/4*34,e.name,35,true,20);
                occupied.Add(e.transform.position);
                index++;
            }
            int total=0;
            void Place(string key,params (int x,int z)[] points)
            {
                var def=Enemies[key];
                var src=Models[Sources[key]];
                int n=0;
                foreach(var (x,z) in points)
                {
                    bool tight=key.StartsWith("vault_")||key.StartsWith("cinderhook");
                    var pos=Site(x,z,key,tight?23:42,true,tight?15:23);
                    occupied.Add(pos);
                    var e=Object.Instantiate(src,pos,Quaternion.Euler(0,total*137%360,0),homes);
                    e.name=def.CharacterProfile.DisplayName+" "+(++n)+" (L"+def.Level+")";
                    var so=new SerializedObject(e);
                    so.FindProperty("definition").objectReferenceValue=def;
                    so.FindProperty("displayNameOverride").stringValue="";
                    so.FindProperty("stableSpawnId").stringValue=Stable(key+"/"+n);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    e.GetComponent<MMOCharacterIdentity>().Configure(def.CharacterProfile,null,true);
                    if(Arms.TryGetValue(def.PopulationId,out var weapon))
                    {
                        var set=e.GetComponent<MMOCharacterEquipment>();
                        set.EquippedItems.Single(s=>s.SlotType==MMOEquipmentSlotType.MainHand)
                            .Configure(MMOEquipmentSlotType.MainHand,weapon);
                        EditorUtility.SetDirty(set);
                    }
                    ++total;
                }
            }
            Place("sicklefur_wolf_l10",(2087,2244),(2119,2220),(2160,2325),(2127,2346),(2166,2364),
                (2098,2420),(2134,2440),(2141,2568),(2108,2586),(2071,2575));
            Place("marrow_wolf_l10",(1736,2106),(1704,2085),(1652,2002),(1686,1987),(1724,1980));
            Place("marrow_wolf_l11",(1797,2028),(1810,1992),(1873,1898),(1907,1917),(1948,1909));
            Place("whistling_wolf_l11",(1484,2028),(1520,2044),(1516,2138),(1486,2168),(1520,2181),
                (1413,2316),(1377,2337),(1230,2443),(1204,2476),(1166,2470));
            Place("sailcloth_embercrest_l10",(2256,2187),(2283,2200),(2304,2172),(2266,2151),
                (2354,2165),(2369,2203),(2336,2211),(2352,2238),(2465,2197),(2458,2232),(2491,2213),(2483,2257));
            Place("hearthguard_embercrest_l11",(2498,2317),(2522,2331),(2504,2377),(2540,2362),(2484,2420),(2514,2441));
            Place("knuckle_trog_l11",(1988,1826),(2020,1843),(2010,1802),(2043,1800),(2047,1765),
                (2074,1782),(2077,1742),(2112,1758),(2110,1725),(2145,1741));
            Place("marrowcart_ogre_l11",(1975,1795),(2051,1724),(2090,1693),(2130,1680));
            Place("marrowcart_ogre_l12",(2162,1648),(2211,1644),(2252,1658),(2248,1616));
            Place("redoubt_bristleback_l11",(1599,2424),(1561,2392),(1544,2429),(1512,2411),(1471,2481),
                (1311,2229),(1283,2254),(1334,2265),(1191,2357),(1160,2392));
            Place("redoubt_scout_l11",(1589,2360),(1542,2354),(1353,2301),(1270,2202),(1239,2308),(1133,2352));
            Place("vault_invader_l12",(1447,2528),(1473,2559),(1126,2609),(1156,2621),
                (1284,2544),(1323,2543),(1345,2572),(1300,2577));
            Place("vault_lancer_l13",(1315,2598),(1328,2614),(1310,2631),(1331,2656),(1304,2658),(1319,2684));
            Place("cinderhook_factor_l11",(647,2441),(621,2419),(617,2455),(599,2399),(586,2445),(568,2423),(546,2416),(539,2451));
            Place("cinderhook_glasskeeper_l12",(574,2461),(523,2453),(507,2480),(479,2463),(476,2504),(453,2505));
            Place("cinderhook_axleguard_l13",(465,2482),(433,2486),(426,2516),(471,2532));
            Place("scree_orjin_l10",(1665,2289),(1701,2256),(1744,2291),(1618,2310),(1568,2067),(1622,2093),(1752,2187),(1710,2216));
            Place("scree_orjin_l11",(2075,1869),(2112,1848),(2122,1810),(2176,1785),(2187,1730),(2237,1717));
            Place("huskback_boar_l10",(2064,2162),(2104,2153),(2149,2146),(2093,2197),(2009,2188),(2026,2146),(2188,2185),(2157,2218));
            Place("huskback_boar_l11",(2338,2523),(2380,2553),(2413,2556),(2459,2567));
            if(total!=140)throw new Exception("Unexpected home count "+total);
            foreach(var e in removed)Object.DestroyImmediate(e.gameObject);
            File.WriteAllText(Work+"changes.txt",$"Replaced {removed.Count}, moved {spur.Count}, added {total}");
        }
    }
}
