Shader "Custom/ForceField"
{
    Properties
    {
        _NoiseTex ("NoiseMap", 2D) = "white" {}
        [HDR]_HitColor ("HitColor", Color) = (1.0,1.0,1.0,1.0)
        _NoiseIntensity ("NoiseIntensity：噪波强度", Range(0.0, 5.0)) = 0.0
        _HitSpread ("HitSpread：扩散边缘对比", Range(0.0, 10.0)) = 0.0
        _HitFadeRange ("HitFadeRange：消失范围", Float) = 0.0
        _HitFadePower ("HitFadePower：消失强度", Float) = 0.0
        _RampTex ("RampMap", 2D) = "white" {}
    }

    SubShader
    {
        Tags       
        { 
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="Opaque" 
            "Queue"="Geometry"
        }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 uv : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
            float4 _NoiseTex_ST;
            half _NoiseIntensity;
            half4 _HitColor;
            half _HitSpread;
            half _HitFadeRange;
            half _HitFadePower;
            uniform float4 _HitPosition;
            uniform half _HitSize;
            CBUFFER_END

            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            TEXTURE2D(_RampTex); SAMPLER(sampler_RampTex);

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.uv.xy = TRANSFORM_TEX(v.uv, _NoiseTex);
                o.uv.zw = v.uv;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                        half var_NoiseTex = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.uv.xy).r * _NoiseIntensity;
                        float dis = distance(_HitPosition.xyz, i.positionWS);
                        float disRange = clamp((_HitSize - dis - var_NoiseTex) / _HitSpread, 0.0, 1.0);
                        float fadeMask = clamp((1.0 - dis / _HitFadeRange) * _HitFadePower, 0.0, 1.0);
                        half var_RampTex = SAMPLE_TEXTURE2D(_RampTex, sampler_RampTex, float2(disRange, 0.5)).r;
                        float mask = var_RampTex * fadeMask;
                        half4 color = half4(mask * _HitColor.rgb, mask);
 
                return color;
            }
            ENDHLSL
        }
    }
}