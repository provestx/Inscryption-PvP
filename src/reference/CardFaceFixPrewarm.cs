using System;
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
[BepInPlugin("local.runpvp.cardfacefix.prewarm", "NativeInk Hub Label Glyph Prewarm", "0.2.3.1")]
[BepInDependency("dev.sdfgh.inscryptionrunpvp", BepInDependency.DependencyFlags.HardDependency)]
public sealed class CardFacePrewarm : BaseUnityPlugin
{
	private bool _done;

	private float _nextTryAt;

	private void Update()
	{
		if (_done || Time.unscaledTime < _nextTryAt)
		{
			return;
		}
		_nextTryAt = Time.unscaledTime + 0.5f;
		try
		{
			Type type = AccessTools.TypeByName("NativeInk");
			if (type == null)
			{
				return;
			}
			FieldInfo fieldInfo = AccessTools.Field(type, "pixel");
			Font font = ((fieldInfo == null) ? null : (fieldInfo.GetValue(null) as Font));
			if (font == null)
			{
				MethodInfo methodInfo = AccessTools.Method(type, "Init");
				if (methodInfo == null)
				{
					return;
				}
				methodInfo.Invoke(null, null);
				font = ((fieldInfo == null) ? null : (fieldInfo.GetValue(null) as Font));
			}
			if (!(font == null))
			{
				int size = ((font.fontSize > 0) ? font.fontSize : 12);
				font.RequestCharactersInTexture("在线联机本地联机退出模组退出游戏", size, FontStyle.Normal);
				_done = true;
				base.Logger.LogInfo("[cardfacefix-prewarm] " + font.name + " size=" + size + " glyphs requested for the four hub labels");
			}
		}
		catch (Exception ex)
		{
			_done = true;
			base.Logger.LogWarning("[cardfacefix-prewarm] failed: " + ex.Message);
		}
	}
}
