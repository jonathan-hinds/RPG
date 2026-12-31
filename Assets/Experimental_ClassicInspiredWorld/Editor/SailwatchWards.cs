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
        static void BridgeThreshold(Transform tower)
        {
            // The region's 36 cm voxel bake leaves a gap where the first incline
            // meets the terrain. Link the adjacent walkable surfaces at the toe.
            var link=Group(tower.parent,"Stair threshold").gameObject.AddComponent<Unity.AI.Navigation.NavMeshLink>();
            link.transform.SetPositionAndRotation(tower.position,tower.rotation);
            link.startPoint=Vector3.Scale(tower.localScale,new Vector3(-1.65f,.05f,-3.7f));
            link.endPoint=Vector3.Scale(tower.localScale,new Vector3(-1.65f,.63f,-1.65f));
            link.width=1.06f;
            link.bidirectional=true;
        }
        static void Walls(Transform parent,Transform built=null)
        {
            var wall=built ? built : Group(parent,"Curtain walls");
            int cursor=0;
            var source=GameObject.Find("11 Cinderhook Hollow").GetComponentsInChildren<Transform>()
                .First(t=>t.name=="Curtain"&&t.GetComponent<LODGroup>());
            // Space the twenty-metre modules at their native length. Set back
            // the northern run beyond the millers' full-depth roofs.
            void Run(float x,float z,int count,float yaw)
            {
                var turn=Quaternion.Euler(0,yaw,0);
                for(int i=0;i<count;i++)
                {
                    var section=built ? wall.GetChild(cursor++) : Object.Instantiate(source,wall);
                    var at=new Vector3(x,0,z)+turn*Vector3.right*(19.94f*i);
                    section.name="Curtain";
                    section.localScale=Vector3.one;
                    section.SetPositionAndRotation(built ? new Vector3(at.x,section.position.y,at.z)
                        : Ground(at.x,at.z),turn);
                }
            }
            Run(1890,2270,2,170);
            Run(1856,2275,1,242);
            Run(1851,2295,2,270);
            Run(1854,2369,1,288);
            Run(1867,2404,4,359);
            Run(1973,2408,2,0);
            Run(2012,2401,3,37);
            Run(2059,2356,1,90);
            Run(2049,2303,1,139);
            Run(2011,2252,1,107);
            Run(1998,2243,2,187);
            if(built && cursor!=wall.childCount)throw new InvalidOperationException("Curtain count");
        }
        static void Wards()
        {
            Walls(town);
            var west=Group(town,"West watch and smithy");
            var north=Group(town,"Granaries and rear courts");
            var south=Group(town,"Drovers' yard");
            var east=Group(town,"Sailmakers and curing racks");
            var hall=Group(town,"Bonded exchange");
            void House(Transform ward,string label,float x,float z,float facing,bool tall=false)
            {
                var standard=HouseStandard(tall);
                var house=Object.Instantiate(standard,ward);
                var p=standard.position;
                house.SetPositionAndRotation(Ground(x,z)+Vector3.up*(p.y-Ground(p.x,p.z).y),Quaternion.Euler(0,facing,0));
                house.name=label;
            }
            var original=GameObject.Find("03 Sailwatch").transform;
            foreach(var old in All<Transform>().Where(t=>t.name.Contains("Spiked_Timber_Canopy")&&
                (t.parent==original||t.parent.name=="Market")&&
                Mathf.Abs(t.position.x-1960)<85&&Mathf.Abs(t.position.z-2310)<85)){
                old.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(old.gameObject);
                var p=old.position;
                Court(hall,"DrapersRoof",Ground(p.x,p.z),old.eulerAngles.y,1,p.x>1950);
            }
            var lookouts=GameObject.Find("10 Watch roofs/Lookouts").transform;
            foreach(var part in original.Cast<Transform>().Where(t=>t.name.Contains("Ropebound_Timber_Plat")).ToArray()){
                var p=part.position;
                var cap=lookouts.Cast<Transform>().Single(t=>t.name.Contains("Spiked_Timber_Canopy")&&
                    Mathf.Abs(t.position.x-p.x)<.2f&&Mathf.Abs(t.position.z-p.z)<.2f);
                Object.DestroyImmediate(cap.gameObject);
                Object.DestroyImmediate(part.gameObject);
            }
            // Turn each gate toward the town, with room to enter at the foot of the stairs.
            BridgeThreshold(Kit(west,"Oathfire/North Watch",1903,2282,-90));
            BridgeThreshold(Kit(south,"Oathfire/North Watch",1939,2255,90));
            BridgeThreshold(Kit(east,"Oathfire/North Watch",2033,2310,90));
            BridgeThreshold(Kit(east,"Oathfire/North Watch",2021,2364,90));
            BridgeThreshold(Kit(north,"Oathfire/North Watch",1936,2390));
            void Store(Transform ward,float x,float z,float yaw=0)
            {
                Prop(ward,"Rustic_Wooden_Crate",Ground(x,z),yaw);
                Prop(ward,"Wooden_Barrel",Ground(x+1.48f,z+.49f),yaw+35);
            }
            for(int i=0;i<4;i++)
            {
                float x=1879+15*i;
                House(north,"Millers' row "+(i+1),x,2391,175+i*3,i==2);
                float front=i<2?1877+i*16:1865+(i-2)*18;
                float frontZ=i<2?2358:2280;
                House(north,"Wainwrights' row "+(i+1),front,frontZ,i*4,i==0);
                Prop(north,i%2==0?"Wooden_Bucket":"Wooden_Barrel",Ground(x-5,2383),45);
                Store(north,front+3,frontZ+8,7*i);
            }
            Prop(north,"Campfire_Cauldron",Ground(1897,2376));
            for(int i=0;i<6;i++)
                Shelf(north,Ground(1844+4*(i%2),2350+4*(i/2)),new(.96f,1.4f,.58f),-7);
            House(west,"Gatehouse",1890,2311,80,true);
            House(west,"Guard quarters",1867,2300,20);
            Court(west,"DrapersRoof",Ground(1916,2292),87);
            Prop(west,"Barrel_of_Spears",Ground(1904,2314));
            Prop(west,"Wooden_Bucket",Ground(1920,2300));
            Store(west,1905,2294,17);
            House(south,"Team stable and hayloft",1997,2254,-76,true);
            for(int i=0;i<3;i++)Court(south,"HitchRail",Ground(1975.45f+5*i,2248));
            foreach(float x in new[]{1973,1988})Court(south,"HitchRail",Ground(x,2251),90);
            Prop(south,"Wooden_Bucket",Ground(1984,2250),38);
            Court(south,"DrapersRoof",Ground(1944,2267),0,1,true);
            Prop(south,"Rustic_Wooden_Cart",Ground(1918,2277),45);
            Store(south,1954,2257);
            Store(south,1986,2253);
            Court(hall,"DrapersRoof",Ground(1934,2337),-12,1,true);
            var counter=Prop(hall,"Rustic_Wooden_Crate",Ground(1932,2334.7f),-12,1.94f,true);
            Court(hall,"Ledgers",new(1932,BoundsOf(counter).max.y,2334.7f),168,.87f);
            Store(hall,1932,2323);
            var supplies=Prop(hall,"Rustic_Wooden_Crate",Ground(1936,2325),-40,2.05f);
            Court(hall,"ClothStock",new(1936,BoundsOf(supplies).max.y,2325),-40);
            Kit(hall,"Furnace/SlipJars",1934,2327,41);
            Store(north,1939,2371,13);
            Prop(north,"Rustic_Wooden_Cart",Ground(1943,2373),24);
            Store(hall,1958,2336,18);
            var cloth=Prop(east,"Rustic_Wooden_Crate",Ground(1988,2307),12);
            Court(east,"ClothStock",new(1988,BoundsOf(cloth).max.y,2307),12);
            Court(east,"HitchRail",Ground(2001,2334),-8);
            Court(east,"DyedLengths",Ground(2001,2334)+Vector3.up*1.35f,-8,.81f);
            House(east,"Sailcloth loft",2041,2351,243,true);
            House(east,"Tack workshop",2020,2302,257);
            Kit(east,"Bristlebacks/StretchingFrame",2010,2258,13);
            Kit(east,"Bristlebacks/Pelt",2006,2258,-35);
            Store(east,2010,2332,-23);
            Prop(east,"Rustic_Charcuterie",Ground(2014,2261),22);
            House(north,"Stillhouse",1994,2375,189);
            Court(north,"HitchRail",Ground(1993,2368),6);
            Prop(north,"Wooden_Bucket",Ground(1995,2367));
            Kit(north,"Furnace/SlipJars",1997,2366);
            for(int i=0;i<5;i++)
                Shelf(north,Ground(1965+i*2,2354+Mathf.Abs(i-2)),new(1.37f,3-Mathf.Abs(i-2)*.66f,1.54f),22*i);
            House(north,"East grain bin",1974,2394,258,true);
            House(north,"West grain bin",1993,2396,216,true);
            Store(north,1974,2384,32);
            Prop(north,"Rustic_Wooden_Cart",Ground(1981,2384),113);
        }
        static void Expeditions()
        {
            var breach=Group(field,"The second payroll");
            var gallery=Kit(breach,"Oathfire/North Watch",454,2526);
            gallery.localScale=new Vector3(1.19f,1,1.19f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(gallery);
            BridgeThreshold(gallery);
            loft=gallery.TransformPoint(new Vector3(-1.8f,6.49f,-.7f));
            Prop(breach,"Campfire_Cauldron",Ground(711,2494));
            Kit(breach,"Furnace/KilnFuel",714,2494);
            Court(breach,"DrapersRoof",Ground(566,2458),130,.9f);
            Prop(breach,"Rustic_Wooden_Cart",Ground(597,2423),39);
            Prop(breach,"Ropebound_Armory",Ground(445,2512),30);
            Kit(breach,"Furnace/MoldRack",548,2450,54);
            Kit(breach,"Furnace/SlipJars",543,2447,54);
            Kit(breach,"Furnace/MoldRack",480,2476,120);
            for(int i=0;i<5;i++){
                Prop(breach,"Wooden_Barrel",Ground(605-i*2,2447+i),28*i);
                Prop(breach,"Rustic_Wooden_Crate",Ground(436+i*2,2497-i),17);
            }
            var orchard=Group(field,"Orchard exchange");
            Kit(orchard,"Bristlebacks/Offcuts",2089,1747);
            Kit(orchard,"Bristlebacks/LeanTo",2079,1752,-49);
            Kit(orchard,"Bristlebacks/Drag",2147,1666,121);
            Kit(orchard,"Bristlebacks/EmptyDrag",2170,1606,97);
            Kit(orchard,"Bristlebacks/Carcass",2227,1640,-20);
            Kit(orchard,"Bristlebacks/BrokenReturn",2199,1641,98);
            var relay=Group(field,"Muster road");
            Kit(relay,"Bristlebacks/SpearRest",1316,2561,95);
            Kit(relay,"Bristlebacks/EmptyDrag",1306,2547,50);
            Kit(relay,"Bristlebacks/Warhide",1461,2535,70);
            Kit(relay,"Bristlebacks/Quills",1578,2417,25);
            var mills=Group(field,"Leeward shelters");
            Dress(mills,"Split sail","Bundle",Ground(2439,2199),false);
            Dress(mills,"Grass cradle","Nest",Ground(2504,2332),false);
            Dress(mills,"Leeward cradle","Nest",Ground(2489,2424),false);
            Kit(mills,"Bristlebacks/Carcass",2132,2312);
            Kit(mills,"Bristlebacks/Carcass",1800,2012);
            Kit(mills,"Bristlebacks/Carcass",1514,2144);
        }
    }
}
