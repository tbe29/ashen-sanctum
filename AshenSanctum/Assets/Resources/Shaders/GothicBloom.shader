Shader "Hidden/AshenSanctum/GothicBloom"
{
    Properties
    {
        _MainTex ("Base (RGB)", 2D) = "white" {}
        _BloomTex ("Bloom (RGB)", 2D) = "black" {}
        _Threshold ("Threshold", Float) = 0.72
        _SoftKnee ("Soft Knee", Float) = 0.35
        _Intensity ("Bloom Intensity", Float) = 1.15
        _SampleScale ("Sample Scale", Float) = 1.0
        _Scatter ("Upsample Scatter", Float) = 0.68
        _VignetteIntensity ("Vignette Intensity", Float) = 0.38
        _VignetteColor ("Vignette Color", Color) = (0.085, 0.012, 0.030, 1.0)
        _ChromaticPunch ("Chromatic Punch", Float) = 0.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "PreviewType" = "Plane" }
        Cull Off
        ZWrite Off
        ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        float4 _MainTex_TexelSize;

        sampler2D _BloomTex;
        float4 _BloomTex_TexelSize;

        float _Threshold;
        float _SoftKnee;
        float _Intensity;
        float _SampleScale;
        float _Scatter;
        float _VignetteIntensity;
        float4 _VignetteColor;
        float _ChromaticPunch;

        struct appdata_gothic
        {
            float4 vertex : POSITION;
            float2 texcoord : TEXCOORD0;
        };

        struct v2f_gothic
        {
            float4 pos : SV_POSITION;
            float2 uv : TEXCOORD0;
        };

        v2f_gothic vert_gothic(appdata_gothic v)
        {
            v2f_gothic o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = v.texcoord;
            return o;
        }

        // Clamps RGB into [0.0, 12.0] to eliminate FP16 NaN / Inf / firefly artifacts on mobile GPUs
        float3 FetchSafeHDR(sampler2D tex, float2 uv)
        {
            float3 col = tex2D(tex, uv).rgb;
            return min(max(col, float3(0.0, 0.0, 0.0)), float3(12.0, 12.0, 12.0));
        }

        // Pass 0: Bright-Pass Prefilter + Soft Knee (with 5-tap anti-firefly box pre-average)
        half4 frag_prefilter(v2f_gothic i) : SV_Target
        {
            float2 d = _MainTex_TexelSize.xy * 0.5;

            float3 c0 = FetchSafeHDR(_MainTex, i.uv);
            float3 c1 = FetchSafeHDR(_MainTex, i.uv + float2(-d.x, -d.y));
            float3 c2 = FetchSafeHDR(_MainTex, i.uv + float2( d.x, -d.y));
            float3 c3 = FetchSafeHDR(_MainTex, i.uv + float2(-d.x,  d.y));
            float3 c4 = FetchSafeHDR(_MainTex, i.uv + float2( d.x,  d.y));

            float3 col = c0 * 0.5 + (c1 + c2 + c3 + c4) * 0.125;

            float brightness = max(col.r, max(col.g, col.b));
            brightness = min(brightness, 12.0);

            float threshold = max(_Threshold, 0.0001);
            float knee = threshold * saturate(_SoftKnee) + 0.0001;

            float soft = clamp(brightness - threshold + knee, 0.0, 2.0 * knee);
            soft = (soft * soft) / (4.0 * knee);

            float contribution = max(soft, brightness - threshold) / max(brightness, 0.0001);
            float3 prefiltered = min(max(col * contribution, float3(0.0, 0.0, 0.0)), float3(12.0, 12.0, 12.0));

            return half4((half3)prefiltered, 1.0h);
        }

        // Pass 1: Dual-Kawase 5-tap Blur Downsample
        half4 frag_downsample(v2f_gothic i) : SV_Target
        {
            float2 d = _MainTex_TexelSize.xy * max(_SampleScale, 0.5);

            float3 sum = FetchSafeHDR(_MainTex, i.uv) * 0.5;
            sum += FetchSafeHDR(_MainTex, i.uv + float2(-d.x, -d.y)) * 0.125;
            sum += FetchSafeHDR(_MainTex, i.uv + float2( d.x, -d.y)) * 0.125;
            sum += FetchSafeHDR(_MainTex, i.uv + float2(-d.x,  d.y)) * 0.125;
            sum += FetchSafeHDR(_MainTex, i.uv + float2( d.x,  d.y)) * 0.125;

            sum = min(sum, float3(12.0, 12.0, 12.0));
            return half4((half3)sum, 1.0h);
        }

        // Pass 2: 9-tap Tent Filter Upsample + Multi-Mip Scatter Combine
        half4 frag_upsample(v2f_gothic i) : SV_Target
        {
            float2 d = _MainTex_TexelSize.xy * max(_SampleScale, 0.5);

            float3 tent = FetchSafeHDR(_MainTex, i.uv + float2(-d.x, -d.y));
            tent += FetchSafeHDR(_MainTex, i.uv + float2( 0.0, -d.y)) * 2.0;
            tent += FetchSafeHDR(_MainTex, i.uv + float2( d.x, -d.y));

            tent += FetchSafeHDR(_MainTex, i.uv + float2(-d.x,  0.0)) * 2.0;
            tent += FetchSafeHDR(_MainTex, i.uv) * 4.0;
            tent += FetchSafeHDR(_MainTex, i.uv + float2( d.x,  0.0)) * 2.0;

            tent += FetchSafeHDR(_MainTex, i.uv + float2(-d.x,  d.y));
            tent += FetchSafeHDR(_MainTex, i.uv + float2( 0.0,  d.y)) * 2.0;
            tent += FetchSafeHDR(_MainTex, i.uv + float2( d.x,  d.y));

            tent *= (1.0 / 16.0);

            float3 highMip = FetchSafeHDR(_BloomTex, i.uv);
            float scatter = saturate(_Scatter);
            float3 combined = lerp(highMip, tent, scatter);
            combined = min(combined, float3(12.0, 12.0, 12.0));

            return half4((half3)combined, 1.0h);
        }

        // Pass 3: Final Composite + Subtle Gothic Dark-Crimson Vignette + Radial Chromatic Impact Fringe
        half4 frag_composite(v2f_gothic i) : SV_Target
        {
            float2 uv = i.uv;
            float2 centered = uv - float2(0.5, 0.5);

            float3 sceneCol;
            if (_ChromaticPunch > 0.0001)
            {
                float radialWeight = 0.5 + dot(centered, centered) * 2.0;
                float2 caOffset = centered * (_ChromaticPunch * radialWeight);

                float rChan = tex2D(_MainTex, saturate(uv + caOffset)).r;
                float gChan = tex2D(_MainTex, uv).g;
                float bChan = tex2D(_MainTex, saturate(uv - caOffset)).b;
                sceneCol = max(float3(rChan, gChan, bChan), float3(0.0, 0.0, 0.0));
            }
            else
            {
                sceneCol = max(tex2D(_MainTex, uv).rgb, float3(0.0, 0.0, 0.0));
            }

            float3 bloomCol = FetchSafeHDR(_BloomTex, uv) * max(_Intensity, 0.0);
            float3 finalCol = sceneCol + bloomCol;

            // Subtle cinematic dark-crimson edge vignette (leaves central arena crystal clear)
            float2 vigDelta = centered * 2.0;
            float distSq = dot(vigDelta, vigDelta) * 0.5;
            float vigMask = saturate(pow(saturate(distSq), 1.35) * saturate(_VignetteIntensity));

            float3 crimsonEdge = finalCol * float3(0.34, 0.08, 0.14) + _VignetteColor.rgb * 0.22;
            finalCol = lerp(finalCol, crimsonEdge, vigMask);

            return half4((half3)max(finalCol, float3(0.0, 0.0, 0.0)), 1.0h);
        }
        ENDCG

        // Pass 0: Bright-Pass Prefilter + Soft Knee
        Pass
        {
            Name "GothicBloomPrefilter"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_gothic
            #pragma fragment frag_prefilter
            ENDCG
        }

        // Pass 1: Downsample Dual-Kawase 5-tap
        Pass
        {
            Name "GothicBloomDownsample"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_gothic
            #pragma fragment frag_downsample
            ENDCG
        }

        // Pass 2: Upsample 9-tap Tent
        Pass
        {
            Name "GothicBloomUpsample"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_gothic
            #pragma fragment frag_upsample
            ENDCG
        }

        // Pass 3: Final Composite + Vignette + Impact Chromatic Fringe
        Pass
        {
            Name "GothicBloomComposite"
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_gothic
            #pragma fragment frag_composite
            ENDCG
        }
    }

    Fallback Off
}
