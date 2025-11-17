Shader "Custom/URP/Floor"
{
    Properties
    {
        _BaseMap   ("Albedo", 2D)  = "white" {}
        _BaseColor ("Color", Color) = (1,1,1,1)
        _Cutoff    ("Alpha Cutoff", Range(0,1)) = 0
        _Tiling  ("Tiling (world space)", Float) = 1.0
        _Sharpness ("Blend Sharpness", Float) = 2.0
        _Contrast ("Contrast", Float) = 1.0
        _ContrastRange("Contrast Pivot", Float) = 0.1
    }

    SubShader
    {
        Tags{
            "RenderPipeline"="UniversalRenderPipeline"
            "RenderType"="Opaque"
            "Queue"="Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags{ "LightMode"="UniversalForward" }
            Offset 5,5
            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag

            // ===== URP 关键关键词（主光阴影/额外光/软阴影/光照贴图 等）=====
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON

            // GPU Instancing（可选）
            #pragma multi_compile_instancing

            // ===== URP 头文件 =====
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // ===== 属性 / 常量 =====
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float4 _BaseColor;
            float _Cutoff;
            float4 _BaseMap_ST;
            
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float4 faceColor  : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_Position;
                float2 uv          : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float3 posWS       : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3; // 主光阴影坐标
                float4 faceColor   : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                // 物体 -> 世界 -> 裁剪坐标
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS   = TransformWorldToHClip(positionWS);
                OUT.posWS         = positionWS;

                // 法线变换到世界
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);

                // 主光阴影坐标（包含级联）
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                    OUT.shadowCoord = TransformWorldToShadowCoord(positionWS);
                #else
                    OUT.shadowCoord = 0;
                #endif
                OUT.faceColor = IN.faceColor;
                return OUT;
            }

            // 简单的 Lambert 漫反射
            float3 ShadeLambert(float3 N, float3 L, float3 lightColor, float atten)
            {
                float NdotL = saturate(dot(N, L));
                return lightColor * (NdotL * atten);
            }

              float4 TriplanarSample(
                float3 worldPos,
                float3 worldNormal,
                float  scale,
                float  sharpness)
            {
                float3 n  = normalize(worldNormal);
                float3 an = abs(n);

                // 权重：根据法线与 XYZ 轴的夹角
                float3 w = pow(an, sharpness);
                w /= (w.x + w.y + w.z + 1e-5);

                // 世界坐标投影到三个平面：
                //  X 轴朝外 => 用 YZ
                //  Y 轴朝外 => 用 XZ
                //  Z 轴朝外 => 用 XY
                float2 uvX = worldPos.zy * scale;
                float2 uvY = worldPos.xz * scale;
                float2 uvZ = worldPos.xy * scale;

                float4 colX = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvX);
                float4 colY = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvY);
                float4 colZ = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvZ);

                return colX * w.x + colY * w.y + colZ * w.z;
            }
       
            // pivot 表示对比度中心（0~1），一般用 0.5
            float3 Contrast(float3 color, float contrast, float contrastPivot)
            {
                const float pivot = contrastPivot;
                // 围绕 pivot 放大/缩小，再移回去
                float3 c = (color - pivot) * contrast + pivot;

                // 可选：防止超出 [0,1]
                c = saturate(c);
                return c;
            }
            float _Tiling;
            float _Sharpness;
            float _Contrast;
            float _ContrastRange;
            float4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                // 采样基础颜色
                float4 albedo = TriplanarSample(IN.posWS, IN.normalWS, _Tiling, _Sharpness);
                float pivot = lerp(0.5-_ContrastRange,0.5+_ContrastRange,IN.faceColor.r);
                albedo.xyz = Contrast(albedo.xyz, _Contrast, pivot) * _BaseColor;
                #if defined(_ALPHATEST_ON)
                    clip(albedo.a - _Cutoff);
                #endif

                // 规范化世界法线
                float3 N = normalize(IN.normalWS);

                // ===== 主光（含阴影）=====
                Light mainLight;
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                    mainLight = GetMainLight(IN.shadowCoord);
                #else
                    mainLight = GetMainLight();
                #endif

                float3 diffuse = ShadeLambert(N, mainLight.direction, mainLight.color, mainLight.distanceAttenuation * mainLight.shadowAttenuation);

                // ===== 额外光累加（逐像素）=====
                #if defined(_ADDITIONAL_LIGHTS)
                    uint addCount = GetAdditionalLightsCount();
                    for (uint i = 0; i < addCount; i++)
                    {
                        Light addLight = GetAdditionalLight(i, IN.posWS);
                        diffuse += ShadeLambert(N, addLight.direction, addLight.color, addLight.distanceAttenuation * addLight.shadowAttenuation);
                    }
                #endif

                // ===== 环境/间接光（简单使用球谐）=====
                float3 sh = SampleSH(N); // 由 Light Probe / 环境提供
                diffuse += sh;

                float3 finalRGB = albedo.rgb * diffuse;

                return float4(finalRGB, albedo.a);
            }
            ENDHLSL
        }

        // 直接复用 URP Lit 的 ShadowCaster / DepthOnly（减少样板代码）
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
        // 如需透明、裁剪、法线贴图等特性，可以再加额外 Pass 或宏
    }

    FallBack Off
}