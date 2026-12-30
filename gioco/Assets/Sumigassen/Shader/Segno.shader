// Il cerchio d'inchiostro che si disegna sotto chi casta: il giro si chiude quando la spell è pronta.
Shader "Sumi/Segno"
{
    Properties
    {
        [MainColor] _BaseColor ("Colore dell'elemento", Color) = (0.93, 0.29, 0.13, 1)
        _Inchiostro ("Inchiostro", Color) = (0.08, 0.085, 0.11, 1)
        _Quanto ("Quanto è pronta", Range(0, 1)) = 0
        _Lati ("Lati della figura", Float) = 3
        _Giro ("Rotazione", Float) = 0
        _Rotto ("Quanto è spezzato", Range(0, 1)) = 0
        _Alfa ("Trasparenza", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+1" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -2, -2
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _Inchiostro;
                float _Quanto, _Lati, _Giro, _Rotto, _Alfa;
            CBUFFER_END

            struct Varianti { float4 clip : SV_POSITION; float2 p : TEXCOORD0; };

            Varianti Vert(float4 posizione : POSITION)
            {
                Varianti o;
                o.clip = TransformObjectToHClip(posizione.xyz);
                o.p = posizione.xz;
                return o;
            }

            float Caso(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Rumore(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Caso(c), Caso(c + float2(1, 0)), f.x), lerp(Caso(c + float2(0, 1)), Caso(c + 1), f.x), f.y);
            }

            // Un tratto morbido solo sul bordo, qualunque sia la distanza da cui lo si guarda.
            float Tratto(float distanza, float mezzo) { float w = fwidth(distanza) + 0.0005; return 1 - smoothstep(mezzo - w, mezzo + w, abs(distanza)); }

            float Figura(float2 p, float lati, float apotema, float mezzo)
            {
                float passo = TWO_PI / lati, a = atan2(p.x, p.y);
                a = a - passo * floor(a / passo + 0.5);
                return Tratto(length(p) * cos(a) - apotema, mezzo);
            }

            half4 Frag(Varianti i) : SV_Target
            {
                float2 p = i.p;
                // Spezzandosi i pezzi si allontanano dal centro, ognuno per conto suo.
                float2 pezzo = floor(p * 5);
                p -= normalize(p + 0.0001) * _Rotto * Caso(pezzo) * 0.35;
                float r = length(p), angolo = frac(atan2(p.x, p.y) / TWO_PI + 1);
                float pelo = Rumore(float2(angolo * 90, r * 40)), onda = (Rumore(float2(angolo * 14, 3)) - 0.5) * 0.02;

                float fatto = step(angolo, _Quanto);
                float giro = Tratto(r - 0.9 + onda, 0.05) * step(0.18, pelo);
                float sottile = Tratto(r - 0.76, 0.013) + Tratto(r - 0.985, 0.009);

                float s = sin(_Giro), c = cos(_Giro);
                float2 q = float2(p.x * c - p.y * s, p.x * s + p.y * c), q2 = float2(p.x * c + p.y * s, -p.x * s + p.y * c);
                float lati = max(3, _Lati);
                float figure = max(Figura(q, lati, 0.72 * cos(PI / lati), 0.02), Figura(-q2, lati, 0.72 * cos(PI / lati), 0.02)) * step(r, 0.75);
                float centro = Tratto(r - 0.26, 0.02) + Tratto(r - 0.12, 0.05) * _Quanto;
                float tacche = step(0.5, frac(angolo * 36)) * step(0.79, r) * step(r, 0.83);

                float inchiostro = saturate(sottile + figure + centro + tacche) * step(0.12, pelo);
                float colorato = giro * fatto;
                float alfa = saturate(inchiostro + giro * (1 - fatto) * 0.25 + colorato);
                alfa = max(alfa, step(r, 0.98) * 0.16 * _Quanto);
                half3 colore = lerp(_Inchiostro.rgb, _BaseColor.rgb, saturate(colorato + step(alfa, 0.17)));
                // Compare dal centro verso fuori.
                alfa *= step(r, 0.3 + _Quanto * 12) * _Alfa * (1 - _Rotto) * step(_Rotto * 0.8, Caso(pezzo + 7));
                return half4(colore, alfa);
            }
            ENDHLSL
        }
    }
}
