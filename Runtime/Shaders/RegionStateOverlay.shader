Shader "CodingRiver/MapRegions/RegionStateOverlay"
{
    Properties
    {

        [Linear][NoScaleOffset]_MaskTex ("Mask Texture", 2D) = "black" {}

        _SafeColor ("Safe fill", Color) = (0,1,0,0)
        _UnsafeColor ("毒区 颜色", Color) = (1,0,0,1)
        _PreUnsafeColor ("预告毒区 颜色", Color) = (1,0,0,1)
        _PreUnsafeBias ("预告毒区 动画最小时偏移", Range(0,1)) =0.1
        _Frequency ("Frequency", Range(0,10)) = 1
        _UnsafeLineColor ("毒区线", Color) = (1, 0, 0, 1)
        _preunsafeLineColor ("预告毒区线", Color) = (1, 0, 0, 1)
        _SafeLineColor ("安全区线", Color) = (0, 1, 0, 1)
        _Ammount("实体线粗细 倍数",Range(1,5)) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }

        blend SrcAlpha OneMinusSrcAlpha
        zwrite off
        ZTest LEqual

        Pass
        {
            Name "REGION"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MaskTex;
            float4 _SafeColor;
            float4 _UnsafeColor;
            float4 _PreUnsafeColor;
            float _Frequency;
            float _PreUnsafeBias;
            float4 _UnsafeLineColor;
            float4 _preunsafeLineColor;
            float4 _SafeLineColor;

            float4 _MaskTex_TexelSize;
            float _Ammount;
            
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);

                o.uv = v.uv;
                return o;
            }

            float ApproximatelyEqual(float a,float b)
            {
                float epsilon = 0.04f;
                float v=abs(a - b);
                return step(v,epsilon);
            }            
            float4 GetPosV(float2 pos)
            {

                float2 size=_MaskTex_TexelSize.zw;
                float2 uv= (pos)/(size+0.0000001f);
                float discardV=step(0,uv.x);
                discardV*=step(0,uv.y);
                discardV*=step(uv.x,1);
                discardV*=step(uv.y,1);
                float mask=tex2D(_MaskTex, uv).r;
                float safe= step(1,mask);
                float unsafe=step(floor(0.5*255)/255,mask)*(1-step(floor(0.53*255)/255,mask));
                float preunsafe=ApproximatelyEqual(mask,0.8);
                float safeLine=ApproximatelyEqual(mask,0.6);
                float unsafeLine=ApproximatelyEqual(mask,0.4);
                float preunsafeLine=ApproximatelyEqual(mask,0.2);
                return float4((safe+preunsafe+safeLine+preunsafeLine)*discardV,(unsafe+unsafeLine)*discardV,(preunsafe+preunsafeLine)*discardV,discardV);
            }
            float4 GetColor(float4 info)
            {
                
                float unsafe=info.y;
                float preunsafe=info.z;
                float discardV= info.w;
                preunsafe= (sin(_Time.y*_Frequency)+1)*0.5*preunsafe*(1-_PreUnsafeBias)+preunsafe*_PreUnsafeBias;
                fixed4 col= _UnsafeColor*unsafe+_PreUnsafeColor*preunsafe;
                col=col*discardV+_UnsafeColor*(1-discardV);
                return col;   
            }
            float GetLineAlpha(float2 uv, float4 sides, float4 corners, float aa)
            {
                float2 farEdge = 1.0 - uv;
                float nearest = 1.0;
                if (sides.x < 0.5) nearest = min(nearest, farEdge.y);
                if (sides.y < 0.5) nearest = min(nearest, uv.y);
                if (sides.z < 0.5) nearest = min(nearest, uv.x);
                if (sides.w < 0.5) nearest = min(nearest, farEdge.x);

                // A missing diagonal needs a square join. Match the distance to
                // both straight segments without rounding or adding their glow.
                if (sides.x * sides.w > 0.5 && corners.x < 0.5)
                    nearest = min(nearest, max(farEdge.x, farEdge.y));
                if (sides.x * sides.z > 0.5 && corners.y < 0.5)
                    nearest = min(nearest, max(uv.x, farEdge.y));
                if (sides.y * sides.w > 0.5 && corners.z < 0.5)
                    nearest = min(nearest, max(farEdge.x, uv.y));
                if (sides.y * sides.z > 0.5 && corners.w < 0.5)
                    nearest = min(nearest, max(uv.x, uv.y));

                // Both cells reach full coverage at the shared edge. Only the
                // outside of the solid stroke fades into the cubic halo.
                float width = max(0.07 * _Ammount, aa);
                float core = 1.0 - smoothstep(width - aa, width + aa, nearest);
                float halo = 1.0 - nearest;
                return lerp(0.7 * halo * halo * halo, 1.0, core);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 pos=i.uv * _MaskTex_TexelSize.zw;
                // Compute the pixel footprint before branching or wrapping UVs.
                float2 footprint = fwidth(pos);
                float aa = clamp(0.5 * max(footprint.x, footprint.y), 0.0001, 0.25);
                float2 local = frac(pos);
                pos = floor(pos) + 0.5;
                float4 info=GetPosV(pos);
                float4 col=GetColor(info);
                col += info.x * (1 - info.z) * _SafeColor;
                float4 finalCol=col;
                float4 preunsafelinecol=0;
                float preunsafelineAlhpa=0;
                float num=step(0.03,info.x+info.y+info.z);
                if(num==0)
                {
                    return finalCol;
                }

                // GetLineAlpha expects up, down, left, right, then NE, NW, SE, SW.
                const float2 offsets[8] = {
                    float2(0,1), float2(0,-1), float2(-1,0), float2(1,0),
                    float2(1,1), float2(-1,1), float2(1,-1), float2(-1,-1)
                };
                float3 info1=num*GetPosV(pos+offsets[0]);
                float3 info2=num*GetPosV(pos+offsets[1]);
                float3 info3=num*GetPosV(pos+offsets[2]);
                float3 info4=num*GetPosV(pos+offsets[3]);
                float3 info5=num*GetPosV(pos+offsets[4]);
                float3 info6=num*GetPosV(pos+offsets[5]);
                float3 info7=num*GetPosV(pos+offsets[6]);
                float3 info8=num*GetPosV(pos+offsets[7]);

                float unsafe=info.y*info1.y*info2.y*info3.y*info4.y*info5.y*info6.y*info7.y*info8.y;

                float preunsafe=info.z*info1.z*info2.z*info3.z*info4.z*info5.z*info6.z*info7.z*info8.z;
                float safe=info.x*info1.x*info2.x*info3.x*info4.x*info5.x*info6.x*info7.x*info8.x;

                if(info.y==1&&unsafe==0)
                {
                    float4 data1=float4(info1.y,info2.y,info3.y,info4.y);
                    float4 data2=float4(info5.y,info6.y,info7.y,info8.y);                    
                    float a = GetLineAlpha(local, data1, data2, aa);
                    return lerp(col, _UnsafeLineColor, a);
                }
                else if(info.z==1&&preunsafe==0)
                {
                    float4 data1=float4(info1.z,info2.z,info3.z,info4.z);
                    float4 data2=float4(info5.z,info6.z,info7.z,info8.z);
                    preunsafelinecol=_preunsafeLineColor*(sin(_Time.y*_Frequency)+1)*0.5;
                    preunsafelineAlhpa = GetLineAlpha(local, data1, data2, aa);

                }
                if(info.x==1&&safe==0)
                {
                    float4 data1=float4(info1.x,info2.x,info3.x,info4.x);
                    float4 data2=float4(info5.x,info6.x,info7.x,info8.x);
                    float a = GetLineAlpha(local, data1, data2, aa);
                    finalCol = lerp(col, _SafeLineColor, a);

                }
                finalCol=lerp(finalCol,lerp(finalCol,preunsafelinecol,preunsafelinecol.a),preunsafelineAlhpa);
                return finalCol;
            }
            ENDCG
        }
    } 
}
