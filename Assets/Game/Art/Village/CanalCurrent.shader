Shader "EchoesOfTheFog/Canal Current"
{
    Properties
    {
        _Color ("Deep water", Color) = (.035,.10,.105,1)
        _Foam ("Foam", Color) = (.62,.76,.74,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard
        #pragma target 3.0
        struct Input { float3 worldPos; };
        fixed4 _Color, _Foam;
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float x = i.worldPos.x, z = i.worldPos.z;
            float t = _Time.y;
            float waves = sin(x * 2.4 - t * 5.5 + sin(z * 5.4) * 1.8);
            float detail = sin(x * 5.3 - t * 10 + z * 8) * .18;
            float bank = smoothstep(3.24, 3.9, abs(z - 40));
            float foam = smoothstep(.87, 1.13, waves + detail + bank * .36);
            o.Albedo = lerp(_Color.rgb * (1 + .18 * waves), _Foam.rgb, foam * .68);
            o.Normal = normalize(float3(.11 * cos(x * 2.4 - t * 5.5), .08 * sin(z * 8 + x), 1));
            o.Smoothness = .62;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
