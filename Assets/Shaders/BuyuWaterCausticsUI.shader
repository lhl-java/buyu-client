Shader "UI/BuyuWaterCaustics"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _WaveSpeed ("Wave Speed", Range(0, 2)) = 0.55
        _WaveAmp ("Wave Distortion", Range(0, 0.015)) = 0.0028
        _CausticStrength ("Caustic Strength", Range(0, 0.35)) = 0.14
        _BackdropSat ("Layer1 Saturation", Range(0.5, 1.1)) = 0.84
        _BackdropLuma ("Layer1 Brightness", Range(0.6, 1.1)) = 0.88
        _Vignette ("Edge Vignette", Range(0, 0.45)) = 0.16

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "BuyuWaterCaustics"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 uv       : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            half _WaveSpeed;
            half _WaveAmp;
            half _CausticStrength;
            half _BackdropSat;
            half _BackdropLuma;
            half _Vignette;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            // Lightweight mobile/WebGL half-precision dual-wave water caustic web
            half CausticPattern(half2 uv, half t)
            {
                half2 p1 = uv * 9.5h + half2(t * 0.42h, -t * 0.28h);
                half2 p2 = uv * 13.0h + half2(-t * 0.31h, t * 0.37h);
                half w1 = sin(p1.x + sin(p1.y * 1.3h + t * 0.6h));
                half w2 = cos(p2.y + sin(p2.x * 1.1h - t * 0.5h));
                half web = abs(w1 + w2) * 0.5h;
                half ridge = saturate(1.0h - web * 2.1h);
                return ridge * ridge;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                half t = (half)_Time.y * _WaveSpeed;

                // Gentle refraction ripple kept safely inside UV bounds
                half2 ripple;
                ripple.x = sin(i.uv.y * 18.0h + t * 1.7h) * _WaveAmp;
                ripple.y = cos(i.uv.x * 14.0h - t * 1.3h) * _WaveAmp * 0.8h;
                half2 sampleUv = saturate(i.uv + ripple);

                half4 col = tex2D(_MainTex, sampleUv) * i.color;

                // Layer-1 Scene Depth Separation: gently temper background saturation & luminance
                // so Layer-2 fishes + contact shadows and Layer-3 bullets/VFX/HUD read crisply.
                half luma = dot(col.rgb, half3(0.299h, 0.587h, 0.114h));
                col.rgb = lerp(half3(luma, luma, luma), col.rgb, _BackdropSat) * _BackdropLuma;

                // Animated sunlit underwater caustics concentrated softly across upper-mid ocean
                half caustic = CausticPattern(i.uv, t);
                half depthFade = saturate(0.35h + i.uv.y * 0.65h);
                col.rgb += half3(0.55h, 0.92h, 0.98h) * (caustic * _CausticStrength * depthFade);

                // Subtle ocean-frame vignette anchoring focus to the playable fishing stage
                half2 centered = i.uv - half2(0.5h, 0.5h);
                half vig = saturate(1.0h - dot(centered, centered) * 2.4h * _Vignette);
                col.rgb *= vig;

                return col;
            }
            ENDCG
        }
    }
}
