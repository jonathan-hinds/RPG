using System.Collections.Generic;
using RPGClone.Crafting;
using UnityEngine;
using Stop = RPGClone.Characters.MMOPatrolRoute.Stop;

namespace RPGClone.Characters
{
    public static partial class MMOHighlandPatrols
    {
        public static readonly Vector3 Bank = new(1932, 0, 2336);
        public static readonly Vector3 Mail = new(1936, 0, 2338);
        public static Walker Clerk => Local(43, "Nima", "Banker");

        static Walker Local(byte id, string name, string title, string greeting = "", MMOPatrolRoute route = null)
        {
            var color = (id % 3) switch { 0 => "hair_chestnut", 1 => "hair_copper", _ => "hair_dark_brown" };
            bool guard = title == "Sailwatch Guard";
            bool cloth = id % 2 == 0;
            return new Walker(id, name, title, greeting, color,
                guard ? "bogiron_hauberk" : cloth ? "heatherwind_tunic" : "reedbank_jerkin",
                guard ? "bogiron_gauntlets" : cloth ? "heatherwind_handwraps" : "reedbank_gloves",
                guard ? "bogiron_legguards" : cloth ? "heatherwind_breeches" : "reedbank_leggings",
                guard ? "bogiron_warboots" : cloth ? "heatherwind_slippers" : "reedbank_treads", route, id * 17);
        }

        public static IEnumerable<(MMOProfession job, Vector3 site, Walker person, float facing)> SailwatchTrainers()
        {
            yield return (MMOProfession.Herbalism, new(1989,0,2362), Local(44,"Adra","Herbalism Trainer"), 120);
            yield return (MMOProfession.Alchemy, new(1995,0,2364), Local(45,"Keth","Alchemy Trainer"), 180);
            yield return (MMOProfession.Skinning, new(2011,0,2264), Local(46,"Vork","Skinning Trainer"), 270);
            yield return (MMOProfession.Leatherworking, new(2005,0,2262), Local(47,"Sava","Leatherworking Trainer"), 320);
            yield return (MMOProfession.Cooking, new(1946,0,2324), Local(48,"Uma","Cooking Trainer"), 170);
            yield return (MMOProfession.Tailoring, new(1994,0,2331), Local(49,"Leth","Tailoring Trainer"), 205);
            yield return (MMOProfession.Enchanting, new(2004,0,2330), Local(50,"Jessa","Enchanting Trainer"), 210);
        }

