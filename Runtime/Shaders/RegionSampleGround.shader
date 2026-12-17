Shader "CodingRiver/MapRegions/RegionSampleGround"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Ground texture", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            struct GroundVertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct GroundFragment
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            GroundFragment vert(GroundVertex input)
            {
                GroundFragment output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                return output;
            }

            fixed4 frag(GroundFragment input) : SV_Target
            {
                return tex2D(_MainTex, input.uv);
            }
            ENDCG
        }
    }
}
