// Cielo de "hora azul" congelada (Nivel 7): degradado de cenit azul profundo a un horizonte azul grisáceo más claro, con un
// resplandor tenue de luz urbana en una dirección. Sin sol ni estrellas: el cielo lleva horas sin cambiar.
// Se usa como skybox (RenderSettings.skybox); el color de la niebla del nivel coincide con _HorizonColor.
Shader "Aula0/BlueHourSky"
{
    Properties
    {
        _ZenithColor ("Cenit", Color) = (0.02, 0.05, 0.16, 1)
        _MidColor ("Altura media", Color) = (0.06, 0.13, 0.33, 1)
        _HorizonColor ("Horizonte", Color) = (0.17, 0.26, 0.46, 1)
        _GroundColor ("Bajo el horizonte", Color) = (0.08, 0.12, 0.22, 1)
        _GlowColor ("Resplandor urbano", Color) = (0.55, 0.42, 0.40, 1)
        _GlowDirection ("Dirección del resplandor", Vector) = (0.4, 0, 1, 0)
        _GlowStrength ("Fuerza del resplandor", Float) = 0.35
        _HorizonSharpness ("Nitidez del horizonte", Float) = 7
        _Exposure ("Exposición", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            fixed4 _ZenithColor, _MidColor, _HorizonColor, _GroundColor, _GlowColor;
            float4 _GlowDirection;
            float _GlowStrength, _HorizonSharpness, _Exposure;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float Hash (float2 p)
            {
                p = frac(p * float2(443.897, 441.423));
                p += dot(p, p.yx + 19.19);
                return frac((p.x + p.y) * p.x);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                float up = saturate(h);

                float3 col = lerp(_HorizonColor.rgb, _MidColor.rgb, saturate(pow(up, 0.5) * 1.5));
                col = lerp(col, _ZenithColor.rgb, saturate((up - 0.3) / 0.7));
                col = lerp(col, _GroundColor.rgb, saturate(-h * _HorizonSharpness));

                // Banda clara del horizonte y resplandor cálido muy tenue hacia la ciudad.
                float band = exp(-abs(h) * _HorizonSharpness);
                float2 flat = normalize(d.xz + 1e-5);
                float2 glowDir = normalize(_GlowDirection.xz + 1e-5);
                float az = saturate(dot(flat, glowDir) * 0.5 + 0.5);
                col += _GlowColor.rgb * band * _GlowStrength * az * az * az;
                col += _HorizonColor.rgb * band * 0.12;

                // Tramado contra el bandeado del degradado.
                col += (Hash(i.pos.xy) - 0.5) / 255.0;
                return fixed4(col * _Exposure, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
