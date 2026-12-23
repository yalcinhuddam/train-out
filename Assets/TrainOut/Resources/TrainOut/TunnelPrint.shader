Shader "TrainOut/Side tunnel"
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
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(float4 vertex:POSITION, float3 uv:TEXCOORD0)
            {
                V o;
                float3 world=mul(unity_ObjectToWorld,vertex).xyz;
                // Depth changes along the orthographic camera ray preserve the
                // outline, even when the entire lower puzzle is recessed.
                float3 ray=UNITY_MATRIX_V[2].xyz;
                world+=ray*((unity_ObjectToWorld._m13+uv.z-world.y)/ray.y);
                o.pos=mul(UNITY_MATRIX_VP,float4(world,1));
                o.uv=uv.xy;
                return o;
            }
            half4 frag(V i):SV_Target { return tex2D(_MainTex,i.uv); }
            ENDCG
        }
    }
}
