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
        static MMOQuestObjectiveDefinition Hunt(string key,string label,string target,string other=null)
        {
            var o=new MMOQuestObjectiveDefinition();
            o.Configure(key,MMOQuestObjectiveType.KillCreature,label,5,newRequiredCreature:Enemies[target],
                newAlternativeKillPopulations:other==null?null:new[]{Enemies[other]});
            return o;
        }
        static MMOQuestObjectiveDefinition Collect(string key,string label,int count,string source=null)
        {
            var o=new MMOQuestObjectiveDefinition();
            o.Configure(key,MMOQuestObjectiveType.CollectItem,label,count,Item("sw_"+key),
                newRequiredCreature:source!=null?Enemies[source]:null);
            return o;
        }
        static MMOQuestObjectiveDefinition Speak(string contact,string title)
        {
            var o=new MMOQuestObjectiveDefinition();
            o.Configure("speak",MMOQuestObjectiveType.SpeakToNpc,title,1,newRequiredNpcId:"sw_"+contact);
            return o;
        }
        static MMOQuestObjectiveDefinition See(string key,string title,float x,float z,string art)
        {
            var o=new MMOQuestObjectiveDefinition();
            o.Configure(key,MMOQuestObjectiveType.Discover,title,1);
            var p=Site(x,z,title,13);
            Dress(field,title,art,p,false);
            o.ConfigureTargets(MMOQuestTargetRule.AllNamed,new[]{new MMOQuestTarget{
                key=key,label=title,instanceId="sw_"+key,position=p,radius=8,heightTolerance=3}});
            return o;
        }
        static MMOQuestObjectiveDefinition Act(string key,string label,string art,params (string,float,float)[] sites)
            =>Use(key,label,null,art,sites);
        static MMOQuestObjectiveDefinition Tins()=>Act("tins","Crew messages read","Tin",
            ("Baker’s jar",603,2440),("Porter’s jar",591,2409),("Teamster’s jar",543,2432),
            ("Guard’s jar",516,2467),("Turned jar",476,2493),("Hidden jar",453,2472));
        static MMOQuestObjectiveDefinition Counterfoil()=>Act("foil","Buyer’s Counterfoil","Ledger",("Sorting loft accounts",454,2526));
        static MMOQuestObjectiveDefinition Use(string key,string title,string tool,string art,
            params (string name,float x,float z)[] sites)
        {
            var loot=key=="foil"?Item("sw_buyers_counterfoil"):null;
            var kind=loot?MMOQuestObjectiveType.CollectQuestItem:tool==null?MMOQuestObjectiveType.Interact:MMOQuestObjectiveType.UseItemOnWorldObject;
            var category="sw_"+key;
            var o=new MMOQuestObjectiveDefinition();
            o.Configure(key,kind,title,key=="tins"?3:sites.Length,loot,tool!=null?Item("sw_"+tool):null,newRequiredWorldObjectId:category);
            var targets=new List<MMOQuestTarget>();
            foreach(var site in sites)
            {
                Vector3 at=key=="foil"?loft:Site(site.x,site.z,site.name,key=="pegs"?8:14);
                var node=Dress(field,site.name,art,at,true);
                var interact=node.gameObject.AddComponent<MMOQuestWorldInteractable>();
                interact.Configure(category,site.name,loot,1,1.4f,false,false);
                var id=Stable(category+"_"+targets.Count);
                interact.ConfigureInstanceId(id);
                targets.Add(new MMOQuestTarget{key=id,instanceId=id,label=site.name,position=at});
            }
            if(!loot) o.ConfigureTargets(key=="tins"?MMOQuestTargetRule.Different:MMOQuestTargetRule.AllNamed,targets);
            return o;
        }

        static void Q(int n,string title,int min,int level,int pre,string from,string to,int xp,int money,
            string offer,string summary,string completion,params MMOQuestObjectiveDefinition[] goals)
        {
            var reward=new MMOQuestRewardDefinition();
            Rewards.TryGetValue(n,out var options);
            reward.Configure(xp,money,null,options);
            var start=goals.Where(o=>o.UsableItem).Select(o=>o.UsableItem).Distinct().Select(i=>new MMOItemStack(i,1)).ToList();
            if(n==2)start.Add(new MMOItemStack(Item("sw_sealed_flour_sample"),1));
            var previous=pre<0?catalog.FindById("redwater_g2"):pre>0?Quests[pre]:null;
            if(pre!=0&&!previous)throw new Exception("Missing prerequisite for "+title);
            Quests[n].Configure($"sailwatch_{n:00}",title,level,min,from,to,offer,summary,completion,summary,goals,reward,
                previous?new[]{previous}:null,start);
        }

        static void Campaign()
        {
            Q(1,"The Fourth Axle",9,10,-1,"rw_sorra","sw_nesk",450,25,
                "I got three loads away clean. Now a wheel has turned up on the road north with our old brand. Take the main road by the abandoned watch. Check the rear axle at the wreck beyond the climb, then tell Nesk at the Relief Post what you saw.",
                "Inspect the rear of the Ransacked Convoy and report to Nesk.",
                "Under that tar? A fourth axle. So somebody kept a team of their own.",
                See("axle","Stripped axle",1452,1934,"Cart"));
            Q(2,"Flour Under the Wax",9,10,0,"sw_nesk","sw_varda",600,35,
                "Feel that grit underneath the seal? Keep the sample shut. Take it up the last rise to Varda, at the northwest corner of Sailwatch market.",
                "Deliver Nesk’s Sealed Flour Sample to Factor Varda.",
                "Flour under unbroken wax. The sack was opened, filled again and sealed with the stolen stamp.",
                Collect("sealed_flour_sample","Sealed Flour Sample",1), Speak("varda","Present the sample to Varda"));
            Q(3,"Where the Herd Won’t Go",10,12,0,"sw_rell","sw_rell",1400,90,
                "I could set a trap behind the stable. What I need is a road I can take a lamb down. Follow the fences east, the old bones south, and the wind gap west. Keep a count for each range as you go.",
                "Kill 5 Sicklefur Wolves near the mills, 5 Marrow Wolves along Fossil Track and 5 Whistling Wolves on Redoubt cut.",
                "Three runs clear. The ewes can go east today. Tomorrow we’ll take the drovers up the cut.",
                Hunt("sickles","Sicklefur Wolves","sicklefur_wolf_l10"),Hunt("marrow","Marrow Wolves","marrow_wolf_l10"),Hunt("whistles","Whistling Wolves","whistling_wolf_l11"));
            Q(4,"An Empty Sacking",10,10,2,"sw_varda","sw_pella",650,40,
                "Mava found scales caught in the canvas. Now our mill hands are losing whole seams. East of the market, look at the sack below the first sail. Follow the bend uphill until you reach Pella at the second.",
                "Examine the torn sacking at Sail 1. Find Pella at Sail 2.",
                "A full sack with its stitching gone. What kind of thief leaves the grain?",
                Act("sack","Torn sack examined","Bundle",("Split sacking",2167,2253)));
            Q(5,"Threadbare",10,10,4,"sw_pella","sw_pella",800,50,
                "Father’s ankle gave way on the slope. I’ve got cloth for a sling and nothing to tie it with. The Sailcloth Embercrests strip waxed cord out of our sails. Search the feeding yards below the warm bend.",
                "Recover 3 Waxed Cord Bundles from Sailcloth Embercrests for Pella.",
                "Good long pieces, too. Hold that end a moment. We’ll have him down before the sun goes.",
                Collect("waxed_cord","Waxed Cord Bundles",3,"sailcloth_embercrest_l10"));
            Q(6,"Borrowed Warmth",10,11,4,"sw_pella","sw_torren",1100,65,
                "The little ones drag cloth up to the warm draft. Look at the abandoned nest here, then climb the east bend and compare it with the one above us. Catch the third mill’s exhaust flap with my hook. Send the heat away from the road.",
                "Inspect both nests, divert the vent at Sail 3 and report to Torren at Sail 4.",
                "The young will follow the warmth. I wish I could say that explained the flashes.",
                See("cold","Cold nest",2455,2207,"Nest"),See("warm","Warm hollow",2512,2361,"Nest"),Use("vent","Exhaust diverted","flap_hook","Shutter",("Third sail exhaust",2451,2496)));
            Q(7,"A Sail at Rest",10,11,6,"sw_torren","sw_varda",850,50,
                "I tied down every sail at dusk. There was still a flash from the watch as each cart went by. Take a reading at North Watch, west of here. Copy the shutter stops for Varda.",
                "Survey North Watch and copy the stops on the signal frame.",
                "A receiver. You broke their lamp in the Furnace, but the men at this end still have their glass. Speak with Oren at the west watch.",
                See("watch","North Watch sightline",2082,2502,"Scope"),Act("stops","Shutter stops copied","Shutter",("Signal rack",2073,2498)));
            Q(8,"One Pair of Boots",10,11,2,"sw_nesk","sw_deka",800,45,
                "The man who crossed the reeds alone came this far. His tracks turn south where Fossil Track leaves the road west of here. Check the cookfire he left beside the track, then head down past the steppe. Look behind the ribs at the Great Kill.",
                "Find the abandoned cookfire on Fossil Track and speak to Deka at the Great Kill.",
                "You found my cookfire? Good. I’ve only the one foot fit to wear it. I followed the patrol’s cold fires till I found this place.",
                See("prints","Driver’s cookfire",1668,1880,"Tracks"),Speak("deka","Find the injured driver"));
            Q(9,"Wages in Marrow",10,11,8,"sw_deka","sw_deka",950,60,
                "Watch them feed. The ogres wait until the little hands have had their fill. Clear the splitters between here and Bone Orchard, then look through the portions and tell me what they’re being paid.",
                "Kill 5 Knuckle Trogs and inspect the marrow portions.",
                "Marrow, still hot from the lightning. The ogres haul whole ribs for the Trogs to split.",
                Hunt("knuckles","Knuckle Trogs","knuckle_trog_l11"),Act("wages","Marrow portions searched","Trough",("Splitter’s share",2086,1749)));
            Q(10,"The Downhill Team",10,12,9,"sw_deka","sw_nesk",1150,70,
                "They use the same pins the thieves pulled out of our wagons. Take this spike. Jam both laden drags on the descent and mark the empty channel for me. I’ll get back under my own steam.",
                "Pin two drags from Bone Orchard to the Bleached Giant, then mark the return lane and tell Nesk.",
                "There he is. One boot and a grin. That’s the first man I can take off my list.",
                Use("drags","Loaded drags pinned","drag_spike","Drag",("Orchard drag",2120,1652),("Giant’s drag",2235,1629)),Act("lane","Return lane marked","Flag",("Empty channel",2160,1602)));
            Q(11,"Under the Jaw",10,12,0,"sw_iri","sw_iri",900,50,
                "Put a hand to this bowl. Mahka heard a voice in the broken stones. Rakka heard it in the cores. Press the wax under the jaw and again on bare rock south along the Old Pack Trail. Let’s see if it needs a carving to speak.",
                "Take two impressions, one under the jaw and one on the shoulder of the Old Pack Trail.",
                "The wax carries the very same rings. Whatever is sounding the stone reaches farther than the marks we made.",
                Act("stone","Impressions taken","Stone",("Carved socket",2261,1617),("Untouched seam",2274,1454)));
            Q(12,"Six Steps Between Calls",10,11,7,"sw_oren","sw_tekk",850,50,
                "Vesha’s ledger gives six steps between the short calls. Go west to First Orders and sight along the rack. Take the lower fork southwest behind the rise. Tekk knows which call the scouts answer.",
                "Survey First Orders and find Tekk near Hidden Line.",
                "That call counts axles. I used to carry the tally till I slipped my bonds.",
                See("calls","First Orders sightline",1606,2384,"Scope"),Speak("tekk","Find Tekk’s blind"));
            Q(13,"Silencing the Runners",10,11,12,"sw_tekk","sw_tekk",950,55,
                "The runners work the length of Hidden Line. The plain Redoubt Bristlebacks carry the count. Leave the scouts if you can. Copy the dispatch interval on the hide before they scrape it clean.",
                "Defeat 5 Redoubt Bristlebacks and copy the tally at Hidden Line.",
                "Six steps. Your outrider got it right. There’s a second call after the count.",
                Hunt("relay","Redoubt Bristlebacks","redoubt_bristleback_l11"),Act("tally","Interval copied","Ledger",("Dispatch hide",1305,2236)));
            Q(14,"The Other Half of the Call",10,12,13,"sw_tekk","sw_oren",1050,65,
                "The trail runs west, then climbs north. Find the listening blind on that climb. Compare its tally with the spear rack at Banner Hill, east of the sentries. Take both counts home.",
                "Compare the blind above Redoubt cut and the forward rack on Banner Hill.",
                "The long call opens the road west. Someone is paying for the privilege. Varda keeps the ration accounts.",
                Act("racks","Call tallies compared","Ledger",("Listening blind",1150,2375),("Forward rack",1466,2541)));
            Q(15,"Bread for Two Crews",11,12,14,"sw_varda","sw_bera",850,55,
                "The ration issue doubles beyond the horn posts. Find the oven on the approach to Broken Barricade in the far west. Look for burnt loaves. Bera always leaves one out for a hungry traveler.",
                "Find Bera’s field oven west of Horn Sentries and speak to her.",
                "The cook at the Hollow fed two crews. The second unloaded here after dark. I’ve kept a little of every batch back for the drivers.",
                Speak("bera","Find Bera at the west oven"));
            Q(16,"A Clean Break",11,12,15,"sw_bera","sw_bera",1050,65,
                "The Factors weigh the food and the Glasskeepers tell them when to move it. Clear a path into the flour yard. The toll punch is still beside the ration mark, if you know where to look.",
                "Kill 5 Cinderhook Factors or Glasskeepers in any mix and compare the exchange marks.",
                "There. A tusk pressed through the hook. They’re feeding the column in return for passage.",
                Hunt("dealers","Cinderhook Factors or Glasskeepers","cinderhook_factor_l11","cinderhook_glasskeeper_l12"),Act("punch","Ration mark compared","Ledger",("Exchange bench",562,2452)));
            Q(17,"The Buyer’s Copy",11,13,16,"sw_bera","sw_oren",1250,80,
                "The counterfoil is kept at the sorting loft, beyond the last picket. Take a rubbing of the pay chest lid on your way in. Oren will need both halves to read the order.",
                "Copy the pay chest at Final Picket and recover the Buyer’s Counterfoil at the sorting loft.",
                "A delivery tonight, paid with safe passage. They’ll wait for the signal before they muster. We can give them one.",
                Act("lid","Pay chest copied","Ledger",("Picket pay chest",433,2503)),Counterfoil());
            Q(18,"Names in the Oven",11,12,0,"sw_bera","sw_nesk",950,55,
                "Some of the drivers can still write. They scratch their names on the bread jars. Search three different jars around both yards. Take word to Nesk on the south road beyond Sailwatch.",
                "Read messages on 3 different bread jars in the Breach and report to Nesk.",
                "Three more names. Leave the list up by the post. Families come here before they go to the hall.",
                Tins());
            Q(19,"A False All Clear",12,13,17,"sw_oren","sw_tekk",1050,65,
                "Use this key on the shutter at First Orders, then the one on Banner Hill. Give them the interval for an empty road. Report to Tekk by the hidden cut before the call comes back.",
                "Set both decoy shutters and return to Tekk.",
                "Hear that? No answer. The runners are waiting and the column has no orders. Go now.",
                Use("decoys","False signals set","shutter_key","Shutter",("First Orders shutter",1576,2410),("Banner Hill shutter",1444,2554)));
            Q(20,"No Grain for the Column",12,13,19,"sw_tekk","sw_oren",1450,90,
                "Take the bar. Pry out the peg at Ledger Guards, then descend through the cut and do the same at the table inside the Vault. With no peg to seal the order, nobody gets their grain.",
                "Defeat 5 Vault Invaders or Vault Lancers and pull both muster pegs.",
                "No grain. No march. Korga gets a season to mend his line, and the drivers get their road back. Varda wants you at the scales.",
                Hunt("column","Vault Invaders or Lancers","vault_invader_l12","vault_lancer_l13"),Use("pegs","Muster pegs pulled","muster_bar","Ledger",("Ledger Guards peg",1323,2558),("Inner Vault peg",1320,2676)));
            Q(21,"The First Honest Load",12,13,20,"sw_varda","sw_hesk",700,40,
                "Sorra counted three that would get home. You’ve bought us the right to send a fourth. Sign the weighing register by the south yard. Carry the count north to Hesk on this side of the pass.",
                "Witness the public weighing and deliver the tally to Hesk at North Gate.",
                "The tally matches. Open the road! The folk down the other side pay in salt. Ever seen where they get it?",
                Act("scales","Weighing register signed","Scale",("Weighing register",1943,2267)),Speak("hesk","Deliver the tally at North Gate"));
        }
    }
}
