Shader "TrainOut/Portal particles"
{
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Cull Off ZWrite Off
            Blend One One
            ColorMask RGB
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Clock, _Flow, _Glow;
            struct V { float4 pos:SV_POSITION; half2 uv:TEXCOORD0; half3 light:COLOR0; };

            V vert(float4 vertex:POSITION, float4 seed:TEXCOORD0)
            {
                V o;
                float id=seed.w;
                float speed=frac(id*.73827+.35);
                float size=frac(id*.2937+.23);
                float age=frac(seed.z+_Clock*(.59+speed*.58));
                // Travel inward at the entrance, outward on the other side.
                float nearSide=_Flow>0 ? 1-age : age;
                float radius=.13+.86*nearSide;
                float angle=id*1.738+age*(3.2+speed*2.6);
                float s,c;
                sincos(angle,s,c);
                float2 centre=float2(.176*c,.401*s)*radius;
                centre.x+=lerp(.064,-.048,nearSide);
                // A few sparks escape the mouth while the rest recede down the bore.
                if(id<10) centre.x-=nearSide*nearSide*(.29+.12*_Glow);
                float2 tangent=normalize(float2(-.44*s,c));
                float scale=(.029+.047*size*size)*(.53+.73*nearSide)*(1+.19*_Glow);
                float2 offset=tangent*seed.x*(1+.84*speed)+float2(-tangent.y,tangent.x)*seed.y;
                vertex.xz+=centre+offset*scale;
                float3 world=mul(unity_ObjectToWorld,vertex).xyz;
                float3 ray=UNITY_MATRIX_V[2].xyz;
                float height=.241+.048*nearSide;
                world+=ray*((height-world.y)/ray.y);
                o.pos=mul(UNITY_MATRIX_VP,float4(world,1));
                o.uv=seed.xy;
                half fade=smoothstep(0,.15,age)*(1-smoothstep(.77,1,age));
                half3 tint=lerp(half3(.36,.65,1),half3(1,.33,.73),frac(id*.374));
                o.light=tint*fade*(.48+.69*nearSide+.27*_Glow);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half d=dot(i.uv,i.uv);
                half core=saturate(1-6*d);
                half halo=saturate(1-d);
                return half4(i.light*(1.62*core*core+.27*halo*halo*halo),0);
            }
            ENDCG
        }
    }
}
