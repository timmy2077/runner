Shader "LifeJourney/Card Surface Highlight"
{
    Properties
    {
        _Strength ("Highlight Strength", Range(0, 1)) = 0.16
        _Sharpness ("Highlight Sharpness", Range(12, 200)) = 72
        _Curvature ("Highlight Spread", Range(0.2, 2)) = 0.9
        _Iridescence ("Subtle Color", Range(0, 1)) = 0.18
        _Tint ("Highlight Tint", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+100" }
        Pass
        {
            Name "CardHighlight"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Strength, _Sharpness, _Curvature, _Iridescence;
                float4 _Tint;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 horizontalWS : TEXCOORD2;
                float3 verticalWS : TEXCOORD3;
                float2 uv : TEXCOORD4;
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.horizontalWS = normalize(TransformObjectToWorldDir(float3(1,0,0)));
                output.verticalWS = normalize(TransformObjectToWorldDir(float3(0,1,0)));
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 view = normalize(GetCameraPositionWS() - input.positionWS);
                // A broad studio reflection on a lightly curved coating. Its position
                // follows the actual card angle, never a looping screen-space sweep.
                float3 normal = normalize(input.normalWS
                    + input.horizontalWS * ((input.uv.x-.5) * _Curvature)
                    + input.verticalWS * ((input.uv.y-.5) * .22));
                float3 light = normalize(float3(-.42, .24, -1));
                float3 halfway = normalize(light + view);
                float specular = pow(saturate(dot(normal,halfway)),_Sharpness);
                float phase = input.uv.y * .55 + dot(view,input.horizontalWS) * .3 + .52;
                float3 spectrum = .5 + .5*cos(6.2831853*(phase+float3(0,.333333,.666667)));
                float3 tint = lerp(float3(1,1,1),spectrum,saturate(_Iridescence))*_Tint.rgb;
                return half4(tint, saturate(specular * _Strength * _Tint.a));
            }
            ENDHLSL
        }
    }
}
