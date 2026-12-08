// 스프라이트 그림 모양을 따라 1픽셀 테두리를 그리는 셰이더 (보스 공격 노랑/빨강 테두리).
// Resources 폴더에 있어야 코드에서 불러올 수 있으니 옮기지 마세요.
Shader "Sprites/Outline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _OutlineColor ("Outline Color", Color) = (1, 0.85, 0.2, 1)
        _Outline ("Outline On", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _OutlineColor;
            float _Outline;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                if (_Outline > 0.5 && c.a < 0.1)
                {
                    float2 d = _MainTex_TexelSize.xy;
                    float a = tex2D(_MainTex, i.uv + float2(d.x, 0)).a
                            + tex2D(_MainTex, i.uv - float2(d.x, 0)).a
                            + tex2D(_MainTex, i.uv + float2(0, d.y)).a
                            + tex2D(_MainTex, i.uv - float2(0, d.y)).a;
                    if (a > 0.3)
                        return fixed4(_OutlineColor.rgb * _OutlineColor.a, _OutlineColor.a);
                }
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
