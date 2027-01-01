using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using RPGClone.Quests;
using RPGClone.Characters;
using RPGClone.Inventory;
using RPGClone.Enemies;
using Object=UnityEngine.Object;

namespace ClassicStudy
{
    public static partial class Sailwatch
    {
        static readonly (int x,int z)[] Landmarks={(1452,1934),(2455,2207),(2512,2361),(2082,2502),(1668,1880),(1606,2384)};
        const string Posts = "Sailwatch field parties";
        static Transform posts;
        static Transform signalTower;

        // The contact points are fixed. Never snap a quest marker away from its prop.
        static MMOQuestObjectiveDefinition FieldGoal(string key,string label,string art,string tool,
            params (string name,float x,float z)[] sites)
        {
            bool use=tool!=null;
            var loot=use?null:Item("sw_"+key);
            var category="sw_"+key;
            var o=new MMOQuestObjectiveDefinition();
            o.Configure(key,use?MMOQuestObjectiveType.UseItemOnWorldObject:MMOQuestObjectiveType.CollectQuestItem,
                label,sites.Length,loot,use?Item("sw_"+tool):null,newRequiredWorldObjectId:category,
                newConsumeRequiredItemsOnTurnIn:key!="egg");
            if(use)o.ConfigureFieldAction(key=="brood",key=="extract"?Item("sw_axle_brand"):null);
            var targets=new List<MMOQuestTarget>();
            foreach(var (name,x,z) in sites)
            {
                bool upstairs=key=="mirror" && targets.Count==2;
                var at=upstairs?signalTower.TransformPoint(new Vector3(-1.8f,6.49f,-.7f)):Ground(x,z);
                var node=Dress(posts,name,art,at,true);
                var box=node.GetComponent<BoxCollider>();
                box.size+=Vector3.one*.12f;
                var go=node.gameObject.AddComponent<MMOQuestWorldInteractable>();
                go.Configure(category,name,loot,1,key=="march"?4f:2f,false,false);
                // Keep the two original scene identities while giving their revised actions
                // new objective IDs. Old exploration credit cannot satisfy the new stages.
                var id=Stable((key switch {"draft"=>"sw_vent","receiver"=>"sw_stops",_=>category})+"_"+targets.Count);
                go.ConfigureInstanceId(id);
                targets.Add(new MMOQuestTarget{key=id,instanceId=id,label=name,position=at});
            }
            o.ConfigureTargets(MMOQuestTargetRule.AllNamed,targets);
            return o;
        }

