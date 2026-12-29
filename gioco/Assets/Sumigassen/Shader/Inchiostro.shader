// Colori pieni, un solo gradino d'ombra e contorno netto: lo stile dei personaggi e delle spell.
Shader "Sumi/Inchiostro"
{
    Properties
    {
        [MainColor] _BaseColor ("Colore", Color) = (1, 1, 1, 1)
        _Ombra ("Colore in ombra", Color) = (0.45, 0.4, 0.55, 1)
        _Luce ("Luce propria", Range(0, 2)) = 0
        _Lampo ("Lampo bianco", Range(0, 1)) = 0
        _Contorno ("Colore del contorno", Color) = (0.08, 0.085, 0.11, 1)
        _Spessore ("Spessore del contorno", Range(0, 0.06)) = 0.014
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _Ombra, _Contorno;
            half _Luce, _Lampo;
            float _Spessore;
        CBUFFER_END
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
                Light sole = GetMainLight(TransformWorldToShadowCoord(i.mondo));
                half luce = dot(normalize(i.normale), sole.direction) * 0.5 + 0.5;
                half gradino = smoothstep(0.47, 0.5, luce) * smoothstep(0.4, 0.6, sole.shadowAttenuation);
                half3 colore = _BaseColor.rgb * lerp(_Ombra.rgb, half3(1, 1, 1), max(gradino, saturate(_Luce)));
                colore += _BaseColor.rgb * _Luce * 0.6;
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

            struct Ingresso { float4 posizione : POSITION; float3 normale : NORMAL; };

            float4 Vert(Ingresso i) : SV_POSITION
            {
                float3 mondo = TransformObjectToWorld(i.posizione.xyz);
                float3 normale = normalize(TransformObjectToWorldNormal(i.normale));
                // Da lontano il contorno si ingrossa un poco, altrimenti sparirebbe.
                float distanza = distance(mondo, _WorldSpaceCameraPos);
                return TransformWorldToHClip(mondo + normale * _Spessore * clamp(distanza * 0.16, 0.7, 2.6));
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
