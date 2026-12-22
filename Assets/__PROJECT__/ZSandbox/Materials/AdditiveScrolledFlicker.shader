Shader "Custom/AdditiveScrolledFlicker"
{
    Properties
    {
        _MainTex ("Particle Texture", 2D) = "white" {}
        _TintColor ("Tint Color", Color) = (0.5, 0.5, 0.5, 0.5)
        _Brightness ("Brightness", Range(0, 8)) = 1
        _Opacity ("Opacity", Range(0, 1)) = 1
        _InvFade ("Soft Particles Factor", Range(0.01, 3)) = 1

        [Header(Texture Scroll)]
        _ScrollSpeedX ("Scroll Speed X (UV per Second)", Float) = 0
        _ScrollSpeedY ("Scroll Speed Y (UV per Second)", Float) = 0

        [Header(Flicker)]
        _FlickerStrength ("Flicker Strength", Range(0, 1)) = 0.6
        _MinOpacity ("Minimum Flicker Opacity", Range(0, 1)) = 0.15
        _FlickerSpeed ("Flicker Speed", Float) = 1
        _FlickerContrast ("Flicker Contrast", Range(0.1, 8)) = 2

        [Header(Perlin Noise Coordinates)]
        [Enum(World,0,LineUV,1)] _NoiseSpace ("Noise Space", Float) = 0
        _NoiseDetail ("Noise Detail", Range(0, 1)) = 0.5
        _NoiseOffset ("Noise Offset (XYZ)", Vector) = (0, 0, 0, 0)

        [Header(World Space Noise)]
        _NoiseSize ("Noise Size (World Units)", Float) = 2
        _NoiseDirection ("Noise Motion Direction (XYZ)", Vector) = (0.31, 0.23, 0.17, 0)

        [Header(Line UV Noise)]
        _NoiseSizeU ("Noise Size Along Line (U)", Float) = 1
        _NoiseSizeV ("Noise Size Across Line (V)", Float) = 1
        [Toggle] _NoiseSyncScroll ("Match Texture Scroll", Float) = 1
        _NoiseScrollSpeedX ("Independent Noise Scroll U (UV per Second)", Float) = 0.1
        _NoiseScrollSpeedY ("Independent Noise Scroll V (UV per Second)", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Blend SrcAlpha One
        ColorMask RGB
        Cull Off
        Lighting Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_particles
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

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
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float2 baseUV : TEXCOORD4;
                UNITY_FOG_COORDS(2)
                #ifdef SOFTPARTICLES_ON
                float4 projPos : TEXCOORD3;
                #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _TintColor;
            float _Brightness;
            float _Opacity;
            float _InvFade;
            float _ScrollSpeedX;
            float _ScrollSpeedY;
            float _FlickerStrength;
            float _MinOpacity;
            float _FlickerSpeed;
            float _FlickerContrast;
            float _NoiseSpace;
            float _NoiseSize;
            float _NoiseDetail;
            float4 _NoiseDirection;
            float4 _NoiseOffset;
            float _NoiseSizeU;
            float _NoiseSizeV;
            float _NoiseSyncScroll;
            float _NoiseScrollSpeedX;
            float _NoiseScrollSpeedY;

            #ifdef SOFTPARTICLES_ON
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            #endif

            float3 noiseGradient(float3 cell)
            {
                float3 hash = frac(cell * float3(0.1031, 0.1030, 0.0973));
                hash += dot(hash, hash.yxz + 33.33);
                float3 gradient = frac((hash.xxy + hash.yxx) * hash.zyx) * 2.0 - 1.0;
                return gradient * rsqrt(max(dot(gradient, gradient), 0.0001));
            }

            // Gradient Perlin noise with quintic interpolation, returned in [0, 1].
            float perlinNoise(float3 position)
            {
                float3 cell = floor(position);
                float3 f = frac(position);
                float3 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);

                float n000 = dot(noiseGradient(cell), f);
                float n100 = dot(noiseGradient(cell + float3(1, 0, 0)), f - float3(1, 0, 0));
                float n010 = dot(noiseGradient(cell + float3(0, 1, 0)), f - float3(0, 1, 0));
                float n110 = dot(noiseGradient(cell + float3(1, 1, 0)), f - float3(1, 1, 0));
                float n001 = dot(noiseGradient(cell + float3(0, 0, 1)), f - float3(0, 0, 1));
                float n101 = dot(noiseGradient(cell + float3(1, 0, 1)), f - float3(1, 0, 1));
                float n011 = dot(noiseGradient(cell + float3(0, 1, 1)), f - float3(0, 1, 1));
                float n111 = dot(noiseGradient(cell + float3(1, 1, 1)), f - float3(1, 1, 1));

                float lower = lerp(lerp(n000, n100, u.x), lerp(n010, n110, u.x), u.y);
                float upper = lerp(lerp(n001, n101, u.x), lerp(n011, n111, u.x), u.y);
                return saturate(0.5 + 0.5 * lerp(lower, upper, u.z));
            }

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.color = IN.color;
                OUT.baseUV = TRANSFORM_TEX(IN.texcoord, _MainTex);
                OUT.uv = OUT.baseUV
                    + float2(_ScrollSpeedX, _ScrollSpeedY) * _Time.y;
                OUT.worldPos = mul(unity_ObjectToWorld, IN.vertex).xyz;

                #ifdef SOFTPARTICLES_ON
                OUT.projPos = ComputeScreenPos(OUT.vertex);
                OUT.projPos.z = -UnityObjectToViewPos(IN.vertex).z;
                #endif

                UNITY_TRANSFER_FOG(OUT, OUT.vertex);
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                #ifdef SOFTPARTICLES_ON
                float sceneDepth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(IN.projPos)));
                IN.color.a *= saturate(_InvFade * (sceneDepth - IN.projPos.z));
                #endif

                // Match legacy Particles/Additive tint and brightness before flicker.
                fixed4 color = 2.0 * IN.color * _TintColor * tex2D(_MainTex, IN.uv);
                color.rgb *= _Brightness;
                color.a = saturate(color.a) * saturate(_Opacity);

                if (_FlickerStrength > 0.0)
                {
                    float3 noisePos;
                    if (_NoiseSpace > 0.5)
                    {
                        // LineRenderer UVs follow the bends: U along the line, V across it.
                        // Use the same material tiling as the texture, without wrapping UVs.
                        float2 noiseScroll = float2(_NoiseScrollSpeedX, _NoiseScrollSpeedY) * _FlickerSpeed;
                        if (_NoiseSyncScroll > 0.5)
                            noiseScroll = float2(_ScrollSpeedX, _ScrollSpeedY);

                        // Divide both position and scroll by size, keeping the apparent
                        // speed equal to the texture regardless of the noise size.
                        float2 noiseUV = (IN.baseUV + noiseScroll * _Time.y)
                            / max(float2(_NoiseSizeU, _NoiseSizeV), float2(0.0001, 0.0001));
                        noisePos = float3(noiseUV, 0.0) + _NoiseOffset.xyz;
                    }
                    else
                    {
                        // Time moves the world-space field even for stationary objects.
                        noisePos = IN.worldPos / max(_NoiseSize, 0.0001)
                            + _NoiseOffset.xyz + _NoiseDirection.xyz * (_Time.y * _FlickerSpeed);
                    }
                    float noise = perlinNoise(noisePos);
                    float detail = saturate(_NoiseDetail) * 0.5;
                    if (detail > 0.0)
                        noise = (noise + detail * perlinNoise(noisePos * 2.0 + float3(17.1, 31.7, 11.3))) / (1.0 + detail);

                    noise = saturate((noise - 0.5) * max(_FlickerContrast, 0.0001) + 0.5);
                    float flickerOpacity = lerp(saturate(_MinOpacity), 1.0, noise);
                    // Flicker only reduces alpha; SrcAlpha blending also dims the additive light.
                    color.a *= lerp(1.0, flickerOpacity, saturate(_FlickerStrength));
                }

                UNITY_APPLY_FOG_COLOR(IN.fogCoord, color, fixed4(0, 0, 0, 0));
                return color;
            }
            ENDCG
        }
    }
}
