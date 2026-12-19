Shader "TextMeshPro/Bitmap Colored"
{
	Properties
	{
		_MainTex ("Font Atlas (RGBA)", 2D) = "white" {}
		_FaceColor ("Text Color", Color) = (1,1,1,1)

		_VertexOffsetX ("Vertex OffsetX", float) = 0
		_VertexOffsetY ("Vertex OffsetY", float) = 0
		_MaskSoftnessX ("Mask SoftnessX", float) = 0
		_MaskSoftnessY ("Mask SoftnessY", float) = 0

		_ClipRect ("Clip Rect", vector) = (-32767, -32767, 32767, 32767)

		_StencilComp ("Stencil Comparison", Float) = 8
		_Stencil ("Stencil ID", Float) = 0
		_StencilOp ("Stencil Operation", Float) = 0
		_StencilWriteMask ("Stencil Write Mask", Float) = 255
		_StencilReadMask ("Stencil Read Mask", Float) = 255

		_CullMode ("Cull Mode", Float) = 0
		_ColorMask ("Color Mask", Float) = 15
	}

	SubShader
	{
		Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }

		Stencil
		{
			Ref [_Stencil]
			Comp [_StencilComp]
			Pass [_StencilOp]
			ReadMask [_StencilReadMask]
			WriteMask [_StencilWriteMask]
		}

		Lighting Off
		Cull [_CullMode]
		ZTest [unity_GUIZTestMode]
		ZWrite Off
		Fog { Mode Off }
		Blend SrcAlpha OneMinusSrcAlpha
		ColorMask [_ColorMask]

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile __ UNITY_UI_CLIP_RECT
			#pragma multi_compile __ UNITY_UI_ALPHACLIP

			#include "UnityCG.cginc"
			#include "UnityUI.cginc"

			struct appdata_t
			{
				float4 vertex : POSITION;
				fixed4 color : COLOR;
				float4 texcoord0 : TEXCOORD0;
			};

			struct v2f
			{
				float4 vertex : SV_POSITION;
				fixed4 color : COLOR;
				float2 texcoord0 : TEXCOORD0;
				float4 mask : TEXCOORD2;
			};

			sampler2D _MainTex;
			fixed4 _FaceColor;
			float _VertexOffsetX;
			float _VertexOffsetY;
			float4 _ClipRect;
			float _MaskSoftnessX;
			float _MaskSoftnessY;
			float _UIMaskSoftnessX;
			float _UIMaskSoftnessY;
			int _UIVertexColorAlwaysGammaSpace;

			// (Rev-2026-12-18 #ARCADE-TALL-FONT2) UnityUI.cginc has UIGammaToLinear only from Unity 2022: Unity 2019 / 2020
			// stopped on "undeclared identifier 'UIGammaToLinear'". The same curve, here, so the shader compiles in every version.
			half3 BitmapColoredGammaToLinear(half3 value)
			{
				half3 low = 0.0849710 * value - 0.000163029;
				half3 high = value * (value * (value * 0.265885 + 0.736584) - 0.00980184) + 0.00319697;
				return (value < (half3)0.0725490) ? low : high; // 18.5 / 255
			}

			v2f vert (appdata_t v)
			{
				float4 vert = v.vertex;
				vert.x += _VertexOffsetX;
				vert.y += _VertexOffsetY;
				vert.xy += (vert.w * 0.5) / _ScreenParams.xy;

				float4 vPosition = UnityPixelSnap(UnityObjectToClipPos(vert));

				if (_UIVertexColorAlwaysGammaSpace && !IsGammaSpace())
					v.color.rgb = BitmapColoredGammaToLinear(v.color.rgb);

				v2f OUT;
				OUT.vertex = vPosition;
				OUT.color = v.color * _FaceColor;
				OUT.texcoord0 = v.texcoord0;
				float2 pixelSize = vPosition.w;
				pixelSize /= abs(float2(_ScreenParams.x * UNITY_MATRIX_P[0][0], _ScreenParams.y * UNITY_MATRIX_P[1][1]));
				const float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
				const half2 maskSoftness = half2(max(_UIMaskSoftnessX, _MaskSoftnessX), max(_UIMaskSoftnessY, _MaskSoftnessY));
				OUT.mask = float4(vert.xy * 2 - clampedRect.xy - clampedRect.zw, 0.25 / (0.25 * maskSoftness + pixelSize.xy));
				return OUT;
			}

			fixed4 frag (v2f IN) : SV_Target
			{
				// Preserve atlas RGB (red + shadow). Vertex/Face white = as authored.
				fixed4 color = tex2D(_MainTex, IN.texcoord0) * IN.color;

				#if UNITY_UI_CLIP_RECT
				half2 m = saturate((_ClipRect.zw - _ClipRect.xy - abs(IN.mask.xy)) * IN.mask.zw);
				color *= m.x * m.y;
				#endif

				#if UNITY_UI_ALPHACLIP
				clip(color.a - 0.001);
				#endif

				return color;
			}
			ENDCG
		}
	}
}
