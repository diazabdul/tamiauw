// Shader kartun sederhana (Built-in RP): cahaya dipecah jadi beberapa tingkat terang, tanpa shadow.
Shader "MazeRivals/ToonLit"
{
    Properties
    {
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _Color ("Warna", Color) = (1,1,1,1)
        _Bands ("Jumlah tingkat terang", Range(2, 5)) = 3
        _Floor ("Tingkat tergelap", Range(0, 1)) = 0.45
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Toon noshadow noforwardadd
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        half _Bands;
        half _Floor;

        struct Input { float2 uv_MainTex; };

        half4 LightingToon (SurfaceOutput s, half3 lightDir, half atten)
        {
            half nl = saturate(dot(s.Normal, lightDir));
            half band = (floor(nl * _Bands) + 1.0) / _Bands;                 // 0..1 bertangga
            band = lerp(_Floor, 1.0, saturate(band));
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * band * atten;
            c.a = s.Alpha;
            return c;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Alpha = c.a;
            o.Emission = c.rgb * UNITY_LIGHTMODEL_AMBIENT.rgb;               // ambient datar
        }
        ENDCG
    }
    FallBack "Diffuse"
}
