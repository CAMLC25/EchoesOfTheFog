Shader "EchoesOfTheFog/Forest Creek"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        CGPROGRAM
        #pragma surface surf Standard
        #pragma target 3.0

        struct Input { float3 worldPos; };

        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float x = i.worldPos.x;
            float z = i.worldPos.z;
            float bend = z - (14 + sin(x * .1) * 1.1);
            float flow = x * 4.1 - _Time.y * 4.5;
            float ripples = sin(flow + sin(z * 6.5) * 1.1);
            float fine = sin(x * 8.7 + z * 11 - _Time.y * 7);
            float nearBank = smoothstep(1.05, 1.9, abs(bend));
            float foam = smoothstep(.72, 1.08, ripples + fine * .22) * nearBank;
            o.Albedo = lerp(float3(.049, .092, .076) * (1 + ripples * .14), float3(.27, .34, .28), foam * .44);
            o.Normal = normalize(float3(ripples * .057, fine * .046, 1));
            o.Smoothness = .32;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
