// Every shape in the playfield (bricks, paddles, balls, gifts, decorations) is one quad drawn with this
// shader: a signed distance field per shape, with border, glow and a few fill patterns.
// uv0 = local position (xy) + half size (zw)
// uv1 = corner radius, shape id, border width, glow size
// uv2 = pattern id, pattern scale
// uv3 = second colour (border / pattern / glow for filled-dark shapes)
Shader "Brickmates/Shape"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float4 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float4 uv2 : TEXCOORD2;
                float4 uv3 : TEXCOORD3;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float4 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float4 uv2 : TEXCOORD2;
                float4 uv3 : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv0 = v.uv0; o.uv1 = v.uv1; o.uv2 = v.uv2; o.uv3 = v.uv3;
                return o;
            }

            float sdRound(float2 p, float2 h, float r)
            {
                r = min(r, min(h.x, h.y));
                float2 q = abs(p) - (h - r);
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            }

            float sdEllipse(float2 p, float2 h)
            {
                float k0 = length(p / h);
                float k1 = length(p / (h * h));
                return k0 * (k0 - 1.0) / max(k1, 1e-5);
            }

            float dot2(float2 v) { return dot(v, v); }

            float sdHeart(float2 p)
            {
                p.x = abs(p.x);
                if (p.y + p.x > 1.0) return sqrt(dot2(p - float2(0.25, 0.75))) - sqrt(2.0) / 4.0;
                return sqrt(min(dot2(p - float2(0.0, 1.0)), dot2(p - 0.5 * max(p.x + p.y, 0.0)))) * sign(p.x - p.y);
            }

            float sdStar5(float2 p, float r, float rf)
            {
                const float2 k1 = float2(0.809016994375, -0.587785252292);
                const float2 k2 = float2(-k1.x, k1.y);
                p.x = abs(p.x);
                p -= 2.0 * max(dot(k1, p), 0.0) * k1;
                p -= 2.0 * max(dot(k2, p), 0.0) * k2;
                p.x = abs(p.x);
                p.y -= r;
                float2 ba = rf * float2(-k1.y, k1.x) - float2(0, 1);
                float h = clamp(dot(p, ba) / dot(ba, ba), 0.0, r);
                return length(p - ba * h) * sign(p.y * ba.x - p.x * ba.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv0.xy;
                float2 h = i.uv0.zw;
                float r = i.uv1.x;
                int shape = (int)(i.uv1.y + 0.5);
                float bw = i.uv1.z;
                float glow = i.uv1.w;
                int pat = (int)(i.uv2.x + 0.5);
                float sc = max(i.uv2.y, 1e-3);
                float4 c2 = i.uv3;

                float d;
                if (shape == 0) d = sdRound(p, h, r);
                else if (shape == 1) d = sdEllipse(p, h);
                else if (shape == 2)
                {
                    float s = h.y * 2.0 / 1.06;
                    float2 pn = float2(p.x, p.y + h.y) / s;
                    d = sdHeart(pn) * s;
                }
                else if (shape == 3)
                {
                    float rx = h.x * (1.0 - 0.16 * clamp(p.y / h.y, -1.0, 1.0));
                    d = sdEllipse(p, float2(rx, h.y));
                }
                else d = sdStar5(p / h.x, 1.0, 0.45) * h.x;

                float aa = max(fwidth(d), 1e-4) * 0.8;
                float fillA = saturate(0.5 - d / aa);

                float4 col = i.color;
                // fill patterns
                if (pat == 1) { float m = step(frac((p.x + p.y) / sc), 0.38); col.rgb = lerp(col.rgb, c2.rgb, m * c2.a); }
                else if (pat == 2) { float m = step(abs(p.x), h.x * 0.14); col.rgb = lerp(col.rgb, c2.rgb, m * c2.a); }
                else if (pat == 3) { float m = step(frac(p.y / sc + 0.25), 0.4); col.rgb = lerp(col.rgb, c2.rgb, m * c2.a); }
                else if (pat == 4) { float m = step(frac(p.x / sc), 0.5); col.rgb = lerp(col.rgb, c2.rgb, m * c2.a); }
                else if (pat == 5)
                {
                    if (p.y > h.y - sc) col.rgb = lerp(col.rgb, float3(1, 1, 1), 0.35);
                    else if (p.y < -h.y + sc) col.rgb *= 0.68;
                }
                else if (pat == 6)
                {
                    float ang = atan2(p.y, p.x) + 3.14159265;
                    int sct = (int)floor(ang / 1.0471976);
                    if (sct % 2 == 0) col.rgb = float3(1, 1, 1);
                    else if (sct % 4 == 3) col.rgb = c2.rgb;
                }
                else if (pat == 7) { if (p.y < -h.y + sc) col.rgb *= 0.86; }
                else if (pat == 8)
                {
                    float2 e = float2(abs(p.x) - h.x * 0.13, p.y);
                    float m = saturate(0.5 - (length(e) - h.y * 0.26) / aa);
                    col.rgb = lerp(col.rgb, c2.rgb, m);
                }

                // border (inside the edge)
                if (bw > 0.0)
                {
                    float bA = saturate(0.5 + (d + bw) / aa);
                    col = lerp(col, float4(c2.rgb, 1.0), bA * c2.a);
                }

                float a = fillA * col.a;
                float3 rgb = col.rgb;
                if (glow > 0.0 && d > 0.0)
                {
                    float g = saturate(1.0 - d / glow);
                    float ga = g * g * 0.55 * i.color.a;
                    float3 gc = bw > 0.0 ? c2.rgb : i.color.rgb;
                    rgb = lerp(gc, rgb, fillA);
                    a = a + (1.0 - fillA) * ga;
                }
                return float4(rgb, a);
            }
            ENDCG
        }
    }
}
