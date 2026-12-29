// Superfici trasparenti e luminose: pozze, scudi, scoppi, segni a terra.
Shader "Sumi/Velo"
{
    Properties
    {
        [MainColor] _BaseColor ("Colore", Color) = (1, 1, 1, 0.5)
        _Chiaro ("Venature", Color) = (1, 1, 1, 1)
        _Bordo ("Forza del bordo", Range(0, 1)) = 0.6
        _Sciolto ("Quanto è svanito", Range(0, 1)) = 0
        _Onda ("Movimento", Range(0, 1)) = 0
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
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _Chiaro;
                half _Bordo, _Sciolto, _Onda;
            CBUFFER_END

            struct Ingresso { float4 posizione : POSITION; float3 normale : NORMAL; float2 uv : TEXCOORD0; };
            struct Varianti { float4 clip : SV_POSITION; float3 mondo : TEXCOORD0; float3 normale : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varianti Vert(Ingresso i)
            {
                Varianti o;
                o.mondo = TransformObjectToWorld(i.posizione.xyz);
                o.clip = TransformWorldToHClip(o.mondo);
                o.normale = TransformObjectToWorldNormal(i.normale);
                o.uv = i.uv;
                return o;
            }

            float Caso(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Macchie(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Caso(c), Caso(c + float2(1, 0)), f.x), lerp(Caso(c + float2(0, 1)), Caso(c + float2(1, 1)), f.x), f.y);
            }

            half4 Frag(Varianti i) : SV_Target
            {
                // uv.x va da 0 al centro a 1 sul bordo.
                float macchie = Macchie(i.mondo.xz * 1.7 + _Time.y * _Onda * float2(0.6, 0.35));
                half bordo = smoothstep(0.75, 0.97, i.uv.x + (macchie - 0.5) * 0.12);
                half chiaro = step(0.6, macchie) * _Onda * 0.85;
                half alfa = saturate(_BaseColor.a + bordo * _Bordo);
                alfa *= step(_Sciolto, macchie * 0.98 + 0.01);
                return half4(lerp(_BaseColor.rgb, _Chiaro.rgb, saturate(chiaro + bordo * _Bordo * 0.6)), alfa);
            }
            ENDHLSL
        }
    }
}
