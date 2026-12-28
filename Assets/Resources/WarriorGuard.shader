Shader "RPGClone/Warrior/Guard"
{
    Properties { _Field("Turbulence", 3D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-16" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
        Pass
        {
            Cull Back ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE3D(_Field);
            SAMPLER(sampler_Field);
            CBUFFER_START(UnityPerMaterial)
                float4 _Feet;
                float4 _Phase; // time, mode (0 returning wave, 1 tower, 2 ram), formation, impact
            CBUFFER_END
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 p : TEXCOORD2;
                float metal : TEXCOORD3;
                float temper : TEXCOORD4;
                float wall : TEXCOORD5;
            };
            Varyings Vert(float3 vertex:POSITION, float3 normal:NORMAL, float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.p = vertex;
                o.temper = 0;
                o.wall = 1;
                if (_Phase.y > 2.5)
                {
                    // The upper silhouette slips sideways and catches up with the rig.
                    float3 world = TransformObjectToWorld(vertex);
                    float h = (world.y-_Feet.y)*_Feet.w;
                    float3 drift = mul((float3x3)UNITY_MATRIX_I_V,float3(1,0,0));
                    float sway = _Phase.w*(.75+.25*sin(h*17-_Phase.x*11));
                    o.normal = TransformObjectToWorldNormal(normal);
                    o.world = world;
                    o.pos = TransformWorldToHClip(world+drift*sway*smoothstep(.35,.96,h)/_Feet.w
                        +o.normal*.012+GetWorldSpaceNormalizeViewDir(world)*.012);
                    o.metal = 0;
                    return o;
                }
                if (_Phase.y > 1.5 && _Phase.y < 2.5)
                {
                    // Twelve individually timed metal wedges swing in edge-first,
                    // then the same pieces fly apart. Transform about each plate's center.
                    bool boss = uv.y < 0;
                    float seed = frac(uv.y*.618034+.28);
                    float a = (uv.y+.5)*.5235988;
                    float3 axis = float3(cos(a),sin(a),0);
                    float3 hinge = float3(-axis.y,axis.x,0);
                    float3 center = boss ? 0 : .31*axis;
                    float start = boss ? 0 : .026+.108*seed;
                    float u = saturate((_Phase.x-start)/(boss ? .127 : .185));
                    float open = 1-smoothstep(0,1,u);
                    float split = saturate(_Phase.w*(.89+.29*seed));
                    float size = smoothstep(0,.46,u)*(1-smoothstep(.05,1,split));
                    float pitch = (seed>.5 ? 1 : -1)*(open*1.5+split*5.7);
                    float s,c; sincos(pitch,s,c);
                    float3 q = (vertex-center)*size;
                    q = q*c+cross(hinge,q)*s+hinge*dot(hinge,q)*(1-c);
                    normal = normal*c+cross(hinge,normal)*s+hinge*dot(hinge,normal)*(1-c);
                    vertex = q+center;
                    if (!boss)
                    {
                        vertex += axis*(open*(.22+.18*seed)+split*(.95+.41*seed));
                        vertex += hinge*(open*.24-split*.26);
                        vertex.y -= .64*split*split;
                    }
                    vertex.z += (boss ? .26 : -.36+.55*seed)*open + split*(seed-.35);
                    o.wall = open+split;
                    o.temper = open*.74+exp2(-abs(u-.86)*19)*.32+split*.55;
                }
                o.normal = TransformObjectToWorldNormal(normal);
                o.world = TransformObjectToWorld(vertex);
                float3 offset = o.normal*.006 + GetWorldSpaceNormalizeViewDir(o.world)*.018;
                o.pos = TransformWorldToHClip(o.world + (_Phase.y < .5 ? offset : 0));
                o.metal = uv.x;
                return o;
            }
            float3 Noise(float3 p) { return SAMPLE_TEXTURE3D_LOD(_Field,sampler_Field,p,0).rgb-.5; }
            half4 Frag(Varyings i):SV_Target
            {
                bool ram = _Phase.y > 1.5;
                if (i.metal > 3.5) clip(i.wall-.008);
                float t = _Phase.x;
                float3 n = normalize(i.normal);
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                float fresnel = pow(1-saturate(dot(n,v)),2);
                if (_Phase.y>2.5)
                {
                    float3 local = (i.world-_Feet.xyz)*_Feet.w;
                    float3 curl = Noise(local*.27-float3(0,t*.14,0));
                    float grain = Noise(local*.63+curl*.046-float3(0,t*.23,0)).x;
                    float intensity = saturate(.54+curl.y*.5+grain*.39+.22*sin(18*local.y-t*13));
                    float mask = smoothstep(.11,1,local.y+.24*intensity);
                    float rim = pow(1-saturate(dot(v,n)),1.18);
                    float3 red = lerp(float3(.17,.001,.007),float3(3.5,.089,.008),rim*intensity);
                    return half4(red, saturate((.19+rim*.71)*mask*_Phase.z));
                }
                float3 mint = float3(.12,2.1,1.63);
                if (_Phase.y < .5)
                {
                    float3 q = (i.world-_Feet.xyz)*_Feet.w;
                    float h = q.y - (t-.72)*1.64 + .11*Noise(q*.6-t*.2).r;
                    float seam = exp2(-22*abs(h));
                    float wake = smoothstep(-.52,0,h)*(1-smoothstep(.01,.12,h));
                    return half4(mint*(.34+fresnel+seam)+seam, wake*(.27+.57*fresnel+.16*seam));
                }
                float3 p = i.p;
                float3 a = Noise(p*.41);
                float3 b = Noise(p*float3(2,7,3)+.06*a);
                float h = (i.world.y-_Feet.y)*_Feet.w;
                float d = ram ? .25 : _Phase.z*1.48-.68-p.y;
                if (!ram) d = min(d,h);
                d += .12*a.g+.045*b.r;
                clip(d);
                float3 accent = ram ? float3(3.3,.58,.063) : mint;
                float3 m = i.metal < .5 ? float3(.028,.065,.114) :
                    i.metal < 1.5 ? float3(.42,.52,.63) : float3(.77,.34,.072);
                float3 r = reflect(-v,normalize(n+.064*b+.048*a));
                float reflection = .19+.39*saturate(.5+.5*r.y)+.27*saturate(n.y);
                float glint = pow(saturate(1-abs(r.y-.42+.23*r.x)),9)
                            + .84*exp2(-22*abs(p.y+.6*p.x+.79-t*(ram ? 2.85 : 2.1)));
                float edge = ram ? 0 : exp2(-31*d);
                if(ram && i.metal<.5) glint*=.52;
                float3 c = m*(reflection+glint*1.52+.24*a.r+.17*b.r)+glint*.19;
                if (ram && i.metal<.5)
                {
                    float radial=length(p.xy);
                    float face=abs(p.x)+abs(p.y)*.55;
                    float chevron=1-smoothstep(.002,.012,abs(face-.194));
                    float inlay=chevron*smoothstep(.16,.18,radial)*(1-smoothstep(.33,.35,radial));
                    c=lerp(c,float3(1,.46,.13)*(.53+glint),inlay);
                }
                if(i.metal>2.5 && i.metal<3.5) c = accent*(.5+.21*n.x+.12*b.g+glint*.55);
                float light = ram ? _Phase.z + i.temper*(.3+fresnel+.38*a.g) : _Phase.w;
                c += accent*(edge+fresnel*(ram ? .076 : .17)+light*.8)+edge*.45;
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
