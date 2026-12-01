// Marcas del suelo del estacionamiento infinito (Nivel 7) que no necesitan iluminación: el charco de luz de cada luminaria
// (aditivo, para las que no tienen luz en tiempo real) y la sombra difusa bajo cada auto (mezcla normal). Sin texturas de
// luz: todo viene del color de vértice y de una textura radial. Las aditivas se funden a negro con la niebla, las otras con
// el color de la niebla.
Shader "Aula0/GroundDecal"
{
    Properties
    {
        _MainTex ("Radial", 2D) = "white" {}
        _Intensity ("Intensidad", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Origen", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destino", Float) = 10
        [Toggle] _Additive ("Aditivo (niebla a negro)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-50" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        Offset -1, -1
        Blend [_SrcBlend] [_DstBlend]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) };

            sampler2D _MainTex;
            float _Intensity, _Additive, _Aula0HaloDim;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed a = tex2D(_MainTex, i.uv).a * i.color.a * _Intensity;
                fixed4 col = fixed4(i.color.rgb, a);
                if (_Additive > 0.5)
                {
                    col.a *= saturate(1 - _Aula0HaloDim);
                    UNITY_APPLY_FOG_COLOR(i.fogCoord, col, fixed4(0, 0, 0, 0));
                }
                else
                {
                    UNITY_APPLY_FOG(i.fogCoord, col);
                }
                return col;
            }
            ENDCG
        }
    }
    Fallback Off
}
