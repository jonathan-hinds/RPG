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
        static void People()
        {
            var sorra=All<MMOQuestNpc>().Single(n=>n.NpcId=="rw_sorra");
            var vendor=All<MMOVendorNpc>().Single(n=>n.VendorId=="rw_general");
            var trainers=All<MMOClassTrainerNpc>();
            sorra.Configure(sorra.NpcId,sorra.DisplayName,sorra.OfferedQuests.Append(Quests[1]).ToArray());
            EditorUtility.SetDirty(sorra);
            const string mail="bogiron_hauberk bogiron_gauntlets bogiron_legguards bogiron_warboots";
            const string cloth="heatherwind_tunic heatherwind_handwraps heatherwind_breeches heatherwind_slippers";
            const string hide="reedbank_jerkin reedbank_gloves reedbank_leggings reedbank_treads";
            int face=0;
            T Place<T>(T original,string name,float x,float z,float yaw,string gear) where T:Component
            {
                var pos=Site(x,z,name,9);
                var person=Object.Instantiate(original,pos,Quaternion.Euler(0,yaw,0),
                    (pos-Ground(1960,2310)).magnitude<115?town:field);
                person.name=name;
                var visual=person.GetComponent<MMONpcVisualAuthoring>();
                var a=visual.AppearanceCatalog;
                var set=gear.Split(' ').Select(k=>Item(k).EquipmentVisual).ToArray();
                ++face;
                visual.Configure(a,a.Hairstyles[face%a.Hairstyles.Count].HairstyleId,
                    a.HairColors[(face+2)%a.HairColors.Count].HairColorId,a.Faces[(face+1)%a.Faces.Count].FaceId,
                    set[0],set[1],set[2],set[3]);
                safe.Add(pos);
                return person;
            }
            void Contact(string id,string name,int x,int z,int yaw,string outfit)
            {
                id="sw_"+id;
                Place(sorra,name,x,z,yaw,outfit).Configure(id,name,Quests.Values.Where(q=>q.OfferedByNpcId==id));
            }
            Contact("varda","Factor Varda",1937,2333,124,cloth);
            Contact("oren","Commander Oren",1908,2320,100,mail);
            Contact("rell","Herd Keeper Rell",1952,2260,300,hide);
            Contact("nesk","Nesk",1803,2145,201,cloth);
            Contact("pella","Miller Pella",2422,2185,270,hide);
            Contact("torren","Torren",2227,2530,127,cloth);
            Contact("deka","Teamster Deka",1934,1850,283,hide);
            Contact("iri","Iri",2290,1580,325,cloth);
            Contact("tekk","Scout Tekk",1374,2216,101,hide);
            Contact("bera","Baker Bera",708,2490,100,cloth);
            Contact("hesk","Hesk",1820,2880,165,mail);
            void Trade(string name,string title,int x,int z,int yaw,string outfit,params (string id,int qty,int price)[] stock)
            {
                var seller=Place(vendor,name,x,z,yaw,outfit);
                seller.Configure("sw_"+name.ToLowerInvariant(),name,title,stock.Select(s=>
                    new MMOVendorStockEntry(Item(s.id),s.qty,Mathf.Max(s.price,Item(s.id).VendorValueCopper*s.qty))),true);
            }
            Trade("Dava","General Goods",1942,2271,300,hide,("sw_rye",1,20),("sw_water",1,20),("brown_leather_satchel",1,400));
            Trade("Bel","Field Supplies",1978,2264,315,hide,("skinning_knife",1,82),("coarse_thread",1,2),("sw_water",1,20));
            Trade("Seli","Reagents",1939,2326,110,cloth,("highland_sage",5,10),("rock_salt",5,10),("coarse_thread",1,2));
            Trade("Marn","Mail and Shields",1926,2302,102,mail,("sw_coat_mail",1,250),("cartside_shield",1,210),("picket_shield",1,135));
            Trade("Desh","Weapons",1927,2296,67,mail,("sw_maul",1,350),("sw_hammer",1,350),("sw_staff",1,350),("sw_wand",1,350));
            Trade("Hurn","Leather Armor",1992,2292,290,hide,("sw_coat_leather",1,220));
            Trade("Ena","Cloth Armor",1986,2309,299,cloth,("sw_coat_cloth",1,200));
            void Train(MMOPlayableClass type,string name,int x,int z,int yaw,string outfit)
            {
                var src=trainers.First(t=>t.TrainerClass==type);
                Place(src,name,x,z,yaw,outfit).Configure("sw_"+type.ToString().ToLowerInvariant(),name,type,src.Offers.ToArray());
            }
            Train(MMOPlayableClass.Warrior,"Borr",1977,2286,139,mail);
            Train(MMOPlayableClass.Mage,"Veil",2009,2328,221,cloth);
            Train(MMOPlayableClass.Shaman,"Ruun",1969,2351,197,hide);
            foreach(var trainer in MMOHighlandPatrols.SailwatchTrainers())safe.Add(Ground(trainer.site.x,trainer.site.z));
            safe.Add(Ground(1932,2336));
            safe.Add(Ground(1936,2338));
        }
    }
}
