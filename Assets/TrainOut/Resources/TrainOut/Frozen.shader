Shader "TrainOut/Frozen"
{
    Properties
    {
        _MainTex ("Ice", 2D) = "white" {}
        _Digits ("Numerals", 2D) = "white" {}
        _Count ("Exits remaining", Float) = 3
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _Digits;
        float _Count;

        float fracture(float2 p,float2 a,float2 b,float start,float end)
        {
            float2 d=b-a;
            float t=saturate(dot(p-a,d)/dot(d,d));
            return length(p-a-d*t)-lerp(start,end,t);
        }

        // Branches grow inwards, leaving the centre and the counter legible.
        float cracks(float2 p)
        {
            float d=1;
            if(_Count<=2)
            {
                d=min(d,fracture(p,float2(.825,.605),float2(.805,.535),.006,.004));
                d=min(d,fracture(p,float2(.805,.535),float2(.89,.47),.005,.001));
                d=min(d,fracture(p,float2(.805,.535),float2(.73,.512),.005,0));
                d=min(d,fracture(p,float2(.16,.61),float2(.13,.54),.004,0));
            }
            if(_Count<=1)
            {
                d=min(d,fracture(p,float2(.12,.862),float2(.14,.70),.011,.006));
                d=min(d,fracture(p,float2(.14,.7),float2(.16,.61),.006,.009));
                d=min(d,fracture(p,float2(.16,.61),float2(.065,.54),.008,.009));
                d=min(d,fracture(p,float2(.065,.54),float2(.012,.51),.009,.014));
                d=min(d,fracture(p,float2(.16,.61),float2(.22,.69),.005,0));
                d=min(d,fracture(p,float2(.065,.54),float2(.18,.39),.009,.004));
                d=min(d,fracture(p,float2(.18,.39),float2(.21,.23),.004,0));
                d=min(d,fracture(p,float2(.986,.619),float2(.79,.47),.013,.006));
                d=min(d,fracture(p,float2(.79,.47),float2(.84,.29),.007,.005));
                d=min(d,fracture(p,float2(.84,.29),float2(.955,.24),.003,.011));
                d=min(d,fracture(p,float2(.84,.29),float2(.765,.17),.005,0));
                d=min(d,fracture(p,float2(.79,.47),float2(.69,.43),.005,0));
            }
            float aa=max(.001,fwidth(p.x)*.55);
            return 1-smoothstep(-aa,aa,d);
        }

        half4 numeral(float2 uv,float digit)
        {
            float row=floor(digit*.25);
            float2 cell=float2(digit-row*4,3-row);
            half4 s=tex2D(_Digits,(cell+clamp(uv,.01,.99))*.25);
            s.a*=step(max(abs(uv.x-.5),abs(uv.y-.5)),.49);
            return s;
        }

        half4 face(float2 p,half overTrain)
        {
            half4 ice=tex2D(_MainTex,p);
            half edge=smoothstep(.32,.49,length((p-float2(.5,.50))*float2(1,1.02)));
            half frost=1-smoothstep(.05,.16,p.y);
            half shine=smoothstep(.42,.93,ice.r);
            half ridge=max(frost,edge);
            // Keep the train's saturated paint visible through the thinner centre.
            half opacity=lerp(.31,.87,ridge);
            half3 tint=lerp(half3(.735,.805,1),ice.rgb,.20);
            tint=lerp(tint,ice.rgb,ridge);
            float streak=p.y-.79*p.x;
            half reflection=(1-smoothstep(.009,.026,abs(streak-.102)))*.24+
                (1-smoothstep(.015,.04,abs(streak+.126)))*.22;
            half light=saturate(shine*.78+reflection);
            // Thin frost across the top and the rims of the wheels.
            half haze=smoothstep(.65,.85,p.y)*overTrain;
            light=saturate(light+haze*.40);
            half split=cracks(p);
            half3 rgb=lerp(ice.rgb,tint,overTrain);
            rgb=lerp(rgb,half3(.96,1,1),saturate(light+split));
            half alpha=lerp(.96,opacity,overTrain);
            alpha=ice.a*lerp(alpha,1,saturate(light+split));
            // A few bubbles in front of the paint give the shell depth.
            float2 bubble=p-float2(.581,.35);
            float radius=length(bubble);
            half ring=1-smoothstep(.001,.003,abs(radius-.012));
            half glint=1-smoothstep(.001,.005,length(bubble-float2(-.004,.005)));
            half bubbleLight=(ring*.68+glint)*saturate(.013/fwidth(p.x));
            rgb=lerp(rgb,half3(.94,1,1),bubbleLight);
            alpha=lerp(alpha,1,bubbleLight);
            half4 number;
            if(_Count<10)
                number=numeral((p-float2(.50,.794))/.391+.5,_Count);
            else
            {
                number=numeral((p-float2(.392,.805))/.36+.5,floor(_Count*.1+.001));
                half4 ones=numeral((p-float2(.608,.805))/.36+.5,_Count-10*floor(_Count*.1+.001));
                if(ones.a>number.a) number=ones;
            }
            return half4(lerp(rgb,number.rgb,number.a),lerp(alpha,1,number.a));
        }
        half4 solid(v2f_img i):SV_Target { return face(i.uv,0); }
        half4 clearIce(v2f_img i):SV_Target { return face(i.uv,1); }
        ENDCG
        Pass
        {
            Stencil { Ref 1 ReadMask 1 Comp NotEqual }
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment solid
            #pragma target 3.0
            ENDCG
        }
        Pass
        {
            Stencil { Ref 1 ReadMask 1 Comp Equal }
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment clearIce
            #pragma target 3.0
            ENDCG
        }
    }
}
