Shader "TrainOut/StationUI"
{
    Properties
    {
        _MainTex ("Station art", 2D) = "white" {}
        _FontTex ("Lettering", 2D) = "white" {}
        _Portrait ("Locomotive", 2D) = "black" {}
        _Hand ("Tap glove", 2D) = "white" {}
        _Lessons ("Feature illustration", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZTest Always ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _FontTex, _Portrait, _Hand, _Lessons;
            struct V
            {
                float4 pos:SV_POSITION;
                float4 uv:TEXCOORD0;
                float4 shape:TEXCOORD1;
                half4 tint:COLOR;
            };
            V vert(float4 vertex:POSITION,float4 uv:TEXCOORD0,float4 shape:TEXCOORD1,half4 tint:COLOR)
            {
                V o;
                o.pos=UnityObjectToClipPos(vertex);
                o.uv=uv;
                o.shape=shape;
                o.tint=tint;
                return o;
            }
            float box(float2 p,float2 size,float r)
            {
                float2 d=abs(p)-size+r;
                return length(max(0,d))+min(max(d.x,d.y),0)-r;
            }
            half4 frag(V i):SV_Target
            {
                float2 q=i.uv.xy, tex=i.uv.zw, size=i.shape.xy, p=q*size;
                float r=i.shape.z, mode=round(i.shape.w);
                half4 c=i.tint;
                // Mode values correspond to StationUI.Face.
                if(mode==1 || mode==2 || mode==3 || mode==4 || mode==11)
                {
                    half3 art=tex2D(_MainTex,tex).rgb;
                    c.rgb*=art;
                    if(mode==2) // raised station sign with two bolt tabs
                    {
                        p.y-=9*q.x*q.x-4;
                        float edge=min(box(p,size-float2(17,5),19),box(p,size-float2(1,18),21));
                        c.a*=saturate(.5-edge);
                        return c;
                    }
                    if(mode==11)
                    {
                        // A four-point glint, without the static sunbeams around it.
                        float2 star=abs(q);
                        c.a*=smoothstep(.4,.7,art.r-art.b)*
                            (1-smoothstep(.96,1.12,star.x+star.y+2.3*star.x*star.y));
                    }
                    if(mode==3) c.a*=smoothstep(.07,.32,art.r-art.b);
                    if(mode==4) c.a*=1-smoothstep(.72,.94,art.r);
                }
                else if(mode==5) { c.a*=tex2D(_FontTex,tex).a; return c; }
                else if(mode==6) return c*tex2D(_Portrait,tex);
                else if(mode==15) c*=tex2D(_Lessons,tex);
                else if(mode==13) return c*tex2D(_Hand,tex);
                else if(mode==14) c.a*=smoothstep(10,11,length(p-float2(6,-5)));
                else if(mode==7) // soft shadow
                {
                    float d=max(0,box(p,size-2*r,min(size.y-2*r,30)));
                    c.a*=exp2(-d*d/(r*r));
                    return c;
                }
                else if(mode==8) // rotating sun
                {
                    float a=atan2(q.y,q.x+.00001);
                    float rays=smoothstep(-.04,.04,sin(22*a));
                    c.a*=saturate(1-dot(q,q))*(.28+.61*rays);
                    return c;
                }
                else if(mode==9)
                {
                    c.a*=smoothstep(0,1,r-abs(length(p)-size.x+r+1));
                    return c;
                }
                else if(mode==10)
                    c.rgb=lerp(c.rgb*(1-.22*saturate(q.y)),half3(1,1,1),.34*pow(saturate(-q.y),3));
                else if(mode==12) // Equal falloff on all four edges, including wide screens.
                {
                    float2 edge=saturate(1-(size-abs(p))/(.28*min(size.x,size.y)));
                    edge*=edge;
                    c.a*=edge.x+edge.y-edge.x*edge.y;
                    return c;
                }
                if(r>0) c.a*=saturate(.5-box(p,size,r));
                return c;
            }
            ENDCG
        }
    }
}
