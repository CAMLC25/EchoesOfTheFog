Shader "EchoesOfTheFog/Survivor Clothing"
{
    Properties
    {
        _MainTex ("Diffuse 1001", 2D) = "white" {}
        _SecondTex ("Diffuse 1002", 2D) = "white" {}
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow alphatest:_Cutoff
        #pragma target 3.0
        sampler2D _MainTex, _SecondTex;
        struct Input { float2 uv_MainTex; };
        void surf(Input input, inout SurfaceOutputStandard output)
        {
            float2 uv = input.uv_MainTex;
            half4 color = uv.x >= 1 ? tex2D(_SecondTex, uv - float2(1, 0)) : tex2D(_MainTex, uv);
            output.Albedo = color.rgb;
            output.Alpha = color.a;
            output.Smoothness = .22;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
