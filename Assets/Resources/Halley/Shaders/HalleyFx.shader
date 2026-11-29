// Trails, sparks and glows (FxMaterials). One unlit pass with no LightMode tag, so it
// renders the same in the Built-in pipeline and in URP (as SRPDefaultUnlit).
//
// Output is premultiplied: additive = Blend One One, alpha = Blend One OneMinusSrcAlpha.
// Colour = _MainTex x vertex colour x _Boost, multiplied by an optional scrolling
// noise mask (_NoiseTex) that makes ribbons look like flowing energy.
// Lives under Resources so builds always include it.
Shader "Halley/Fx"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _NoiseTex ("Noise (grey)", 2D) = "white" {}
        _NoiseAmount ("Noise amount", Range(0, 1)) = 0
        // xy = noise tiling, zw = noise scroll per second (in noise UV)
        _NoiseST ("Noise tiling / scroll", Vector) = (1, 1, 0, 0)
        _Boost ("Brightness", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst blend", Float) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off
        Lighting Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _NoiseTex;
            float4 _NoiseST;
            half _NoiseAmount;
            half _Boost;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 noiseUv : TEXCOORD1;
                fixed4 color : COLOR;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.noiseUv = v.uv * _NoiseST.xy + _NoiseST.zw * _Time.y;
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                half noise = tex2D(_NoiseTex, i.noiseUv).r;
                // amount 0 = no effect; amount 1 = full mask, boosted so the average stays near 1
                half mask = lerp(1.0h, saturate(noise * 1.6h), _NoiseAmount);
                half a = saturate(tex.a * i.color.a * mask);
                half3 rgb = tex.rgb * i.color.rgb * a * _Boost;
                return fixed4(rgb, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
