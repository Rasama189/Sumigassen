// Il personaggio disegnato sul foglio: prima compaiono le linee, nell'ordine in cui la matita le traccia, poi il colore si allarga a macchie.
Shader "Sumi/Schizzo"
{
    Properties
    {
        _Linee ("Linee", 2D) = "black" {}
        _Colore ("Colore", 2D) = "black" {}
        _Tempo ("Quando si traccia ogni punto", 2D) = "white" {}
        _China ("China", Color) = (0.08, 0.085, 0.11, 1)
        _Avanti ("Linee fatte", Range(0, 1)) = 0
        _Tinta ("Colore steso", Range(0, 1)) = 0
        _Svanisce ("Svanisce", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Linee); SAMPLER(sampler_Linee);
            TEXTURE2D(_Colore); SAMPLER(sampler_Colore);
            TEXTURE2D(_Tempo); SAMPLER(sampler_Tempo);
            CBUFFER_START(UnityPerMaterial)
                half4 _China;
                float _Avanti, _Tinta, _Svanisce;
            CBUFFER_END

            struct Varianti { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            Varianti Vert(float4 posizione : POSITION, float2 uv : TEXCOORD0) { Varianti o; o.clip = TransformObjectToHClip(posizione.xyz); o.uv = uv; return o; }

            float Caso(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Macchie(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Caso(i), Caso(i + float2(1, 0)), f.x), lerp(Caso(i + float2(0, 1)), Caso(i + 1), f.x), f.y);
            }

            half4 Frag(Varianti i) : SV_Target
            {
                half4 linea = SAMPLE_TEXTURE2D(_Linee, sampler_Linee, i.uv), colore = SAMPLE_TEXTURE2D(_Colore, sampler_Colore, i.uv);
                float tempo = SAMPLE_TEXTURE2D(_Tempo, sampler_Tempo, i.uv).r;
                half segno = linea.a * (1 - dot(linea.rgb, half3(0.3, 0.59, 0.11))) * step(tempo, _Avanti);
                float quando = Macchie(i.uv * float2(5, 8)) * 0.55 + Macchie(i.uv * float2(17, 25)) * 0.15 + distance(i.uv, float2(0.5, 0.62)) * 0.5;
                half steso = colore.a * smoothstep(quando, quando + 0.07, _Tinta * 1.3);
                half3 c = lerp(colore.rgb, _China.rgb, segno);
                return half4(c, max(segno, steso) * (1 - _Svanisce));
            }
            ENDHLSL
        }
    }
}
