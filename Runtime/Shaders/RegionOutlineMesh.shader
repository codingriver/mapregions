Shader "CodingRiver/MapRegions/RegionOutlineMesh" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_Color ("Color", Vector) = (1,1,1,1)
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
		_PreUnsafeBias ("预告毒区 动画最小时偏移", Range(0,1)) =0.1
        _Frequency ("Frequency", Range(0,10)) = 1
	}
    SubShader
    {
        Tags { "IGNOREPROJECTOR" = "true" "QUEUE" = "Transparent+20" "RenderType" = "Transparent" }
		Blend SrcAlpha OneMinusSrcAlpha, SrcAlpha OneMinusSrcAlpha
		ZTest [_ZTest]
		ZWrite Off
        Cull Off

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
            float4 _Color;
            bool _isPreunsafe;
			float _Frequency;
            float _PreUnsafeBias;
            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv * _MainTex_ST.xy;
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {

                fixed4 col_1;
			    fixed4 tmpvar_2;
				tmpvar_2 = (i.color * _Color);
				col_1 = tmpvar_2;
				col_1.w = (col_1.w * tex2D (_MainTex, i.uv).w);
            	if (_isPreunsafe)
            	{
            		float alpha= (sin(_Time.y*_Frequency)+1)*0.5*(1-_PreUnsafeBias);
            		col_1*=alpha;
            	}
                return col_1;
            }
            ENDCG
        }
    }
}
