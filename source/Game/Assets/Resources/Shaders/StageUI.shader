Shader "Tsukikage/StageUI"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        // V4.2.4c：原来用 Blend One Zero 且强制 alpha=1，角色轮廓的 MSAA 边缘像素
        // （颜色已经和黑色透明背景混过一次，alpha 只剩覆盖率）被当成不透明直接贴上去，
        // 于是整个人外面套了一圈锯齿状黑描边。改成普通 alpha 混合 + 反预乘还原。
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            sampler2D _MainTex;
            fixed4 _Color;
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
                if (c.a < 0.004) discard;
                // 相机清屏色是全透明黑，MSAA 解析后的边缘像素颜色已被覆盖率乘过一遍（近似预乘），
                // 这里除回去恢复原色，否则轮廓仍会偏暗。
                c.rgb = saturate(c.rgb / max(c.a, 0.004));
                return c;
            }
            ENDCG
        }
    }
}