// Stylized flowing water for waterfalls, streams and pools: scrolling faceted foam bands along uv.y, fresnel sky tint,
// soft edge fade from vertex alpha, frozen variant by _FlowSpeed = 0 (ice falls). Transparent, fogged, unlit-ish.
Shader "Abyss/Water"
{
    Properties
    {
        _DeepColor ("Deep", Color) = (0.12, 0.32, 0.38, 0.85)
        _ShallowColor ("Shallow", Color) = (0.45, 0.75, 0.78, 0.7)
        _FoamColor ("Foam", Color) = (0.92, 0.97, 1, 1)
        _FlowSpeed ("Flow Speed", Float) = 1.6
        _BandScale ("Band Scale", Float) = 1.2
        _FoamAmount ("Foam Amount", Range(0, 1)) = 0.35
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "AbyssLowPolyCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor, _ShallowColor, _FoamColor;
                float _FlowSpeed, _BandScale, _FoamAmount, _FresnelPower;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half4 color : TEXCOORD2; float2 uv : TEXCOORD3; float fogFactor : TEXCOORD4; };
            Varyings Vert(Attributes input)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(input);
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.color = input.color; o.uv = input.uv; o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = AbyssFacetNormal(i.positionWS, AbyssSafeNormal(i.normalWS, float3(0.0, 1.0, 0.0)) * (front ? 1.0 : -1.0));
                float3 viewDir = SafeNormalize(GetWorldSpaceNormalizeViewDir(i.positionWS));
                float fresnel = pow(1.0 - saturate(abs(dot(n, viewDir))), _FresnelPower);
                float flow = i.uv.y * _BandScale - _Time.y * _FlowSpeed; // streaks travel down the fall
                float streak = AbyssValueNoise(float3(i.uv.x * 9.0, flow * 0.35, 0.0));
                float fine = AbyssValueNoise(float3(i.uv.x * 23.0, flow * 0.9, 5.0));
                float foam = smoothstep(0.55, 0.9, streak * 0.65 + fine * 0.45) * saturate(_FoamAmount * 2.0);
                foam = saturate(foam + (1.0 - i.color.a) * 0.35);
                Light mainLight = GetMainLight();
                half lit = 0.55 + 0.45 * saturate(dot(n, mainLight.direction));
                half3 water = lerp(_DeepColor.rgb, _ShallowColor.rgb, fresnel) * lit * mainLight.color + SampleSH(n) * 0.25;
                half3 color = lerp(water, _FoamColor.rgb, foam);
                half alpha = saturate(lerp(_DeepColor.a, 1.0, foam * 0.8 + fresnel * 0.3)) * i.color.a;
                color = MixFog(color, InitializeInputDataFog(float4(i.positionWS, 1.0), i.fogFactor));
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
