Shader "UI/WaveComposite"
{
    Properties
    {
        // Image still supplies its texture, but the procedural effect never samples it.
        [HideInInspector] [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [Header(Canvas Pixel Grid)]
        _CellSize ("Cell Size (Canvas Pixels)", Float) = 4
        [HDR] _WaveColor ("Wave Color (Value 1, RGB Only)", Color) = (0.15, 0.65, 1, 1)
        [HDR] _InterferenceColor ("Interference Color (Value 2, RGB Only)", Color) = (1, 0.85, 0.3, 1)
        _TimeScale ("Animation Time Scale", Float) = 1
        _TimeOffset ("Animation Time Offset (Seconds)", Float) = 0

        [Header(Wave A)]
        [Enum(Radial,0,Grid,1,DiamondGrid,2,Square,3,Diamond,4,Stripes,5)] _WaveAShape ("A Shape", Float) = 0
        [Enum(Static,0,Standing,1,Traveling,2,TravelingPulsing,3,StandingReversing,4)] _WaveAMode ("A Animation", Float) = 1
        _WaveAStrength ("A Strength", Range(0, 1)) = 1
        _WaveACenter ("A Center (Normalized XY)", Vector) = (0.5, 0.5, 0, 0)
        _WaveARotation ("A Rotation (Degrees)", Float) = 0
        _WaveASpacing ("A Crest Spacing (Canvas Pixels)", Float) = 64
        _WaveAWidth ("A Crest Width (Canvas Pixels)", Float) = 12
        _WaveASoftness ("A Crest Edge Softness (Canvas Pixels)", Float) = 4
        _WaveAPhase ("A Spatial Phase (Cycles)", Float) = 0
        _WaveASpeed ("A Travel Speed (Canvas Pixels Per Second)", Float) = 24
        _WaveAPulsePeriod ("A Pulse Period (Seconds)", Float) = 3
        _WaveAPulsePhase ("A Pulse Phase (Cycles)", Float) = 0
        _WaveAPulseDepth ("A Pulse Depth", Range(0, 1)) = 1
        _WaveARadius ("A Area Radius (Canvas Pixels, 0 = Unlimited)", Float) = 0
        _WaveARadiusSoftness ("A Area Edge Softness (Canvas Pixels)", Float) = 16

        [Header(Wave B)]
        [Enum(Radial,0,Grid,1,DiamondGrid,2,Square,3,Diamond,4,Stripes,5)] _WaveBShape ("B Shape", Float) = 1
        [Enum(Static,0,Standing,1,Traveling,2,TravelingPulsing,3,StandingReversing,4)] _WaveBMode ("B Animation", Float) = 1
        _WaveBStrength ("B Strength", Range(0, 1)) = 1
        _WaveBCenter ("B Center (Normalized XY)", Vector) = (0.5, 0.5, 0, 0)
        _WaveBRotation ("B Rotation (Degrees)", Float) = 0
        _WaveBSpacing ("B Crest Spacing (Canvas Pixels)", Float) = 48
        _WaveBWidth ("B Crest Width (Canvas Pixels)", Float) = 10
        _WaveBSoftness ("B Crest Edge Softness (Canvas Pixels)", Float) = 4
        _WaveBPhase ("B Spatial Phase (Cycles)", Float) = 0
        _WaveBSpeed ("B Travel Speed (Canvas Pixels Per Second)", Float) = 16
        _WaveBPulsePeriod ("B Pulse Period (Seconds)", Float) = 5
        _WaveBPulsePhase ("B Pulse Phase (Cycles)", Float) = 0.15
        _WaveBPulseDepth ("B Pulse Depth", Range(0, 1)) = 1
        _WaveBRadius ("B Area Radius (Canvas Pixels, 0 = Unlimited)", Float) = 0
        _WaveBRadiusSoftness ("B Area Edge Softness (Canvas Pixels)", Float) = 16

        [Header(Wave C)]
        [Enum(Radial,0,Grid,1,DiamondGrid,2,Square,3,Diamond,4,Stripes,5)] _WaveCShape ("C Shape", Float) = 3
        [Enum(Static,0,Standing,1,Traveling,2,TravelingPulsing,3,StandingReversing,4)] _WaveCMode ("C Animation", Float) = 2
        _WaveCStrength ("C Strength", Range(0, 1)) = 0
        _WaveCCenter ("C Center (Normalized XY)", Vector) = (0.5, 0.5, 0, 0)
        _WaveCRotation ("C Rotation (Degrees)", Float) = 0
        _WaveCSpacing ("C Crest Spacing (Canvas Pixels)", Float) = 80
        _WaveCWidth ("C Crest Width (Canvas Pixels)", Float) = 12
        _WaveCSoftness ("C Crest Edge Softness (Canvas Pixels)", Float) = 4
        _WaveCPhase ("C Spatial Phase (Cycles)", Float) = 0
        _WaveCSpeed ("C Travel Speed (Canvas Pixels Per Second)", Float) = 20
        _WaveCPulsePeriod ("C Pulse Period (Seconds)", Float) = 4
        _WaveCPulsePhase ("C Pulse Phase (Cycles)", Float) = 0
        _WaveCPulseDepth ("C Pulse Depth", Range(0, 1)) = 1
        _WaveCRadius ("C Area Radius (Canvas Pixels, 0 = Unlimited)", Float) = 0
        _WaveCRadiusSoftness ("C Area Edge Softness (Canvas Pixels)", Float) = 16

        [Header(Wave D)]
        [Enum(Radial,0,Grid,1,DiamondGrid,2,Square,3,Diamond,4,Stripes,5)] _WaveDShape ("D Shape", Float) = 4
        [Enum(Static,0,Standing,1,Traveling,2,TravelingPulsing,3,StandingReversing,4)] _WaveDMode ("D Animation", Float) = 3
        _WaveDStrength ("D Strength", Range(0, 1)) = 0
        _WaveDCenter ("D Center (Normalized XY)", Vector) = (0.5, 0.5, 0, 0)
        _WaveDRotation ("D Rotation (Degrees)", Float) = 0
        _WaveDSpacing ("D Crest Spacing (Canvas Pixels)", Float) = 96
        _WaveDWidth ("D Crest Width (Canvas Pixels)", Float) = 12
        _WaveDSoftness ("D Crest Edge Softness (Canvas Pixels)", Float) = 4
        _WaveDPhase ("D Spatial Phase (Cycles)", Float) = 0
        _WaveDSpeed ("D Travel Speed (Canvas Pixels Per Second)", Float) = -16
        _WaveDPulsePeriod ("D Pulse Period (Seconds)", Float) = 7
        _WaveDPulsePhase ("D Pulse Phase (Cycles)", Float) = 0.35
        _WaveDPulseDepth ("D Pulse Depth", Range(0, 1)) = 1
        _WaveDRadius ("D Area Radius (Canvas Pixels, 0 = Unlimited)", Float) = 0
        _WaveDRadiusSoftness ("D Area Edge Softness (Canvas Pixels)", Float) = 16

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
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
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
            Name "Default"

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 rectSize : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                half4 color : COLOR;
                float2 canvasPosition : TEXCOORD0;
                float2 rectSize : TEXCOORD1;
                half4 mask : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            half4 _WaveColor;
            half4 _InterferenceColor;
            float _CellSize;
            float _TimeScale;
            float _TimeOffset;
            float4 _ClipRect;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
            int _UIVertexColorAlwaysGammaSpace;

            // Keep each layer independent; all lengths below use Canvas pixels.
            #define DECLARE_WAVE(ID) \
                float _Wave##ID##Shape; \
                float _Wave##ID##Mode; \
                float _Wave##ID##Strength; \
                float4 _Wave##ID##Center; \
                float _Wave##ID##Rotation; \
                float _Wave##ID##Spacing; \
                float _Wave##ID##Width; \
                float _Wave##ID##Softness; \
                float _Wave##ID##Phase; \
                float _Wave##ID##Speed; \
                float _Wave##ID##PulsePeriod; \
                float _Wave##ID##PulsePhase; \
                float _Wave##ID##PulseDepth; \
                float _Wave##ID##Radius; \
                float _Wave##ID##RadiusSoftness;

            DECLARE_WAVE(A)
            DECLARE_WAVE(B)
            DECLARE_WAVE(C)
            DECLARE_WAVE(D)

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.color = IN.color;
                if (_UIVertexColorAlwaysGammaSpace && !IsGammaSpace())
                    OUT.color.rgb = UIGammaToLinear(OUT.color.rgb);

                // UV0 and UV1 are supplied by UIWaveCompositeImage. They survive
                // Canvas batching and do not depend on the sprite atlas or pivot.
                OUT.rectSize = IN.rectSize;
                OUT.canvasPosition = IN.uv * IN.rectSize;

                float2 pixelSize = OUT.vertex.w;
                pixelSize /= abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float4 clipRect = clamp(_ClipRect, -2e10, 2e10);
                OUT.mask = half4(IN.vertex.xy * 2 - clipRect.xy - clipRect.zw,
                    0.25 / (0.25 * half2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixelSize)));
                return OUT;
            }

            float Crest(float distance, float spacing, float width, float softness, float phase)
            {
                // Distance to the nearest periodic crest, measured in Canvas pixels.
                float crestDistance = abs(frac(distance / spacing + phase + 0.5) - 0.5) * spacing;
                float halfWidth = clamp(width * 0.5, 0.0, spacing * 0.5);
                float edgeWidth = clamp(softness, 0.0001, max(halfWidth, 0.0001));
                float profile = 1.0 - smoothstep(max(halfWidth - edgeWidth, 0.0),
                    max(halfWidth, 0.0001), crestDistance);
                return width > 0.0 ? profile : 0.0;
            }

            float EvaluateWave(float2 position, float2 rectSize, float time,
                float shape, float mode, float strength, float2 center, float rotation,
                float spacing, float width, float softness, float phase, float speed,
                float pulsePeriod, float pulsePhase, float pulseDepth, float radius, float radiusSoftness)
            {
                if (strength <= 0.0 || width <= 0.0)
                    return 0.0;

                spacing = max(spacing, 0.001);
                float2 delta = position - center * rectSize;
                float sine, cosine;
                sincos(radians(rotation), sine, cosine);
                float2 p = float2(cosine * delta.x + sine * delta.y,
                    -sine * delta.x + cosine * delta.y);

                // Both standing modes keep the spatial pattern fixed. Only the
                // two traveling modes move their crests.
                float spatialPhase = phase;
                if (mode > 1.5 && mode < 3.5)
                    spatialPhase -= time * speed / spacing;

                float value;
                float areaDistance;
                if (shape < 0.5) // Radial rings.
                {
                    areaDistance = length(p);
                    value = Crest(areaDistance, spacing, width, softness, spatialPhase);
                }
                else if (shape < 2.5) // Orthogonal or diagonal line grid.
                {
                    if (shape > 1.5)
                        p = float2(p.x + p.y, p.y - p.x) * 0.70710678118;
                    areaDistance = max(abs(p.x), abs(p.y));
                    // A grid is one layer: its own crossings stay within [0, 1].
                    value = max(Crest(p.x, spacing, width, softness, spatialPhase),
                        Crest(p.y, spacing, width, softness, spatialPhase));
                }
                else if (shape < 3.5) // Concentric squares.
                {
                    areaDistance = max(abs(p.x), abs(p.y));
                    value = Crest(areaDistance, spacing, width, softness, spatialPhase);
                }
                else if (shape < 4.5) // Concentric diamonds; distances measured normal to an edge.
                {
                    areaDistance = (abs(p.x) + abs(p.y)) * 0.70710678118;
                    value = Crest(areaDistance, spacing, width, softness, spatialPhase);
                }
                else // Parallel stripes.
                {
                    areaDistance = length(p);
                    value = Crest(p.x, spacing, width, softness, spatialPhase);
                }

                if ((mode > 0.5 && mode < 1.5) || mode > 2.5)
                {
                    float pulse = 0.5 + 0.5 * cos(UNITY_TWO_PI *
                        (time / max(pulsePeriod, 0.001) + pulsePhase));
                    if (mode > 3.5)
                    {
                        // At phase 0 keep the original pattern; half a period
                        // later swap its bright crests and dark gaps. Apply this
                        // before the area mask so the exterior stays dark.
                        value = lerp(value, 1.0 - value, (1.0 - pulse) * saturate(pulseDepth));
                    }
                    else
                    {
                        value *= lerp(1.0, pulse, saturate(pulseDepth));
                    }
                }

                if (radius > 0.0)
                {
                    float edge = clamp(radiusSoftness, 0.0001, radius);
                    value *= 1.0 - smoothstep(radius - edge, radius, areaDistance);
                }

                return value * saturate(strength);
            }

            #define SAMPLE_WAVE(ID) EvaluateWave(position, IN.rectSize, time, \
                _Wave##ID##Shape, _Wave##ID##Mode, _Wave##ID##Strength, \
                _Wave##ID##Center.xy, _Wave##ID##Rotation, _Wave##ID##Spacing, \
                _Wave##ID##Width, _Wave##ID##Softness, _Wave##ID##Phase, _Wave##ID##Speed, \
                _Wave##ID##PulsePeriod, _Wave##ID##PulsePhase, _Wave##ID##PulseDepth, \
                _Wave##ID##Radius, _Wave##ID##RadiusSoftness)

            half4 frag(v2f IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                float cellSize = max(_CellSize, 0.001);
                // Anchor the square grid at the bottom left of the rect. Every
                // layer, including its area mask, samples the same cell center.
                float2 position = (floor(IN.canvasPosition / cellSize) + 0.5) * cellSize;
                float time = _Time.y * _TimeScale + _TimeOffset;
                float value = SAMPLE_WAVE(A) + SAMPLE_WAVE(B) + SAMPLE_WAVE(C) + SAMPLE_WAVE(D);

                half3 rgb = lerp(IN.color.rgb, _WaveColor.rgb, saturate(value));
                rgb = lerp(rgb, _InterferenceColor.rgb, saturate(value - 1.0));
                half4 color = half4(rgb, IN.color.a);

                #ifdef UNITY_UI_CLIP_RECT
                half2 mask = saturate((_ClipRect.zw - _ClipRect.xy - abs(IN.mask.xy)) * IN.mask.zw);
                color.a *= mask.x * mask.y;
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}
