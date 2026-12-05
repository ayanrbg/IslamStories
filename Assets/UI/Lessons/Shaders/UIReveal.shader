// «Потри пальчиком»: a sticker drawn as a flat silhouette, its colours come back where the
// mask is painted (RevealStepView). UI/Default with two more textures: stencil and clip rect
// kept so it works under Mask and RectMask2D.
Shader "Nooria/UI/Reveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _MaskTex ("Rubbed (alpha)", 2D) = "black" {}
        _MaskRect ("Sprite rect in its texture (x, y, w, h)", Vector) = (0,0,1,1)
        _Shadow ("Silhouette", Color) = (0.33,0.27,0.52,1)
        _Reveal ("Revealed everywhere", Range(0,1)) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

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
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                float2 maskcoord : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            sampler2D _MaskTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;
            float4 _MaskRect;
            fixed4 _Shadow;
            float _Reveal;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(o.worldPosition);
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.maskcoord = (v.texcoord - _MaskRect.xy) / _MaskRect.zw;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.texcoord) + _TextureSampleAdd;
                fixed m = saturate(max(tex2D(_MaskTex, i.maskcoord).a, _Reveal));
                fixed4 c;
                c.rgb = lerp(_Shadow.rgb, tex.rgb, m);
                // The sticker alpha is nearly binary (its dark outline hides that); a flat
                // silhouette needs a softer edge: the average of four taps around.
                float2 d = _MainTex_TexelSize.xy * 1.5;
                fixed soft = (tex.a + tex2D(_MainTex, i.texcoord + float2(d.x, d.y)).a + tex2D(_MainTex, i.texcoord - float2(d.x, d.y)).a
                    + tex2D(_MainTex, i.texcoord + float2(d.x, -d.y)).a + tex2D(_MainTex, i.texcoord - float2(d.x, -d.y)).a) * 0.2;
                c.a = lerp(soft, tex.a, m);
                c *= i.color;

                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - 0.001);
                #endif
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
