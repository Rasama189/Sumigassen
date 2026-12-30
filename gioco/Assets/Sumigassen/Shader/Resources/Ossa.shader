// Le ossa dello scheletro: colore piatto con il contorno, disegnate davanti al corpo che le contiene ma dietro ai muri.
Shader "Sumi/Ossa"
{
    Properties
    {
        [MainColor] _BaseColor ("Colore", Color) = (1, 1, 1, 1)
        _Contorno ("Colore del contorno", Color) = (0, 0, 0, 1)
        _Spessore ("Spessore del contorno", Range(0, 0.06)) = 0.009
        _Avanti ("Metri verso chi guarda", Range(0, 2)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+20" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _Contorno;
            float _Spessore, _Avanti;
        CBUFFER_END
        struct Ingresso { float4 posizione : POSITION; float3 normale : NORMAL; };

        // Resta dov'è sullo schermo, ma per la profondità è più vicina: così il corpo non la copre.
        float4 Davanti(float3 mondo)
        {
            float4 c = TransformWorldToHClip(mondo);
            float3 verso = _WorldSpaceCameraPos - mondo;
            float4 v = TransformWorldToHClip(mondo + normalize(verso) * min(_Avanti, length(verso) * 0.5));
            c.z = v.z / v.w * c.w;
            return c;
        }
        ENDHLSL

        Pass
        {
            Name "Colore"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(Ingresso i) : SV_POSITION { return Davanti(TransformObjectToWorld(i.posizione.xyz)); }
            half4 Frag() : SV_Target { return half4(_BaseColor.rgb, 1); }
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
            float4 Vert(Ingresso i) : SV_POSITION
            {
                float3 mondo = TransformObjectToWorld(i.posizione.xyz);
                return Davanti(mondo + normalize(TransformObjectToWorldNormal(i.normale)) * _Spessore * clamp(distance(mondo, _WorldSpaceCameraPos) * 0.16, 0.7, 2.2));
            }
            half4 Frag() : SV_Target { return half4(_Contorno.rgb, 1); }
            ENDHLSL
        }
    }
}
