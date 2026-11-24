// Halos de luminarias, calaveras y faros (Nivel 7). Una sola malla con un cuadro por halo: cada vértice guarda el CENTRO del
// halo y en TEXCOORD1 la esquina (xy), el tamaño (z) y cuánto crece con la distancia (w). El shader orienta el cuadro hacia
// la cámara. Es aditivo y NO usa la niebla de la escena (las luces se ven a través de ella, como en la bruma real); se
// atenúa solo muy cerca y muy lejos. _Intensity se puede bajar por MaterialPropertyBlock y el global _Aula0HaloDim (0..1)
// apaga todos los halos a la vez (temblor de la secuencia de salida del estacionamiento infinito).
Shader "Aula0/LightHalo"
{
    Properties
    {
        _MainTex ("Radial", 2D) = "white" {}
        _Intensity ("Intensidad", Float) = 1
        _NearFade ("Cerca: inicio, fin (m)", Vector) = (0.5, 4, 0, 0)
        _FarFade ("Lejos: inicio, fin (m)", Vector) = (150, 240, 0, 0)
        _TowardCamera ("Adelantar hacia la cámara (m)", Float) = 0.35
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 data : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            float _Intensity, _TowardCamera, _Aula0HaloDim;
            float4 _NearFade, _FarFade;

            v2f vert (appdata v)
            {
                v2f o;
                float3 center = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                float3 toCam = _WorldSpaceCameraPos - center;
                float dist = length(toCam);
                center += toCam / max(dist, 0.001) * min(_TowardCamera, dist * 0.5);
                float3 right = UNITY_MATRIX_V[0].xyz;
                float3 up = UNITY_MATRIX_V[1].xyz;
                float size = v.data.z * (1 + dist * v.data.w);
                float3 wp = center + (right * v.data.x + up * v.data.y) * size;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                float nearK = saturate((dist - _NearFade.x) / max(0.01, _NearFade.y - _NearFade.x));
                float farK = 1 - saturate((dist - _FarFade.x) / max(0.01, _FarFade.y - _FarFade.x));
                o.color = v.color;
                o.color.a *= nearK * farK * _Intensity * saturate(1 - _Aula0HaloDim);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed a = tex2D(_MainTex, i.uv).a * i.color.a;
                return fixed4(i.color.rgb, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
