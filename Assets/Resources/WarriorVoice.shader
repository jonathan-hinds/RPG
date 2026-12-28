Shader "RPGClone/Warrior/Voice"
{
    SubShader
    {
        Tags { "Queue"="Transparent+15" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off Cull Back ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings
            {
                float4 pos:SV_POSITION;
                float3 local:TEXCOORD0;
                float3 world:TEXCOORD1;
                half3 tint:COLOR;
            };
            Varyings Vert(float3 vertex:POSITION, half4 color:COLOR)
            {
                Varyings o;
                o.local=vertex;
                o.world=TransformObjectToWorld(vertex);
                o.pos=TransformWorldToHClip(o.world);
                o.tint=color.rgb;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float3 n=normalize(cross(ddy(i.world),ddx(i.world)));
                float3 light=normalize(float3(-.43,.81,-.32));
                float3 view=GetWorldSpaceNormalizeViewDir(i.world);
                float bevel=1-abs(dot(view,n));
                float shine=saturate(abs(dot(n,light)));
                float streak=exp2(-40*abs(i.local.y-.47*i.local.x-.74));
                float3 red=i.tint*(.81+.25*i.local.y+streak*.19);
                float edge=saturate((-i.local.z-.019)*73);
                red+=edge*float3(1.4,.32,.21)*(shine*bevel*1.9+.38*streak);
                return half4(red,1);
            }
            ENDHLSL
        }
    }
}
