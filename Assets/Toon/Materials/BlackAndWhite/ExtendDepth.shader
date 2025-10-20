Shader "Unlit/ExtendDepth"
{
    Properties
    {

    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalRenderPipeline"
            "RenderType"="Opaque"
            "Queue"="Geometry"
        }
        LOD 100

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthNormalsOnly" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Offset 2,2
            CGPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 tangent : TANGENT;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };


            inline float4 moveOnScreen(float4 cs, float2 screenOffset)
            {
                float2 sp = _ScreenParams.xy * (cs.xy / cs.w * 0.5 + 0.5);
                return float4(((sp - _ProjectionParams.x * screenOffset) / _ScreenParams.xy - 0.5) * 2 * cs.w, cs.z, cs.w);
            }

            inline float2 cs2ss(float4 cs)
            {
                return _ScreenParams.xy * (cs.xy / cs.w * 0.5 + 0.5);
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float4 pos_cs = UnityObjectToClipPos(v.vertex);

                float4x4 mvp = UNITY_MATRIX_MVP;
                float4 tan_cs = mul(mvp, float4(v.vertex.xyz + v.tangent.xyz, 1));

                float dir = sign(v.tangent.w);
                float2 tan_ss = cs2ss(tan_cs);
                float2 pos_ss = cs2ss(pos_cs);
                float2 dir_ss = normalize(tan_ss - pos_ss);

                float w = 1;
                float2 offsetDir = w * dir * float2(dir_ss.y, -dir_ss.x);
                pos_cs = moveOnScreen(pos_cs, offsetDir);

                o.vertex = pos_cs;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target0
            {
                UNITY_SETUP_INSTANCE_ID(i);
                return 0;
            }
            ENDCG
        }
    }
}
