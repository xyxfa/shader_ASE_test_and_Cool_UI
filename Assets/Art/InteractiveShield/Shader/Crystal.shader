Shader "Custom/Crystal"
{
    Properties
    {
        [Header(Base)]
        _MainTex ("Base Map", 2D) = "white" {}
        [HDR]_BaseColor ("Base Color", Color) = (1,1,1,1)

        [Header(Bump)]
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1.0

        [Header(Parallax)]
        _ParallaxMap ("Height Map", 2D) = "black" {}
        _Parallax ("Parallax Scale", Range(0.005, 0.08)) = 0.02

        [Header(MatCap)]
        _MatCap ("MatCap Texture", 2D) = "white" {}
        _MatCapIntensity ("MatCap Intensity", Range(0, 5)) = 1.0

        [Header(Rim)]
        [HDR]_RimColor ("Rim Color", Color) = (0,1,1,1)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 3.0

        [Header(Hit Effect)]
        _HitPos ("Hit Position (World)", Vector) = (0,0,0,0)
        _HitRadius ("Hit Radius", Float) = 0
        _HitWidth ("Hit Width", Float) = 0.5
        [HDR]_HitColor ("Hit Color", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags 
        { 
            "RenderPipeline"="UniversalPipeline" 
            "RenderType"="Transparent" 
            "Queue"="Transparent" 
        }
        
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 viewDirWS  : TEXCOORD3;
                float2 uv         : TEXCOORD4;
                float3 tangentWS  : TEXCOORD5;
                float3 bitangentWS : TEXCOORD6;
                float3 viewDirTS  : TEXCOORD7; // Tangent Space View Dir for Parallax
            };

            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _BaseColor;
            float4 _BumpMap_ST;
            half _BumpScale;
            float4 _ParallaxMap_ST;
            half _Parallax;
            half _MatCapIntensity;
            half4 _RimColor;
            half _RimPower;
            float4 _HitPos;
            float _HitRadius;
            float _HitWidth;
            half4 _HitColor;
            CBUFFER_END

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_ParallaxMap); SAMPLER(sampler_ParallaxMap);
            TEXTURE2D(_MatCap); SAMPLER(sampler_MatCap);

            Varyings vert (Attributes v)
            {
                Varyings o;
                
                // World Position
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                
                // Normal & Tangent
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.tangentWS = normalize(TransformObjectToWorldDir(v.tangentOS.xyz));
                o.bitangentWS = cross(o.normalWS, o.tangentWS) * v.tangentOS.w * unity_WorldTransformParams.w;

                // View Direction
                o.viewDirWS = normalize(_WorldSpaceCameraPos.xyz - o.positionWS);

                // Tangent Space View Dir (for Parallax)
                float3x3 TBN = float3x3(o.tangentWS, o.bitangentWS, o.normalWS);
                o.viewDirTS = mul(TBN, o.viewDirWS); // Transpose of orthogonal matrix is inverse

                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                // --- 1. Parallax Mapping ---
                float3 viewDirTS = normalize(i.viewDirTS);
                float height = SAMPLE_TEXTURE2D(_ParallaxMap, sampler_ParallaxMap, i.uv).g; // Assume height in Green channel
                float2 parallaxOffset = viewDirTS.xy * (height * _Parallax);
                float2 uv = i.uv + parallaxOffset;

                // --- 2. Normal Mapping ---
                half4 packedNormal = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv);
                half3 localNormal = UnpackNormalScale(packedNormal, _BumpScale);
                half3x3 TBN = half3x3(i.tangentWS, i.bitangentWS, i.normalWS);
                half3 normalWS = normalize(mul(localNormal, TBN));

                // --- 3. Base Color ---
                half4 baseMap = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half4 finalColor = baseMap * _BaseColor;

                // --- 4. MatCap Reflection ---
                // Transform normal to View Space for MatCap
                float3 normalVS = TransformWorldToViewDir(normalWS, true); // true for direction
                float2 matCapUV = normalVS.xy * 0.5 + 0.5;
                half4 matCapColor = SAMPLE_TEXTURE2D(_MatCap, sampler_MatCap, matCapUV);
                finalColor.rgb += matCapColor.rgb * _MatCapIntensity;

                // --- 5. Rim Light (Fresnel) ---
                float NdotV = saturate(dot(normalWS, i.viewDirWS));
                float rim = pow(1.0 - NdotV, _RimPower);
                finalColor.rgb += rim * _RimColor.rgb;

                // --- 6. Hit Ripple Effect ---
                float dist = distance(i.positionWS, _HitPos.xyz);
                // Create a ring: 1.0 when dist is close to radius, 0.0 otherwise
                float diff = abs(dist - _HitRadius);
                float hitMask = 1.0 - smoothstep(0, _HitWidth, diff);
                // Fade out as it gets larger (optional)
                // hitMask *= saturate(1.0 - _HitRadius * 0.1); 
                
                finalColor.rgb += hitMask * _HitColor.rgb * _HitColor.a;

                return finalColor;
            }
            ENDHLSL
        }
    }
}
