Shader "Hidden/RealmOfInk/DepthPreview"
{
    Properties { _MainTex("Independent depth", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 Frag(v2f_img i) : SV_Target
            {
                float d = tex2D(_MainTex, i.uv).r;
                return float4(d, d, d, 1);
            }
            ENDHLSL
        }
    }
}
