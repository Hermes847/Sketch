Shader "WireDepthBias"
{
    Properties
    {
        _Color("Color", Color) = (1,1,1,1)
        _RawDepthBias("RawDepth Bias", Float) = 0.001
        _SlopeBias("Slope Bias", Float) = 1.0
    }
    SubShader
    {
        Tags { "Queue"="Geometry+1" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off
            ZWrite Off
            Offset 1,1
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Color;
            float  _RawDepthBias;
            float  _SlopeBias;

            struct appdata { float4 vertex : POSITION; };
            struct v2f
            {
                float4 pos       : SV_POSITION;
                float4 screenPos : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float4 posCS = UnityObjectToClipPos(v.vertex);
                o.pos = posCS;
                o.screenPos = ComputeScreenPos(posCS);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return _Color;
            }
            ENDCG
        }
    }
}