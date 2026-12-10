// Butcher Hero - Nước toon (Built-in RP), học theo shader nước bản web:
// sóng đỉnh nhẹ, màu nông -> sâu theo khoảng cách tới bờ đảo, 2 vòng bọt chạy quanh bờ, lấp lánh.
Shader "ButcherHero/Water"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.024, 0.188, 0.227, 1)
        _Shallow ("Shallow", Color) = (0.122, 0.541, 0.549, 1)
        _Foam ("Foam", Color) = (0.85, 0.97, 0.97, 1)
        _IslandRadius ("Island Radius", Float) = 30
        _IslB ("Neighbor Island B", Vector) = (0,0,0,0)
        _IslC ("Neighbor Island C", Vector) = (0,0,0,0)
        _ShoreWidth ("Shallow Width", Float) = 9
        _WaveHeight ("Wave Height", Float) = 0.12
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+1" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _Deep, _Shallow, _Foam;
            float _BH_LookSet, _BH_Exposure, _BH_Sparkle;
            float _IslandRadius, _ShoreWidth, _WaveHeight, _Seed;
            // đảo kề (chuỗi đảo nối cầu): xy = tâm (x, z), z = bán kính, w = seed; z = 0 là không có
            float4 _IslB, _IslC;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; UNITY_FOG_COORDS(1) };

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float edgeR(float ang, float radius, float seed)
            {
                // khớp gần đúng với RpgLook.EdgeRadius (viền đảo lồi lõm)
                return radius + 0.6 + 1.2 + 0.9 * sin(ang * 3.0 + seed) + 0.5 * sin(ang * 7.0 + seed * 1.7);
            }

            // khoảng cách ra biển tính từ bờ đảo gần nhất (đảo hiện tại ở gốc + tối đa 2 đảo kề)
            float shoreDist(float2 p, out float ang)
            {
                ang = atan2(p.y, p.x);
                float d = length(p) - edgeR(ang, _IslandRadius, _Seed);
                if (_IslB.z > 0)
                {
                    float2 q = p - _IslB.xy;
                    float a = atan2(q.y, q.x);
                    float db = length(q) - edgeR(a, _IslB.z, _IslB.w);
                    if (db < d) { d = db; ang = a; }
                }
                if (_IslC.z > 0)
                {
                    float2 q = p - _IslC.xy;
                    float a = atan2(q.y, q.x);
                    float dc = length(q) - edgeR(a, _IslC.z, _IslC.w);
                    if (dc < d) { d = dc; ang = a; }
                }
                return d;
            }

            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float t = _Time.y;
                wp.y += (sin(wp.x * 0.35 + t * 1.3) + cos(wp.z * 0.3 + t * 1.1)) * _WaveHeight;
                o.wp = wp;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;
                float ang;
                float d = shoreDist(i.wp.xz, ang);              // khoảng cách ra biển tính từ bờ
                float sh = saturate(1.0 - d / _ShoreWidth);
                float3 col = lerp(_Deep.rgb, _Shallow.rgb, sh * sh);

                // dải sáng gợn sóng (toon, 2 bậc)
                float ripple = sin(i.wp.x * 0.8 + t * 1.6) * sin(i.wp.z * 0.7 - t * 1.3);
                half spk = _BH_LookSet > 0.5 ? _BH_Sparkle : 1.0;
                col += step(0.82, ripple) * 0.06 * (0.4 + sh) * spk;

                // 2 vòng bọt: một bám bờ, một trôi ra rồi mờ dần
                float f1 = 1.0 - smoothstep(0.25, 0.55, abs(d - 0.35 - 0.25 * sin(ang * 9.0 + t * 1.8)));
                float ph = frac(t * 0.18);
                float f2 = (1.0 - smoothstep(0.08, 0.3, abs(d - (1.2 + ph * 4.5)))) * (1.0 - ph);
                float foam = saturate(max(f1, f2 * step(0.35, frac(ang * 6.0 + t * 0.1))));
                col = lerp(col, _Foam.rgb, foam * step(-0.5, d));

                // lấp lánh
                float2 cell = floor(i.wp.xz * 1.5);
                float tw = hash(cell + floor(t * 2.0));
                col += step(0.995, tw) * 0.5 * spk;

                // ánh mặt trời nhẹ
                col *= 0.75 + 0.35 * _LightColor0.rgb;
                col *= _BH_LookSet > 0.5 ? _BH_Exposure : 1.0;
                fixed4 c = fixed4(col, 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
    FallBack "Unlit/Color"
}
