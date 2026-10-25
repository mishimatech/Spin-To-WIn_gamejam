Shader "UI/BrushReveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1,1,1,1)
        _BrushMask ("Brush Mask (Grayscale)", 2D) = "white" {}
        _Reveal ("Reveal Amount", Range(0, 1)) = 0
        _Softness ("Edge Softness", Range(0.01, 0.5)) = 0.05
    }
    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord  : TEXCOORD0;
            };

            sampler2D _MainTex;
            sampler2D _BrushMask;
            fixed4 _Color;
            float _Reveal;
            float _Softness;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // FIXED: Changed '+' to '*' so it multiplies the texture by the tint color instead of blowing it out to white.
                half4 color = (tex2D(_MainTex, IN.texcoord) * IN.color);
                float mask = tex2D(_BrushMask, IN.texcoord).r;

                // Animates the paint wiping across the screen
                float alpha = smoothstep(mask - _Softness, mask + _Softness, _Reveal);

                color.a *= alpha;
                return color;
            }
            ENDCG
        }
    }
}