        static void FieldQuests()
        {
            posts=Group(field,Posts);
            CampKits();
            Q(1,"The Fourth Axle",9,10,-1,"rw_sorra","sw_nesk",450,25,
                "Three loads, three stamped axles. So why did a scout find our wheel on a fourth? The Cinderhooks are stripping a convoy above the abandoned watch. Take a prybar off a salvager and lever the plate out from under the tar. Nesk will know the mark.",
                "Loot a Salvager’s Prybar at the Ransacked Convoy. Use it on the rear axle to recover the Concealed Axle Brand for Nesk.",
                "There’s the nick in the stamp. Sorra made it herself. Somebody kept a fourth team on the road.",
                Collect("prybar","Salvager’s Prybar",1,"cinderhook_salvager_l10"),
                FieldGoal("extract","Concealed Axle Brand recovered","Cart","prybar",("Tarred rear axle",1452,1934)));
            Q(6,"Borrowed Warmth",10,11,4,"sw_pella","sw_torren",1100,65,
                "Feel that draft? The brood moved uphill when the second mill stopped. Three eggs are still down here in the cloth. Carry them up the east bend and tuck one into each of the warm cradles. Then take my hook to the third sail and turn the heat away from the road.",
                "Take an egg from each cold nest, use the eggs in three warm cradles, then use the Flap Hook at Sail 3. Find Torren at Sail 4.",
                "Three little shells rattling in the warm straw. I can hear them from here. Now, about those flashes…",
                FieldGoal("egg","Abandoned Embercrest Eggs recovered","Nest",null,("Cold nest",2455,2207),("Torn nest",2470,2209),("Downwind nest",2467,2226)),
                FieldGoal("brood","Eggs settled in separate cradles","Nest","egg",("Warm hollow",2512,2361),("Lower cradle",2509,2345),("Sheltered cradle",2515,2377)),
                FieldGoal("draft","Exhaust diverted","Shutter","flap_hook",("Third sail exhaust",2451,2496)));
            Q(7,"A Sail at Rest",10,11,6,"sw_torren","sw_varda",850,50,
                "I tied down every sail at dusk. Still saw a flash for each passing cart. Cinderhook has taken North Watch. Look for mirror cases at the sightline, in the freight shelter and upstairs in the tower. The signalmen carry a wrench that fits the shutter.",
                "Loot a Shutter Adjustment Wrench and three Concealed Signal Mirrors at North Watch. Use the wrench to jam the receiver. Report to Varda.",
                "See this hinge? They could count my wagons all the way from the mill road. Oren needs to hear about this.",
                Collect("wrench","Shutter Adjustment Wrench",1,"cinderhook_signalman_l11"),
                FieldGoal("mirror","Concealed Signal Mirrors","Cache",null,("Sightline mirror case",2082,2502),("Freight shelter case",2101,2504),("Tower mirror case",2083,2518)),
                FieldGoal("receiver","Receiver disabled","Shutter","wrench",("Signal rack",2072.9436f,2498.04f)));
            Q(8,"One Pair of Boots",10,11,2,"sw_nesk","sw_deka",800,45,
                "One bootprint and a long scrape. Deka’s hurt. Scavengers have picked over his cookfire on Fossil Track. Look beside the pot for the linen and in their rack for his brace. Follow the trail down to the Great Kill and fit it to him behind the ribs.",
                "Take Deka’s Splint Bindings and Walking Brace from the Trogs. Use the brace at Deka’s bedding at the Great Kill, then speak to him.",
                "A little tighter there. Good. I could walk out in one boot if I had to. First, have a look at what they’re hauling.",
                FieldGoal("bindings","Deka’s Splint Bindings","Bundle",null,("Cookfire supplies",1668,1880)),
                FieldGoal("brace","Deka’s Walking Brace","Rack",null,("Scavengers’ rack",1653,1884)),
                FieldGoal("splint","Deka’s leg braced","Bedding","brace",("Deka’s bedding",1933,1848)),
                Speak("deka","Speak to Deka"));
            Q(12,"Six Steps Between Calls",10,11,7,"sw_oren","sw_tekk",850,50,
                "Vesha counted six steps between the calls. At First Orders they stretch a hide across a great frame. Take the light, middle and heavy mallets from their racks. Strike the marching call on that hide and listen for the answer. Tekk waits southwest, behind the rise.",
                "Take a Ceremonial Drum Mallet from each of three racks at First Orders. Use them on the marching drum, then meet Tekk near Hidden Line.",
                "I heard it. Two short calls back from the ridge. That’s how they count axles. I carried the tally myself until I slipped my bonds.",
                FieldGoal("mallet","Ceremonial Drum Mallets","Rack",null,("Light mallet rack",1584,2394),("Middle mallet rack",1609,2402),("Heavy mallet rack",1595,2376)),
                FieldGoal("march","Marching call sounded","Drum","mallet",("Warhide marching drum",1606,2384)),
                Speak("tekk","Find Tekk’s blind"));
            CampGuards();
        }

