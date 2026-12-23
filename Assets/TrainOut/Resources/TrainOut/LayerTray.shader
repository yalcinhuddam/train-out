Shader "TrainOut/LayerTray"
{
    Properties
    {
        _HalfSize ("Tray half extents in rim widths", Vector) = (30,30,0,0)
        _Upper ("Blue upper deck", Float) = 0
        _Slide ("Separation", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-100" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float2 _HalfSize;
            float _Upper, _Slide;
            struct ScreenPoint { float4 vertex:SV_POSITION; float2 local:TEXCOORD0; };
            ScreenPoint vert(float4 vertex:POSITION, float2 uv:TEXCOORD0)
            {
                ScreenPoint o;
                o.vertex=UnityObjectToClipPos(vertex);
                o.local=uv;
                return o;
            }

            // Keep the outside corners fixed while the two rounded leading
            // edges travel outwards. Distances never scale with panel width.
            float outline(float2 p,float wall,float gap,float split)
            {
                p.x=abs(p.x);
                float halfWidth=(_HalfSize.x-gap)*.5;
                float radius=min(4.35,halfWidth);
                float2 extent=float2(halfWidth,_HalfSize.y+wall*.5);
                p.y+=wall*.5;
                float x=p.x-(gap+halfWidth);
                if(x<0) radius=min(radius,1.32*split);
                float2 d=float2(x<0 ? -x-lerp(3,0,split) : x,abs(p.y))-extent+radius;
                return min(max(d.x,d.y),0)+length(max(d,0))-radius;
            }

            half4 frag(ScreenPoint i):SV_Target
            {
                float2 p=i.local;
                float aa=max(.003,abs(ddx(p.x)));
                float gap=_Slide*_HalfSize.x;
                float split=smoothstep(0,.55,gap);
                float wall=lerp(1.68,1.03,_Upper);
                float d=outline(p,0,gap,split);
                float base=outline(p,wall,gap,split);
                float drop=outline(p-float2(.11,-.84),wall,gap,split);
                float edge=saturate(.5-base/aa);
                float shadow=.19*exp2(-1.6*max(drop,0))+.12*exp2(-3*max(base,0));
                shadow*=lerp(1,.58,_Upper*smoothstep(_HalfSize.x-4,_HalfSize.x,abs(p.x)));

                // Sculpted lip, inset white playing surface and a darker skirt.
                half3 paint=lerp(half3(.31,.96,.815),half3(.33,.74,1),_Upper);
                float crown=saturate(1-abs(d+.43)*1.95);
                float light=saturate(.55+ddy(d)*(.45/aa)*_ProjectionParams.x);
                half3 rim=paint*(.90+.13*crown);
                rim=lerp(rim,half3(.99,1,1),(.12+.29*light)*crown*crown);
                float groove=1-smoothstep(.0,.28,abs(d+1.01));
                rim*=1-.19*groove;
                half shade=exp2(-2.30*max(-d-1,0));
                half3 surface=half3(1,1,1)-shade*half3(.115,.105,.092);
                float seam=1-smoothstep(.025,.065+aa*.55,abs(p.x));
                surface-=_Upper*(1-split)*seam*half3(.19,.16,.13);
                half3 face=lerp(surface,rim,saturate(.5+(d+1.015)/aa));
                half3 skirt=paint*(.74+.15*smoothstep(0,wall,d));
                skirt*=.78+.22*smoothstep(0,.18,-base);
                half3 color=lerp(face,skirt,saturate(.5+d/aa));
                float alpha=edge+shadow*(1-edge);
                color=lerp(half3(.15,.105,.10),color,edge/max(.001,alpha));
                return half4(color,alpha*(1-smoothstep(_HalfSize.x-1.25,_HalfSize.x,gap)));
            }
            ENDCG
        }
    }
}
