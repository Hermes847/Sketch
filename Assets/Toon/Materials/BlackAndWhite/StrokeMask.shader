Shader "Unlit/StrokeMask"
{
    SubShader
    {
        Tags
        {
            "RenderType"="Opaque"
        }
        LOD 100

        Pass
        {
            Offset -1,-1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
                float4 uv0 : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 uv0 : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv0 = v.uv0;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                return i.uv0;
            }
            ENDCG
        }
    }
}