        // Small level pads feather back into the existing slope. Leave the track,
        // older props, mill foundations and the six original anchors at grade.
        static void CampSoil()
        {
            var d=terrain.terrainData;
            if(d.heightmapResolution!=2049 || d.alphamapWidth!=2048 || d.alphamapLayers!=4)
                throw new InvalidOperationException("Expected Highland terrain");
            void Pad(float cx,float cz,float rx,float rz,float apron=3,bool level=true)
            {
                int left=(int)((cx-rx-apron-2)/1.5f), bottom=(int)((cz-rz-apron-2)/1.5f);
                int w=Mathf.CeilToInt((rx+apron+3)*2/1.5f),h=Mathf.CeilToInt((rz+apron+3)*2/1.5f);
                var heights=d.GetHeights(left,bottom,w,h);
                var soil=d.GetAlphamaps(left,bottom,w,h);
                float y=Ground(cx,cz).y;
                for(int j=0;j<h;++j)
                for(int i=0;i<w;++i)
                {
                    float x=(left+i)*1.5f-cx,z=(bottom+j)*1.5f-cz;
                    float edge=Mathf.Max(Mathf.Abs(x)-rx,Mathf.Abs(z)-rz);
                    float influence=1-Ease(0,apron,edge);
                    if(level)heights[j,i]=Mathf.Lerp(heights[j,i],y/400,influence);
                    float noise=Mathf.PerlinNoise((cx+x)*.24f,(cz+z)*.24f);
                    float dist=new Vector2((x+.75f)/rx,(z+.75f)/rz).magnitude;
                    float wear=(1-Ease(.52f,1.56f,dist+noise*.34f))*(.55f+noise*.4f);
                    for(int c=0;c<4;++c)soil[j,i,c]=Mathf.Lerp(soil[j,i,c],c==1?.78f:c==3?.22f:0,wear);
                }
                if(level)d.SetHeights(left,bottom,heights);
                d.SetAlphamaps(left,bottom,soil);
            }
            Pad(1467,1938,6,6);
            Pad(2083,2518,5.8f,8,5);
            Pad(2101,2504,6,6,4);
            Pad(2073,2498,2.4f,1.5f);
            Pad(1651,1893,4.9f,4.9f);
            Pad(1660,1872,3.6f,3.6f);
            Pad(1653,1884,2,2);
            Pad(1679,1886,3.6f,3.6f);
            Pad(2476,2219,3,3);
            Pad(2512,2353,3,3);
            foreach(var (x,z) in new[]{(2455,2207),(2470,2209),(2467,2226),(2512,2361),(2509,2345),(2515,2377)})
                Pad(x,z,2.3f,2.3f,2);
            Pad(1605,2385,6,7,3,false);
            Pad(1595,2376,6,4,3,false);
            d.SetBaseMapDirty();
            d.alphamapTextures[0].Apply(true);
            EditorUtility.SetDirty(d.alphamapTextures[0]);
            EditorUtility.SetDirty(d);
            terrain.Flush();
        }

