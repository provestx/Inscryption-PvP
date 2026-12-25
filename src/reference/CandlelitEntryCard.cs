using System;
using System.Diagnostics;
using System.IO;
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
[BepInPlugin("local.runpvp.candlelitentrycard", "Candlelit Duel Entry Card", "1.1")]
[BepInDependency("dev.sdfgh.inscryptionrunpvp", BepInDependency.DependencyFlags.HardDependency)]
public sealed class CandlelitEntryCard : BaseUnityPlugin
{
	private const string ResourceName = "CandlelitEntryCard.art.png";

	private static CandlelitEntryCard _instance;

	private Harmony _harmony;

	private byte[] _pngBytes;

	private Sprite _customSprite;

	private Texture2D _customTexture;

	private bool _appliedLogged;

	private bool _warnedOnce;

	private void Awake()
	{
		_instance = this;
		try
		{
			using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CandlelitEntryCard.art.png"))
			{
				if (stream == null)
				{
					throw new InvalidOperationException("embedded art resource not found: CandlelitEntryCard.art.png");
				}
				using MemoryStream memoryStream = new MemoryStream();
				stream.CopyTo(memoryStream);
				_pngBytes = memoryStream.ToArray();
			}
			Type type = AccessTools.TypeByName("InscryptionMP.MenuCardEntry");
			if (type == null)
			{
				throw new InvalidOperationException("InscryptionMP.MenuCardEntry not found");
			}
			MethodInfo methodInfo = AccessTools.Method(type, "GiveDistinctArt");
			if (methodInfo == null)
			{
				throw new InvalidOperationException("MenuCardEntry.GiveDistinctArt not found");
			}
			_harmony = new Harmony("local.runpvp.candlelitentrycard");
			HarmonyMethod harmonyMethod = new HarmonyMethod(typeof(CandlelitEntryCard), "AfterGiveDistinctArt");
			harmonyMethod.priority = 0;
			_harmony.Patch(methodInfo, null, harmonyMethod);
			base.Logger.LogInfo("[candlelitcard] hook installed on MenuCardEntry.GiveDistinctArt (postfix, Priority.Last); embedded art bytes=" + _pngBytes.Length);
		}
		catch (Exception ex)
		{
			base.Logger.LogError("[candlelitcard] setup failed: " + ex);
		}
	}

	private static void AfterGiveDistinctArt(object __0)
	{
		if (_instance == null || __0 == null)
		{
			return;
		}
		try
		{
			Component component = __0 as Component;
			if (component == null)
			{
				_instance.WarnOnce("[candlelitcard] entry argument is not a Unity Component: " + __0.GetType().FullName);
				return;
			}
			SpriteRenderer component2 = component.GetComponent<SpriteRenderer>();
			if (component2 == null)
			{
				_instance.WarnOnce("[candlelitcard] entry card has no SpriteRenderer");
				return;
			}
			float pixelsPerUnit = ((component2.sprite != null) ? component2.sprite.pixelsPerUnit : 100f);
			Sprite customSprite = _instance.GetCustomSprite(pixelsPerUnit);
			if (!(customSprite == null))
			{
				component2.sprite = customSprite;
				component2.color = Color.white;
				if (!_instance._appliedLogged)
				{
					_instance._appliedLogged = true;
					_instance.Logger.LogInfo("[candlelitcard] installed Candlelit Duel sprite on the multiplayer entry card (42x56, point filter, ppu=" + pixelsPerUnit + ")");
				}
			}
		}
		catch (Exception ex)
		{
			_instance.WarnOnce("[candlelitcard] apply failed: " + ex.Message);
		}
	}

	private Sprite GetCustomSprite(float pixelsPerUnit)
	{
		if (_customSprite != null)
		{
			return _customSprite;
		}
		if (_pngBytes == null)
		{
			return null;
		}
		try
		{
			Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
			texture2D.name = "menucard_candlelit_duel_42x56";
			texture2D.filterMode = FilterMode.Point;
			texture2D.wrapMode = TextureWrapMode.Clamp;
			texture2D.anisoLevel = 0;
			if (!texture2D.LoadImage(_pngBytes, markNonReadable: false))
			{
				throw new InvalidOperationException("ImageConversion.LoadImage returned false");
			}
			if (texture2D.width != 42 || texture2D.height != 56)
			{
				throw new InvalidOperationException("embedded art is " + texture2D.width + "x" + texture2D.height + ", expected 42x56");
			}
			_customTexture = texture2D;
			_customSprite = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
			_customSprite.name = "menucard_multiplayer";
			base.Logger.LogInfo("[candlelitcard] embedded 42x56 art decoded and sprite created; colors are the pixel-art palette directly");
			return _customSprite;
		}
		catch (Exception ex)
		{
			base.Logger.LogError("[candlelitcard] sprite creation failed: " + ex);
			return null;
		}
	}

	private void WarnOnce(string msg)
	{
		if (!_warnedOnce)
		{
			_warnedOnce = true;
			base.Logger.LogWarning(msg);
		}
	}

	private void OnDestroy()
	{
		if (_harmony != null)
		{
			_harmony.UnpatchSelf();
		}
		if (_customSprite != null)
		{
			UnityEngine.Object.Destroy(_customSprite);
		}
		if (_customTexture != null)
		{
			UnityEngine.Object.Destroy(_customTexture);
		}
	}
}
