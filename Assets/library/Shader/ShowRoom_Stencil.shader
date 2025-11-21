Shader "Custom/ShowRoom_Stencil"
{
    //面板参数
    Properties
    {
        _MainTex            ("MainMap：基础色贴图", 2D) = "white" {}
        _BaseColor          ("BaseColor：基础色", Color) = (1,1,1,1)
        _MaskTex            ("MaskMap：遮罩贴图", 2D) = "" {}
        [Toggle]_MaskEnable ("MaskEnable", int) = 0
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
            Tags { "LightMode"="UniversalForward" }
            
            Stencil
            {
                Ref 1
                Comp NotEqual
                Pass Replace
            }
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_instancing
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma shader_feature _MASKENABLE_ON

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "Assets/Art/InteractiveShield/Script/MyHlslLibrary.hlsl"

            //模型数据 (appdata)
            struct Attributes
            {
                float4 positionOS    : POSITION;
                float3 normalOS      : NORMAL;
                float2 uv            : TEXCOORD0;
            };

            //顶点着色器处理后传入片元着色器的结构体 (v2f)
            struct Varyings
            {
                float4 positionCS    : SV_POSITION;
                float3 normalWS      : NORMAL;
                float4 uv            : TEXCOORD0;
                float3 positionWS    : TEXCOORD1;
                
            };

            //参数数据 (需要写在CBUFFER内部)
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _BaseColor;
            CBUFFER_END
            //贴图数据
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_MaskTex); SAMPLER(sampler_MaskTex);
            
            //顶点着色器
            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.uv.xy = TRANSFORM_TEX(v.uv, _MainTex);
                o.uv.zw = v.uv;
                return o;
            }

            //片元着色器
            half4 frag (Varyings i) : SV_Target
            {
                float3 lightDir = normalize(_MainLightPosition.xyz);
                
                //投影部分
                Light mylight=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                
                //遮罩部分
                half4 mask = 1;
                //遮罩开关
                #if _MASKENABLE_ON
                mask = half4(SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, i.uv.zw).xyz, 1);
                #endif
                
                //贴图采样
                half4 var_MainTex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy)  * _BaseColor.rgba * mask ;
                
                //直接光
                half3 directDiffCol = _MainLightColor.rgb * var_MainTex.rgb * max(0, dot(i.normalWS, normalize(lightDir)))  * mylight.shadowAttenuation;
            	//间接光(环境光)
                float3 envColor = ThreeColorAmbient(i.normalWS, unity_AmbientSky.rgb, unity_AmbientEquator.rgb, unity_AmbientGround.rgb);
            	half3 indirectDiffCol = envColor * var_MainTex.rgb;
                //计算最终混合颜色
                half3 color = directDiffCol + indirectDiffCol;
                return half4(color.rgb, 1);
            }
            ENDHLSL
        }
    }
    Fallback "Diffuse"
}
