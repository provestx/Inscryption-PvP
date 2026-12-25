using System;
using System.Collections.Generic;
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
[BepInPlugin("local.runpvp.cardfacefix", "Multiplayer Menu Card Face Hotfix", "1.1")]
[BepInDependency("dev.sdfgh.inscryptionrunpvp", BepInDependency.DependencyFlags.HardDependency)]
public sealed class CardFaceFix : BaseUnityPlugin
{
	private Harmony _harmony;

	private static CardFaceFix _instance;

	private static readonly HashSet<string> _stampLogged = new HashSet<string>();

	private void Awake()
	{
		_instance = this;
		try
		{
			Type type = Type.GetType("NativeInk, NativeInk");
			MethodInfo methodInfo = ((type == null) ? null : AccessTools.Method(type, "Versus", new Type[1] { typeof(Texture2D) }));
			if (methodInfo == null)
			{
				base.Logger.LogWarning("[cardfacefix] NativeInk.Versus not found; hotfix not applied.");
				return;
			}
			_harmony = new Harmony("local.runpvp.cardfacefix");
			_harmony.Patch(methodInfo, new HarmonyMethod(typeof(CardFaceFix), "BeforeNativeInkVersus"));
			base.Logger.LogInfo("[cardfacefix] active: menu-card VS uses the old pixel StampVersus glyphs");
			MethodInfo methodInfo2 = AccessTools.Method(type, "Stamp", new Type[3]
			{
				typeof(Texture2D),
				typeof(Font),
				typeof(string)
			});
			if (methodInfo2 != null)
			{
				_harmony.Patch(methodInfo2, new HarmonyMethod(typeof(CardFaceFix), "BeforeNativeInkStamp"));
				base.Logger.LogInfo("[cardfacefix] active: NativeInk.Stamp requests dynamic-font glyphs before drawing");
			}
			else
			{
				base.Logger.LogWarning("[cardfacefix] NativeInk.Stamp not found; hub-card labels may stay blank.");
			}
		}
		catch (Exception ex)
		{
			base.Logger.LogError("[cardfacefix] setup failed: " + ex);
		}
	}

	private static bool BeforeNativeInkVersus(Texture2D __0)
	{
		try
		{
			Type type = AccessTools.TypeByName("InscryptionMP.VersusCardArt");
			MethodInfo methodInfo = ((type == null) ? null : AccessTools.Method(type, "StampVersus", new Type[1] { typeof(Texture2D) }));
			if (__0 == null || methodInfo == null)
			{
				return true;
			}
			methodInfo.Invoke(null, new object[1] { __0 });
			return false;
		}
		catch
		{
			return true;
		}
	}

	private static void BeforeNativeInkStamp(Font __1, string __2)
	{
		if (__1 == null || string.IsNullOrEmpty(__2))
		{
			return;
		}
		try
		{
			int size = ((__1.fontSize > 0) ? __1.fontSize : 16);
			FontStyle fontStyle = FontStyle.Normal;
			__1.RequestCharactersInTexture(__2, size, fontStyle);
			if (_instance != null)
			{
				string[] obj = new string[7]
				{
					__1.name,
					"|",
					size.ToString(),
					"|",
					null,
					null,
					null
				};
				int num = (int)fontStyle;
				obj[4] = num.ToString();
				obj[5] = "|";
				obj[6] = __2;
				string item = string.Concat(obj);
				if (_stampLogged.Add(item))
				{
					CharacterInfo info;
					bool characterInfo = __1.GetCharacterInfo(__2[0], out info, size, fontStyle);
					_instance.Logger.LogInfo("[cardfacefix] stamp " + __1.name + " size=" + size + " style=" + fontStyle.ToString() + " text=" + __2 + " firstGlyph=" + characterInfo);
				}
			}
		}
		catch (Exception ex)
		{
			if (_instance != null)
			{
				_instance.Logger.LogWarning("[cardfacefix] Stamp request failed: " + ex.Message);
			}
		}
	}

	private void OnDestroy()
	{
		if (_harmony != null)
		{
			_harmony.UnpatchSelf();
		}
	}
}
