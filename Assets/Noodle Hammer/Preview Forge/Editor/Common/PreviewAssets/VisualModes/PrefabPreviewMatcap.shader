Shader "Hidden/PrefabPreview/Matcap"
{
    Properties
    {
        _MatcapTex ("Matcap Texture", 2D) = "white" {}
    }

    HLSLINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MatcapTex;

    struct Attributes
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float3 viewNormal : TEXCOORD0;
    };

    Varyings Vert(Attributes input)
    {
        Varyings output;
        output.positionCS = UnityObjectToClipPos(input.vertex);
        float3 worldNormal = UnityObjectToWorldNormal(input.normal);
        output.viewNormal = mul((float3x3) UNITY_MATRIX_V, worldNormal);
        return output;
    }

    half4 Frag(Varyings input) : SV_Target
    {
        float3 viewNormal = normalize(input.viewNormal);
        float2 uv = viewNormal.xy * 0.5 + 0.5;
        half4 matcap = tex2D(_MatcapTex, uv);
        return half4(matcap.rgb, 1.0h);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Back
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }

    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Back
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Back
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }

    Fallback Off
}
