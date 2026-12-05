Shader "Mammoth/Acorn Presentation" {
 Properties { _Color ("Color",Color)=(1,1,1,1) }
 SubShader { Tags { "RenderType"="Opaque" } Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 fixed4 _Color;
 struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; fixed4 color:COLOR; };
 struct v2f { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; fixed4 color:COLOR; };
 v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.normal=UnityObjectToWorldNormal(v.normal);o.color=v.color;return o;}
 fixed4 frag(v2f i):SV_Target { float3 n=normalize(i.normal);float light=.64+.36*max(0,dot(n,normalize(float3(-.5,.8,-.6))));return fixed4(_Color.rgb*i.color.rgb*light,1); }
 ENDCG
 } }
}
