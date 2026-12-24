Shader "Hidden/TF/HeightNormal"
{
    // height (alpha) of a repeating picture -> normal map; Art/Props/NatArt.cs runs it once at the start
    Properties { _MainTex ("Picture", 2D) = "black" {} _Depth ("Depth", Float) = 6 }
    SubShader
    {
        ZTest Always ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize; float _Depth;
            struct Vary { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            Vary vert(appdata_img v) { Vary o; o.p = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
            float H(float2 uv) { return tex2Dlod(_MainTex, float4(uv, 0, 0)).a; }
            float4 frag(Vary i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy; float2 g = 0;
                [unroll] for (int k = -1; k <= 1; k++) { float w = k == 0 ? 2 : 1; g.x += w * (H(i.uv + float2(e.x, k * e.y)) - H(i.uv + float2(-e.x, k * e.y))); g.y += w * (H(i.uv + float2(k * e.x, e.y)) - H(i.uv + float2(k * e.x, -e.y))); }
                float3 n = normalize(float3(-g * _Depth * 0.25, 1)); return float4(n * 0.5 + 0.5, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
