Shader "Hidden/PrefabPreview/Normals"
{
    HLSLINCLUDE
    #include "UnityCG.cginc"

    struct Attributes
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float3 normalWS : TEXCOORD0;
    };

    Varyings Vert(Attributes input)
    {
        Varyings output;
        output.positionCS = UnityObjectToClipPos(input.vertex);
        output.normalWS = UnityObjectToWorldNormal(input.normal);
        return output;
    }

    half4 Frag(Varyings input) : SV_Target
    {
        float3 normalWS = normalize(input.normalWS);
        return half4(normalWS * 0.5h + 0.5h, 1.0h);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }

    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }

    Fallback Off
}
