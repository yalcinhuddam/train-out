Shader "TrainOut/ImpactCross"
{
    Properties { _Opacity ("Opacity", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent+40" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            half _Opacity;
            struct V { float4 pos:SV_POSITION; float2 p:TEXCOORD0; };
            V vert(float4 vertex:POSITION,float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=UnityObjectToClipPos(vertex);
                o.p=(uv-.5)*1.52;
                return o;
            }
            // Union of two diagonal moulded bars, with a continuous outer rim.
            float crossDistance(float2 p)
            {
                float2 q=abs(float2(p.x+p.y,p.x-p.y))*.707107;
                float2 d=float2(max(q.x,q.y),min(q.x,q.y))-float2(.425,.044);
                return length(max(d,0))+min(0,max(d.x,d.y))-.085;
            }
            half4 frag(V i):SV_Target
            {
                float2 p=i.p;
                float d=crossDistance(p);
                float aa=max(.001,fwidth(p.x));
                half rim=saturate(.5+(.084-d)/aa);
                half red=saturate(.5-d/aa);
                float shadow=max(0,crossDistance(p+float2(-.012,.055))-.072);
                half alpha=rim+(1-rim)*.38*exp2(-175*shadow*shadow);
                float2 slope=float2(crossDistance(p+float2(.002,0))-d,crossDistance(p+float2(0,.002))-d)*500;
                half top=saturate(.53+p.y);
                half light=saturate(dot(slope,float2(-.46,.88)));
                half3 enamel=lerp(half3(.77,.014,.008),half3(1,.105,.07),top);
                enamel+=.09*(1-smoothstep(-.072,0,d));
                enamel+=light*.53*exp2(-abs(d+.027)*70);
                enamel*=.78+.22*smoothstep(0,.035,-d);
                half3 white=lerp(half3(.77,.8,.83),half3(1,1,1),saturate((.085-d)*34+light));
                half3 color=lerp(white,enamel,red);
                return half4(lerp(half3(.12,.04,.035),color,rim/max(.001,alpha)),alpha*_Opacity);
            }
            ENDCG
        }
    }
}
