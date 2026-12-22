Shader "UI/Blurred"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture (Not Sampled)", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BlurRadius ("Blur Radius (Pixels)", Range(0, 32)) = 8
        _BlurStrength ("Blur Strength", Range(0, 1)) = 1
        _EffectOpacity ("Effect Opacity", Range(0, 1)) = 1

        [Header(Chromatic Aberration)]
        _ChromaticStrength ("Chromatic Separation (Pixels)", Range(0, 20)) = 1.5
        [Enum(Radial,0,Edges,1)] _ChromaticMode ("Chromatic Mode", Float) = 1
        _ChromaticCenter ("Center (Panel UV)", Vector) = (0.5, 0.5, 0, 0)
        _ChromaticEdgeWidth ("Edge Width", Range(0.01, 1)) = 0.35
        _ChromaticPower ("Falloff Power", Range(0.1, 8)) = 1

        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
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
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        // Capture immediately before this UI batch, including previously drawn UI.
        // An unnamed grab avoids reusing the first panel's background for later panels.
        GrabPass { }

        Pass
        {
            Name "Default"

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 panelUV : TEXCOORD0;
                float4 grabPosition : TEXCOORD1;
                half4 mask : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _GrabTexture;
            float4 _GrabTexture_TexelSize;
            fixed4 _Color;
            float4 _ClipRect;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
            float _BlurRadius;
            float _BlurStrength;
            float _EffectOpacity;
            float _ChromaticStrength;
            float _ChromaticMode;
            float4 _ChromaticCenter;
            float _ChromaticEdgeWidth;
            float _ChromaticPower;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.color = IN.color * _Color;
                // A simple, unpacked white square provides normalized panel UVs.
                // Sprite RGB and alpha are intentionally ignored.
                OUT.panelUV = IN.texcoord;
                OUT.grabPosition = ComputeGrabScreenPos(OUT.vertex);

                float2 pixelSize = OUT.vertex.w;
                pixelSize /= abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float4 rect = clamp(_ClipRect, -2e10, 2e10);
                OUT.mask = half4(IN.vertex.xy * 2.0 - rect.xy - rect.zw,
                    0.25 / (0.25 * float2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixelSize)));
                return OUT;
            }

            float2 clampGrabUV(float2 uv)
            {
                float2 halfTexel = abs(_GrabTexture_TexelSize.xy) * 0.5;
                return clamp(uv, halfTexel, 1.0 - halfTexel);
            }

            half3 sampleBackground(float2 uv, float2 chromaticOffset)
            {
                if (_ChromaticStrength <= 0.0)
                    return tex2D(_GrabTexture, clampGrabUV(uv)).rgb;

                half red = tex2D(_GrabTexture, clampGrabUV(uv + chromaticOffset)).r;
                half green = tex2D(_GrabTexture, clampGrabUV(uv)).g;
                half blue = tex2D(_GrabTexture, clampGrabUV(uv - chromaticOffset)).b;
                return half3(red, green, blue);
            }

            half3 blurBackground(float2 uv, float2 chromaticOffset)
            {
                half3 center = sampleBackground(uv, chromaticOffset);
                if (_BlurRadius <= 0.0 || _BlurStrength <= 0.0)
                    return center;

                // A normalized 5x5 Gaussian approximation: [1, 4, 6, 4, 1]^2 / 256.
                // Sample the captured background directly, including beyond panel edges.
                // This avoids seams from blurring only the panel in a separate pass.
                float2 stepUV = abs(_GrabTexture_TexelSize.xy) * max(_BlurRadius, 0.0) * 0.5;
                half3 sum = 0;
                [unroll]
                for (int y = -2; y <= 2; y++)
                {
                    float wy = y == 0 ? 6.0 : (abs(y) == 1 ? 4.0 : 1.0);
                    [unroll]
                    for (int x = -2; x <= 2; x++)
                    {
                        float wx = x == 0 ? 6.0 : (abs(x) == 1 ? 4.0 : 1.0);
                        half3 sampleColor;
                        if (x == 0 && y == 0)
                            sampleColor = center;
                        else
                            sampleColor = sampleBackground(uv + float2(x, y) * stepUV, chromaticOffset);
                        sum += sampleColor * (wx * wy / 256.0);
                    }
                }
                return lerp(center, sum, saturate(_BlurStrength));
            }

            half4 frag(v2f IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                float2 grabUV = IN.grabPosition.xy / IN.grabPosition.w;
                float2 texelSize = abs(_GrabTexture_TexelSize.xy);
                float2 delta = IN.panelUV - _ChromaticCenter.xy;

                // Convert the panel-space radial direction into grab-texture pixels.
                // Derivatives account for rotated panels, aspect ratio and UV inversion.
                float2 uvDx = ddx(IN.panelUV);
                float2 uvDy = ddy(IN.panelUV);
                float determinant = uvDx.x * uvDy.y - uvDx.y * uvDy.x;
                float safeDeterminant = (determinant < 0.0 ? -1.0 : 1.0) * max(abs(determinant), 1e-12);
                float2 screenDelta = float2(
                    uvDy.y * delta.x - uvDy.x * delta.y,
                    uvDx.x * delta.y - uvDx.y * delta.x) / safeDeterminant;
                float2 grabDelta = ddx(grabUV) * screenDelta.x + ddy(grabUV) * screenDelta.y;
                float2 pixelDelta = grabDelta / max(texelSize, float2(1e-8, 1e-8));
                float2 direction = pixelDelta / max(length(pixelDelta), 0.0001);

                float falloff = saturate(length(delta * 2.0));
                if (_ChromaticMode > 0.5)
                {
                    float edgeDistance = max(abs(delta.x), abs(delta.y)) * 2.0;
                    falloff = smoothstep(1.0 - max(_ChromaticEdgeWidth, 0.0001), 1.0, edgeDistance);
                }
                falloff = pow(saturate(falloff), max(_ChromaticPower, 0.0001));
                float2 chromaticOffset = direction * max(_ChromaticStrength, 0.0) * falloff * texelSize;

                float alpha = saturate(_EffectOpacity);
                #ifdef UNITY_UI_CLIP_RECT
                half2 clipMask = saturate((_ClipRect.zw - _ClipRect.xy - abs(IN.mask.xy)) * IN.mask.zw);
                alpha *= clipMask.x * clipMask.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha - 0.001);
                #endif

                half3 background = blurBackground(grabUV, chromaticOffset);
                // Image alpha controls tint coverage, independently of background blur.
                // Half-transparent black therefore darkens the blurred background by half.
                half3 tinted = lerp(background, IN.color.rgb, saturate(IN.color.a));
                return half4(tinted * alpha, alpha);
            }
            ENDCG
        }
    }
}
