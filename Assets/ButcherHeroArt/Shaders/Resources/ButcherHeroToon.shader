// Butcher Hero - Toon shader (Built-in Render Pipeline).
// Học theo bản web (MeshToonMaterial + gradientMap 4 bậc + rim + viền inverted-hull):
//  - Màu đỉnh (sRGB, xuất từ Blender) x _Color, ánh sáng chia 4 bậc 70/140/205/255.
//  - Rim light kiểu Fresnel, ambient từ RenderSettings (Trilight -> SH).
//  - Vertex alpha = 0 -> phát sáng (mắt quái xương), _Emission điều chỉnh.
//  - Viền đen dày theo mét thế giới, gió cho cây cỏ (_Wind), chớp trắng khi trúng đòn (_Flash).
Shader "ButcherHero/Toon"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        [Toggle] _UseVertexColor ("Use Vertex Color", Float) = 1
        _RimColor ("Rim Color", Color) = (0.42, 0.33, 0.27, 1)
        _RimPower ("Rim Power", Float) = 3
        [HDR] _EmissionColor ("Emission (vertex alpha = 0)", Color) = (1.6, 1.9, 2.4, 1)
        [HDR] _SelfEmission ("Self Emission", Color) = (0,0,0,0)
        _Flash ("Hit Flash", Range(0,1)) = 0
        _FlashColor ("Flash Color", Color) = (1,1,1,1)
        _Wind ("Wind Sway", Float) = 0
        _OutlineColor ("Outline Color", Color) = (0.039, 0.02, 0.027, 1)
        _OutlineWidth ("Outline Width (m)", Float) = 0.02
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    fixed4 _Color;
    float _UseVertexColor;
    fixed4 _RimColor;
    float _RimPower;
    half4 _EmissionColor;
    half4 _SelfEmission;
    float _Flash;
    fixed4 _FlashColor;
    float _Wind;
    // hệ số global từ RpgScaleSettings (RpgLook.ApplyShaderGlobals); chưa đặt (_BH_LookSet = 0) thì giữ như cũ
    float _BH_LookSet, _BH_Exposure, _BH_RimMult;
    fixed4 _OutlineColor;
    float _OutlineWidth;

    // Lắc theo gió: càng cao càng lắc, lệch pha theo vị trí thế giới (giống shader 'rimw' bản web).
    float3 WindOffset(float3 objPos)
    {
        if (_Wind <= 0) return 0;
        float3 pivot = mul(unity_ObjectToWorld, float4(0,0,0,1)).xyz;
        float h = max(0, objPos.y);
        float t = _Time.y;
        return float3(sin(t * 2.2 + pivot.x * 0.6 + pivot.z * 0.45) * h * 0.06,
                      0,
                      cos(t * 1.7 + pivot.z * 0.5) * h * 0.03) * _Wind;
    }

    // Màu đỉnh được xuất ở sRGB: đưa về linear khi project dùng Linear color space.
    fixed4 VertexTint(float4 vc)
    {
        float4 c = _UseVertexColor > 0.5 ? vc : float4(1,1,1,1);
        #ifndef UNITY_COLORSPACE_GAMMA
        c.rgb = GammaToLinearSpace(c.rgb);
        #endif
        return c;
    }

    // Gradient 4 bậc giống DataTexture [70,140,205,255] của bản web.
    half ToonRamp(half halfLambert)
    {
        half k = floor(saturate(halfLambert) * 3.999);
        return k < 0.5 ? 0.2745 : (k < 1.5 ? 0.549 : (k < 2.5 ? 0.804 : 1.0));
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wn : TEXCOORD0;
                float3 wp : TEXCOORD1;
                fixed4 col : COLOR;
                SHADOW_COORDS(2)
                UNITY_FOG_COORDS(3)
            };

            v2f vert(appdata v)
            {
                v2f o;
                v.vertex.xyz += mul((float3x3)unity_WorldToObject, WindOffset(v.vertex.xyz));
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.col = VertexTint(v.color);
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.wn);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                UNITY_LIGHT_ATTENUATION(atten, i, i.wp);
                half hl = dot(n, l) * 0.5 + 0.5;
                half ramp = ToonRamp(hl * lerp(0.45, 1.0, atten));
                fixed3 albedo = i.col.rgb * _Color.rgb;
                half3 light = _LightColor0.rgb * ramp + ShadeSH9(half4(n, 1));
                half3 c = albedo * light;
                half rimK = _BH_LookSet > 0.5 ? _BH_RimMult : 1.0;
                half expo = _BH_LookSet > 0.5 ? _BH_Exposure : 1.0;
                c += _RimColor.rgb * pow(1.0 - saturate(dot(n, v)), _RimPower) * rimK;
                c *= expo;
                c += (1.0 - i.col.a) * _EmissionColor.rgb * (_UseVertexColor > 0.5 ? 1 : 0);
                c += _SelfEmission.rgb;
                c = lerp(c, _FlashColor.rgb, _Flash);
                fixed4 col = fixed4(c, 1);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }

        Pass
        {
            Name "FORWARD_ADD"
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd
            #pragma multi_compile_fog
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wn : TEXCOORD0;
                float3 wp : TEXCOORD1;
                fixed4 col : COLOR;
                SHADOW_COORDS(2)
                UNITY_FOG_COORDS(3)
            };

            v2f vert(appdata v)
            {
                v2f o;
                v.vertex.xyz += mul((float3x3)unity_WorldToObject, WindOffset(v.vertex.xyz));
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.col = VertexTint(v.color);
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.wn);
                float3 l = normalize(UnityWorldSpaceLightDir(i.wp));
                UNITY_LIGHT_ATTENUATION(atten, i, i.wp);
                half ramp = ToonRamp((dot(n, l) * 0.5 + 0.5)) * atten;
                half expo = _BH_LookSet > 0.5 ? _BH_Exposure : 1.0;
                fixed4 col = fixed4(i.col.rgb * _Color.rgb * _LightColor0.rgb * ramp * (1 - _Flash) * expo, 1);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, col, fixed4(0,0,0,0));
                return col;
            }
            ENDCG
        }

        // Viền inverted-hull: đẩy đỉnh theo normal (mét thế giới), chỉ vẽ mặt sau.
        Pass
        {
            Name "OUTLINE"
            Tags { "LightMode"="Always" }
            Cull Front
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; UNITY_FOG_COORDS(0) };

            v2f vert(appdata v)
            {
                v2f o;
                v.vertex.xyz += mul((float3x3)unity_WorldToObject, WindOffset(v.vertex.xyz));
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 wn = UnityObjectToWorldNormal(v.normal);
                wp += wn * _OutlineWidth;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                if (_OutlineWidth <= 0) o.pos = float4(0, 0, -2, 1); // tắt viền: đẩy ra ngoài clip
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = _OutlineColor;
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }

        Pass
        {
            Name "SHADOWCASTER"
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster

            struct v2f { V2F_SHADOW_CASTER; };

            v2f vert(appdata_base v)
            {
                v2f o;
                v.vertex.xyz += mul((float3x3)unity_WorldToObject, WindOffset(v.vertex.xyz));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
