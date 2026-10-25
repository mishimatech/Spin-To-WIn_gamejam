Shader "Hidden/PosterizeFullscreen"
{
    Properties
    {
        _Bands ("Bands", Float) = 4
        _GrainStrength ("Grain Strength", Float) = 0.15
        _Contrast ("Contrast", Float) = 1.8
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always
        Pass
        {
            Name "PosterizePass"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float _Bands;
            float _GrainStrength;
            float _Contrast;
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord);

                // Posterize with fewer bands = chunkier
                col.rgb = floor(col.rgb * _Bands) / _Bands;

                // Thick chunky grain
                float2 uv = input.texcoord * _ScreenParams.xy * 0.5; // scale down = bigger grain chunks
                float grain = frac(sin(dot(floor(uv) + _Time.y * 10.0, float2(127.1, 311.7))) * 43758.5453);
                grain = step(0.4, grain); // makes grain binary – pure black or white chunks, not smooth
                col.rgb += (grain - 0.5) * _GrainStrength;

                // Contrast boost – makes bands punchier
                col.rgb = saturate((col.rgb - 0.5) * _Contrast + 0.5);

                return col;
            }
            ENDHLSL
        }
    }
}