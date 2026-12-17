// Copyright (c) 2026 Lucasoft Arts.
// Additive HDR glow layer for 2D Infinite Character Forge Core.
// Draws an emission-mask sprite on top of the character. Output values above 1 (via _EmissionIntensity) are
// picked up by Bloom in Built-in (Post Processing), URP Universal Renderer and URP 2D Renderer.
// Dependency-free: no render-pipeline package include, one untagged pass that every pipeline renders.
Shader "Lucasoft/ICF Core/Sprite Emission Additive"
{
    Properties
    {
        [PerRendererData] _MainTex ("Emission Mask", 2D) = "black" {}
        [HDR] _Color ("Tint", Color) = (1,1,1,1)
        _EmissionIntensity ("Intensity", Range(0, 8)) = 2.5
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            float _EmissionIntensity;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float4 e = tex2D(_MainTex, i.uv);
                // Premultiplied by mask alpha and renderer alpha, so fading the character fades its lights.
                float3 rgb = e.rgb * e.a * i.color.rgb * i.color.a * _EmissionIntensity;
                return float4(rgb, 0);
            }
            ENDCG
        }
    }
    Fallback Off
}
