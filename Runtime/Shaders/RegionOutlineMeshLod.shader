Shader "CodingRiver/MapRegions/RegionOutlineMeshLod"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "IGNOREPROJECTOR" = "true" "QUEUE" = "Transparent+20" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha, SrcAlpha OneMinusSrcAlpha
		ZWrite Off
        Cull Off
        ZTest LEqual

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR; //颜色
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR; //颜色
            };
            
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv =  v.uv * _MainTex_ST.xy;
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // TerritoryOutlineProfile.png peaks 3.5 texels above the UV origin. Mirror it around
                // the contour and keep a solid core across the wider far strip.
                float distanceToLine = abs(2.0 * i.uv.y - 1.0);
                const float core = 0.12;
                const float crest = 3.5 / 64.0;
                float v = lerp(crest, 1.0, saturate((distanceToLine - core) / (1.0 - core)));
                return tex2D(_MainTex, float2(i.uv.x, v)) * _Color * i.color;
            }
            ENDCG
        }
    }
}
