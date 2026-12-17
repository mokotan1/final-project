Shader "CushionChallenge/UI/BartenderPalette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _StencilComp ("Stencil comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil operation", Float) = 0
        _StencilWriteMask ("Write mask", Float) = 255
        _StencilReadMask ("Read mask", Float) = 255
        _ColorMask ("Color mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _ClipRect;
            struct Varying
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
                half4 color : COLOR;
            };
            Varying vert(appdata_full v)
            {
                Varying o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.local = v.vertex.xy;
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }

            // One ink for silhouette and interior contours. All values are sRGB bytes.
            static const half3 Ink = half3(15, 10, 24);
            float4 _MainTex_TexelSize;

            half3 palette(half3 c, bool face)
            {
                half r = c.r, g = c.g, b = c.b;
                if (max(max(r,g),b) < 60) return Ink;

                // Shirt, sclera and glints.
                if (min(min(r,g),b) >= 232) return half3(255,253,249);
                if (b >= r - 9 && b >= g - 8)
                {
                    if (r > 167 && g > 170) return half3(220,217,239);
                    if (b - r < 40) return b > 163 ? half3(190,189,220) : Ink;
                    if (!face) return b > 70 ? half3(27,49,101) : Ink;
                    if (b > 186) return g > 150 ? half3(132,191,249) : half3(46,123,215);
                    if (b > 125) return half3(28,77,150);
                    return b >= 83 ? half3(27,49,101) : half3(12,25,58);
                }

                // Hair, waistcoat and brass.
                if (g - b > 52 && g > r * .39h)
                {
                    if (g >= 219) return half3(255,233,155);
                    if (g >= 173) return half3(255,195,61);
                    if (g >= 123) return half3(227,149,41);
                    return g >= 79 ? half3(150,82,31) : Ink;
                }

                // Skin, fingers and mouth.
                if (r >= 218 && g >= 162) return half3(255,196,164);
                if (r >= 211 && g >= 120) return half3(251,153,128);
                if (r >= 197 && g >= 72) return half3(234,106,91);
                if (r > 157 && r > g * 1.7h) return half3(184,53,54);
                if (r > 105 && r > g * 1.7h) return half3(112,32,40);
                return Ink;
            }

            // Treat the teal counter baked under the cuffs as empty space.
            half4 sampleCel(float2 uv, bool desk)
            {
                half4 c = tex2D(_MainTex, uv);
                if (desk && frac((1.0 - uv.y) * 2.0) > .82
                    && c.b > c.r + .025h && c.g > c.r + .025h && c.b < .57h)
                    c.a = 0;
                return c;
            }

            // Reject isolated specks without blurring the outline or sampling across
            // a detached lip/eyelid. A connected run of two pixels survives.
            half3 cleanTone(float2 uv, float2 texel, half3 center)
            {
                half3 a = tex2D(_MainTex, uv + float2(texel.x,0)).rgb;
                half3 b = tex2D(_MainTex, uv - float2(texel.x,0)).rgb;
                half3 c = tex2D(_MainTex, uv + float2(0,texel.y)).rgb;
                half3 d = tex2D(_MainTex, uv - float2(0,texel.y)).rgb;
                half3 lo = min(min(a,b),min(c,d));
                half3 hi = max(max(a,b),max(c,d));
                return clamp(center,lo,hi);
            }

            half4 frag(Varying i) : SV_Target
            {
                // The large counter cel and the smaller standing cel have different
                // native pixel densities. Work in the original sheet so the ink
                // follows the animated joints and stays fixed when the UI scales.
                bool desk = _MainTex_TexelSize.z > 1300;
                float2 texel = _MainTex_TexelSize.xy;
                float2 uv = i.uv;
                half4 c = sampleCel(uv, desk);
                float radius = c.a > .5h ? (desk ? 6 : 4) : (desk ? 3 : 2);
                float2 x = float2(radius * texel.x, 0);
                float2 y = float2(0, radius * texel.y);
                float2 d = floor(radius * .707 + .5) * texel;
                half4 crossA = half4(sampleCel(uv+x,desk).a, sampleCel(uv-x,desk).a,
                                    sampleCel(uv+y,desk).a, sampleCel(uv-y,desk).a);
                half4 diagonalA = half4(sampleCel(uv+d,desk).a, sampleCel(uv-d,desk).a,
                                       sampleCel(uv+float2(d.x,-d.y),desk).a,
                                       sampleCel(uv+float2(-d.x,d.y),desk).a);
                if (c.a < .5h)
                {
                    if (!any(crossA > .5h) && !any(diagonalA > .5h)) discard;
                    c = half4(Ink,1);
                }
                else if (any(crossA < .5h) || any(diagonalA < .5h))
                    c.rgb = Ink;
                else
                {
                    float row = frac((1.0 - uv.y) * 2.0);
                    bool face = row < (desk ? .49 : .21);
                    c.rgb = cleanTone(uv,texel,c.rgb);
                    #ifndef UNITY_COLORSPACE_GAMMA
                        c.rgb = LinearToGammaSpace(c.rgb);
                    #endif
                    c.rgb = palette(c.rgb * 255.0h, face);
                }
                c.rgb /= 255.0h;
                #ifndef UNITY_COLORSPACE_GAMMA
                    c.rgb = GammaToLinearSpace(c.rgb);
                #endif
                c *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                    c.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                    clip(c.a - .001h);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
