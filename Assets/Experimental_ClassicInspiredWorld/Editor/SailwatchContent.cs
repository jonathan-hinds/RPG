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
        static readonly Dictionary<string,MMOItemDefinition> Items = new();
        static readonly Dictionary<int,MMOQuestDefinition> Quests = new();
        static readonly Dictionary<string,MMOEnemyDefinition> Enemies = new();
        static readonly Dictionary<string,MMOEnemyController> Models = new();
        static readonly Dictionary<string,MMOEnemyDefinition> Templates = new();
        static readonly Dictionary<string,string> Sources = new();
        static readonly Dictionary<int,MMOItemDefinition[]> Rewards = new();
        static readonly Dictionary<string,MMOItemDefinition> Arms = new();
        static MMOItemCatalog items;
        static MMOQuestCatalog catalog;

        static T Asset<T>(string folder,string id) where T:ScriptableObject
        {
            string path = Config+folder+"/Sailwatch";
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(Config+folder,"Sailwatch");
            path += "/"+id+".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset,path);
            }
            EditorUtility.SetDirty(asset);
            return asset;
        }
        static MMOItemDefinition Item(string id)
        {
            if (Items.TryGetValue(id,out var it)) return it;
            return items.FindById(id) ?? Resources.Load<RPGClone.Multiplayer.MMORealmContent>("RPGClone/Realm/Content").FindItem(id)
                ?? throw new Exception("Missing source item "+id);
        }
        static MMOItemDefinition New(string key)
        {
            var id = "sw_"+key;
            return Items[id] = Asset<MMOItemDefinition>("Items",id);
        }
        static void QuestItem(string key,string name,string description,int stack=1)
        {
            string path = "Assets/_Project/Art/Sailwatch/sw_"+key+".png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer.textureType!=TextureImporterType.Sprite || importer.maxTextureSize!=256)
            {
                importer.textureType=TextureImporterType.Sprite;
                importer.spriteImportMode=SpriteImportMode.Single;
                importer.maxTextureSize=256;
                importer.mipmapEnabled=false;
                importer.SaveAndReimport();
            }
            New(key).Configure("sw_"+key,name,description,MMOItemType.Quest,MMOItemQuality.Common,stack,0,Read<Sprite>(path));
        }
        static MMOCharacterStats Bonus(int sta=0,int str=0,int intel=0,int armor=0,int spell=0)
        {
            var s = new MMOCharacterStats();
            s.Configure(sta,str,0,intel,0,armor,0,spell,0,0,2,3);
            return s;
        }
        static MMOItemDefinition Weapon(string key,string label,string art,int level,int low,int high,float speed,
            MMOCharacterStats stats=null,bool npc=false)
        {
            var source=Item(art);
            var it=New(key);
            it.ConfigureWeapon("sw_"+key,label,"",stats==null?MMOItemQuality.Common:MMOItemQuality.Uncommon,
                source.WeaponType,low,high,speed,stats,npc?0:level*5,source.AllowedClasses,source.Icon);
            it.SetRequiredLevel(level);
            it.SetEquipmentVisual(source.EquipmentVisual);
            if(source.IsWand) it.SetWandSchool(source.WandSchool);
            return it;
        }
        static void Equipment(bool fieldOnly=false)
        {
            QuestItem("prybar","Salvager's Prybar","Work the fork under the axle plate at the Ransacked Convoy.");
            QuestItem("axle_brand","Concealed Axle Brand","The wheel stamp under the tar belongs to Sorra's fourth wagon.");
            QuestItem("egg","Abandoned Embercrest Egg","Still warm. Set one in each cradle above the east bend.",3);
            QuestItem("wrench","Shutter Adjustment Wrench","Lock the receiver at North Watch after removing its mirrors.");
            QuestItem("mirror","Concealed Signal Mirror","A swivel on the back points the glass down the wagon road.",3);
            QuestItem("bindings","Deka's Splint Bindings","Long strips of clean linen to hold a brace in place.");
            QuestItem("brace","Deka's Walking Brace","Fit the slats to Deka's leg at his bedding behind the ribs.");
            QuestItem("mallet","Ceremonial Drum Mallet","Three weights of hide. Strike the marching call at First Orders.",3);
            if(fieldOnly)
            {
                Rewards[7]=new[]{Item("sw_mill_maul"),Item("sw_mill_hammer"),Item("sw_mill_staff")};
                Arms["cinderhook_salvager"]=Item("sw_factor_blade");
                Arms["cinderhook_signalman"]=Item("sw_factor_blade");
                return;
            }
            QuestItem("sealed_flour_sample","Sealed Flour Sample","Nesk's wax seal has flour trapped underneath.");
            QuestItem("waxed_cord","Waxed Cord Bundle","Pella needs three lengths for the rescue sling.",3);
            QuestItem("flap_hook","Miller's Flap Hook","Hook the exhaust flap at Sail 3.");
            QuestItem("drag_spike","Drag Spike","Jam the two loaded drags with Deka's iron pin.");
            QuestItem("buyers_counterfoil","Buyer's Counterfoil","A grain debt payable at the War Vault.");
            QuestItem("shutter_key","Shutter Key","Turn the false shutters at First Orders and Banner Hill.");
            QuestItem("muster_bar","Muster Bar","Pull the muster pegs above and inside the War Vault.");
            void Supply(string id,string title,string src,int hp,int mp)
            {
                var template=Item(src);
                New(id).ConfigureConsumable("sw_"+id,title,"",MMOItemQuality.Common,20,4,template.ConsumableType,hp,mp,10,true,template.Icon);
            }
            Supply("rye","Hot Millstone Rye","razorcrag_jerky",260,0);
            Supply("water","Highland Spring Jug","springwater_flask",0,460);
            Weapon("maul","Granary Maul","barracks_maul",10,18,26,3.5f);
            Weapon("hammer","Farrier's Hammer","patrol_hammer",10,10,16,2.5f);
            Weapon("staff","Passwood Staff","sailsong_staff",10,14,20,3f);
            Weapon("wand","Wickwood Wand","cinderpeak_wand",10,10,15,1.8f);
            Rewards[7]=new[]{
                Weapon("mill_maul","Gristbreaker","bellfoundry_maul",10,19,28,3.5f,Bonus(1,1)),
                Weapon("mill_hammer","Windlass Hammer","patrol_hammer",10,11,17,2.5f,Bonus(1,0,1)),
                Weapon("mill_staff","North Watch Staff","sailsong_staff",10,15,21,3,Bonus(1,0,1,0,1))};
            Rewards[20]=new[]{
                Weapon("vault_maul","Muster's End","bellfoundry_maul",12,22,34,3.5f,Bonus(2,2)),
                Weapon("vault_mace","Column Breaker","patrol_hammer",12,13,20,2.5f,Bonus(1,0,2)),
                Weapon("vault_staff","Voice of the Pass","ashreaders_staff",12,17,26,3,Bonus(1,0,2,0,2)),
                Weapon("vault_wand","Last Ember","cinderpeak_wand",12,14,20,1.9f,Bonus(0,0,1))};
            var boots=new List<MMOItemDefinition>();
            string[] weights={"cloth","leather","mail"};
            string[] names={"Slippers","Treads","Warboots"};
            for(int i=0;i<3;i++)
            {
                var src=Item("rw_b2_"+weights[i]);
                string id="drag_"+weights[i];
                var it=New(id);
                it.ConfigureEquipment("sw_"+id,"Hauler's "+names[i],"",MMOItemQuality.Uncommon,src.EquipmentSlot,src.ArmorWeight,
                    Bonus(1,i==2?1:0,i==2?0:1,new[]{16,39,78}[i]),65,src.Icon);
                it.SetEquipmentVisual(src.EquipmentVisual);
                it.SetRequiredLevel(11);
                boots.Add(it);
                var chest=Item("rw_g2_"+weights[i]);
                string coat="coat_"+weights[i];
                var plain=New(coat);
                plain.ConfigureEquipment("sw_"+coat,"Sailwatch "+new[]{"Tunic","Jerkin","Hauberk"}[i],"",MMOItemQuality.Common,
                    chest.EquipmentSlot,chest.ArmorWeight,Bonus(armor:new[]{24,61,117}[i]),38,chest.Icon);
                plain.SetRequiredLevel(10);
                plain.SetEquipmentVisual(chest.EquipmentVisual);
            }
            Rewards[10]=boots.ToArray();
            Arms["cinderhook_factor"]=Weapon("factor_blade","Factor's Blade","millguard_saber",11,4,7,2.1f,null,true);
            Arms["cinderhook_salvager"]=Item("sw_factor_blade");
            Arms["cinderhook_signalman"]=Item("sw_factor_blade");
            Arms["cinderhook_glasskeeper"]=Weapon("glass_rod","Glasskeeper's Rod","sailsong_staff",12,6,9,2.9f,null,true);
            Arms["cinderhook_axleguard"]=Weapon("axle_sword","Axleguard's Sword","valley_greatsword",13,8,12,3.3f,null,true);
        }

        static void Profiles(bool fieldOnly=false)
        {
            var skin=Read<MMOSkinningTable>("Assets/Resources/RPGClone/Professions/SkinningTable.asset");
            void Define(string model,string id,string title,int level,int hp,int armor,int min,int max,float sec,
                int ap=0,int power=0,int mana=0)
            {
                if(fieldOnly && id is not ("cinderhook_salvager" or "cinderhook_signalman" or "fossil_scavenger" or "muster_drummer"))return;
                string key=id+"_l"+level;
                var example=Templates[model];
                var src=example.CharacterProfile;
                var b=src.BaseStats;
                var profile=Asset<MMOCharacterProfile>("Characters",key);
                var stats=new MMOCharacterStats();
                int delta=level-src.Level;
                int agi=b.Agility+delta;
                int str=b.Strength+delta;
                stats.Configure(b.Stamina+2*delta,str,agi,b.Intellect+(mana>0?delta:0),b.Spirit+delta,
                    armor-2*agi,ap==0?b.BaseAttackPower+2*delta:ap-2*str,power,min,max,sec,b.MeleeRange);
                profile.Configure(title,level,hp,mana,src.PortraitTint,src.Portrait,true,src.Faction,stats);
                var loot=Asset<MMOLootTable>("Loot",id+"_loot");
                var drops=new List<MMOLootTableEntry>();
                bool beast=model is "flint_wolf" or "embercrest" or "reed_orjin" or "ironhide_boar";
                if(!beast) drops.Add(new MMOLootTableEntry(Item("copper"),.55f,1,2));
                string scrap=model switch{
                    "flint_wolf"=>"dull_wolf_fang", "embercrest"=>"brittle_crest","ironhide_boar"=>"stiff_bristles",
                    "reed_orjin"=>"torn_orjin_fin","trog_caster"=>"clouded_trog_eye","orchard_ogre"=>"gnawed_marrowbone",
                    "bristleback" or "bristleback_scout" or "bristleback_lancer" or "bristleback_invader"=>"straight_quills",
                    _=>"split_wooden_buckle"};
                drops.Add(new MMOLootTableEntry(Item(scrap),.22f,1,1));
                // Carry over the family's ordinary equipment and cloth rolls. Never copy
                // quest rows or the inventory-counted meat and scales from the valley.
                foreach(var row in example.LootTable.Entries.Where(r=>!r.RequiredQuest&&r.IncludesLevel(example.Level)
                    && (r.Item.ItemId=="highland_linen" || r.Item.IsEquipment && r.Item.Quality==MMOItemQuality.Uncommon)))
                    drops.Add(new MMOLootTableEntry(row.Item,row.DropChance,row.MinQuantity,row.MaxQuantity));
                if(model=="flint_wolf")
                    drops.Add(example.LootTable.Entries.Single(row=>row.Item.ItemId=="wolf_ribs"));
                if(id=="cinderhook_salvager") drops.Add(new MMOLootTableEntry(Item("sw_prybar"),1,1,1,Quests[1],true));
                if(id=="cinderhook_signalman") drops.Add(new MMOLootTableEntry(Item("sw_wrench"),1,1,1,Quests[7],true));
                if(id=="sailcloth_embercrest")
                    drops.Add(new MMOLootTableEntry(Item("sw_waxed_cord"),.65f,1,1,Quests[5],true));
                loot.Configure(drops);
                var def=Asset<MMOEnemyDefinition>("Enemies",key);
                EditorUtility.CopySerialized(example,def);
                def.name=key;
                var so=new SerializedObject(def);
                so.FindProperty("populationId").stringValue=id;
                so.FindProperty("characterProfile").objectReferenceValue=profile;
                so.FindProperty("experienceReward").intValue=MMOExperienceScaling.NormalKillExperience(level);
                so.FindProperty("lootTable").objectReferenceValue=loot;
                so.ApplyModifiedPropertiesWithoutUndo();
                Enemies[key]=def;
                Sources[key]=model;
                if(skin.wildlife.Contains(example)&&!skin.wildlife.Contains(def)) skin.wildlife.Add(def);
            }
            Define("flint_wolf","sicklefur_wolf","Sicklefur Wolf",10,204,274,14,22,2.1f);
            Define("flint_wolf","marrow_wolf","Marrow Wolf",10,208,274,14,22,2.1f);
            Define("flint_wolf","marrow_wolf","Marrow Wolf",11,229,293,16,23,2.1f);
            Define("flint_wolf","whistling_wolf","Whistling Wolf",11,225,293,15,24,2.1f);
            Define("embercrest","sailcloth_embercrest","Sailcloth Embercrest",10,218,353,16,23,2.3f);
            Define("embercrest","hearthguard_embercrest","Hearthguard Embercrest",11,250,377,17,25,2.3f);
            Define("trog_caster","knuckle_trog","Knuckle Trog",11,215,182,11,17,2.5f,0,28,120);
            Define("orchard_ogre","marrowcart_ogre","Marrowcart Ogre",11,275,254,22,33,2.8f);
            Define("orchard_ogre","marrowcart_ogre","Marrowcart Ogre",12,300,270,24,36,2.8f);
            Define("bristleback","redoubt_bristleback","Redoubt Bristleback",11,232,334,18,26,2.4f);
            Define("bristleback_scout","redoubt_scout","Redoubt Scout",11,220,293,15,23,2.1f);
            Define("bristleback_invader","vault_invader","Vault Invader",12,265,448,15,22,2.5f,116);
            Define("bristleback_lancer","vault_lancer","Vault Lancer",13,293,502,16,24,2.5f,124);
            Define("cinderhook_outrunner","cinderhook_salvager","Cinderhook Salvager",10,229,267,4,7,2.1f,84);
            Define("cinderhook_outrunner","cinderhook_signalman","Cinderhook Signalman",11,248,293,4,7,2.1f,94);
            Define("trog_caster","fossil_scavenger","Fossil Track Scavenger",11,215,182,11,17,2.5f,0,28,120);
            Define("bristleback","muster_drummer","Bristleback Drummer",11,232,334,18,26,2.4f);
            Define("cinderhook_outrunner","cinderhook_factor","Cinderhook Factor",11,266,293,4,7,2.1f,94);
            Define("cinderhook_mystic","cinderhook_glasskeeper","Cinderhook Glasskeeper",12,275,194,6,9,2.9f,54,32,60);
            Define("cinderhook_roadman","cinderhook_axleguard","Cinderhook Axleguard",13,352,376,8,12,3.3f,114);
            Define("reed_orjin","scree_orjin","Scree Orjin",10,215,312,16,23,2.3f);
            Define("reed_orjin","scree_orjin","Scree Orjin",11,237,334,17,25,2.3f);
            Define("ironhide_boar","huskback_boar","Huskback Boar",10,231,417,16,23,2.3f);
            Define("ironhide_boar","huskback_boar","Huskback Boar",11,255,445,17,25,2.3f);
            EditorUtility.SetDirty(skin);
        }
        public static void RefreshProfiles()
        {
            Start();
            LoadAssets();
            SaveAssets();
        }
        static void LoadAssets(bool fieldOnly=false)
        {
            Items.Clear(); Enemies.Clear(); Models.Clear(); Sources.Clear(); Quests.Clear(); Arms.Clear(); Rewards.Clear();
            items=Read<MMOItemCatalog>(Config+"Items/Starter_Item_Catalog.asset");
            catalog=Read<MMOQuestCatalog>(Config+"Quests/Starter_Quest_Catalog.asset");
            foreach(var e in All<MMOEnemyController>().Where(e=>e.Definition&&!string.IsNullOrEmpty(e.Definition.PopulationId)))
                Models.TryAdd(e.Definition.PopulationId,e);
            Templates.Clear();
            foreach(var pair in Models)Templates[pair.Key]=pair.Value.Definition;
            foreach(var guid in AssetDatabase.FindAssets("t:MMOEnemyDefinition",new[]{Config+"Enemies"})){
                var d=Read<MMOEnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if(!string.IsNullOrEmpty(d.PopulationId))Templates.TryAdd(d.PopulationId,d);
            }
            for(int i=1;i<=21;i++) Quests[i]=fieldOnly ? catalog.FindById($"sailwatch_{i:00}") : Asset<MMOQuestDefinition>("Quests",$"sailwatch_{i:00}");
            Equipment(fieldOnly);
            Profiles(fieldOnly);
        }
        static void LinkVisuals()
        {
            var visuals=AssetDatabase.FindAssets("t:MMOCreatureVisualDefinition").Select(guid=>
                Read<RPGClone.Animation.MMOCreatureVisualDefinition>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            foreach(var pair in Enemies)
            {
                var pop=Sources[pair.Key];
                var visual=visuals.Single(v=>v.MatchingEnemyDefinitions.Append(v.DefaultEnemyDefinition)
                    .Any(e=>e && e.PopulationId==pop));
                if(visual.MatchingEnemyDefinitions.Contains(pair.Value))continue;
                var so=new SerializedObject(visual);
                var list=so.FindProperty("matchingEnemyDefinitions");
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize-1).objectReferenceValue=pair.Value;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(visual);
            }
        }
        static void SaveAssets()
        {
            LinkVisuals();
            items.Configure(items.Items.Concat(Items.Values).Distinct().ToArray());
            catalog.Configure(catalog.Quests.Concat(Quests.Values).Distinct().ToArray());
            EditorUtility.SetDirty(items);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            RPGClone.EditorTools.MMODedicatedBuilds.PrepareContent();
        }
    }
}
