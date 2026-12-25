using System;
using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using HarmonyLib;
using Microsoft.CodeAnalysis;
using UnityEngine;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: Debuggable(DebuggableAttribute.DebuggingModes.IgnoreSymbolStoreSequencePoints)]
[assembly: AssemblyVersion("0.0.0.0")]
[module: RefSafetyRules(11)]
namespace Microsoft.CodeAnalysis
{
	[CompilerGenerated]
	[Microsoft.CodeAnalysis.Embedded]
	internal sealed class EmbeddedAttribute : Attribute
	{
	}
}
namespace System.Runtime.CompilerServices
{
	[CompilerGenerated]
	[Microsoft.CodeAnalysis.Embedded]
	[AttributeUsage(AttributeTargets.Module, AllowMultiple = false, Inherited = false)]
	internal sealed class RefSafetyRulesAttribute : Attribute
	{
		public readonly int Version;

		public RefSafetyRulesAttribute(int P_0)
		{
			Version = P_0;
		}
	}
}
[BepInPlugin("local.runpvp.uipolish", "Room Button Remover and Hub Label Bake", "0.2.3.1")]
[BepInDependency("dev.sdfgh.inscryptionrunpvp", BepInDependency.DependencyFlags.HardDependency)]
public sealed class UiPolish : BaseUnityPlugin
{
	private static readonly string[] Words = new string[4] { "在线联机", "本地联机", "退出模组", "退出游戏" };

	private const string AllChars = "在线联机本地退出模组游戏";

	private static readonly Color32 Cream = new Color32(245, 231, 196, byte.MaxValue);

	private static UiPolish _inst;

	private static Harmony _harmony;

	private static Type _runTableType;

	private static FieldInfo _hubCardsField;

	private static Font _font;

	private static int _requestFrame = -1;

	private static bool _editorButtonLogged;

	private static bool _metricsLogged;

	private static float _lastWarnAt;

	private void Awake()
	{
		_inst = this;
		_harmony = new Harmony("local.runpvp.uipolish");
		try
		{
			_runTableType = AccessTools.TypeByName("RunTable");
			if (_runTableType != null)
			{
				MethodInfo methodInfo = AccessTools.Method(_runTableType, "LobbyButton");
				if (methodInfo != null)
				{
					_harmony.Patch(methodInfo, new HarmonyMethod(typeof(UiPolish), "RoomButtonPrefix"));
					base.Logger.LogInfo("[uipolish] room '编辑卡组' button draw hook active");
				}
				else
				{
					base.Logger.LogWarning("[uipolish] RunTable.LobbyButton not found");
				}
			}
			_hubCardsField = ((_runTableType == null) ? null : AccessTools.Field(_runTableType, "hubCards"));
			if (_hubCardsField == null)
			{
				base.Logger.LogWarning("[uipolish] RunTable.hubCards not found");
			}
			base.Logger.LogInfo("[uipolish] zpix texture label bake active (no OnGUI overlay)");
		}
		catch (Exception ex)
		{
			base.Logger.LogError("[uipolish] setup failed: " + ex);
		}
	}

	private void OnDestroy()
	{
		if (_harmony != null)
		{
			_harmony.UnpatchSelf();
		}
	}

	private static bool RoomButtonPrefix(Rect r, string text, bool primary, bool enabled, ref bool __result)
	{
		if (text != "编辑卡组")
		{
			return true;
		}
		__result = false;
		if (!_editorButtonLogged && _inst != null)
		{
			_editorButtonLogged = true;
			_inst.Logger.LogInfo("[uipolish] room screen '编辑卡组' button suppressed");
		}
		return false;
	}

	private static Font GetFont()
	{
		if (_font != null)
		{
			return _font;
		}
		try
		{
			Type type = AccessTools.TypeByName("NativeInk");
			FieldInfo fieldInfo = ((type == null) ? null : AccessTools.Field(type, "pixel"));
			if (fieldInfo != null)
			{
				_font = fieldInfo.GetValue(null) as Font;
			}
		}
		catch
		{
		}
		if (_font == null)
		{
			_font = Resources.Load<Font>("fonts/pixel art fonts/zpix crisp/zpix (crisp)");
		}
		return _font;
	}

