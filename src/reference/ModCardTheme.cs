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
[BepInPlugin("local.runpvp.cardfacefix.theme", "Mod Card Lobby Theme", "1.1")]
[BepInDependency("dev.sdfgh.inscryptionrunpvp", BepInDependency.DependencyFlags.HardDependency)]
public sealed class ModCardTheme : BaseUnityPlugin
{
	private Harmony _harmony;

	private static ModCardTheme _instance;

	private static bool _vsLogged;

	private static bool _hubLogged;

	private static bool _readableWarned;

	private void Awake()
	{
		_instance = this;
		try
		{
			_harmony = new Harmony("local.runpvp.cardfacefix.theme");
			Type type = AccessTools.TypeByName("InscryptionMP.VersusCardArt");
			MethodInfo methodInfo = ((type == null) ? null : AccessTools.Method(type, "Build", new Type[1] { typeof(Sprite) }));
			if (methodInfo != null)
			{
				_harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(ModCardTheme), "AfterVersusBuild"));
				base.Logger.LogInfo("[cardtheme] title VS card base hook active");
			}
			else
			{
				base.Logger.LogWarning("[cardtheme] VersusCardArt.Build(Sprite) not found");
			}
			Type type2 = Type.GetType("RunTable, RunTable");
			MethodInfo methodInfo2 = ((type2 == null) ? null : AccessTools.Method(type2, "BuildHub"));
			if (methodInfo2 != null)
			{
				_harmony.Patch(methodInfo2, null, new HarmonyMethod(typeof(ModCardTheme), "AfterHubBuilt"));
				base.Logger.LogInfo("[cardtheme] hub-card base hook active");
			}
			else
			{
				base.Logger.LogWarning("[cardtheme] RunTable.BuildHub not found");
			}
		}
		catch (Exception ex)
		{
			base.Logger.LogError("[cardtheme] setup failed: " + ex);
		}
	}

	private static void AfterVersusBuild(Sprite __result)
	{
		if (!(__result == null) && ThemeSprite(__result, keepGlyphs: true) && !_vsLogged && _instance != null)
		{
			_vsLogged = true;
			_instance.Logger.LogInfo("[cardtheme] themed title VS card (42x56 palette, VS glyphs kept)");
		}
	}

	private static void AfterHubBuilt()
	{
		try
		{
			Type type = AccessTools.TypeByName("RunTable");
			FieldInfo fieldInfo = ((type == null) ? null : AccessTools.Field(type, "hubCards"));
			IList list = ((fieldInfo == null) ? null : (fieldInfo.GetValue(null) as IList));
			if (list == null)
			{
				return;
			}
			int num = 0;
			for (int i = 0; i < list.Count; i++)
			{
				Component component = list[i] as Component;
				if (!(component == null))
				{
					SpriteRenderer component2 = component.GetComponent<SpriteRenderer>();
					if (!(component2 == null) && !(component2.sprite == null) && ThemeSprite(component2.sprite, keepGlyphs: false))
					{
						num++;
					}
				}
			}
			if (num > 0 && !_hubLogged && _instance != null)
			{
				_hubLogged = true;
				_instance.Logger.LogInfo("[cardtheme] themed " + num + " hub card faces with the lobby palette");
			}
		}
		catch (Exception ex)
		{
			if (_instance != null)
			{
				_instance.Logger.LogWarning("[cardtheme] hub theme failed: " + ex.Message);
			}
		}
	}

	private static bool ThemeSprite(Sprite sprite, bool keepGlyphs)
	{
		try
		{
			Texture2D texture = sprite.texture;
			if (texture == null)
			{
				return false;
			}
			if (!texture.isReadable)
			{
				if (!_readableWarned && _instance != null)
				{
					_readableWarned = true;
					_instance.Logger.LogWarning("[cardtheme] card texture is not readable; skipped");
				}
				return false;
			}
			int width = texture.width;
			int height = texture.height;
			Color32[] pixels = texture.GetPixels32();
			for (int i = 0; i < height; i++)
			{
				for (int j = 0; j < width; j++)
				{
					int num = i * width + j;
					Color32 c = pixels[num];
					if (keepGlyphs && IsLightGlyph(c))
					{
						continue;
					}
					float num2 = ((float)j + 0.5f) / (float)width * 2f - 1f;
					float num3 = ((float)i + 0.5f) / (float)height * 2f - 1f;
					float f = Mathf.Clamp01(1f - 0.6f * num2 * num2 - 0.78f * num3 * num3);
					f = Mathf.Pow(f, 1.25f);
					float num4 = 16f + 42f * f;
					float num5 = 12f + 24f * f;
					float num6 = 22f + 10f * f;
					float num7 = ((float)(Hash01(j, i, 37) & 0xFFFF) / 65535f - 0.5f) * 0.06f;
					num4 *= 1f + num7;
					num5 *= 1f + num7;
					num6 *= 1f + num7;
					if ((i & 1) == 0)
					{
						num4 *= 0.86f;
						num5 *= 0.86f;
						num6 *= 0.86f;
					}
					if (j == 0 || j == width - 1 || i == 0 || i == height - 1)
					{
						num4 = 6f;
						num5 = 4f;
						num6 = 13f;
					}
					else if (j == 1 || j == width - 2 || i == 1 || i == height - 2)
					{
						if (j == 1 || j == width - 2)
						{
							num4 = 163f;
							num5 = 54f;
							num6 = 59f;
						}
						else
						{
							num4 = 124f;
							num5 = 42f;
							num6 = 48f;
						}
					}
					if ((i == 5 || i == height - 6) && j >= 6 && j <= width - 7)
					{
						num4 = 107f;
						num5 = 38f;
						num6 = 44f;
						if (j == width / 2 - 1 || j == width / 2)
						{
							num4 = 186f;
							num5 = 64f;
							num6 = 68f;
						}
					}
					pixels[num] = new Color32(ToByte(num4), ToByte(num5), ToByte(num6), byte.MaxValue);
				}
			}
			texture.SetPixels32(pixels);
			texture.Apply(updateMipmaps: false, makeNoLongerReadable: false);
			return true;
		}
		catch (Exception ex)
		{
			if (_instance != null)
			{
				_instance.Logger.LogWarning("[cardtheme] theme error: " + ex.Message);
			}
			return false;
		}
	}

	private static byte ToByte(float v)
	{
		return (byte)Mathf.Clamp(Mathf.RoundToInt(v), 0, 255);
	}

	private static bool IsLightGlyph(Color32 c)
	{
		return (0.299f * (float)(int)c.r + 0.587f * (float)(int)c.g + 0.114f * (float)(int)c.b) / 255f > 0.34f;
	}

	private static uint Hash01(int x, int y, int seed)
	{
		int num = x * 374761393 + y * 668265263 + seed * 1274126177;
		int num2 = (num ^ (num >>> 13)) * 1274126177;
		return (uint)((num2 ^ (num2 >>> 16)) & 0xFFFF);
	}

	private void OnDestroy()
	{
		if (_harmony != null)
		{
			_harmony.UnpatchSelf();
		}
	}
}
