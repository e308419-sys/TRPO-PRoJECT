// Copyright (c) 2026 Lucasoft Arts.
// Single-material alternative for unlit games: the sprite plus its emission mask in one draw.
// The emission mask is read from the sprite's secondary texture "_EmissionMap", which the forge attaches to every
// sprite it creates (live views, generated clips and baked animation sets).
// Dependency-free: works in Built-in, URP Universal Renderer and URP 2D Renderer (unlit; 2D lights do not affect it).
// For lit sprites keep your lit material and add a PixelCharacterEmission component instead.
Shader "Lucasoft/ICF Core/Sprite Unlit Emissive"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _EmissionMap ("Emission Mask", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _EmissionIntensity ("Emission Intensity", Range(0, 8)) = 2.5
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _EmissionMap;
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
                float4 c = tex2D(_MainTex, i.uv) * i.color;
                float4 e = tex2D(_EmissionMap, i.uv);
                float3 rgb = c.rgb * c.a + e.rgb * e.a * i.color.a * _EmissionIntensity;
                // Effect pixels outside the body (eye beams, muzzle flashes) are additive light.
                return float4(rgb, c.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
