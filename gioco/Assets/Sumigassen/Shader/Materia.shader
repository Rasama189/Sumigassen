// Una materia che si raffredda: lava liquida, crosta spaccata, roccia. Stessi gradini di luce e stesso contorno dei personaggi.
Shader "Sumi/Materia"
{
    Properties
    {
        [MainColor] _BaseColor ("Corpo liquido", Color) = (0.93, 0.29, 0.13, 1)
        _Chiaro ("Vene calde", Color) = (1, 0.78, 0.26, 1)
        _Scuro ("Liquido in ombra", Color) = (0.66, 0.1, 0.09, 1)
        _Roccia ("Roccia", Color) = (0.36, 0.31, 0.32, 1)
        _RocciaOmbra ("Roccia in ombra", Color) = (0.17, 0.14, 0.18, 1)
        _Contorno ("Contorno", Color) = (0.08, 0.085, 0.11, 1)
        _Spessore ("Spessore del contorno", Range(0, 0.06)) = 0.02
        _Freddo ("Quanto è fredda", Range(0, 1)) = 0
        _Centro ("Centro e raggio", Vector) = (0, 0, 0, 2)
        _Scorre ("Tempo dello scorrimento", Float) = 0
        _Grana ("Quanto è fitto il disegno", Float) = 1
        _Crepe ("Quanto è rovinata", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _Chiaro, _Scuro, _Roccia, _RocciaOmbra, _Contorno;
            float4 _Centro;
            float _Spessore, _Freddo, _Scorre, _Grana, _Crepe;
        CBUFFER_END

        // Chi si sta guardando: ciò che gli sta davanti si apre a puntini, così un muro di lava non copre mai lo schermo.
        float4 _Fulcro;

        // Il contorno si toglie un po' oltre: dove la pelle è aperta si vedrebbe l'inchiostro del lato interno.
        void Apri(float3 mondo, float2 pixel, float fin_dove)
        {
            float3 v = mondo - _WorldSpaceCameraPos, p = _Fulcro.xyz - _WorldSpaceCameraPos;
            float t = dot(v, p) / max(0.01, dot(p, p));
            if (_Fulcro.w < 0.5 || t > fin_dove) return;
            float lontano = length(v - p * t) / (0.35 + 1.5 * saturate(t));
            // Vicinissimo alla telecamera sparisce comunque.
            float quanto = min(smoothstep(0.75, 1.5, lontano), smoothstep(0.5, 1.6, length(v)));
            float2 q = fmod(floor(pixel / 2), 4);
            float soglia = frac((q.x * 5 + q.y * 7 + q.x * q.y * 3) / 16.0) * 0.96 + 0.02;
            clip(quanto - soglia);
        }

        float3 Caso3(float3 p)
        {
            p = float3(dot(p, float3(127.1, 311.7, 74.7)), dot(p, float3(269.5, 183.3, 246.1)), dot(p, float3(113.5, 271.9, 124.6)));
            return frac(sin(p) * 43758.5453);
        }

        float Rumore(float3 p)
        {
            float3 c = floor(p), f = frac(p);
            f = f * f * (3 - 2 * f);
            #define A(i, j, k) Caso3(c + float3(i, j, k)).r
            return lerp(lerp(lerp(A(0,0,0), A(1,0,0), f.x), lerp(A(0,1,0), A(1,1,0), f.x), f.y),
                        lerp(lerp(A(0,0,1), A(1,0,1), f.x), lerp(A(0,1,1), A(1,1,1), f.x), f.y), f.z);
        }

        // Placche irregolari: x è la distanza dalla crepa più vicina, y un numero proprio di ogni placca.
        float2 Placche(float3 p)
        {
            float3 c = floor(p), f = frac(p);
            float primo = 8, secondo = 8, chi = 0;
            for (int z = -1; z <= 1; z++) for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
            {
                float3 v = float3(x, y, z), r = Caso3(c + v);
                float d = length(v + r - f);
                if (d < primo) { secondo = primo; primo = d; chi = r.x; }
                else if (d < secondo) secondo = d;
            }
            return float2(secondo - primo, chi);
        }

        // Si raffredda prima ai bordi e a macchie, poi al centro.
        float FreddoQui(float3 mondo)
        {
            float lontano = saturate(distance(mondo.xz, _Centro.xz) / max(0.1, _Centro.w));
            float qui = lontano * 0.55 + Rumore(mondo * 2.3) * 0.45;
            // La crosta si chiude al centro proprio quando le regole la dicono crosta; le ultime braci muoiono quando diventa roccia.
            return max(saturate((_Freddo - 0.3) * 1.9 - (1 - qui) * 0.6), smoothstep(0.86, 1, _Freddo));
        }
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

            struct Ingresso { float4 posizione : POSITION; float3 normale : NORMAL; };
            struct Varianti { float4 clip : SV_POSITION; float3 mondo : TEXCOORD0; float3 normale : TEXCOORD1; };

            Varianti Vert(Ingresso i)
            {
                Varianti o;
                o.mondo = TransformObjectToWorld(i.posizione.xyz);
                o.clip = TransformWorldToHClip(o.mondo);
                o.normale = TransformObjectToWorldNormal(i.normale);
                return o;
            }

            half4 Frag(Varianti i) : SV_Target
            {
                Apri(i.mondo, i.clip.xy, 0.93);
                float freddo = FreddoQui(i.mondo);
                float3 liscia = normalize(i.normale);
                float2 placca = Placche(i.mondo * 2.1);
                // La roccia ha facce piatte: ogni placca piega la luce a modo suo.
                float3 storta = normalize(liscia + (Caso3(placca.yyy * 91.7) - 0.5) * 0.9);
                float3 normale = normalize(lerp(liscia, storta, smoothstep(0.35, 0.9, freddo)));

                Light sole = GetMainLight(TransformWorldToShadowCoord(i.mondo));
                half luce = dot(normale, sole.direction) * 0.5 + 0.5;
                half gradino = smoothstep(0.47, 0.5, luce) * smoothstep(0.4, 0.6, sole.shadowAttenuation);

                // Liquida: bande larghe che scorrono piano, come miele incandescente.
                float3 q = i.mondo * float3(1.1, 1.6, 1.1) * _Grana + float3(_Scorre * 0.35, -_Scorre * 0.5, _Scorre * 0.2);
                float bande = Rumore(q + Rumore(q * 1.7) * 1.6);
                half3 liquido = lerp(_Scuro.rgb, _BaseColor.rgb, max(gradino, step(0.42, bande)));
                liquido = lerp(liquido, _Chiaro.rgb, step(0.64, bande));
                half3 occhio = normalize(GetWorldSpaceViewDir(i.mondo));
                // Un riflesso netto, da cosa bagnata e densa.
                half riflesso = step(0.965, dot(normale, normalize(sole.direction + occhio)));
                liquido = lerp(liquido, half3(1, 0.96, 0.82), riflesso * (1 - freddo));

                half3 roccia = lerp(_RocciaOmbra.rgb, _Roccia.rgb, gradino) * (0.88 + placca.y * 0.24);
                // Dove si può camminare la pietra è più chiara: i piani si leggono da lontano.
                roccia = lerp(roccia, roccia * 1.5 + 0.03, step(0.8, liscia.y) * gradino);

                // Le crepe restano accese finché dentro c'è calore, e si stringono raffreddandosi.
                float crosta = smoothstep(0.3, 0.42, freddo - (placca.y - 0.5) * 0.25);
                float larga = lerp(0.2, 0.015, saturate((freddo - 0.3) / 0.65)) + _Crepe * 0.11;
                float crepa = 1 - step(larga, placca.x);
                float brace = saturate((1 - freddo) * 5);
                half3 dentro = lerp(_RocciaOmbra.rgb * 0.7, lerp(_BaseColor.rgb, _Chiaro.rgb, step(placca.x, larga * 0.45)), brace);
                half3 freddissima = lerp(roccia, dentro, crepa);
                return half4(lerp(liquido, freddissima, crosta), 1);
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
            struct Ingresso { float4 posizione : POSITION; float3 normale : NORMAL; };

            struct Varianti { float4 clip : SV_POSITION; float3 mondo : TEXCOORD0; };

            Varianti Vert(Ingresso i)
            {
                Varianti o;
                o.mondo = TransformObjectToWorld(i.posizione.xyz);
                float3 normale = normalize(TransformObjectToWorldNormal(i.normale));
                float distanza = distance(o.mondo, _WorldSpaceCameraPos);
                o.clip = TransformWorldToHClip(o.mondo + normale * _Spessore * clamp(distanza * 0.16, 0.7, 2.6));
                return o;
            }
            half4 Frag(Varianti i) : SV_Target { Apri(i.mondo, i.clip.xy, 1.6); return _Contorno; }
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
            struct Varianti { float4 clip : SV_POSITION; float3 mondo : TEXCOORD0; };
            Varianti Vert(float4 posizione : POSITION) { Varianti o; o.mondo = TransformObjectToWorld(posizione.xyz); o.clip = TransformWorldToHClip(o.mondo); return o; }
            half4 Frag(Varianti i) : SV_Target { Apri(i.mondo, i.clip.xy, 0.93); return 0; }
            ENDHLSL
        }
    }
}
