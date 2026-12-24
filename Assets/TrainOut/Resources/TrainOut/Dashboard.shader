Shader "TrainOut/Dashboard"
{
    Properties
    {
        _Break ("Heart split",Float) = 0
        _Night ("Night",Float) = 0
        _Paint ("Paint", Color) = (1,1,1,1)
        [Enum(Floor,0,Level,1,Heart,2,Gear,3)] _Icon ("Icon", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            half4 _Paint;
            float _Icon, _Break, _Night;
            struct V {float4 pos:SV_POSITION; float2 p:TEXCOORD0;};
            V vert(float4 vertex:POSITION, float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=UnityObjectToClipPos(vertex);
                o.p=uv;
                return o;
            }

            // Distances in dashboard units. Position and hit tests use the
            // same frame even when zooming or moving the game camera.
            float outline(float2 p)
            {
                if(_Icon==1)
                {
                    float2 d=abs(p)-float2(32,13);
                    return length(max(0,d))+min(max(d.x,d.y),0)-20;
                }
                if(_Icon==2)
                {
                    p.x=sqrt(p.x*p.x+3);
                    p.y-=2;
                    float2 q=p-float2(13,8);
                    return q.x+q.y>0 ? length(q)-15 : (q.x-q.y)*.707107-15;
                }
                float radius=length(p);
                float tooth=cos(8*atan2(p.y,p.x+.0001));
                return max(12-radius,radius-28-3.8*tanh(1.75*tooth));
            }

            half4 frag(V i):SV_Target
            {
                float2 p=i.p;
                if(_Icon==0)
                {
                    // A cool lavender surround with a warm, diffuse pool of light
                    // under the toys. This stays fixed during a pan or pinch.
                    float2 q=p*float2(.78,1.06)+float2(.02,.04);
                    half edge=saturate(1-exp2(-1.94*dot(q,q)));
                    half3 paper=lerp(half3(.952,.956,.996),half3(.903,.921,.989),edge);
                    if(_Night>0)
                        paper=lerp(half3(.29,.278,.282),half3(.167,.162,.174),edge);
                    // One level of screen-space dithering avoids visible gradient rings.
                    float grain=frac(52.982*frac(dot(i.pos.xy,float2(.06711056,.00583715))));
                    return half4(paper+(grain-.5)*.004,1);
                }
                float aa=max(.01,abs(ddx(p.x)));
                float fade=1;
                if(_Icon==2 && _Break>0)
                {
                    p.y+=26*_Break*_Break-6*sin(3.14159*_Break);
                    float crack=4*abs(frac(p.y/21+.5)*2-1)-2;
                    float gap=14*smoothstep(0,.8,_Break);
                    fade=(1-smoothstep(.52,1,_Break))*smoothstep(gap-aa,gap+aa,abs(p.x-crack));
                    p.x-=sign(p.x-crack)*gap;
                }
                float d=outline(p);
                float depth=_Icon==1 ? 6 : 2.7;
                float base=outline(p+float2(0,depth));
                float drop=outline(p+float2(-1,depth+5));
                half shadow=.15*exp2(-.012*pow(max(0,drop),2))+.11*exp2(-.36*max(0,base));
                shadow*=smoothstep(-.1,.75,.63-p.y/62);
                float edge=saturate(.5-min(d,base)/aa);
                float alpha=edge+(1-edge)*shadow;
                if(edge==0) return half4(.08,.115,.19,shadow*fade);

                float bevel=_Icon==1 ? 10 : _Icon==2 ? 13 : 6.8;
                float2 slope=float2(outline(p+float2(1,0))-d,outline(p+float2(0,1))-d);
                float t=saturate(1+d/bevel);
                float3 normal=normalize(float3(slope*t,max(.06,sqrt(saturate(1-t*t)))));
                float highlight=saturate(dot(normal,normalize(float3(-.38,.59,.71))));
                float glint=pow(highlight,14)*.22+pow(highlight,54)*.48;
                float top=saturate(.48+p.y*.014);
                half3 col=_Paint.rgb;
                if(_Icon==1)
                {
                    col=lerp(half3(.015,.47,.83),half3(.14,.71,1),top);
                    col*=.85+.15*smoothstep(.45,1,top);
                    col+=half3(.05,.14,.15)*exp2(-abs(d+6)*.48)*top;
                    col*=.7+.30*smoothstep(0,3,-d);
                }
                else if(_Icon==2)
                {
                    col*=.93+.13*top;
                    col+=half3(.09,.14,.12)*top*top;
                    glint+=.16*pow(saturate(normal.y),3);
                }
                else col*=.82+.27*top;
                col*=1+.13*normal.y-.06*normal.x-.13*t*t;
                col=lerp(col,half3(1,1,1),saturate(glint));
                half3 wall=_Paint.rgb*lerp(.43,.80,saturate(-base/depth));
                col=lerp(col,wall,saturate(.5+d/aa));
                return half4(lerp(half3(.08,.115,.19),col,edge/max(.001,alpha)),alpha*fade);
            }
            ENDCG
        }
    }
}
