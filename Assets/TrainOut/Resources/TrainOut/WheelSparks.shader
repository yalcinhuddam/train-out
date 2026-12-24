Shader "TrainOut/Wheel sparks"
{
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _Age;
            struct V {float4 pos:SV_POSITION; half2 p:TEXCOORD0;};
            V vert(float4 vertex:POSITION,float2 uv:TEXCOORD0)
            {
                V o;
                o.p=uv*half2(.41,.39)-half2(.07,.14);
                o.pos=UnityObjectToClipPos(vertex);
                return o;
            }
            half fleck(half2 p,half2 drift,half t,half size)
            {
                p-=drift*t;
                half2 axis=normalize(drift);
                half2 q=half2(dot(p,axis),dot(p,half2(-axis.y,axis.x)));
                q*=half2(14,29)/size;
                half d=dot(q,q);
                return saturate(1-d)+.25*saturate(1-d*.25);
            }
            half4 frag(V i):SV_Target
            {
                half t=.10+.90*_Age;
                half2 p=i.p;
                p.y+=.085*t*t;
                half light=fleck(p,half2(.24,.11),t,1)
                    +fleck(p,half2(.11,.19),t,.76)
                    +fleck(p,half2(.15,-.04),t,.59);
                light=min(light,1.2);
                half fade=1-smoothstep(.22,1,t);
                half3 tint=lerp(half3(1,.40,.035),half3(1,.93,.50),saturate(light*(1-t)));
                return half4(tint*light,saturate(light))*fade;
            }
            ENDCG
        }
    }
}
