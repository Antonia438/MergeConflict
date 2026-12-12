Shader "Hidden/MergeConflict/CRTScanlines"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Curvature ("Curvature", Range(0, 0.08)) = 0.015
        _ScanlineCount ("Scanline Count", Range(100, 900)) = 360
        _ScanlineIntensity ("Scanline Intensity", Range(0, 0.6)) = 0.18
        _VignetteIntensity ("Vignette Intensity", Range(0, 0.6)) = 0.22
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Curvature;
            float _ScanlineCount;
            float _ScanlineIntensity;
            float _VignetteIntensity;

            float2 WarpUV(float2 uv)
            {
                float2 centered = uv * 2.0 - 1.0;
                float2 offset = abs(centered.yx) * _Curvature;
                centered = centered + centered * offset * offset;
                return centered * 0.5 + 0.5;
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = WarpUV(i.uv);

                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0)
                {
                    return fixed4(0, 0, 0, 1);
                }

                fixed4 col = tex2D(_MainTex, uv);

                // Horizontal CRT scanlines
                float scan = sin(uv.y * _ScanlineCount * 3.14159265) * 0.5 + 0.5;
                col.rgb *= 1.0 - _ScanlineIntensity * (1.0 - scan);

                // Subtle phosphor shimmer
                float flicker = 1.0 - 0.015 * sin(_Time.y * 45.0);
                col.rgb *= flicker;

                // Dark vignette around screen corners
                float2 v = uv * (1.0 - uv.yx);
                float vig = pow(saturate(v.x * v.y * 16.0), _VignetteIntensity * 2.0 + 0.05);
                col.rgb *= vig;

                return col;
            }
            ENDCG
        }
    }
}
