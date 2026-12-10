// Built-in Render Pipeline replacement for the Waterfall_Ripples Shader Graph (URP only).
Shader "XRI Examples/Built-in/Waterfall Ripples"
{
    Properties
    {
        _Color ("Color", Color) = (0.284,0.585,0.792,1)
        _SampleTexture2D_A56A9E3F_Texture_1 ("Ripple Texture", 2D) = "bump" {}
        Vector2_FB515F72 ("Scroll Speed (XY)", Vector) = (0,0.5,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard alpha:fade
        #pragma target 3.0

        sampler2D _SampleTexture2D_A56A9E3F_Texture_1;
        half4 _Color;
        float4 Vector2_FB515F72;

        struct Input { float2 uv_SampleTexture2D_A56A9E3F_Texture_1; };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv = IN.uv_SampleTexture2D_A56A9E3F_Texture_1 + _Time.y * Vector2_FB515F72.xy;
            half4 tex = tex2D(_SampleTexture2D_A56A9E3F_Texture_1, uv);
            o.Albedo = _Color.rgb;
            o.Normal = UnpackNormal(tex);
            o.Metallic = 0;
            o.Smoothness = 0.8;
            o.Alpha = saturate(tex.g);
        }
        ENDCG
    }
    FallBack "Transparent/Diffuse"
}
