Shader "TrainOut/Brick tunnel"
{
    Properties { _MainTex ("Brickwork", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Portal, _Glow;
            struct V { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; };
            V vert(float4 vertex:POSITION, float4 uv:TEXCOORD0)
            {
                V o;
                float3 world=mul(unity_ObjectToWorld,vertex).xyz;
                // Depth changes along the orthographic camera ray preserve the
                // outline, even when the entire lower puzzle is recessed.
                float3 ray=UNITY_MATRIX_V[2].xyz;
                float height=uv.w>2.5 ? uv.z : unity_ObjectToWorld._m13+uv.z;
                world+=ray*((height-world.y)/ray.y);
                o.pos=mul(UNITY_MATRIX_VP,float4(world,1));
                o.uv=uv.xyw;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                // Keep the luminous opening behind the cab and just above the rails.
                if(i.uv.z>2.5)
                {
                    float2 p=i.uv.xy;
                    if(i.uv.z>4.5)
                    {
                        p.x+=p.x<0 ? .45 : -.45;
                        float2 q=float2(p.x,abs(p.y))-float2(.24,0);
                        float2 slope=float2(-.42,.62);
                        float dist=length(q-slope*saturate(dot(q,slope)/dot(slope,slope)));
                        clip(.265-dist);
                        return half4(lerp(half3(.88,1,.94),half3(.01,.69,.25),smoothstep(.13,.21,dist)),1);
                    }
                    if(i.uv.z>3.5)
                    {
                        float d=dot(sqrt(abs(p)),float2(1,1));
                        clip(1-d);
                        return half4(lerp(half3(1,.98,1),half3(.71,.28,1),smoothstep(.70,.90,d)),1);
                    }
                    float r=length(p);
                    clip(1-r);
                    // A recessed violet throat behind the moving sparks.
                    half depth=saturate(length(p-float2(.25,.04)));
                    half3 throat=lerp(half3(.085,.018,.24),half3(.53,.065,.92),smoothstep(.05,.99,depth));
                    half rim=saturate(1-abs(r-.81)*5);
                    throat+=half3(.30,.13,.35)*rim*rim;
                    throat+=half3(.33,.13,.41)*_Glow;
                    return half4(throat*(1-.38*smoothstep(.89,1,r)),1);
                }
                half3 tile=tex2D(_MainTex,i.uv.xy).rgb;
                half lift=saturate(i.uv.z-1);
                half3 bore=lerp(half3(.14,.068,.033),half3(.455,.377,.343),lift*sqrt(lift));
                if(_Portal>.5)
                {
                    tile=half3(tile.r*.19+tile.g*.32,tile.r*.13+tile.g*.42,tile.r*.57+tile.g*.49)+tile.b*.32;
                    bore=half3(.20,.055,.40)+lift*half3(.15,.04,.31);
                    tile+=_Glow*half3(.08,.045,.14);
                }
                return half4(i.uv.z>.5 ? bore : tile,1);
            }
            ENDCG
        }
    }
}
