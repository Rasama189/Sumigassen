// Un personaggio intero con un solo materiale: colore e ombra stanno nei vertici, così corpo e vestiti si disegnano in un colpo.
// Lo stile è quello di Inchiostro: colori pieni, un solo gradino d'ombra, contorno netto.
Shader "Sumi/Vestito"
{
    Properties
    {
        _Velo ("Colore che copre tutto (alfa: quanto)", Color) = (1, 1, 1, 0)
        _Lampo ("Lampo bianco", Range(0, 1)) = 0
        _Contorno ("Colore del contorno", Color) = (0.08, 0.085, 0.11, 1)
        _Spessore ("Spessore del contorno", Range(0, 0.06)) = 0.006
        _Schizzo ("Solo linee", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Velo, _Contorno;
            half _Lampo, _Schizzo;
            float _Spessore;
        CBUFFER_END
        // I colori nei vertici arrivano così come li si sceglie: qui diventano lineari.
        half3 Lineare(half3 c) { return c * (c * (c * 0.305306011h + 0.682171111h) + 0.012522878h); }
        ENDHLSL

        Pass
        {
            Name "Colore"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // colore.a è la luce propria; ombra.a dice se il pezzo ha il contorno.
            struct Ingresso { float4 posizione : POSITION; float3 normale : NORMAL; half4 colore : COLOR; half4 ombra : TEXCOORD0; };
            struct Varianti { float4 clip : SV_POSITION; float3 mondo : TEXCOORD0; float3 normale : TEXCOORD1; half4 colore : TEXCOORD2; half4 ombra : TEXCOORD3; float3 suo : TEXCOORD4; };

            Varianti Vert(Ingresso i)
            {
                Varianti o;
                o.mondo = TransformObjectToWorld(i.posizione.xyz);
                o.clip = TransformWorldToHClip(o.mondo);
                o.normale = TransformObjectToWorldNormal(i.normale);
                o.colore = half4(lerp(Lineare(i.colore.rgb), _Velo.rgb, _Velo.a), i.colore.a);
                o.ombra = half4(Lineare(i.ombra.rgb), i.ombra.a);
                o.suo = i.posizione.xyz;
                return o;
            }

            half4 Frag(Varianti i) : SV_Target
            {
                // Nello schizzo restano i contorni e ciò che sul viso è scuro: ciglia, pupille, bocca, segni.
                if (_Schizzo > 0.5) return half4((i.ombra.a < 0.5 && dot(i.colore.rgb, half3(0.3, 0.59, 0.11)) < 0.16 ? 0 : 1).xxx, 1);
                Light sole = GetMainLight(TransformWorldToShadowCoord(i.mondo));
                half luce = dot(normalize(i.normale), sole.direction) * 0.5 + 0.5;
                half gradino = smoothstep(0.47, 0.5, luce) * smoothstep(0.4, 0.6, sole.shadowAttenuation);
                // Il legno del manichino ha le venature: strisce lunghe e un po' storte.
                half3 base = i.colore.rgb;
                if (i.ombra.a < 0.9)
                {
                    float onda = sin(i.suo.y * 9.0) * 0.6 + sin(i.suo.y * 23.0 + i.suo.x * 11.0) * 0.25;
                    float vena = frac((i.suo.x * 0.8 + i.suo.z) * 34.0 + onda);
                    base *= lerp(half3(1, 1, 1), half3(0.86, 0.77, 0.66), smoothstep(0.80, 0.86, vena) * (1 - smoothstep(0.93, 0.99, vena)));
                }
                half3 colore = base * lerp(i.ombra.rgb, half3(1, 1, 1), max(gradino, i.colore.a));
                return half4(lerp(colore, half3(1, 1, 1), _Lampo), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Contorno"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Ingresso { float4 posizione : POSITION; float3 normale : NORMAL; half4 ombra : TEXCOORD0; };

            float4 Vert(Ingresso i) : SV_POSITION
            {
                float3 mondo = TransformObjectToWorld(i.posizione.xyz);
                float3 normale = normalize(TransformObjectToWorldNormal(i.normale));
                // Da lontano il contorno si ingrossa un poco, altrimenti sparirebbe. Occhi e bocca non ne hanno: finiscono fuori dallo schermo.
                float distanza = distance(mondo, _WorldSpaceCameraPos);
                return i.ombra.a < 0.5 ? float4(0, 0, -10, 1) : TransformWorldToHClip(mondo + normale * _Spessore * clamp(distanza * 0.2, 0.55, 2.6));
            }

            half4 Frag() : SV_Target { return _Contorno; }
            ENDHLSL
        }

        Pass
        {
            Name "Ombre"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;

            struct Ingresso { float4 posizione : POSITION; float3 normale : NORMAL; };

            float4 Vert(Ingresso i) : SV_POSITION
            {
                float3 mondo = TransformObjectToWorld(i.posizione.xyz);
                float3 normale = TransformObjectToWorldNormal(i.normale);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(mondo, normale, _LightDirection)));
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "Profondita"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 posizione : POSITION) : SV_POSITION { return TransformObjectToHClip(posizione.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
