Shader "UI/CharacterCutInBlur"
{
    Properties { _MainTex("Snapshot",2D)="white" {} _Radius("Radius",Float)=2 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR; };
            sampler2D _MainTex;float4 _MainTex_TexelSize;float _Radius;
            v2f vert(appdata v) { v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o; }
            fixed4 frag(v2f i):SV_Target
            {
                float2 d=_MainTex_TexelSize.xy*_Radius;
                fixed4 c=tex2D(_MainTex,i.uv)*4;
                c+=tex2D(_MainTex,i.uv+d*float2(1,0))*2+tex2D(_MainTex,i.uv+d*float2(-1,0))*2;
                c+=tex2D(_MainTex,i.uv+d*float2(0,1))*2+tex2D(_MainTex,i.uv+d*float2(0,-1))*2;
                c+=tex2D(_MainTex,i.uv+d)+tex2D(_MainTex,i.uv-d);
                c+=tex2D(_MainTex,i.uv+d*float2(1,-1))+tex2D(_MainTex,i.uv+d*float2(-1,1));
                return fixed4(c.rgb/16,i.color.a);
            }
            ENDCG
        }
    }
}
