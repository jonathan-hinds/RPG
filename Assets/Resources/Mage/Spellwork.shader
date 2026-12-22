Shader "RPGClone/Mage/Spellwork"
{
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 position:SV_POSITION; float4 color:COLOR; float3 world:TEXCOORD0; float2 uv:TEXCOORD1; };
            Varyings Vert(float3 vertex:POSITION,float4 color:COLOR,float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.world=TransformObjectToWorld(vertex);
                o.position=TransformWorldToHClip(o.world);
                o.color=color;
                o.uv=uv;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float3 col=i.color.rgb;
                float opacity=.48;
                if(i.uv.y < -5.5)
                {
                    float3 n=normalize(cross(ddx(i.world),ddy(i.world)));
                    float3 eye=GetWorldSpaceNormalizeViewDir(i.world);
                    float3 sun=float3(.48,.8,-.35);
                    float fres=pow(1-saturate(abs(dot(n,eye))),3);
                    float bevel=saturate(i.uv.x);
                    float3 p=i.world;
                    if(i.uv.y < -8.5) // rolling water, deep at the heel and aerated at the crest
                    {
                        float3 uvw=p*float3(9,17,11)+_Time.y*float3(3,-6,2);
                        float3 chop=sin(uvw+sin(uvw.zxy*.81))+cos(uvw.zxy*2.1+uvw.yzx);
                        float3 wet=normalize(col*2-1+chop*.16);
                        float sheen=pow(1-saturate(abs(dot(wet,eye))),2);
                        float glint=pow(saturate(abs(dot(wet,normalize(eye+sun)))),23);
                        float foam=smoothstep(.77,1,bevel+.11*chop.y);
                        float lace=exp2(-abs(chop.x+.38*chop.y)*11);
                        float3 water=lerp(float3(.001,.057,.21),float3(.008,.43,.75),bevel*bevel);
                        water*=.41+.57*abs(dot(wet,sun))+.16*chop.z;
                        water+=float3(.14,.89,1.16)*(.51*sheen+.28*lace)+float3(.84,1.26,1.51)*(glint+.66*foam);
                        return half4(water,.43+.21*foam)*i.color.a*smoothstep(0,.33,bevel);
                    }
                    if(i.uv.y < -7.5) // translucent leaf with a warm vein
                    {
                        float vein=exp2(-abs(bevel-.5)*14);
                        float edge=pow(abs(bevel*2-1),6);
                        float3 leaf=col*(.41+.57*abs(dot(n,sun))+.46*fres);
                        leaf+=float3(.67,1.07,.54)*(vein*.51+edge*.34);
                        return half4(leaf,.55)*i.color.a;
                    }
                    if(i.uv.y < -6.5)
                    {
                        float glint=pow(saturate(abs(dot(n,normalize(eye+sun)))),19);
                        float vein=abs(sin(dot(p,float3(7,12,8))+sin(22*p.y+9*p.z)+sin(31*p.x)*.28));
                        float edge=exp2(-vein*21);
                        float refraction=.26+.44*abs(n.x)+.41*abs(n.z)+.12*vein;
                        float3 ice=lerp(float3(.009,.06,.22),col,bevel)*refraction;
                        ice+=float3(.44,1.12,1.39)*(fres*.69+pow(bevel,6)*.92+edge*.42);
                        return half4(ice+float3(.51,.77,1)*glint*(.49+.37*vein),.87)*i.color.a;
                    }
                    float grain=sin(dot(p,float3(63,72,34)))*cos(dot(p,float3(33,-51,65)));
                    float strata=.5+.5*sin(32*p.y+sin(7*p.x)+3*p.z+.51*grain);
                    float lit=.26+.78*abs(dot(n,sun));
                    float3 rock=col*lit*(.42+.36*strata+.31*bevel+.15*grain);
                    rock+=float3(.68,.078,.005)*pow(1-bevel,7)*(.72+.28*grain);
                    return half4(rock,.98)*i.color.a;
                }
                if(i.uv.y < -3.5)
                {
                    float3 n=normalize(cross(ddx(i.world),ddy(i.world)));
                    float3 eye=GetWorldSpaceNormalizeViewDir(i.world);
                    float3 sun=float3(.44,.82,-.36);
                    float highlight=pow(saturate(abs(dot(n,normalize(eye+sun)))),16);
                    float rim=pow(1-saturate(abs(dot(n,eye))),3);
                    float light=abs(dot(n,sun));
                    if(i.uv.y < -4.5)
                        col=col*(.12+light*.87+rim*.42)+highlight*2.4;
                    else
                        col=col*(.23+.37*light+.92*rim)+float3(.91,.31,.27)*highlight;
                    return half4(col,.96)*i.color.a;
                }
                if(i.uv.y < -2.5)
                {
                    float3 n=normalize(cross(ddx(i.world),ddy(i.world)));
                    float diffuse=.24+.66*abs(dot(n,float3(.4,.86,-.31)));
                    return half4(col*diffuse+float3(.097,.066,.04)*i.uv.x,.98)*i.color.a;
                }
                if(i.uv.y < -.5)
                {
                    float v=-1-i.uv.y;
                    float u=i.uv.x;
                    float striae=sin(73*v+u*13)+.55*sin(181*v-u*7);
                    float light=exp2(-v*26)+.7*exp2(-abs(v-.112)*110);
                    float wear=saturate(1.4-v*(1+.48*sin(12*u)+.42*striae));
                    return half4(col*(.71+light+.23*striae),.6)*i.color.a*wear;
                }
                if (i.uv.y>1.5)
                {
                    float v=i.uv.x, u=abs(i.uv.y-2.5)*2;
                    float t=i.color.x;
                    float3 n=normalize(cross(ddx(i.world),ddy(i.world)));
                    float rim=1-abs(dot(n,GetWorldSpaceNormalizeViewDir(i.world)));
                    float filigree=abs(abs(v-.66)+u*.20-.145);
                    float band=exp2(-abs(v-t*.84+u*.13)*18);
                    float lineGlow=exp2(-filigree*141)+exp2(-abs(u-.87)*83);
                    col=lerp(float3(.035,.013,.19),float3(.018,.21,.62),u);
                    col+=float3(.075,.63,1.62)*(pow(u,6)+rim*rim+.41*band);
                    col+=float3(1.46,.67,.185)*lineGlow;
                    opacity=.56+.34*rim;
                    return half4(col,opacity)*i.color.a*saturate(.3+rim+u*.36);
                }
                if(i.uv.y>.5)
                {
                    float3 n=normalize(cross(ddx(i.world),ddy(i.world)));
                    float3 v=GetWorldSpaceNormalizeViewDir(i.world);
                    float rim=pow(1-saturate(abs(dot(n,v))),3);
                    float glint=pow(saturate(abs(dot(n,normalize(v+float3(.45,.8,-.4))))),24);
                    float band=frac(i.uv.x*4.5+dot(i.world,float3(1,1.6,1))*.85);
                    float light=.068+.51*abs(n.x)+.19*abs(n.y)+.26*band+rim;
                    light*=.52+.75*i.uv.x;
                    col=col*light+float3(.55,1.15,1.7)*(glint+rim*.37+smoothstep(.78,1,i.uv.x));
                    opacity=.9;
                }
                return half4(col,opacity)*i.color.a;
            }
            ENDHLSL
        }
    }
}
