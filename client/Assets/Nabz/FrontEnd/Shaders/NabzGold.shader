// Gold 3D title: bevel gradient, moving shimmer sweep, cyan/violet energy, left-to-right reveal.
// Works in URP and Built-in, single-pass instanced stereo safe (Quest).
Shader "Nabz/Gold"
{
    Properties
    {
        _MainTex ("Alpha (font atlas or logo)", 2D) = "white" {}
        _Reveal ("Reveal", Range(0,1)) = 1
        _Shimmer ("Shimmer position", Float) = -1
        _Energy ("Energy", Range(0,1)) = 1
        _Alpha ("Alpha", Range(0,1)) = 1
        _UseTexColor ("Use texture colour", Range(0,1)) = 0
        _Layer ("Depth layer 0 front 1 back", Range(0,1)) = 0
        _Bounds ("Local bounds xmin xmax ymin ymax", Vector) = (-1,1,-1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_ST;
            float _Reveal, _Shimmer, _Energy, _Alpha, _UseTexColor, _Layer; float4 _Bounds;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 lp : TEXCOORD1; fixed4 color : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert (appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(v2f, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv, _MainTex); o.lp = v.vertex.xy; o.color = v.color;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                fixed4 t = tex2D(_MainTex, i.uv);
                float2 b = (i.lp - _Bounds.xz) / max(_Bounds.yw - _Bounds.xz, 1e-4);
                float3 g = lerp(float3(0.42,0.24,0.03), float3(1.0,0.83,0.36), smoothstep(0.0, 0.75, b.y));
                g = lerp(g, float3(1.0,0.97,0.84), smoothstep(0.52,0.6,b.y) * (1.0 - smoothstep(0.6,0.72,b.y)));
                g = lerp(g, t.rgb * 1.12, _UseTexColor);
                float e = sin(b.x * 10.0 - _Time.y * 2.6 + b.y * 5.0) * 0.5 + 0.5;
                float3 energy = lerp(float3(0.1,0.95,1.0), float3(0.68,0.25,1.0), e);
                float back = saturate(_Layer * 1.5);
                float3 col = lerp(g, lerp(g * 0.3, energy * 1.25, _Energy), back);
                float vein = pow(saturate(sin(b.x * 22.0 + b.y * 9.0 - _Time.y * 4.0)), 24.0) * _Energy * (1.0 - back);
                col += energy * vein * 0.7;
                float s = exp(-pow((b.x + b.y * 0.35 - _Shimmer) * 9.0, 2.0));
                col += float3(1.0,1.0,0.92) * s * 1.5 * (1.0 - back);
                float rv = _Reveal * 1.3 - 0.15;
                float m = 1.0 - smoothstep(rv - 0.08, rv, b.x);
                float edge = exp(-pow((b.x - rv) * 30.0, 2.0)) * step(_Reveal, 0.999);
                col += float3(0.6,1.0,1.0) * edge * 2.0;
                float a = t.a * i.color.a * _Alpha * saturate(m + edge);
                return fixed4(col * i.color.rgb, a);
            }
            ENDCG
        }
    }
}
