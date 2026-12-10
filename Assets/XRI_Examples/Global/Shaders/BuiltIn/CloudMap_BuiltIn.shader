// Built-in Render Pipeline replacement for the CloudMap Shader Graph (URP only).
// Unlit, transparent, two-sided cubemap sphere tinted by the scene fog color.
Shader "XRI Examples/Built-in/Cloud Map"
{
    Properties
    {
        [NoScaleOffset] Cubemap_CB15C0C8 ("Cubemap", Cube) = "" {}
        Vector1_113B00BD ("Fog Blend", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            samplerCUBE Cubemap_CB15C0C8;
            half Vector1_113B00BD;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half4 c = texCUBE(Cubemap_CB15C0C8, normalize(i.dir));
                c.rgb *= lerp(unity_FogColor.rgb, half3(1,1,1), Vector1_113B00BD);
                return c;
            }
            ENDCG
        }
    }
    FallBack Off
}
