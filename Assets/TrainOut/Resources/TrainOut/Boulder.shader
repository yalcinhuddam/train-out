Shader "TrainOut/Boulder"
{
    Properties { _Damage ("Fracture stage", Range(0,3)) = 0 }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Damage;
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 p : TEXCOORD0;
                half3 normal : TEXCOORD1;
            };
            Varyings vert(float4 vertex : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(vertex);
                o.p=vertex.xz;
                o.normal=UnityObjectToWorldNormal(normal);
                return o;
            }

            // A tapered fissure with a shadowed groove and one sunlit bevel.
            // Coordinates run along and across the fracture in the stone's local plane.
            half3 split(half3 color, float2 uv, float width, float end, float pixel)
            {
                float u=uv.x;
                float jag=.11*saturate((u+.50)*4)-.08*saturate((u+.25)*8)
                          +.13*saturate((u+.125)*3.8)-.10*saturate((u-.14)*7)
                          +.08*saturate((u-.283)*4);
                float d=uv.y-jag;
                float r=width*(.83+.17*cos(17*u))*saturate((end-u)*4);
                float edge=abs(d)-r;
                float mask=saturate(r/pixel*2);
                float bevel=saturate(.5+(.026-edge)/pixel)*mask;
                float core=saturate(.5-edge/pixel)*mask;
                color=lerp(color, color+(d<0 ? .13 : -.10),bevel);
                return lerp(color,half3(.073,.091,.116)+.075*saturate(-d/max(.01,r)),core);
            }
            half4 frag(Varyings i) : SV_Target
            {
                half3 n=normalize(i.normal);
                half3 view=UNITY_MATRIX_V[2].xyz;
                half3 light=normalize(half3(-.46,.86,.28));
                half k=saturate(.47+.53*dot(n,light));
                half3 stone=lerp(half3(.205,.242,.285),half3(.58,.66,.735),k*k);
                stone+=.055*pow(saturate(dot(n,normalize(view+light))),12);
                stone*=.86+.14*saturate(3*dot(n,view));
                float2 p=i.p;
                float pixel=max(.002,length(ddx(p)));
                if(_Damage>0)
                {
                    float2 left=float2(p.x+p.y,p.y-p.x)*.7071;
                    stone=split(stone,float2(left.x,left.y-.64),.015+.017*_Damage,.82,pixel);
                    if(_Damage>1)
                    {
                        stone=split(stone,float2(-p.y,p.x-.48),.023*_Damage,_Damage>2?.96:.06,pixel);
                        float2 lower=float2(p.x-p.y,p.x+p.y)*.7071;
                        stone=split(stone,float2(lower.x,lower.y+.80),.019*_Damage,_Damage>2?.85:.37,pixel);
                    }
                }
                return half4(stone,1);
            }
            ENDCG
        }
    }
}
