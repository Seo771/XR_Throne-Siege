// Built-in Render Pipeline replacement for the Water / Waterfall_Plane Shader Graphs (URP only).
// Property names match the original graphs so existing materials keep their values.
// Depth-based color is approximated with a view-angle (fresnel) blend so it works without a camera depth texture (e.g. on Quest).
Shader "XRI Examples/Built-in/Water"
{
    Properties
    {
        _ShallowWater ("Shallow Water", Color) = (0.51,0.86,0.87,0.48)
        _DeepWater ("Deep Water", Color) = (0.2,0.5,0.55,0.67)
        [Normal] _MainNormal ("Main Normal", 2D) = "bump" {}
        [Normal] _SecondaryNormal ("Second Normal", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Float) = 1
        _Smoothness ("Smoothness", Range(0,1)) = 0.5
        Vector1_D8266549 ("Strength", Float) = 1
        _Depth ("Depth", Float) = 0
        _Displacement ("Displacement (scroll speed)", Float) = 0.0005
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard alpha:fade
        #pragma target 3.0

        sampler2D _MainNormal, _SecondaryNormal;
        half4 _ShallowWater, _DeepWater;
        half _NormalStrength, _Smoothness, Vector1_D8266549, _Displacement;

        struct Input { float2 uv_MainNormal; float2 uv_SecondaryNormal; float3 viewDir; };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float t = _Time.y * max(_Displacement * 100.0, 0.02);
            half3 n1 = UnpackNormal(tex2D(_MainNormal, IN.uv_MainNormal + float2(t, t * 0.5)));
            half3 n2 = UnpackNormal(tex2D(_SecondaryNormal, IN.uv_SecondaryNormal * 0.7 - float2(t * 0.6, t)));
            half3 n = normalize(half3(n1.xy + n2.xy, n1.z * n2.z));
            o.Normal = normalize(lerp(half3(0,0,1), n, saturate(_NormalStrength)));

            half facing = saturate(dot(normalize(IN.viewDir), half3(0,0,1)));
            half blend = saturate(pow(facing, max(Vector1_D8266549, 0.01)));
            half4 col = lerp(_ShallowWater, _DeepWater, blend);
            o.Albedo = col.rgb;
            o.Alpha = col.a;
            o.Metallic = 0;
            o.Smoothness = _Smoothness;
        }
        ENDCG
    }
    FallBack "Transparent/Diffuse"
}
