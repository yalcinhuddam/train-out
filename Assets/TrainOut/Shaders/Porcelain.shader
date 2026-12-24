Shader "TrainOut/Satin"
{
    Properties { [HideInInspector] _IceMask ("Ice silhouette",Int) = 0
        [HideInInspector] _Wheel ("Wheel rotation and pin offset",Vector) = (1,0,0,0)
        [HideInInspector] _Piston ("Rod rotation and slide",Vector) = (1,0,0,0)
        [HideInInspector] _Button ("Controller travel",Float) = 0
        [HideInInspector] _Sweep ("Tension highlight",Float) = -1
        [HideInInspector] _RailLight ("Rail light",Float) = -100
        _Paint ("Enamel",Color) = (1,1,1,1) _Flash ("Hit", Range(0,1))=0 }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Stencil { Ref [_IceMask] WriteMask 1 Comp Always Pass Replace }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ TRAIN_ENTRY
            #include "UnityCG.cginc"
            float4 _TunnelPlane, _Wheel, _Piston;
            float2 rotatePart(float2 p,float2 cs)
            {
                return p*cs.x+float2(-p.y,p.x)*cs.y;
            }
            struct Attributes { float4 vertex:POSITION; float3 normal:NORMAL; half4 color:COLOR; float3 profile:TEXCOORD1; };
            struct Varyings { float4 pos:SV_POSITION; float3 n:TEXCOORD0; half4 tint:COLOR; float2 profile:TEXCOORD1; float depth:TEXCOORD2; };
            half4 _Paint;
            half _Flash;
            float _Button, _Sweep, _RailLight;
            Varyings vert(Attributes v)
            {
                Varyings o;
                // Rigid parts in local XY, before the common turn, ice and
                // tunnel transforms. Both sides share the same two axles.
                float part=v.profile.z;
                if(part>0)
                {
                    if(part<=2)
                    {
                        float2 axle=float2(part==1 ? -.24 : .20,.15);
                        v.vertex.xy=axle+rotatePart(v.vertex.xy-axle,_Wheel.xy);
                        v.normal.xy=rotatePart(v.normal.xy,_Wheel.xy);
                    }
                    else if(part==3) v.vertex.xy+=_Wheel.zw;
                    else if(part==4) v.vertex.x+=_Piston.z;
                    else
                    {
                        const float2 pin=float2(.20,.103);
                        v.vertex.xy=pin+_Wheel.zw+rotatePart(v.vertex.xy-pin,_Piston.xy);
                        v.normal.xy=rotatePart(v.normal.xy,_Piston.xy);
                    }
                }
                // Isolate the raised right button from the other button and the cable sleeve.
                if(v.profile.x==4 && v.color.a>.5 && v.vertex.x>.18 && v.vertex.x+.5*v.vertex.z>.215 && v.vertex.y>.02)
                    v.vertex.y-=_Button*.065;
                float4 world=mul(unity_ObjectToWorld,v.vertex);
                // In the orthographic board view, shift only the dark tunnel
                // interior along the camera ray, below the rail heads.
                if(v.profile.x<0)
                {
                    float3 ray=UNITY_MATRIX_V[2].xyz;
                    // The portal pivot is .62 above its own track bed, which
                    // can be recessed while the blue deck is opening.
                    float localHeight=world.y-(unity_ObjectToWorld._m13-.62);
                    if(ray.y>.01) world.xyz+=ray*((.106+.009*localHeight-localHeight)/ray.y);
                }
                o.pos=mul(UNITY_MATRIX_VP,world);
                o.depth=dot(_TunnelPlane,world);
                o.profile=v.profile.xy;
                if(v.profile.x==5) o.profile.y=world.x+world.z*.68;
                o.n=UnityObjectToWorldNormal(v.normal);
                o.tint=half4(v.color.rgb*lerp(half3(1,1,1),_Paint.rgb,v.color.a),v.color.a);
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                // Fixed studio rig in a single unlit pass. Gamma output.
                half3 n=normalize(i.n);
                half3 v=UNITY_MATRIX_V[2].xyz;
                half3 key=normalize(half3(-.40,.91,-.065));
                half diffuse=saturate(dot(n,key)*.64+.39);
                half front=saturate(dot(n,v));
                half shade=.52+.435*diffuse+.09*front;
                // UV2.x identifies the finish before meshes are combined.
                // Zero is reserved for the existing puzzle props.
                half kind=round(i.profile.x);
                half enamel=kind==1;
                half gradient=smoothstep(.19,.89,i.profile.y);
                shade*=lerp(1,.83+.22*gradient,enamel*i.tint.a);
                // Soft lower bounce keeps the hubs and the recessed cylinder
                // readable when either side of the locomotive faces the camera.
                shade+=enamel*i.tint.a*(1-diffuse)*(.24+.09*front);
                half3 col=i.tint.rgb*shade;
                col=lerp(col,half3(1,1,.995),gradient*gradient*enamel*i.tint.a*.072);

                half facing=saturate(dot(n,normalize(key+v)));
                half gloss=pow(facing,8)*.09 + pow(facing,34)*.115 + pow(facing,98)*.145;
                // Rounded moulded plastic has a soft band of colour under its top lip.
                half broad=pow(saturate(dot(n,normalize(half3(-.22,.95,.29)))),9);
                gloss+=enamel*i.tint.a*broad*.14;
                half cap=enamel*(1-i.tint.a)*(1-smoothstep(.31,.40,i.profile.y));
                gloss+=cap*.11*pow(saturate(dot(n,normalize(half3(-.24,.78,-.58)))),14);
                half rim=pow(1-front,3)*saturate(n.y+.12);
                if(kind>0)
                {
                    // Softbox reflection from camera left and a cool sky fill.
                    half3 r=reflect(-v,n);
                    half spot=saturate(dot(r,normalize(half3(-.41,.87,-.26))));
                    half band=saturate(1-abs(r.y-.88)*6.5);
                    half shine=kind==5 ? .38 : kind==3 ? .63 : 1;
                    if(enamel && !i.tint.a && max(i.tint.r,i.tint.g)<.35) shine=.26;
                    gloss=shine*(gloss*1.15+pow(spot,32)*.36+band*band*.14);
                    // Long light panels are reflected along the rounded
                    // roofs, arch stones and the continuous steel rail head.
                    half strip=pow(saturate(1-abs(r.y-.67)),12)*saturate(.8-r.x);
                    if(kind==1 || kind==4)
                        gloss+=i.tint.a*(strip*.23+pow(spot,8)*.19);
                    if(enamel)
                    {
                        half reflected=pow(saturate(dot(r,normalize(half3(.74,.58,-.34)))),14);
                        gloss+=i.tint.a*(.12*reflected+.09*pow(saturate(n.y),8));
                    }
                    if(kind==3)
                    {
                        col*=.89+.14*diffuse;
                        gloss+=strip*.35+.15*pow(spot,8);
                    }
                    if(kind==5)
                    {
                        col=lerp(col,half3(.96,.97,1),.18*pow(front,8));
                        gloss+=.17*strip;
                        float band=1-smoothstep(0,.62,abs(i.profile.y-_RailLight));
                        gloss+=band*band*.17*saturate(n.y)*saturate((i.tint.b-i.tint.r)*15);
                    }
                    if(kind==6)
                    {
                        gloss+=.34*pow(saturate(dot(n,normalize(half3(0,.97,-.24)))),30);
                        gloss+=.6*(1-smoothstep(0,.10,abs(i.profile.y-_Sweep)));
                    }
                }
                col=lerp(col,half3(1,.995,.985),saturate(gloss+rim*.21));
                if(kind==2)
                {
                    half x=i.profile.y;
                    half stripe=1-smoothstep(.016,.032,abs(x+.018));
                    stripe+=.48*(1-smoothstep(.003,.011,abs(x-.026)));
                    col=lerp(col,half3(.40,.66,.90),.34*stripe+.04);
                }
                col=lerp(col,half3(1,.14,.07),_Flash*.72);
                #if defined(TRAIN_ENTRY)
                clip(-i.depth);
                col=lerp(col,half3(.12,.095,.085),.93*smoothstep(-.82,-.06,i.depth));
                #endif
                return half4(col,1);
            }
            ENDCG
        }
    }
}
