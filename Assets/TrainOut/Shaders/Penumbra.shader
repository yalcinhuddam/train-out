Shader "TrainOut/Contact"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ TRAIN_ENTRY
            #include "UnityCG.cginc"
            float4 _TunnelPlane;
            struct V { float4 pos:SV_POSITION; float4 data:TEXCOORD0; float depth:TEXCOORD1; };
            V vert(float4 vertex:POSITION, float4 texcoord:TEXCOORD0)
            {
                V o;
                o.pos=UnityObjectToClipPos(vertex);
                o.depth=dot(_TunnelPlane,mul(unity_ObjectToWorld,vertex));
                o.data=texcoord;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half2 v=abs(i.data.xy);
                half2 q=v*v;
                half d2=lerp(q.x+q.y,length(q),i.data.w);
                half a=saturate(1-d2);
                #if defined(TRAIN_ENTRY)
                a*=1-smoothstep(-.95,-.36,i.depth);
                #endif
                return half4(.119,.073,.085,a*a*i.data.z);
            }
            ENDCG
        }
    }
}