        static void CampKits()
        {
            var hollow=GameObject.Find("11 Cinderhook Hollow").transform;
            var stock=hollow.GetComponentsInChildren<Transform>();
            void Freight(Transform group,string key,float x,float z,float yaw)
            {
                var source=stock.First(t=>t.name.StartsWith("Meshy_AI_"+key));
                var t=Object.Instantiate(source,group);
                t.name=key;
                t.rotation=Quaternion.Euler(0,yaw,0)*Quaternion.Euler(-90,0,0);
                var b=BoundsOf(t);
                t.position+=Ground(x,z)-b.center+Vector3.up*(b.extents.y-.07f);
            }
            var yard=Group(posts,"Convoy salvage");
            Freight(yard,"Spiked_Timber_Canopy",1467,1938,8);
            Freight(yard,"Ropebound_Armory",1470,1940,-98);
            Freight(yard,"Rustic_Wooden_Crate",1464,1940,18);
            Freight(yard,"Wooden_Barrel",1466,1941,21);
            Freight(yard,"Rustic_Wooden_Cart",1465,1934,48);
            Freight(yard,"Barbed_Timber",1474,1934,65);
            Freight(yard,"Barbed_Timber",1471,1929,14);
            Freight(yard,"Barbed_Timber",1450,1923,-17);
            Freight(yard,"Campfire_Cauldron",1458,1926,21);
            Freight(yard,"Wooden_Barrel",1464,1927,41);
            Freight(yard,"Rustic_Wooden_Crate",1462,1926,-24);

            var watch=Group(posts,"Receiving station");
            signalTower=Kit(watch,"Oathfire/North Watch",2083,2518);
            BridgeThreshold(signalTower);
            Freight(watch,"Spiked_Timber_Canopy",2101,2504,-19);
            Freight(watch,"Rustic_Wooden_Crate",2104,2505,11);
            Freight(watch,"Wooden_Barrel",2103,2506,23);
            Freight(watch,"Ropebound_Armory",2100,2508,-14);
            Freight(watch,"Barbed_Timber",2105,2496,15);
            Freight(watch,"Barbed_Timber",2099,2496,-12);
            Freight(watch,"Barbed_Timber",2068,2502,-62);
            Freight(watch,"Barbed_Timber",2071,2507,-50);
            Freight(watch,"Barrel_of_Spears",2076,2497,13);
            Freight(watch,"Campfire_Cauldron",2092,2510,40);
            Freight(watch,"Wooden_Barrel",2087,2510,38);
            Freight(watch,"Rustic_Wooden_Crate",2088,2509,-16);
            Freight(watch,"Barrel_of_Spears",2084,2502,0);
            Freight(watch,"Rustic_Wooden_Cart",2093,2504,-23);
            Freight(watch,"Wooden_Barrel",2096,2507,-20);
            Freight(watch,"Rustic_Wooden_Crate",2094,2507,17);
            Freight(watch,"Rustic_Wooden_Crate",2075,2506,8);
            Freight(watch,"Wooden_Barrel",2073,2506,39);
            Freight(watch,"Barbed_Timber",2099,2514,-12);
            Freight(watch,"Barbed_Timber",2094,2517,63);
            Freight(watch,"Barrel_of_Spears",2098,2498,0);

            var nests=Group(posts,"Leeward brood");
            Kit(nests,"Furnace/RibLash",2459,2211,-26);
            Kit(nests,"Furnace/KilnFuel",2471,2213,40);
            Kit(nests,"Furnace/Stavewall",2476,2219,60);
            Kit(nests,"Furnace/SlipJars",2463,2227,150);
            Kit(nests,"Furnace/Heelstones",2462,2218,30);
            Kit(nests,"Furnace/Stavewall",2457,2224,-38);
            Kit(nests,"Furnace/SlipJars",2452,2211,-21);
            Kit(nests,"Furnace/KilnFuel",2459,2205,71);
            Kit(nests,"Furnace/RibLash",2473,2206,84);
            Kit(nests,"Furnace/Heelstones",2467,2205,-41);
            Kit(nests,"Furnace/Stavewall",2512,2353,-75);
            Kit(nests,"Furnace/RibLash",2505,2345,-70);
            Kit(nests,"Furnace/KilnFuel",2516,2363,20);
            Kit(nests,"Furnace/Heelstones",2516,2371,-12);
            Kit(nests,"Furnace/RibLash",2511,2379,-20);
            Kit(nests,"Furnace/SlipJars",2518,2379,-40);
            Kit(nests,"Furnace/KilnFuel",2508,2376,-14);
            Kit(nests,"Furnace/RibLash",2518,2347,20);
            Kit(nests,"Furnace/Heelstones",2508,2363,-18);

            var lost=Group(posts,"Fossil scavengers");
            Kit(lost,"Bristlebacks/Lair",1651,1893,-43);
            Kit(lost,"Furnace/SleepingHide",1651,1893,14);
            Kit(lost,"Bristlebacks/LeanTo",1660,1872,-138);
            Kit(lost,"Bristlebacks/Offcuts",1660,1872,-16);
            Kit(lost,"Bristlebacks/Thornwork",1645,1885,-55);
            Kit(lost,"Bristlebacks/BrokenReturn",1649,1879,-32);
            Kit(lost,"Bristlebacks/Carcass",1657,1889,10);
            Kit(lost,"Bristlebacks/Drag",1679,1886,142);
            Kit(lost,"Bristlebacks/Quills",1676,1889,45);
            Prop(lost,"Campfire_Cauldron",Ground(1665,1878),29);
            Prop(lost,"Wooden_Bucket",Ground(1663,1878),40);
            var muster=Group(posts,"Drummers' court");
            Kit(muster,"Bristlebacks/Quills",1606,2390,30);
            Kit(muster,"Furnace/Heelstones",1603,2380,24);
            Kit(muster,"Bristlebacks/LeanTo",1588,2376,-117);
            Kit(muster,"Furnace/SleepingHide",1588,2376,110);
            Kit(muster,"Bristlebacks/Thornwork",1587,2383,-65);
            Kit(muster,"Bristlebacks/EmptyDrag",1614,2397,-20);
        }

