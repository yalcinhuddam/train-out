Shader "TrainOut/Rail trail"
{
    SubShader
    {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Progress;
            struct V { float4 pos:SV_POSITION; float4 path:TEXCOORD0; };
            V vert(float4 vertex:POSITION,float4 path:TEXCOORD0)
            {
                V o;
                o.pos=UnityObjectToClipPos(vertex);
                o.path=path;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float age=(_Progress-i.path.z)*i.path.y;
                clip(min(age,1-age));
                half fade=(1-smoothstep(0,1,age))*smoothstep(0,.18,min(i.path.z,i.path.w));
                half x=abs(i.path.x);
                half d=abs(x-.37)*(1+age*.85);
                half lines=exp2(-135*d*d);
                half halo=exp2(-12*d*d)*(1-smoothstep(.74,1,x));
                half fresh=1-smoothstep(0,.21,age);
                // Tiny warm highlights along the two former rail heads.
                float along=i.path.z*1.72+step(0,i.path.x)*.41;
                half u=frac(along)-.5;
                half mote=exp2(-185*u*u-55*d*d);
                half glint=mote*(.52+.48*cos(4*age+floor(along)*4.3));
                half3 gold=lerp(half3(1,.58,.12),half3(1,.91,.60),saturate(fresh*.6+glint));
                return half4(gold,fade*saturate(.25*halo+.43*lines+.38*glint+.16*fresh*halo));
            }
            ENDCG
        }
    }
}
