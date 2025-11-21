Shader "Custom/EnergyShield"
{
    Properties
    {
        [Header(RenderingMode)]
        [Enum(UnityEngine.Rendering.BlendMode)]_SrcBlend("SrcBlend：源混合因子", int) = 0
        [Enum(UnityEngine.Rendering.BlendMode)]_DstBlend("DstBlend：目标混合因子", int) = 0
        
        [Space(10)]
        [Header(Main)]
        _MainTex             ("MainMap：主纹理", 2D) = "white" {}
        [HDR]_MainColor      ("MainColor：主纹理颜色", Color) = (1.0, 1.0, 1.0 ,1.0)
        _MainUVSpeedX        ("MainUVSpeed X：主纹理X轴移动度", Float) = 0
        _MainUVSpeedY        ("MainUVSpeed Y：主纹理Y轴移动度", Float) = 0
        
        [Space(10)]
        [Header(Normal)]
        _BumpMap             ("NormalMap：法线贴图", 2D) = "bump" {}
        _BumpScale           ("NormalScale：法线强度", Float) = 1.0
        
        [Space(10)]
        [Header(EdgeLight)]
        [HDR]_EdgeLightColor ("EdgeLightColor：边缘光颜色", Color) = (1.0, 1.0, 1.0 ,1.0)
        _EdgeLightFade       ("EdgeLightFade：边缘光范围", Range(0.1,5.0)) = 0.0
        
        [Space(10)]
        [Header(Fresnel)]
        [HDR]_FresnelColor  ("FresnelColor：菲涅尔颜色", Color) = (1.0,1.0,1.0,1.0)
        _FresnelScale       ("FresnelScale：菲涅尔反射率", Range(0.0,1.0)) = 1.0
        _FresnelPower       ("FresnelPower：菲涅尔强度", Range(0.0,10.0)) = 1.0
        
        [Space(10)]
        [Header(Distort)]
        _DistortTex        ("DistortMap", 2D) = "white" {}
        _DistortUVSpeedX   ("DistortUVSpeed X：扭曲X轴移动度", Float) = 0
        _DistortUVSpeedY   ("DistortUVSpeed Y：扭曲Y轴移动度", Float) = 0
        _DistortPower      ("DistortPower：扭曲强度", Range(0,1)) = 0
        
        [Space(10)]
        [Header(Streamer)]
        _StreamerSpeed     ("StreamerSpeed：流光速度",Float) = 50.0
        _StreamerDensity   ("StreamerDensity：流光密度", Float) = 0.01
        _StreamerPower     ("StreamerPower：流光强度", Range(0.0, 10.0)) = 8.0
    }
    
    SubShader
    {
        Tags       
        { 
            "RenderPipeline"="UniversalPipeline"
            "Queue"="Transparent"
            "RenderType"="Transparent"
        }

        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS :  SV_POSITION;
                float3 positionVS :  TEXCOORD0;
                float3 positionWS :  TEXCOORD1;
                float3 normalWS   :  NORMAL;
                float4 uv : TEXCOORD2;
                float3 vDirWS : TEXCOORD4;
                float3 tangentWS : TEXCOORD5;
                float3 bitangentWS : TEXCOORD6;
            };

            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _MainColor;
            float4 _DistortTex_ST;
            float4 _BumpMap_ST;
            half _BumpScale;
            half4 _EdgeLightColor;
            half _EdgeLightFade;
            half4 _FresnelColor;
            float _FresnelPower;
            half _FresnelScale;
            float _MainUVSpeedX; float _MainUVSpeedY;
            float _DistortUVSpeedX; float _DistortUVSpeedY;
            float _DistortPower;
            half _StreamerSpeed;
            half _StreamerDensity;
            half _StreamerPower;
            CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_CameraDepthTexture);SAMPLER(sampler_CameraDepthTexture);
            TEXTURE2D(_CameraOpaqueTexture);SAMPLER(sampler_CameraOpaqueTexture);
            TEXTURE2D(_DistortTex); SAMPLER(sampler_DistortTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            
            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionVS = TransformWorldToView(o.positionWS);
                o.positionCS = TransformWViewToHClip(o.positionVS);
                o.normalWS = normalize(TransformObjectToWorldNormal(v.normalOS));
                o.tangentWS = normalize(TransformObjectToWorldDir(v.tangentOS.xyz));
                o.bitangentWS = cross(o.normalWS, o.tangentWS) * v.tangentOS.w * unity_WorldTransformParams.w;
                o.vDirWS = normalize(_WorldSpaceCameraPos.xyz - o.positionWS);
                o.uv.xy = TRANSFORM_TEX(v.uv, _MainTex)  + float2(_MainUVSpeedX, _MainUVSpeedY) * _Time.y;
                o.uv.zw = TRANSFORM_TEX(v.uv, _DistortTex)  + float2(_DistortUVSpeedX, _DistortUVSpeedY) * _Time.y;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                // Normal Map Calculation
                half4 packedNormal = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv.xy);
                half3 localNormal = UnpackNormalScale(packedNormal, _BumpScale);
                half3x3 TBN = half3x3(i.tangentWS, i.bitangentWS, i.normalWS);
                half3 normalWS = normalize(mul(localNormal, TBN));

                float nDotv = saturate(dot(normalWS, i.vDirWS));                                                                                        // 菲涅尔
                float fresnel = pow(abs(1.0 - nDotv), _FresnelPower) * _FresnelScale;
                half4 fresnelColor = fresnel * _FresnelColor;
                
                float2 screenUV = i.positionCS.xy / _ScreenParams.xy;                                                                                     // 边缘交界线
                half depthtex = SAMPLE_TEXTURE2D(_CameraDepthTexture, sampler_CameraDepthTexture, screenUV).r;
                half depth = LinearEyeDepth(depthtex, _ZBufferParams);
                half edgeLight = saturate(1.0 -  (depth + i.positionVS.z) * _EdgeLightFade);
                half4 edgeLightColor = _EdgeLightColor * edgeLight;
                

                half timeMask = pow(abs(frac((i.positionWS.y + _Time.y * _StreamerSpeed) * _StreamerDensity) - 0.5) * 2, _StreamerPower);                 // 流动遮罩
                
                half distortValue = SAMPLE_TEXTURE2D(_DistortTex, sampler_DistortTex, i.uv.zw).r;                                                         // 扭曲效果
                half2 distortUV = lerp(screenUV,distortValue,_DistortPower);

                half var_MainTex = 1.0 - SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy).r;
                half4 var_Opaque = SAMPLE_TEXTURE2D(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, distortUV);                                        // 抓屏扭曲效果

                half4 finalColor = fresnelColor  + edgeLightColor + var_MainTex * 0.1 * _MainColor + var_Opaque * timeMask;                              // 最终颜色混合
                return finalColor;
            }
            ENDHLSL
        }
    }
}
