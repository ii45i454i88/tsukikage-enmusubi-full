Shader "Tsukikage/Character3D"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.25
        _SphereTex ("Sphere Texture", 2D) = "black" {}
        _SphereMode ("Sphere Mode", Float) = 0
        _SphereStrength ("Sphere Strength", Range(0,3)) = 1
        _Emission ("Emission", Range(0,2)) = 0
        _ZWrite ("ZWrite", Float) = 1
        _ZTest ("ZTest", Float) = 4
        _Cull ("Cull", Float) = 2
        _FaceMode ("Face Mode", Float) = 0
        _EyeMode ("Eye Mode", Float) = 0
        _FaceDetail ("Face Detail Layer", Float) = 0
        _ShadowTint ("Shadow Tint", Color) = (0.82, 0.80, 0.93, 1)
        _ShadowTintPower ("Shadow Tint Power", Range(0,1)) = 0.5
        _RimColor ("Rim Color", Color) = (1, 0.96, 0.92, 1)
        _RimPower ("Rim Power", Range(1,8)) = 3
        _RimStrength ("Rim Strength", Range(0,1)) = 0.22
        _LightSteps ("Light Steps (shadow, lit)", Vector) = (0.34, 0.70, 0, 0)
        _Brightness ("Brightness", Range(0.5,1.8)) = 1.0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull [_Cull]
        LOD 200

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            // 眼睛/眉毛/嘴是几乎和脸共面的贴片，给一点深度偏移避免 z-fighting 把五官切碎。
            Offset -2, -2
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _SphereTex;
            fixed4 _Color;
            float _Cutoff;
            float _SphereMode;
            float _SphereStrength;
            float _Emission;
            float _FaceMode;
            float _EyeMode;
            float _FaceDetail;
            fixed4 _ShadowTint;
            float _ShadowTintPower;
            fixed4 _RimColor;
            float _RimPower;
            float _RimStrength;
            float4 _LightSteps;
            float _Brightness;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i, fixed facing : VFACE) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
                // 睫毛、刘海等靠贴图 alpha 镂空。
                clip(c.a - _Cutoff);
                // V4.2.4c：裁剪之后一律按不透明输出。贴图里 alpha 0.3~0.9 的柔和噪点
                // 一旦带进 RT，在 UI 合成时会被当成半透明而与黑底相乘，脸和衣服上就出现
                // 一颗颗暗点。统一成 alpha=1 后，只有几何边缘的 MSAA 覆盖率会留下半透明。

                float3 n = normalize(i.worldNormal) * (facing > 0 ? 1.0 : -1.0);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                float ndl = dot(n, l);
                float halfLambert = ndl * 0.5 + 0.5;

                // 五官贴片（眼线 / 眉毛 / 嘴 / 睫毛 / 高光）：直接按贴图原色输出，
                // 只叠极弱的方向光。这些贴片本来就是按 Blender 视口画的，
                // 一旦吃三段色阶就会被压成灰片，眼睛没神、嘴唇发黑。
                if (_FaceDetail > 0.5)
                {
                    float3 flatCol = c.rgb * (0.93 + 0.07 * halfLambert) * _Brightness;
                    // 眼白别偏黄，轻微往冷白拉一点，瞳色不变。
                    flatCol.b = lerp(flatCol.b, min(1.0, flatCol.b * 1.02), 0.5);
                    return fixed4(flatCol, 1.0);
                }

                // 环境光只做底色，主光负责层次。
                float3 ambient = ShadeSH9(half4(n, 1.0)) * 0.35 + 0.10;

                // 三段色阶：阴影 / 中间 / 亮部，模仿 MMD 卡通渲染的硬边过渡。
                float shadowStep = smoothstep(_LightSteps.x - 0.06, _LightSteps.x + 0.06, halfLambert);
                float litStep = smoothstep(_LightSteps.y - 0.06, _LightSteps.y + 0.06, halfLambert);
                float shade = lerp(0.48, 0.78, shadowStep);
                shade = lerp(shade, 0.92, litStep);

                float3 col = c.rgb * (ambient + shade * 0.50 * _LightColor0.rgb) * _Brightness;

                // 皮肤：贴图本身接近纯白（FDE8E2），之前乘 1.16 会直接顶到纯白，
                // 看着像纸片。这里改成压亮度 + 提饱和 + 偏粉，才是 Blender 里的粉白肤色。
                if (_FaceMode > 0.5)
                {
                    // V4.2.5：原来 0.80~0.94 把粉白肤色压成了灰白，和脖子（body 贴图）有明显色差。
                    // 抬到 0.95~1.03 之后脸和脖子亮度接上，血色也回来了。
                    float faceLight = lerp(0.95, 1.03, halfLambert) * _Brightness;
                    float3 skin = c.rgb;
                    float lum = dot(skin, float3(0.299, 0.587, 0.114));
                    skin = lerp(float3(lum, lum, lum), skin, 1.22);   // 提饱和
                    skin = saturate(skin);
                    col = skin * faceLight;
                    // 原来是 (1.05,0.955,0.94)，绿蓝压得太狠，脸会发黄；改成轻微偏粉暖。
                    col *= float3(1.03, 0.985, 0.975);
                    // 暗部补一点血色，脸颊/下巴不会发灰。
                    // 注意：这里必须用连续渐变，不能用三段色阶的 shadowStep。
                    // 脸由「头 左侧 / 头 右侧 / 后脑」三块材质拼成，接缝处法线不连续，
                    // 一旦乘硬遮罩，接缝就会被打成一串暗点，看起来像脸破了个洞。
                    float shadeMask = 1.0 - smoothstep(0.14, 0.76, halfLambert);
                    col += float3(0.055, 0.012, 0.014) * shadeMask * c.rgb;
                }

                // 阴影区偏冷紫，亮部保持贴图原色。脸部同样走连续渐变，避免接缝放大。
                float shadowMask = 1.0 - (_FaceMode > 0.5
                    ? smoothstep(0.14, 0.76, halfLambert)
                    : shadowStep);
                if (_FaceMode > 0.5) shadowMask *= 0.30;
                col *= lerp(float3(1, 1, 1), _ShadowTint.rgb, shadowMask * _ShadowTintPower);

                // 边缘光：把角色从深色背景里勾出来，头发和肩线更立体。
                float rim = pow(1.0 - saturate(dot(n, viewDir)), _RimPower) * _RimStrength * 0.7;
                col += _RimColor.rgb * rim * c.rgb;

                // 眼部：几乎按贴图原色走，只保留一点点明暗，瞳孔不会被阴影吃掉。
                if (_EyeMode > 0.5)
                {
                    float3 eyeCol = c.rgb * (0.97 + 0.03 * halfLambert) * _Brightness;
                    col = lerp(col, eyeCol, 0.92);
                }

                // MMD 球面贴图：SPH(乘算) 提升瞳孔层次，SPA(加算) 负责高光。
                if (_SphereMode > 0.5)
                {
                    fixed4 sp = tex2D(_SphereTex, i.uv);
                    if (_SphereMode < 1.5) col = lerp(col, col * sp.rgb * 1.45, _SphereStrength);
                    else col = col + sp.rgb * sp.a * _SphereStrength * 0.45;
                }

                // 轻微高光：头发与衣服有质感，皮肤不出油光。
                float3 h = normalize(l + viewDir);
                float spec = pow(saturate(dot(n, h)), 32.0) * 0.08 * (1.0 - _FaceMode);
                col += spec * _LightColor0.rgb;

                col += c.rgb * _Emission;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    FallBack "Unlit/Texture"
}

