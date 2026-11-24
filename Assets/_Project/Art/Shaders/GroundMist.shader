// Bruma baja del Nivel 7. Una sola malla con cientos de "bancos de niebla": cada vértice guarda el CENTRO de su banco (en la
// base, sobre el suelo) y en TEXCOORD1 la esquina (x de -0.5 a 0.5, y de 0 a 1), el ancho (z) y el alto (w). El shader los
// gira solo alrededor del eje vertical para que miren a la cámara. La densidad es máxima pegada al asfalto y se desvanece
// hacia arriba; un ruido que se desplaza muy despacio la hace variar. Se funde con el suelo y los autos (textura de
// profundidad), desaparece cerca de la cámara y lejos (donde manda la niebla global), y recibe la niebla de la escena.
// El color de cada banco lo calcula el constructor (más cálido junto a las luminarias).
Shader "Aula0/GroundMist"
{
    Properties
    {
        _NoiseTex ("Ruido", 2D) = "gray" {}
        _Density ("Densidad", Float) = 1
        _NoiseScale ("Escala del ruido", Float) = 0.07
        _Drift ("Deriva (xy) y velocidad (z)", Vector) = (0.6, 0.25, 0.012, 0)
        _HeightPower ("Caída con la altura", Float) = 1.8
        _Softness ("Fusión con la geometría", Float) = 0.9
        _NearFade ("Cerca: inicio, fin (m)", Vector) = (1.5, 7, 0, 0)
        _FarFade ("Lejos: inicio, fin (m)", Vector) = (55, 95, 0, 0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 data : TEXCOORD1; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float eyeDepth : TEXCOORD3;
                float fade : TEXCOORD4;
                UNITY_FOG_COORDS(5)
            };

            sampler2D _NoiseTex;
            float _Density, _NoiseScale, _HeightPower, _Softness;
            float4 _Drift, _NearFade, _FarFade;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            v2f vert (appdata v)
            {
                v2f o;
                float3 center = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                float3 toCam = _WorldSpaceCameraPos - center;
                float2 flat = normalize(toCam.xz + 1e-4);
                float3 right = float3(flat.y, 0, -flat.x);
                float3 wp = center + right * (v.data.x * v.data.z) + float3(0, v.data.y * v.data.w, 0);
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                o.world = wp;
                o.uv = v.uv;
                o.color = v.color;
                o.screenPos = ComputeScreenPos(o.pos);
                o.eyeDepth = -mul(UNITY_MATRIX_V, float4(wp, 1)).z;
                float dist = length(toCam);
                float nearK = saturate((dist - _NearFade.x) / max(0.01, _NearFade.y - _NearFade.x));
                float farK = 1 - saturate((dist - _FarFade.x) / max(0.01, _FarFade.y - _FarFade.x));
                o.fade = nearK * farK;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 drift = _Drift.xy * (_Time.y * _Drift.z);
                float n1 = tex2D(_NoiseTex, i.world.xz * _NoiseScale + float2(i.world.y * 0.15, 0) + drift).r;
                float n2 = tex2D(_NoiseTex, i.world.zx * (_NoiseScale * 2.3) - drift * 1.7 + 0.37).r;
                float cloud = smoothstep(0.25, 0.85, n1 * 0.65 + n2 * 0.45);
                float vertical = pow(saturate(1 - i.uv.y), _HeightPower);
                float horizontal = sin(saturate(i.uv.x) * 3.14159);
                float sceneZ = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screenPos)));
                float soft = saturate((sceneZ - i.eyeDepth) * _Softness);
                float a = i.color.a * _Density * cloud * vertical * horizontal * soft * i.fade;
                fixed3 col = i.color.rgb;
                UNITY_APPLY_FOG(i.fogCoord, col);
                return fixed4(col, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
