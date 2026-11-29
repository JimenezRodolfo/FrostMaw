Shader "Abyss/UIGlass"
{
    // Frosted glass for uGUI: shows the blurred frame behind the panel, tinted by the graphic's colour, with fine grain and
    // a light rim taken from the blue channel of the rounded sprite. Vertex alpha only fades the panel in and out.
    Properties
    {
        [PerRendererData] _MainTex ("Rounded sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _PanelAlpha ("Tint strength", Range(0, 1)) = 0.5
        _Brightness ("Backdrop brightness", Range(0, 2)) = 0.92
        _Saturation ("Backdrop saturation", Range(0, 2)) = 1.18
        _Grain ("Frost grain", Range(0, 0.1)) = 0.018
        _Paper ("Paper (sprite red = fibres, green = burnt edges)", Range(0, 1)) = 0
        _RimColor ("Rim light", Color) = (1, 1, 1, 0.3)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Glass"
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct Attributes { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 local : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            sampler2D _MainTex, _AbyssGlassTex;
            fixed4 _Color, _RimColor, _TextureSampleAdd;
            float4 _ClipRect, _MainTex_ST;
            float _PanelAlpha, _Brightness, _Saturation, _Grain, _AbyssGlassFlipY, _Paper;

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.local = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 Frag(Varyings i) : SV_Target
            {
                fixed4 shape = tex2D(_MainTex, i.uv);
                float2 screen = i.vertex.xy / _ScreenParams.xy;
                #if UNITY_UV_STARTS_AT_TOP
                if (_AbyssGlassFlipY < 0.5) screen.y = 1.0 - screen.y; // the overlay is drawn top-down, render textures bottom-up
                #endif
                float3 back = tex2D(_AbyssGlassTex, screen).rgb;
                float grey = dot(back, float3(0.299, 0.587, 0.114));
                back = lerp(grey.xxx, back, _Saturation) * _Brightness;
                back += (frac(sin(dot(i.vertex.xy, float2(12.9898, 78.233))) * 43758.5453) - 0.5) * _Grain;
                float3 glass = lerp(back, i.color.rgb, _PanelAlpha);
                glass *= lerp(1.0, (0.75 + 0.5 * shape.r) * shape.g, _Paper); // weathered paper: fibres and darker, burnt edges
                glass += _RimColor.rgb * _RimColor.a * (1.0 - shape.b);
                fixed4 color = fixed4(glass, shape.a * saturate(i.color.a / max(_PanelAlpha, 0.001)));
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.local.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
