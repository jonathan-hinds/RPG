Shader "RPG Clone/Water/Surface"
{
    Properties
    {
        _Silk ("Flow noise", 2D) = "gray" {}
        _Eddy ("Impact", 2D) = "gray" {}
        _Shallows ("Shallows", Color) = (.29,.76,.70,1)
        _Deep ("Depth", Color) = (.045,.33,.40,1)
        _Sky ("Sky", Color) = (.65,.83,.86,1)
        _Foam ("Foam", Color) = (.92,.98,.98,1)
        _Bank ("Bank reflection", Color) = (.29,.76,.70,1)
        _Inland ("Highland palette", Range(0,1)) = 0
        _Waves ("Wave height", Range(0,0.18)) = .042
        _Flow ("Drift", Vector) = (.019,.014,0,0)
        [Toggle(_CASCADE)] _Cascade ("Waterfall", Float) = 0
        [Toggle(_IMPACT)] _Impact ("Impact foam", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _CASCADE
            #pragma shader_feature_local _IMPACT
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Silk); SAMPLER(sampler_Silk);
            TEXTURE2D(_Eddy); SAMPLER(sampler_Eddy);
            CBUFFER_START(UnityPerMaterial)
                float4 _Shallows, _Deep, _Sky, _Flow;
                float4 _Foam, _Bank;
                float _Waves, _Inland;
            CBUFFER_END
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float2 mask : TEXCOORD2;
                half fog : TEXCOORD3;
            };
            Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0, float2 mask : TEXCOORD1)
            {
                Varyings o;
                float t = _Time.y;
                #if _CASCADE
                    p.z += (.13*sin(uv.x*31+t*3-uv.y*7)+.075*sin(uv.x*66-t*2))*smoothstep(0,.18,uv.y);
                #else
                    p.y += _Waves*(sin(p.x*1.5+t*1.4+p.z*.72)+.6*sin(p.z*2.1-t*1.2))*saturate(mask.x);
                #endif
                o.world = TransformObjectToWorld(p);
                o.pos = TransformWorldToHClip(o.world);
                o.uv = uv;
                o.mask = mask;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Silk(float2 p) { return SAMPLE_TEXTURE2D(_Silk,sampler_Silk,p); }
            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                half3 color;
                half alpha;
                #if _CASCADE
                    float2 p = i.uv;
                    float2 warp = Silk(p*float2(.8,1.5)-float2(0,t*.33)).rg-.5;
                    p += warp*float2(.036,.09);
                    half4 a = Silk(p*float2(1.4,1.7)-float2(.012,t*.92));
                    half4 b = Silk(p*float2(2.2,2.4)-float2(-.015,t*1.48));
                    half edge = smoothstep(0,.09,min(p.x,1-p.x));
                    half foam = smoothstep(.48,.77,a.b*.69+b.b*.31+i.mask.x*.19+smoothstep(.72,1,p.y)*.21);
                    color = lerp(lerp(_Deep.rgb,_Shallows.rgb,b.a),_Foam.rgb,foam);
                    alpha = edge*saturate(.15+a.a*.74+foam*.6)*(1-smoothstep(.938,.986,i.uv.y));
                    // Fade in beneath the Highland rock shelf to hide the upstream mesh edge.
                    alpha *= lerp(1, smoothstep(.18,.225,i.uv.y), _Inland);
                #else
                    float2 uv = i.world.xz * float2(.077,.155);
                    float2 drift = _Flow.xy*t;
                    half2 n = Silk(uv+drift).rg - .5;
                    half2 wave = Silk(uv.yx*1.62-drift+n*.077).gr-.5;
                    float3 N = normalize(float3(n.x+wave.x,5,n.y+wave.y));
                    float3 V = GetWorldSpaceNormalizeViewDir(i.world);
                    half rim = pow(1-saturate(abs(dot(V,N))),3);
                    half depth = smoothstep(0,5,i.mask.x+wave.x*.27);
                    // Echo the ochre shore in the first metre, keeping deeper water cool.
                    half bank = _Inland * (1-smoothstep(.1,2.4,i.mask.x+.24*n.y));
                    color = lerp(lerp(_Shallows.rgb,_Bank.rgb,bank),_Deep.rgb,depth);
                    color = lerp(color,_Sky.rgb,saturate(.025+rim*lerp(.57,.40,_Inland)+wave.x*.073));
                    half streak = Silk(uv.yx*float2(.66,.29)+drift+n*.045).b;
                    half glints = smoothstep(.67,.96,n.y+wave.x*.42+streak*.54);
                    color += lerp(half3(.01,.065,.051),half3(.012,.018,.013),_Inland)*streak;
                    half shore = 1-smoothstep(.02,.43,i.mask.x+.24*wave.x+.22*n.y);
                    half foam = glints*lerp(.55,.32,_Inland)
                        + shore*saturate(.48+n.x+wave.y)*lerp(1,.19,_Inland);
                    alpha = lerp(.25,.82+.075*_Inland,depth)+rim*.21;
                    #if _IMPACT
                        half4 flow = SAMPLE_TEXTURE2D(_Eddy,sampler_Eddy,saturate(i.uv));
                        float2 axis = (flow.rg-.5)*.6;
                        float f = frac(t*.6);
                        float g = frac(f+.5);
                        float2 q = i.uv*2+n*.08;
                        half bubbles = lerp(Silk(q-axis*f).g,Silk(q-axis*g).g,abs(2*f-1));
                        half ring = sin(length(i.uv-.5)*62-t*5+n.y*2);
                        half basin = 1-smoothstep(.36,.50,length(i.uv-.5));
                        foam += smoothstep(.26,.87,bubbles+.27*ring+.39*flow.a)*flow.a*basin*1.37;
                    #endif
                    color = lerp(color,_Foam.rgb,saturate(foam));
                    alpha = saturate(alpha+foam);
                #endif
                half light = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
                color *= lerp(1,lerp(.67,1,light),_Inland);
                return half4(MixFog(color,i.fog),alpha);
            }
            ENDHLSL
        }
    }
}
