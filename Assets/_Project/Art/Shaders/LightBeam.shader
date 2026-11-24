// Haz de luz falso (faros de los autos, linterna del guardia) sobre un cono abierto: aditivo, se desvanece a lo largo del
// cono (uv.y = 0 en la fuente, 1 en la punta) y en los bordes de la silueta, y se funde suavemente donde toca el suelo
// (textura de profundidad de la cámara; el Nivel 7 la pide en BlueHourAtmosphere). _Intensity se anima por
// MaterialPropertyBlock (parpadeo de la linterna).
Shader "Aula0/LightBeam"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.9, 0.7, 0.35)
        _Intensity ("Intensidad", Float) = 1
        _Falloff ("Caída a lo largo del haz", Float) = 1.6
        _EdgePower ("Suavidad del borde", Float) = 2.2
        _Softness ("Fusión con el suelo", Float) = 1.2
        _FarFade ("Lejos: inicio, fin (m)", Vector) = (60, 110, 0, 0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "IgnoreProjector"="True" "RenderType"="Transparent" }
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

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 viewDir : TEXCOORD2;
                float4 screenPos : TEXCOORD3;
                float eyeDepth : TEXCOORD4;
                float dist : TEXCOORD5;
            };

            fixed4 _Color;
            float _Intensity, _Falloff, _EdgePower, _Softness;
            float4 _FarFade;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            v2f vert (appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = _WorldSpaceCameraPos - wp;
                o.dist = length(o.viewDir);
                o.screenPos = ComputeScreenPos(o.pos);
                COMPUTE_EYEDEPTH(o.eyeDepth);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float along = pow(saturate(1 - i.uv.y), _Falloff);
                float facing = abs(dot(normalize(i.worldNormal), normalize(i.viewDir)));
                float edge = pow(facing, _EdgePower);
                float sceneZ = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screenPos)));
                float soft = saturate((sceneZ - i.eyeDepth) * _Softness);
                float farK = 1 - saturate((i.dist - _FarFade.x) / max(0.01, _FarFade.y - _FarFade.x));
                float a = _Color.a * along * edge * soft * farK * _Intensity;
                return fixed4(_Color.rgb, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
