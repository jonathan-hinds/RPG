using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ClassicStudy
{
    public static partial class Sailwatch
    {
        // Heights above the first earthworks, in metres. Broad level areas under
        // floors and stair links, with longer grades along the wagon approaches.
        static float Terrace(float x,float z)
        {
            float Strip(float a,float b,float c,float d) => Ease(a,b,x)*Ease(d,c,x);
            float Bench(float a,float b,float c,float d) => Ease(a,b,z)*Ease(d,c,z);

            // The exchange fronts the low road. Leave room for the cart to turn
            // at the foot of the ramp and for the cookfire on the east side.
            float hall=2.48f*Strip(1895,1907,1942,1949)*Bench(2310,2321,2364,2376);
            float west=3.25f*Strip(1842,1857,1898,1910)*Bench(2260,2274,2320,2339);
            // The west watch stands forward of the houses, facing the smithy.
            west*=1-Ease(1890,1896,x)*Ease(2299,2288,z);
            float south=2.72f*Strip(1901,1922,1957,1973)*Bench(2226,2246,2276,2289);

            // The col between the grain stores and watch is gentler than the
            // climb to the cottages. Wrap the grade behind the unloading roof.
            float start=Lerp(2364,2376, Ease(1900,1936,x));
            float north=Strip(1844,1869,1941,1954)*Bench(start,2384,2401,2420);
            float rim=north*Lerp(4.7f,3.15f,Ease(1900,1931,x));
            float saddle=1.45f*Strip(1926,1944,1957,1973)*Bench(2376,2391,2405,2423);
            float grain=3.45f*Strip(1952,1967,2007,2027)*Bench(2376,2387,2403,2421);
            // The north-east stair and the loft share a landing. Ease back to
            // the level dye yard before reaching the two-storey workshop.
            float apron=Ease(2352,2360,z);
            float loft=4.35f*Strip(Lerp(2019,2004,apron),Lerp(2031,2014,apron),2050,2068)
                *Bench(2327,2341,2371,2394);
            return Max(Max(hall,west), Max(Max(rim,saddle),Max(Max(grain,loft),south)));
        }

        // All positions are sampled before the height edit. This carries the
        // existing embed depth, props on counters, and the tower links together.
        static void RaiseDistricts()
        {
            if (Ground(1932,2336).y>104.5f) throw new InvalidOperationException("Terraces already in place.");
            var d=terrain.terrainData;
            var banks=town.Find(Banks);
            var roots=new HashSet<Transform>();
            var original=GameObject.Find("03 Sailwatch").transform;
            foreach (Transform t in original) if (t.gameObject.activeSelf) roots.Add(t);
            foreach (Transform ward in town)
            {
                if (ward==banks || ward.name=="Curtain walls") continue;
                if (ward.GetComponent<MonoBehaviour>()) roots.Add(ward);
                else foreach (Transform t in ward) roots.Add(t);
            }
            foreach (Transform set in banks)
            {
                if (set.name=="Exchange colours") roots.Add(set);
                else foreach (Transform t in set) roots.Add(t);
            }
            foreach (Transform t in field)
                if (t.name=="Weighing register") roots.Add(t);
            foreach (var t in All<Transform>())
            {
                if (!t.parent || !t.gameObject.activeInHierarchy) continue;
                var p=t.position;
                if (p.x<West || p.x>2078 || p.z<2225 || p.z>2425) continue;
                if (t.name=="Weathered shelf" && t.parent.name=="Scree" ||
                    t.name.StartsWith("Bend ") && t.root.name=="01 Roads" ||
                    t.parent.name=="Market" && t.name.StartsWith("Meshy_AI_")) roots.Add(t);
            }
            // The stone fence's model pivot is well beyond its own footprint.
            Vector3 Foot(Transform t)
            {
                if (t.name=="StoneFence") return BoundsOf(t).center;
                var trunk=t.Find("Trunk");
                return trunk ? trunk.position : t.position;
            }
            var placed=roots.Select(t=>(t,p:Foot(t))).Where(o=>o.p.x>West && o.p.z>South)
                .Select(o=>(o.t,o.p,y:Ground(o.p.x,o.p.z).y)).ToArray();
            int x0=West/3*2,z0=South/3*2;
            const int n=170;
            var heights=d.GetHeights(x0,z0,n,n);
            for (int j=0;j<n;j++)
            for (int i=0;i<n;i++)
            {
                float x=(i+x0)*1.5f,z=(j+z0)*1.5f;
                float h=heights[j,i]*d.size.y;
                h+=Terrace(x,z);
                // A cart or a four-post shelter needs a level patch across its
                // entire footprint. Keep the ramp on the approach to the court.
                void Pad(float cx,float cz,float rx,float rz,float skirt,float level)
                {
                    float dist=Max(Abs(x-cx)-rx,Abs(z-cz)-rz);
                    h=Lerp(h,level,Ease(skirt,0,dist));
                }
                Pad(1941,2371,6.5f,6,6,105.42f);
                Pad(1978,2384,5.5f,2.5f,5.2f,107.34f);
                Pad(1949,2325,2.5f,3.5f,4,103.89f);
                Pad(1916,2293,4.5f,4.5f,3.8f,103.89f);
                Pad(1918,2277,2.4f,2.4f,5.2f,106.52f);
                Pad(1897,2376,3.2f,3.4f,5.2f,106.95f);
                heights[j,i]=h/d.size.y;
            }
            d.SetHeights(x0,z0,heights);
            EditorUtility.SetDirty(d);
            terrain.Flush();
            foreach (var (t,p,y) in placed)
            {
                float delta=Ground(p.x,p.z).y-y;
                if (t.parent==town && t.GetComponent<MonoBehaviour>()) delta=Ground(p.x,p.z).y-p.y;
                if (Abs(delta)<.005f) continue;
                t.position+=delta*Vector3.up;
                if (PrefabUtility.IsPartOfPrefabInstance(t)) PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            // The loose block formerly sat in the centre of the loft ramp.
            var rock=roots.FirstOrDefault(t=>t.name=="Weathered shelf" &&
                Abs(t.position.x-2029.44f)<.2f && Abs(t.position.z-2343.3f)<.2f);
            if (rock) rock.position=Ground(2023,2342)-Vector3.up*.36f;
            Physics.SyncTransforms();
        }
    }
}
