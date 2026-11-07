// Halo de resaltado de la cámara de mano. Se dibuja SIEMPRE por encima de la geometría (ZTest Always) para que los objetos
// importantes se vean a través de paredes y estantes mientras la cámara está activa.
Shader "Aula0/CameraAura"
{
    Properties
    {
        _MainTex ("Radial", 2D) = "white" {}
        _Tint ("Tint", Color) = (0.4,1,0.75,1)
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha One   // aditivo

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t { float4 vertex : POSITION; float2 texcoord : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Tint;

            v2f vert (appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed a = tex2D(_MainTex, i.uv).a;
                return fixed4(_Tint.rgb, a * _Tint.a);
            }
            ENDCG
        }
    }
}
