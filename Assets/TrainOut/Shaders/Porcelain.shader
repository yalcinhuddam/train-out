Shader "TrainOut/Satin"
{
    Properties { [HideInInspector] _IceMask ("Ice silhouette",Int) = 0
        [HideInInspector] _Wheel ("Wheel rotation and pin offset",Vector) = (1,0,0,0)
        [HideInInspector] _Piston ("Rod rotation and slide",Vector) = (1,0,0,0)
        [HideInInspector] _BodyRock ("Body rotation",Vector) = (0,0,0,1)
        [HideInInspector] _StackPose ("Chimney placement",Vector) = (.256,.256,1,.89)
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
            half _PortalLight;
            float4 _TunnelPlane, _Wheel, _Piston, _StackPose, _BodyRock;
            float3 rockBody(float3 v)
            {
                float3 t=2*cross(_BodyRock.xyz,v);
                return v+_BodyRock.w*t+cross(_BodyRock.xyz,t);
            }
            float2 stackScale(float height)
            {
                // A round seat against the boiler, a shallower rim on steep tracks.
                float flare=(1-smoothstep(.714,.819,height))*(1-_StackPose.z);
                return _StackPose.zw+float2(1.87,.38)*flare;
            }
            float2 rotatePart(float2 p,float2 cs)
            {
                return p*cs.x+float2(-p.y,p.x)*cs.y;
            }
            struct Attributes { float4 vertex:POSITION; float3 normal:NORMAL; half4 color:COLOR; float3 profile:TEXCOORD1; };
            struct Varyings { float4 pos:SV_POSITION; float3 n:TEXCOORD0; half4 tint:COLOR; float2 profile:TEXCOORD1; float depth:TEXCOORD2; half4 model:TEXCOORD3; };
            half4 _Paint;
            half _Flash;
            float _Button, _Sweep, _RailLight;
            Varyings vert(Attributes v)
            {
                Varyings o;
                // Rigid parts in local XY, before the common turn, ice and
                // tunnel transforms. Both sides share the same two axles.
                float part=v.profile.z;
                o.model=half4(v.vertex.xyz,part);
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
                        const float2 pin=float2(.20,.184);
                        v.vertex.xy=pin+_Wheel.zw+rotatePart(v.vertex.xy-pin,_Piston.xy);
                        v.normal.xy=rotatePart(v.normal.xy,_Piston.xy);
                    }
                }
                if(v.profile.x==12)
                {
                    o.model.x-=_StackPose.x;
                    float2 scale=stackScale(v.vertex.y);
                    v.vertex.xz=float2(_StackPose.y,0)+o.model.xz*scale;
                    // Keep the rolled edge visible from above without moving the steam outlet.
                    v.vertex.y-=.052*(1-_StackPose.z)*smoothstep(.72,.816,o.model.y)*(1-smoothstep(.845,.93,o.model.y));
                    v.normal.xz/=scale;
                }
                // Rock only the sprung shell around View.RearSocket. Axles,
                // linkages and the actual cable fitting stay on the chassis.
                if(part<0)
                {
                    const float3 pivot=float3(-.526,.32,0);
                    v.vertex.xyz=pivot+rockBody(v.vertex.xyz-pivot);
                    v.normal=rockBody(v.normal);
                }
                // The full button moves as one piece. Both sleeve orientations stay fixed.
                if(v.profile.x==4) v.vertex.y-=_Button*.065*v.profile.y;
                float4 world=mul(unity_ObjectToWorld,v.vertex);
                o.pos=mul(UNITY_MATRIX_VP,world);
                o.depth=dot(_TunnelPlane,world);
                o.profile=v.profile.xy;
                if(v.profile.x==5) o.profile.y=world.x+world.z*.68;
                if(v.profile.x==8 || v.profile.x==11)
                {
                    // Express the strip light across the crown in model units.
                    // It follows the cab through bends, zoom and the result pose.
                    float3 axis=normalize(unity_ObjectToWorld._m00_m10_m20);
                    float lateral=abs(dot(axis,UNITY_MATRIX_V[0].xyz));
                    float side=smoothstep(.12,.96,lateral);
                    float3 local=o.model.xyz-float3(-.221,.798,0);
                    local.xz*=float2(1-side,side);
                    float3 delta=mul((float3x3)unity_ObjectToWorld,rockBody(local));
                    o.profile.y=dot(delta,UNITY_MATRIX_V[1].xyz)/max(.0001,length(unity_ObjectToWorld._m01_m11_m21));
                    o.model.w=side;
                }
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
                shade*=lerp(1,.91+.22*gradient,enamel*i.tint.a);
                // Soft lower bounce keeps the hubs and the recessed cylinder
                // readable when either side of the locomotive faces the camera.
                shade+=enamel*i.tint.a*(1-diffuse)*(.18+.095*front);
                half3 col=i.tint.rgb*shade;
                col=lerp(col,half3(1,1,.995),gradient*gradient*enamel*i.tint.a*.036);

                half facing=saturate(dot(n,normalize(key+v)));
                half gloss=pow(facing,8)*.09 + pow(facing,34)*.115 + pow(facing,98)*.145;
                // Rounded moulded plastic has a soft band of colour under its top lip.
                half broad=pow(saturate(dot(n,normalize(half3(-.22,.95,.29)))),9);
                gloss+=enamel*i.tint.a*broad*.14;
                half cap=enamel*(1-i.tint.a)*(1-smoothstep(.31,.40,i.profile.y));
                gloss+=cap*.11*pow(saturate(dot(n,normalize(half3(-.24,.78,-.58)))),14);
                half rim=pow(1-front,3)*saturate(n.y+.12);
                if(kind>0 && kind<8)
                {
                    // Softbox reflection from camera left and a cool sky fill.
                    half3 r=reflect(-v,n);
                    half spot=saturate(dot(r,normalize(half3(-.41,.87,-.26))));
                    half band=saturate(1-abs(r.y-.88)*6.5);
                    half shine=kind==5 ? .42 : .90;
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
                        gloss+=i.tint.a*(.14*reflected+.045*pow(saturate(n.y),8));
                        // Red lacquer and blue lacquer share the same curved
                        // white softbox reflection, including at the rim.
                        half bloom=pow(saturate(dot(n,normalize(half3(-.22,.93,-.31)))),34);
                        gloss+=i.tint.a*(.17*bloom+.24*rim);
                        col*=1-.15*pow(1-front,2);
                        // Cylindrical boiler and rounded roof reflect a long
                        // area light. Keep its edges soft on distant trains.
                        if(i.tint.a>.5)
                        {
                            half roof=step(.69,i.model.y);
                            half drum=step(.06,i.model.x)*smoothstep(.40,.52,i.model.y);
                            half edgeGlow=pow(saturate(1-abs(n.y-.88)*3.2),3);
                            half softbox=pow(saturate(dot(n,normalize(half3(0,.94,-.34)))),24);
                            gloss+=roof*(.11*softbox+.17*edgeGlow+.44*rim);
                            gloss+=drum*(.14*softbox+.11*edgeGlow);
                            half shadeLine=1-smoothstep(.0,.072,abs(i.model.y-.67));
                            col*=1-.14*shadeLine*step(i.model.x,.06);
                            // A wide horizontal light reflected across the curved cab.
                            half rolloff=saturate(1-abs(n.y-.89)*4);
                            gloss*=1-roof*(.30+.31*smoothstep(.94,1,n.y));
                            gloss+=roof*rolloff*rolloff*.16;
                            gloss*=1-.12*roof;
                        }
                    }
                    if(enamel && !i.tint.a)
                    {
                        // Graphite has a broad reflected edge. The steel crank
                        // and its polished pin catch a tighter white streak.
                        half metal=smoothstep(.22,.47,i.tint.r);
                        half edge=smoothstep(.25,.87,front);
                        gloss+=lerp(.10*pow(spot,5),.27*pow(facing,15),metal);
                        col*=lerp(.78,1.08,edge);
                        if(i.model.y>.645)
                        {
                            // Polished edge of the rolled graphite stack.
                            half trim=smoothstep(.84,.91,i.model.y);
                            gloss+=.22*trim*pow(facing,9)+.095*pow(front,12);
                        }
                        if(i.model.w>2.5 && i.model.w<3.5)
                        {
                            half h=saturate(.5+10*(i.model.y-.184));
                            col*=.59+.49*h;
                            gloss+=.30*pow(saturate(1-abs(h-.78)),6);
                        }
                    }
                    if(kind==4)
                    {
                        // A satin finish on the ivory casing and a broad
                        // highlight on the raised coloured button.
                        gloss*=.59;
                        gloss+=i.tint.a*.42*pow(facing,11);
                    }
                    if(kind==7)
                    {
                        half joint=abs(abs(i.profile.y)-.19);
                        col*=.96-.34*(1-smoothstep(.03,.114,joint));
                        col*=.82+.18*saturate(n.y);
                        gloss*=.42;
                    }
                    if(kind==5)
                    {
                        // Both orientations get a bright steel crown and a narrow dark edge.
                        col=lerp(col,half3(.96,.97,1),.18*pow(front,8));
                        col*=.69+.31*smoothstep(.28,.98,front);
                        gloss+=.14*pow(saturate(n.y),24);
                        gloss+=.17*strip;
                        float band=1-smoothstep(0,.62,abs(i.profile.y-_RailLight));
                        gloss+=band*band*.17*saturate(n.y)*saturate((i.tint.b-i.tint.r)*15);
                    }
                    if(kind==6)
                    {
                        gloss+=.41*pow(saturate(dot(n,normalize(half3(0,.97,-.24)))),30);
                        gloss+=.34*pow(saturate(dot(n,normalize(half3(-.50,.78,-.38)))),22);
                        // A continuous strip runs along the lit shoulder even
                        // when the cord turns from a horizontal to a vertical span.
                        half shoulder=pow(saturate(1-abs(front-.88)),20);
                        gloss+=shoulder*saturate(.37-.62*n.x+.49*n.y)*.48;
                        gloss+=.6*(1-smoothstep(0,.10,abs(i.profile.y-_Sweep)));
                    }
                }
                col=lerp(col,half3(1,.995,.985),saturate(gloss+rim*.21));
                if(kind==2)
                {
                    half glow=smoothstep(-.19,.13,i.profile.y);
                    col=lerp(half3(.067,.064,.087),half3(.247,.242,.263),glow);
                    col+=half3(.038,.045,.058)*pow(facing,6);
                }
                if(kind==8)
                {
                    // Rounded painted roof. The side presents a soft reflection
                    // across the eave, the end a thinner arc across the crown.
                    half side=i.model.w;
                    half u=lerp(i.model.z/.305,(i.model.x+.221)/.289,side);
                    half h=i.profile.y+lerp(.045,.002,side)*u*u;
                    half d=h+lerp(.173,.064,side);
                    half width=lerp(.018,.049,side);
                    half edge=smoothstep(.72,1,abs(u));
                    half light=exp2(-d*d/(width*width));
                    half lift=smoothstep(lerp(-.10,-.17,side),-.005,d);
                    half3 paint=_Paint.rgb*lerp(.62,1.06,lift)*(1-.11*edge);
                    half shine=lerp(.20,.27,side);
                    shine+=lerp(.125,-.10,side)*u*u;
                    shine+=side*.26*light*(1-.70*edge);
                    shine*=smoothstep(lerp(-.065,-.135,side),.008,d);
                    half aa=max(.011,fwidth(d));
                    shine+=lerp(.38,.28,side)*(1-edge)*(1-smoothstep(0,aa*1.6,abs(d)));
                    half ridge=h-lerp(.177,.121,side);
                    shine+=.34*exp2(-5300*ridge*ridge);
                    half joint=h-.211;
                    half seam=exp2(-3400*joint*joint)*(1-side);
                    shine*=1-seam;
                    paint*=1-.15*seam;
                    col=lerp(paint,half3(1,1,1),saturate(shine+.20*rim));
                    col*=.77+.23*smoothstep(0,.56,front);
                    col*=1-.12*edge;
                    col*=1-.17*(1-lift);
                    col+=.060*(1-side)*exp2(-230*(abs(u)-.835)*(abs(u)-.835))*lift;
                }
                if(kind==9)
                {
                    // Painted reveal with contact shadow below the overhang.
                    half h=i.model.y;
                    half endFace=step(i.model.x,-.414);
                    half upper=smoothstep(.595,.75,h);
                    half bevel=smoothstep(.35,.99,n.y);
                    half base=lerp(.59,1.05,smoothstep(.09,.54,h));
                    half x=lerp(abs(i.model.x+.215),abs(i.model.z),endFace);
                    half shoulder=exp2(-2500*(x-.238)*(x-.238));
                    half sill=exp2(-4200*(h-.432)*(h-.432))*(1-smoothstep(.145,.19,x));
                    col=_Paint.rgb*base*(1-.46*upper*upper)*(.82+.23*front);
                    col=lerp(col,half3(1,1,1),saturate(.27*bevel*(1-upper)+.155*shoulder*(1-upper)+.21*sill+.06*rim));
                    col*=1-.30*max(0,-n.y);
                    col*=1-.28*pow(1-front,2);
                }
                if(kind==10)
                {
                    // Tinted inset glass is dark at the top and picks up a
                    // soft reflection of the floor along the lower edge.
                    half rear=step(i.model.x,-.41);
                    half h=saturate((.71-i.model.y)/.26);
                    half x=lerp(abs(i.model.x+.215)/.175,abs(i.model.z)/.195,rear);
                    half frame=smoothstep(.86,1,x)+smoothstep(.89,1,h);
                    half3 glassTint=lerp(half3(.056,.048,.062),half3(.25,.24,.265),sqrt(h));
                    half3 backTint=lerp(half3(.074,.110,.155),half3(.211,.264,.312),smoothstep(.03,.87,h));
                    col=lerp(glassTint,backTint,rear)*(1-.35*saturate(frame));
                }
                if(kind==11)
                {
                    // Reflections wrap around the boiler and soften near the cab.
                    half side=i.model.w;
                    half d=i.profile.y+.252;
                    half strip=exp2(-335*d*d);
                    half top=exp2(-34*i.model.z*i.model.z);
                    half socket=length((i.model.xz-half2(_StackPose.y,0))/stackScale(.65));
                    half shadow=1-.42*(1-smoothstep(.08,.135,socket))*smoothstep(.55,.66,i.model.y);
                    half glintOffset=i.profile.y-.223+.34*i.model.z*i.model.z;
                    half light=lerp(top*(.31+.40*exp2(-2200*glintOffset*glintOffset))+.04,.43*strip+.08,side);
                    half contact=smoothstep(.045,.138,i.model.x);
                    half3 base=_Paint.rgb*(.65+.41*smoothstep(.30,.61,i.model.y));
                    col=lerp(base,half3(1,1,1),light+.15*rim)*lerp(.72,1,contact)*shadow;
                    col*=.78+.22*smoothstep(0,.45,front);
                }
                if(kind==12)
                {
                    // A satin graphite neck, a dark shoulder and a broad rolled
                    // lip. The recess has its own inner wall and shaded floor.
                    half h=i.model.y;
                    half radius=length(i.model.xz);
                    half core=saturate(dot(n,normalize(half3(0,.48,-.88))));
                    half neck=.164+.135*pow(core,7)*(1-smoothstep(.717,.836,h));
                    neck*=.54+.46*smoothstep(.643,.68,h);
                    neck*=.65+.35*smoothstep(.05,.52,front);
                    neck*=1-.53*smoothstep(.791,.822,h);
                    half collar=.122+.096*front;
                    half light=pow(saturate(dot(n,normalize(half3(-.04,.90,-.43)))),22);
                    half face=.395+.234*front+.45*light*_StackPose.z;
                    face*=.72+.28*smoothstep(.32,.68,n.y);
                    half top=smoothstep(.891,.926,h);
                    half tone=lerp(neck,lerp(collar,face,top),smoothstep(.815,.844,h));
                    half well=.175+.27*(1-_StackPose.z)+.30*smoothstep(.902,.931,h);
                    tone=lerp(well,tone,smoothstep(.055,.067,radius));
                    col=half3(tone,tone-.003,tone+.008);
                }
                col=lerp(col,half3(1,.14,.07),_Flash*.72);
                #if defined(TRAIN_ENTRY)
                clip(-i.depth);
                half3 portalShade=lerp(half3(.12,.095,.085),half3(.89,.48,1),_PortalLight);
                col=lerp(col,portalShade,.93*smoothstep(lerp(-.58,-.24,_PortalLight),.03,i.depth));
                #endif
                return half4(col,1);
            }
            ENDCG
        }
    }
}
