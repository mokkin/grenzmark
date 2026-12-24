// Beleuchtung mit Eckfarben; der Kriegsnebel wird über die Weltposition eingerechnet.
Shader "Grenzmark/Lit"
{
    Properties
    {
        _Tint ("Tönung", Color) = (1,1,1,1)
        _UseFog ("Kriegsnebel", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert addshadow fullforwardshadows
        #pragma multi_compile_instancing
        #pragma target 3.0

        sampler2D _GmFog;
        float _GmFogScale;
        fixed4 _Tint;
        half _UseFog;

        struct Input
        {
            float3 worldPos;
            float4 color : COLOR;
        };

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed fog = tex2D(_GmFog, IN.worldPos.xz * _GmFogScale).r;
            o.Albedo = IN.color.rgb * _Tint.rgb * lerp(1, fog, _UseFog);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