        static void CampGuards()
        {
            // Standard fixed-level homes. No old home is replaced or given a new drop.
            safe.Clear();
            occupied.Clear();
            safe.AddRange(All<MMOQuestNpc>().Select(t=>t.transform.position));
            occupied.AddRange(All<MMOEnemyController>().Select(t=>t.transform.position));
            var guard=Group(posts,"Field guards");
            void Post(string key,params (int x,int z,int facing)[] points)
            {
                bool nest=key=="hearthguard_embercrest_l11";
                var def=nest && !Enemies.ContainsKey(key)?Templates["hearthguard_embercrest"]:Enemies[key];
                var src=Models[nest?"embercrest":Sources[key]];
                int n=nest?6:0;
                foreach(var (x,z,yaw) in points)
                {
                    var p=Site(x,z,key,6,true,15);
                    occupied.Add(p);
                    var npc=Object.Instantiate(src,p,Quaternion.Euler(0,yaw,0),guard);
                    npc.name=def.CharacterProfile.DisplayName+" "+(++n)+" (L"+def.Level+")";
                    var so=new SerializedObject(npc);
                    so.FindProperty("definition").objectReferenceValue=def;
                    so.FindProperty("displayNameOverride").stringValue="";
                    so.FindProperty("stableSpawnId").stringValue=Stable(key+"/"+n);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    npc.GetComponent<MMOCharacterIdentity>().Configure(def.CharacterProfile,null,true);
                    if(Arms.TryGetValue(def.PopulationId,out var weapon))
                    {
                        var set=npc.GetComponent<MMOCharacterEquipment>();
                        set.EquippedItems.Single(s=>s.SlotType==MMOEquipmentSlotType.MainHand)
                            .Configure(MMOEquipmentSlotType.MainHand,weapon);
                        EditorUtility.SetDirty(set);
                    }
                }
            }
            Post("cinderhook_salvager_l10",(1450,1928,26),(1467,1936,235),(1482,1942,262),(1434,1925,82));
            Post("cinderhook_signalman_l11",(2076,2502,150),(2099,2501,267),(2091,2519,190),(2067,2519,156),(2115,2510,240));
            Post("hearthguard_embercrest_l11",(2518,2357,150));
            Post("fossil_scavenger_l11",(1658,1883,121),(1644,1895,97),(1674,1876,220),(1686,1890,225));
            Post("muster_drummer_l11",(1602,2388,110),(1585,2390,170),(1614,2405,220));
        }

        [MenuItem("Tools/Classic Study/Sailwatch/Refresh field parties")]
        static void SaveOutposts()
        {
            var scene=Start();
            Existing();
            LoadAssets(true);
            var old=field.Find(Posts);
            if(old)Object.DestroyImmediate(old.gameObject);
            else
            {
                foreach(var name in new[]{"Stripped axle","Cold nest","Warm hollow","Third sail exhaust",
                    "North Watch sightline","Signal rack","Driver’s cookfire","First Orders sightline"})
                {
                    var node=field.Find(name);
                    if(node==null)throw new Exception("Missing original site "+name);
                    Object.DestroyImmediate(node.gameObject);
                }
                CampSoil();
            }
            FieldQuests();
            SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Field save failed");
            CheckOutposts();
        }

        static void CheckOutposts()
        {
            Physics.SyncTransforms();
            posts=field.Find(Posts);
            using var f=new StreamWriter(Work+"approaches.txt");
            var path=new NavMeshPath();
            NavMesh.SamplePosition(Ground(1951,2315),out var square,3,NavMesh.AllAreas);
            foreach(var node in posts.GetComponentsInChildren<MMOQuestWorldInteractable>())
            {
                var p=node.transform.position;
                var center=node.GetComponent<BoxCollider>().bounds.center;
                bool ok=false;
                for(int i=0;i<32&&!ok;i++){
                    var at=p+Quaternion.Euler(0,i*45,0)*Vector3.forward*(1.4f+i/8);
                    if(!NavMesh.SamplePosition(at,out var h,1f,NavMesh.AllAreas)||Vector3.Distance(p,h.position)>5)continue;
                    var eye=h.position+Vector3.up*1.6f;
                    if(!Physics.Raycast(eye,center-eye,out var ray,7,~0,QueryTriggerInteraction.Collide)
                        ||ray.collider.GetComponentInParent<MMOQuestWorldInteractable>()!=node)continue;
                    ok=NavMesh.CalculatePath(square.position,h.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
                }
                f.WriteLine($"{(ok?"OK":"FAIL")} {node.name} {p}");
            }
            foreach(var npc in posts.GetComponentsInChildren<MMOEnemyController>())
            {
                var p=npc.transform.position;
                bool ok=NavMesh.SamplePosition(p,out var hit,1,NavMesh.AllAreas)
                    &&NavMesh.CalculatePath(square.position,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
                f.WriteLine($"{(ok?"OK":"FAIL")} {npc.name} {p}");
            }
            foreach(var (x,z) in Landmarks)
                Shot("post"+x,x,z,25,x==1668?315:x==2512?270:0,x==2512?28:40);
        }
    }
}
