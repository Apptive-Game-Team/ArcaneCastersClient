Shader "ArcaneCasters/HealingLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _Sweep ("Bottom, inverse height, progress", Vector) = (0,1,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnitySprites.cginc"
            float4 _Sweep;
            struct Output { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float height : TEXCOORD1; };
            Output vert(appdata_base v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(UnityFlipSprite(v.vertex.xyz, _Flip));
                o.uv = v.texcoord.xy;
                o.height = (v.vertex.y - _Sweep.x) * _Sweep.y;
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                float t = _Sweep.z;
                float d = i.height - lerp(-0.25, 1.45, t);
                float band = exp2(-14 * d * d);
                float glow = sin(t * UNITY_PI) * (0.09 + 0.41 * band);
                return fixed4(0.48, 1, 0.24, tex2D(_MainTex, i.uv).a * glow);
            }
            ENDCG
        }
    }
}
