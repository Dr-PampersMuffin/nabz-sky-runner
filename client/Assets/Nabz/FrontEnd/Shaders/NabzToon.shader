// Cheap stylised lighting for islands, Zuzu, gloves: wrap diffuse + rim + emission. No realtime lights needed.
Shader "Nabz/Toon"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) _RimColor ("Rim", Color) = (0.6,0.9,1,1) _Emission ("Emission", Color) = (0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
                UNITY_DEFINE_INSTANCED_PROP(fixed4, _Emission)
            UNITY_INSTANCING_BUFFER_END(Props)
            fixed4 _RimColor;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 wp : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert (appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(v2f, o); UNITY_TRANSFER_INSTANCE_ID(v, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.n);
                float3 l = normalize(float3(0.35, 0.85, 0.4));
                float3 vd = normalize(_WorldSpaceCameraPos - i.wp);
                float diff = saturate(dot(n, l)) * 0.6 + 0.42;
                float rim = pow(1.0 - saturate(dot(n, vd)), 3.0);
                fixed4 c = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                fixed4 e = UNITY_ACCESS_INSTANCED_PROP(Props, _Emission);
                return fixed4(c.rgb * diff + _RimColor.rgb * rim * 0.6 + e.rgb, 1);
            }
            ENDCG
        }
    }
}
