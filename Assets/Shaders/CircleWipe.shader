Shader "Hidden/CircleWipe"
{
    Properties
    {
        _MainTex ("Base (RGB)", 2D) = "white" {}
        _Radius ("Radius", Range(0, 1.1)) = 0
        _AspectRatio ("Aspect Ratio", Float) = 1.777
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Overlay" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            float _Radius;
            float _AspectRatio;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 将UV中心移到(0,0)，范围-1到1
                float2 centered = (i.uv - 0.5) * 2.0;
                // 修正宽高比，使圆形在屏幕上为正圆
                centered.x *= _AspectRatio;
                float dist = length(centered);
                // 从中心到角落的最大距离
                float maxDist = length(float2(_AspectRatio, 1.0));
                float normalizedDist = dist / maxDist;
                // 圆内=黑色，圆外=透明，边缘平滑过渡
                float alpha = smoothstep(_Radius, _Radius - 0.015, normalizedDist);
                return fixed4(0, 0, 0, alpha);
            }
            ENDCG
        }
    }
}
