// Siluetas lejanas (edificios en el horizonte del Nivel 7). Con niebla exponencial a más de 120 m ya no se vería nada, así
// que estas siluetas no usan la niebla de la escena: se mezclan con el color del horizonte en una proporción fija para que
// queden como recortes azul oscuro contra el cielo. Las ventanas encendidas (textura, canal alfa) brillan un poco a través.
Shader "Aula0/FarSilhouette"
{
    Properties
    {
        _Color ("Silueta", Color) = (0.05, 0.07, 0.13, 1)
        _HazeColor ("Bruma (horizonte)", Color) = (0.17, 0.26, 0.46, 1)
        _Haze ("Mezcla con la bruma", Range(0, 1)) = 0.55
        _HazeHeight ("Más bruma abajo (m)", Float) = 6
        _WindowTex ("Ventanas (alfa = encendida)", 2D) = "black" {}
        _WindowColor ("Color de ventana", Color) = (1, 0.78, 0.5, 1)
        _WindowStrength ("Brillo de ventana", Float) = 0.6
    }
    SubShader
    {
        Tags { "Queue"="Geometry+50" "RenderType"="Opaque" }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float worldY : TEXCOORD1; };

            fixed4 _Color, _HazeColor, _WindowColor;
            float _Haze, _HazeHeight, _WindowStrength;
            sampler2D _WindowTex;
            float4 _WindowTex_ST;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _WindowTex);
                o.worldY = mul(unity_ObjectToWorld, v.vertex).y;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float haze = saturate(_Haze + (1 - saturate(i.worldY / max(0.01, _HazeHeight))) * 0.25);
                fixed3 col = lerp(_Color.rgb, _HazeColor.rgb, haze);
                fixed w = tex2D(_WindowTex, i.uv).a;
                col += _WindowColor.rgb * w * _WindowStrength * (1 - haze * 0.6);
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
