Shader "IREM/SSCurve_Instanced"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _CurveWidth("Curve Width Factor",Float) = 3
        [ShowAsVector2]_UVScale("UV Scale",Vector) = (1,1,0,0)
        _Color("Color",Color) = (1,1,1,1)
        _AlphaClipThreshold("Alpha Clip Threshold", Float) = 0.2
        _MinWidth("Min Width",Float) = 0
        _MaxWidth("Max Width",Float) = 6
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Transparent" "Queue"="Geometry" "CustomRendererType" = "Stroke"
        }
        LOD 100

        Pass
        {
            Cull Back
            ZWrite Off
            ZTest Always
            Offset -2,-2
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "UnityCG.cginc"
            StructuredBuffer<float4x4> _Matrices;

            #define UNITY_INSTANCING_PROCEDURAL_FUNC ProcSetup

            void ProcSetup()
            {
                #if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
                // 注意：只有 Procedural 打开我们才去访问 _Matrices
                float4x4 M = _Matrices[unity_InstanceID];
                unity_ObjectToWorld = M;
                unity_WorldToObject = inverse(M);
                #endif
            }


            struct appdata
            {
                float4 vertex : POSITION;
                float4 tangent : TANGENT;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 screen : TEXCOORD1; // 供深度/遮罩投影采样
                float4 center : TEXCOORD2; // 顶点中心（裁剪空间）
                float depth : TEXCOORD3;
                UNITY_FOG_COORDS(4)
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };


            // ---------- Instanced properties ----------
            UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
            UNITY_DEFINE_INSTANCED_PROP(float, _CurveWidth)
            UNITY_DEFINE_INSTANCED_PROP(float4, _UVScale)
            UNITY_DEFINE_INSTANCED_PROP(float, _AlphaClipThreshold)
            UNITY_DEFINE_INSTANCED_PROP(float, _MinWidth)
            UNITY_DEFINE_INSTANCED_PROP(float, _MaxWidth)
            UNITY_INSTANCING_BUFFER_END(Props)
            // -----------------------------------------

            inline float4 moveOnScreen(float4 cs, float2 screenOffset)
            {
                float2 sp = _ScreenParams.xy * (cs.xy / cs.w * 0.5 + 0.5);
                return float4(((sp - _ProjectionParams.x * screenOffset) / _ScreenParams.xy - 0.5) * 2 * cs.w, cs.z, cs.w);
            }

            inline float2 cs2ss(float4 cs)
            {
                return _ScreenParams.xy * (cs.xy / cs.w * 0.5 + 0.5);
            }

            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _StrokeMask;
            sampler2D _CameraDepthTexture;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);

                // 读取每实例参数
                float curveWidth = UNITY_ACCESS_INSTANCED_PROP(Props, _CurveWidth);
                float4 uvScale = UNITY_ACCESS_INSTANCED_PROP(Props, _UVScale);
                float minW = UNITY_ACCESS_INSTANCED_PROP(Props, _MinWidth);
                float maxW = UNITY_ACCESS_INSTANCED_PROP(Props, _MaxWidth);

                float4 pos_cs = UnityObjectToClipPos(v.vertex);
                o.center = pos_cs;

                float3 eyePos = mul(UNITY_MATRIX_MV, v.vertex).xyz;
                const float distance = abs(eyePos.z); // 避免过近异常

                float4x4 mvp = UNITY_MATRIX_MVP;
                float4 tan_cs = mul(mvp, float4(v.vertex.xyz + v.tangent.xyz, 1));

                float dir = sign(v.tangent.w);
                float dist = abs(v.tangent.w);

                // 构造“线段条带”的局部 UV（再走 _MainTex_ST）
                float2 uv = float2(dist * uvScale.x, 0.5 * dir * uvScale.y + 0.5);

                float2 tan_ss = cs2ss(tan_cs);
                float2 pos_ss = cs2ss(pos_cs);
                float2 dir_ss = normalize(tan_ss - pos_ss);

                float w = clamp(curveWidth / distance, minW, maxW);
                float2 offsetDir = w * dir * float2(dir_ss.y, -dir_ss.x);
                pos_cs = moveOnScreen(pos_cs, offsetDir);

                o.vertex = pos_cs;
                o.uv = TRANSFORM_TEX(uv, _MainTex);
                // 用 center 做投影采样坐标（未偏移）
                o.screen = ComputeScreenPos(o.center);
                o.depth = o.center.z / o.center.w;
                UNITY_TRANSFER_FOG(o, o.vertex);
                return o;
            }

            float SampleSceneRawDepth(float2 screenPos)
            {
                return SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, screenPos);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float dScene = tex2D(_StrokeMask, i.screen.xy / i.screen.w).r;
                float dSelf = i.depth;
                if (dScene < 0.000001 || (dSelf + 0.0000001 + fwidth(dScene) < dScene)) discard;

                float4 color = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                float alphaClipT = UNITY_ACCESS_INSTANCED_PROP(Props, _AlphaClipThreshold);

                fixed4 col = tex2D(_MainTex, i.uv.yx) * color;

                clip(col.a - alphaClipT);

                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}