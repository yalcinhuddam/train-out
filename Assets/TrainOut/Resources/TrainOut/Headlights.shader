Shader "TrainOut/Headlights"
{
    Properties { _Intensity ("Lamp brightness",Range(0,1)) = 0.9 }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _Intensity;
            struct V { float4 pos:SV_POSITION; float4 lamp:TEXCOORD0; };
            V vert(float4 vertex:POSITION,float4 lamp:TEXCOORD0)
            {
                V o;
                o.pos=UnityObjectToClipPos(vertex);
                o.lamp=lamp;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half2 p=i.lamp.xy;
                half power=_Intensity*(1-smoothstep(-.15,0,i.lamp.z));
                if(i.lamp.w>.5)
                {
                    half r=dot(p,p);
                    half core=1-smoothstep(.06,.14,r);
                    half glow=exp2(-8*r);
                    return half4(half3(1,.96,.72)*core+half3(.36,.19,.04)*glow,core)*power;
                }
                // Broad, feathered spill with a warmer edge and a narrow centre.
                half x=p.x*1.15+.91;
                half spread=.27+.46*saturate(x+.1);
                half y=p.y/spread;
                half beam=exp2(-1.95*y*y-1.05*x*x);
                beam*=smoothstep(-.24,.07,x)*(1-smoothstep(.70,1,abs(p.y)));
                beam*=1-smoothstep(1.5,2.06,x);
                return half4(half3(.91,.53,.13)*beam+.18*beam*beam,.52*beam)*power;
            }
            ENDCG
        }
    }
}
