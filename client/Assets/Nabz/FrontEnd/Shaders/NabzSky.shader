// Animated sky dome: night -> dawn -> day, sun glow, sea-of-clouds horizon. Put on an inverted sphere around the camera.
Shader "Nabz/Sky"
{
    Properties { _Dawn ("Night 0 / Dawn 0.5 / Day 1", Range(0,1)) = 1 _SunDir ("Sun direction", Vector) = (0,0.15,1,0) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        ZWrite Off Cull Front
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            float _Dawn; float4 _SunDir;
            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert (appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(v2f, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.wp - _WorldSpaceCameraPos);
                float y = d.y;
                float night = 1.0 - saturate(_Dawn * 2.0);
                float day = saturate(_Dawn * 2.0 - 1.0);
                float dawnW = 1.0 - abs(_Dawn * 2.0 - 1.0);
                float3 zen = lerp(lerp(float3(0.01,0.01,0.05), float3(0.2,0.25,0.6), saturate(_Dawn*2.0)), float3(0.14,0.42,0.95), day);
                float3 hor = lerp(lerp(float3(0.06,0.03,0.16), float3(1.0,0.58,0.36), saturate(_Dawn*2.0)), float3(0.78,0.9,1.0), day);
                float3 col = lerp(hor, zen, pow(saturate(y), 0.55));
                float3 sd = normalize(_SunDir.xyz);
                float sun = saturate(dot(d, sd));
                col += float3(1.0,0.75,0.45) * pow(sun, 8.0) * (0.35 + dawnW * 0.6) * (1.0 - night);
                col += float3(1.0,0.95,0.85) * pow(sun, 400.0) * 3.0 * (1.0 - night);
                float3 sea = lerp(float3(0.02,0.03,0.08), lerp(float3(0.85,0.62,0.6), float3(0.93,0.96,1.0), day), saturate(_Dawn*2.0));
                col = lerp(col, sea, smoothstep(0.0, -0.08, y));
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}
