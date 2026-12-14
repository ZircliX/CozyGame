// Trace le bord du masque (silhouette des objets entourés) par-dessus l'image : voir InteractionOutlineFeature.
Shader "Hidden/CozyGame/OutlineComposite"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "OutlineComposite"
            ZTest Always
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 _OutlineColor;
            float _OutlineWidth;

            float SampleMask(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).r;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float inside = SampleMask(uv);

                // Le pixel est sur le contour s'il est hors de la silhouette et qu'un voisin (à 1/2 et 1 largeur) est dedans.
                float2 texel = _BlitTexture_TexelSize.xy * _OutlineWidth;
                float neighbours = 0;
                [unroll]
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * (TWO_PI / 12.0);
                    float2 direction = float2(cos(angle), sin(angle));
                    neighbours = max(neighbours, SampleMask(uv + direction * texel));
                    neighbours = max(neighbours, SampleMask(uv + direction * texel * 0.5));
                }

                float edge = saturate(neighbours - inside);
                return half4(_OutlineColor.rgb, _OutlineColor.a * edge);
            }
            ENDHLSL
        }
    }
}