        public static IEnumerable<Walker> SailwatchRoutes()
        {
            // Stops use the same server-time schedule and conversation pauses as the valley.
            const string watch = "Sailwatch Guard";
            yield return Local(16,"Gorva",watch,"Oren keeps the west watch. Look for the spare spears past the forge.",
                OutAndBack(1.4f,new(1935,2294,21,1924,2298),new(1938,2309),new(1923,2317),new(1904,2318,31,1881,2335)));
            yield return Local(17,"Kurn",watch,"If you hear two calls, get off the road.",
                OutAndBack(1.48f,new(1902,2324,42,1870,2330),new(1926,2320),new(1938,2312),new(1937,2296,17,1930,2296)));
            yield return Local(18,"Raga",watch,"There was grain on the floor and no hole in the sack.",
                OutAndBack(1.41f,new(1946,2337,16,1932,2336),new(1948,2368),new(1946,2392,26,1940,2405)));
            yield return Local(19,"Zek",watch,"Hesk takes the tally at North Gate. Stay on the main track.",
                OutAndBack(1.36f,new(1951,2395,32,1950,2410),new(1955,2364),new(1957,2333,22,1948,2320)));
            yield return Local(20,"Urik",watch,"Keep the empty drags on the far side of the lane.",
                OutAndBack(1.46f,new(1968,2262,31,1960,2250),new(1961,2292),new(1960,2309),new(1973,2319),new(2001,2320,25,2040,2330)));
            yield return Local(21,"Halla",watch,"You can see three sails from the east watch. The fourth hides behind the hill.",
                OutAndBack(1.4f,new(2014,2319,27,2030,2330),new(1998,2316),new(1972,2316),new(1961,2308),new(1961,2298),new(1964,2261,25,1961,2245)));
            yield return Local(22,"Tori","Grain Porter","A clean seal and a short sack. Ask Varda how that happens.",
                OutAndBack(1.22f,new(1980,2330,20,1987,2332),new(1966,2333),new(1963,2341),new(1958,2365),new(1954,2385,32,1940,2385)));
            yield return Local(23,"Barg","Granary Hand","One bag in twenty goes to the watch.",
                OutAndBack(1.26f,new(1951,2372,27,1941,2372),new(1954,2339),new(1944,2332,15,1935,2327)));
            yield return Local(24,"Sika","Drover","The wolves come down for water just before dawn. Rell keeps count.",
                OutAndBack(1.21f,new(1958,2261,39,1960,2251),new(1962,2296),new(1969,2332),new(1974,2335,28,1979,2337)));
            yield return Local(25,"Dorn","Teamster","I sent my brother after the missing team. Nobody has seen him since.",
                OutAndBack(1.33f,new(1962,2256,31,1978,2259),new(1960,2302),new(1966,2326),new(1974,2340,17,1979,2337)));
            yield return Local(26,"Neru","Post Runner","Mail leaves with the fourth load. The box is just outside Nima’s window.",
                OutAndBack(1.67f,new(1938,2339,18,1936,2338),new(1945,2331),new(1946,2316),new(1930,2315),new(1906,2317,19,1890,2320)));
            yield return Local(27,"Kiri","Stable Hand","Nobody wants the short straw. I get a cartload.",
                OutAndBack(1.3f,new(1976,2261,32,1984,2254),new(1966,2270),new(1951,2267,27,1945,2264)));
            yield return Local(28,"Vesh","Baker","They want another dozen loaves for the west watch.",
                OutAndBack(1.38f,new(1949,2321,20,1948,2325),new(1941,2311),new(1919,2315,16,1916,2303)));
            yield return Local(29,"Mora","Sail Mender","A ripped sail is dear. Losing a miller costs more.",
                OutAndBack(1.26f,new(1993,2329,28,1995,2331),new(2000,2322),new(2020,2316,39,2027,2306)));
            yield return Local(30,"Sadra","Resident","The north team is back early today.",
                OutAndBack(1.16f,new(1974,2334,31,1979,2337),new(1961,2307),new(1950,2290),new(1923,2284,28,1910,2260)));
            yield return Local(31,"Ivo","Resident","Count the sacks before you call that good news.",
                OutAndBack(1.23f,new(1975,2340,24,1979,2337),new(1965,2331),new(1957,2315),new(1947,2292),new(1920,2286,31,1910,2272)));

            Walker Worker(byte id,string name,string job,string line,float x,float z,float lookX,float lookZ) =>
                Local(id,name,job,line,new MMOPatrolRoute(1.1f,new(x,z,43,lookX,lookZ),new(x+1.6f,z,29,lookX,lookZ)));
            yield return Worker(51,"Gera","Weigh Clerk","Nesk checks samples at the Relief Post, down the south road.",1945,2265,1940,2260);
            yield return Worker(52,"Mot","Oven Tender","Keep the draft low till the crust sets.",1950,2328,1948,2325);
            yield return Worker(53,"Lura","Ostler","Mind the bridles.",1979,2257,1987,2250);
            yield return Worker(54,"Drok","Forge Hand","The pins on those axles were pulled clean.",1916,2309,1916,2303);
            yield return Worker(55,"Wen","Loom Tender","You can hear the shuttle all the way from the mill road.",1997,2328,1994,2331);
            yield return Worker(56,"Rokael","Bin Keeper","If the grain turns damp, the bottom heats up first.",1948,2376,1940,2375);
        }
    }
}
