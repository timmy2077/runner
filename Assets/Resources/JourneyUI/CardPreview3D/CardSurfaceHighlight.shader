Shader "LifeJourney/Card Surface Highlight"
{
    Properties
    {
        _Strength ("Highlight Strength", Range(0, 1)) = 0.32
        _Sharpness ("Highlight Sharpness", Range(12, 200)) = 40
        _Curvature ("Highlight Spread", Range(0.2, 2)) = 0.9
        _Iridescence ("Rainbow Saturation", Range(0, 1)) = 1
        _Tint ("Highlight Tint", Color) = (1, 1, 1, 1)
        _PurpleMode ("Purple Holographic Mode", Range(0, 1)) = 0
        _PurpleLow ("Purple Shadow", Color) = (0.47, 0.12, 0.83, 1)
        _PurpleHigh ("Purple Gleam", Color) = (1, 0.65, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+100" }
        Pass
        {
            Name "CardHighlight"
            Tags { "LightMode"="SRPDefaultUnlit" }
            // Screen-blend light into RGB, preserving the render target's alpha.
            // Ordinary alpha blending also faded the opaque card into the dark UI.
            Blend One OneMinusSrcColor, Zero One
            ZWrite Off
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Strength, _Sharpness, _Curvature, _Iridescence, _PurpleMode;
                float4 _Tint, _PurpleLow, _PurpleHigh;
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
                float phase = input.uv.y * .85 + input.uv.x * .25
                    + dot(view,input.horizontalWS) * .6 + dot(view,input.verticalWS) * .2 + .08;
                float3 spectrum = saturate(abs(frac(phase + float3(0, .666667, .333333)) * 6 - 3) - 1);
                float purpleShift = .5 + .5 * sin(phase * 12.56637);
                float3 purple = lerp(_PurpleLow.rgb, _PurpleHigh.rgb, purpleShift);
                float3 rainbow = lerp(float3(1,1,1),spectrum,saturate(_Iridescence));
                float3 tint = lerp(rainbow,purple,saturate(_PurpleMode))*_Tint.rgb;
                float intensity = saturate(specular * _Strength * _Tint.a);
                return half4(saturate(tint * intensity), 0);
            }
            ENDHLSL
        }
    }
}