	private static bool HasLightText(Texture2D tex)
	{
		if (tex == null)
		{
			return false;
		}
		try
		{
			Color32[] pixels = tex.GetPixels32();
			for (int i = 0; i < pixels.Length; i++)
			{
				Color32 color = pixels[i];
				if (color.a > 180 && color.r > 200 && color.g > 170 && color.b > 120)
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private void Update()
	{
		try
		{
			if (_hubCardsField == null)
			{
				return;
			}
			if (_hubCardsField.GetValue(null) is IList { Count: 4 } list)
			{
				Font font = GetFont();
				if (font == null)
				{
					return;
				}
				SpriteRenderer[] array = new SpriteRenderer[4];
				bool flag = false;
				for (int i = 0; i < 4; i++)
				{
					Component component = list[i] as Component;
					if (component == null)
					{
						return;
					}
					SpriteRenderer component2 = component.GetComponent<SpriteRenderer>();
					if (component2 == null || component2.sprite == null || component2.sprite.texture == null)
					{
						_requestFrame = -1;
						return;
					}
					array[i] = component2;
					if (!HasLightText(component2.sprite.texture))
					{
						flag = true;
					}
				}
				if (!flag)
				{
					_requestFrame = -1;
				}
				else if (_requestFrame < 0)
				{
					int size = ((font.fontSize > 0) ? font.fontSize : 12);
					font.RequestCharactersInTexture("在线联机本地退出模组游戏", size, FontStyle.Normal);
					_requestFrame = Time.frameCount;
				}
				else
				{
					if (Time.frameCount <= _requestFrame)
					{
						return;
					}
					int num = 0;
					for (int j = 0; j < 4; j++)
					{
						Texture2D texture = array[j].sprite.texture;
						if (!HasLightText(texture) && StampWord(texture, font, Words[j]))
						{
							num++;
						}
					}
					_requestFrame = -1;
					if (num > 0 && _inst != null)
					{
						_inst.Logger.LogInfo("[uipolish] baked zpix labels into " + num + " hub card texture(s)");
					}
				}
			}
			else
			{
				_requestFrame = -1;
			}
		}
		catch (Exception ex)
		{
			if (_inst != null && Time.unscaledTime - _lastWarnAt > 1f)
			{
				_lastWarnAt = Time.unscaledTime;
				_inst.Logger.LogWarning("[uipolish] bake tick failed: " + ex.Message);
			}
		}
	}

	private static bool StampWord(Texture2D face, Font font, string word)
	{
		if (word.Length != 4)
		{
			return false;
		}
		CharacterInfo[] array = new CharacterInfo[4];
		int size = ((font.fontSize > 0) ? font.fontSize : 12);
		for (int i = 0; i < 4; i++)
		{
			CharacterInfo info;
			bool characterInfo = font.GetCharacterInfo(word[i], out info, size, FontStyle.Normal);
			if (!characterInfo)
			{
				font.GetCharacterInfo(word[i], out info);
			}
			if (!_metricsLogged && _inst != null)
			{
				_metricsLogged = true;
				_inst.Logger.LogInfo("[uipolish] glyph '" + word[0] + "' ok=" + characterInfo + " gw=" + info.glyphWidth + " gh=" + info.glyphHeight + " adv=" + info.advance.ToString("0.##") + " minX=" + info.minX + " maxX=" + info.maxX + " minY=" + info.minY + " maxY=" + info.maxY);
			}
			if (info.glyphWidth <= 0 || info.glyphHeight <= 0)
			{
				return false;
			}
			array[i] = info;
		}
		Texture texture = ((font.material == null) ? null : font.material.mainTexture);
		if (texture == null)
		{
			return false;
		}
		int width = texture.width;
		int height = texture.height;
		RenderTexture active = RenderTexture.active;
		RenderTexture temporary = RenderTexture.GetTemporary(width, height, 0);
		Texture2D texture2D = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false);
		Color32[] pixels;
		try
		{
			Graphics.Blit(texture, temporary);
			RenderTexture.active = temporary;
			texture2D.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, recalculateMipMaps: false);
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: false);
			pixels = texture2D.GetPixels32();
		}
		finally
		{
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
			UnityEngine.Object.Destroy(texture2D);
		}
		int width2 = face.width;
		int height2 = face.height;
		Color32[] pixels2 = face.GetPixels32();
		int num = 4;
		int num2 = array[0].glyphHeight + Mathf.Max(array[1].glyphHeight, array[2].glyphHeight) + num;
		int num3 = (height2 + num2) / 2;
		for (int j = 0; j < 4; j++)
		{
			CharacterInfo characterInfo2 = array[j];
			int glyphWidth = characterInfo2.glyphWidth;
			int glyphHeight = characterInfo2.glyphHeight;
			int num4 = j / 2;
			int num5 = j % 2;
			int num6 = array[num4 * 2].glyphWidth + Mathf.Max(1, array[num4 * 2 + 1].glyphWidth) + 1;
			int num7 = (width2 - num6) / 2 + ((num5 != 0) ? (array[num4 * 2].glyphWidth + 1) : 0);
			int num8 = num3 - glyphHeight - ((num4 != 0) ? (array[0].glyphHeight + num) : 0);
			Vector2 uvBottomLeft = characterInfo2.uvBottomLeft;
			Vector2 uvBottomRight = characterInfo2.uvBottomRight;
			Vector2 uvTopLeft = characterInfo2.uvTopLeft;
			for (int k = 0; k < glyphHeight; k++)
			{
				float num9 = ((float)k + 0.5f) / (float)glyphHeight;
				for (int l = 0; l < glyphWidth; l++)
				{
					float num10 = ((float)l + 0.5f) / (float)glyphWidth;
					Vector2 vector = uvBottomLeft + (uvBottomRight - uvBottomLeft) * num10 + (uvTopLeft - uvBottomLeft) * num9;
					int num11 = Mathf.Clamp((int)(vector.x * (float)width), 0, width - 1);
					int num12 = Mathf.Clamp((int)(vector.y * (float)height), 0, height - 1);
					if (!((float)(int)pixels[num12 * width + num11].a <= 0.4f))
					{
						int num13 = num7 + l;
						int num14 = num8 + k;
						if (num13 >= 0 && num13 < width2 && num14 >= 0 && num14 < height2)
						{
							pixels2[num14 * width2 + num13] = Cream;
						}
					}
				}
			}
		}
		face.SetPixels32(pixels2);
		face.Apply(updateMipmaps: false, makeNoLongerReadable: false);
		return true;
	}
}
