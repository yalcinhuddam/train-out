Shader "TrainOut/Pedal glow"
{
    SubShader
    {
        Tags { "Queue"="Transparent+3" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _Energy;
            struct V { float4 pos:SV_POSITION; float4 shape:TEXCOORD0; };
            V vert(float4 vertex:POSITION, float4 shape:TEXCOORD0)
            {
                V o;
                o.pos=UnityObjectToClipPos(vertex);
                o.shape=shape;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                // Signed distance to a round bead or to the depressed tread.
                float2 q=abs(i.shape.xy)-i.shape.zw;
                float d=length(max(q,0))+min(max(q.x,q.y),0)-.084;
                if(i.shape.z>0) d=abs(d)-.011;
                half halo=saturate(1-max(d,0)*5.0);
                half core=1-smoothstep(0,.022,d);
                half edge=1-smoothstep(-.027,-.002,d);
                half intensity=saturate(.65*halo*halo+core)*_Energy;
                return half4(lerp(half3(.02,.88,1),half3(.94,1,1),edge)*intensity,intensity*.85);
            }
            ENDCG
        }
    }
}
