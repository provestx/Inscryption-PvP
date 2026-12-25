using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using DiskCardGame;
using HarmonyLib;
using InscryptionMP;
using Microsoft.CodeAnalysis;
using UnityEngine;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: Debuggable(DebuggableAttribute.DebuggingModes.IgnoreSymbolStoreSequencePoints)]
[assembly: AssemblyVersion("0.3.5.0")]
[module: System.Runtime.CompilerServices.RefSafetyRules(11)]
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
public static class StoatEgg
{
	private static bool enabled = true;

	private static int live;

	private static volatile int pending;

	private static volatile bool remote;

	private static readonly System.Random random = new System.Random();

	private static readonly string[] cards = new string[4] { null, "Stoat_Talking", "Stinkbug_Talking", "Wolf_Talking" };

	private static bool FirstAct
	{
		get
		{
			if (VersusMode.InMatch)
			{
				return ActInfo.Current == MatchAct.Act1;
			}
			return false;
		}
	}

	private static bool Battle
	{
		get
		{
			if (live != 0)
			{
				return FirstAct;
			}
			return false;
		}
	}

	private static bool GuestSlot
	{
		get
		{
			if (Battle && !RunSession.Active)
			{
				return !RunSession.IsRunBattle;
			}
			return false;
		}
	}

	public static RuleBook.Dial[] AddDial(RuleBook.Dial[] d)
	{
		return d;
	}

	public static void Reset()
	{
		enabled = true;
	}

	public static void Forget()
	{
		remote = false;
	}

	public static string Announce(string line)
	{
		if (line != null)
		{
			return line + (enabled ? ";stoategg=1" : ";stoategg=0");
		}
		return null;
	}

	public static void Receive(string line)
	{
		if (!MatchRules.WeDecide)
		{
			bool flag = Array.IndexOf((line ?? "").Split(';'), "stoategg=1") >= 0;
			if (remote != flag)
			{
				remote = flag;
				Lobby.NoteRulesChanged();
			}
		}
	}

	public static void Roll(ref string line)
	{
		pending = 0;
		if (enabled && (!(line != "START 1 G") || !(line != "START 1 H")))
		{
			int num = random.Next(60);
			if (num < 3)
			{
				pending = num + 1;
				line = line + " " + pending;
			}
		}
	}

	public static void Read(ref string line)
	{
		if (line != null && line.StartsWith("START ", StringComparison.Ordinal))
		{
			int num = 0;
			if (line.Length == 11 && line[9] == ' ' && line[10] >= '1' && line[10] <= '3' && (line.StartsWith("START 1 G", StringComparison.Ordinal) || line.StartsWith("START 1 H", StringComparison.Ordinal)))
			{
				num = line[10] - 48;
				line = line.Substring(0, 9);
			}
			if (!Net.IsHost)
			{
				pending = num;
			}
		}
	}

	public static void Lock()
	{
		live = pending;
		pending = 0;
		Debug.Log("[StoatEgg] battle speaker=" + (cards[live] ?? "none"));
	}

	public static int ReserveSlot(int count)
	{
		if (!GuestSlot)
		{
			return count;
		}
		return Math.Max(1, count - 1);
	}

	public static IEnumerator Opening(IEnumerator deal)
	{
		if (!GuestSlot)
		{
			return deal;
		}
		return WithGuest(deal, live);
	}

	private static IEnumerator WithGuest(IEnumerator deal, int id)
	{
		yield return deal;
		if (GuestSlot && live == id)
		{
			CardInfo card = CardLoader.GetCardByName(cards[id]);
			if (!((UnityEngine.Object)(object)card == null))
			{
				yield return Singleton<CardSpawner>.Instance.SpawnCardToHand(card, 0.1f);
				Debug.Log("[StoatEgg] dealt " + ((UnityEngine.Object)(object)card).name);
			}
		}
	}

	public static void Install()
	{
		Harmony harmony = new Harmony("local.runpvp.stoategg");
		harmony.Patch(AccessTools.Method(typeof(CardSpawner), "SpawnPlayableCard"), new HarmonyMethod(typeof(StoatEgg), "Spawn"));
		harmony.Patch(AccessTools.Method(typeof(TalkingCardChooser), "Awake"), new HarmonyMethod(typeof(StoatEgg), "Choose"));
		harmony.Patch(AccessTools.PropertyGetter(typeof(CardInfo), "AnimatedPortrait"), new HarmonyMethod(typeof(StoatEgg), "Portrait"));
		Type[] array = new Type[3]
		{
			typeof(StoatTalkingCard),
			typeof(StinkbugTalkingCard),
			typeof(WolfTalkingCard)
		};
		foreach (Type type in array)
		{
			harmony.Patch(AccessTools.PropertyGetter(type, "OnDrawnDialogueId"), new HarmonyMethod(typeof(StoatEgg), "Drawn"));
		}
	}

	private static void Spawn(ref CardInfo __0)
	{
		if (!Battle || live != 1 || (UnityEngine.Object)(object)__0 == null || ((UnityEngine.Object)(object)__0).name != "Stoat")
		{
			return;
		}
		CardInfo cardByName = CardLoader.GetCardByName(cards[1]);
		if (!((UnityEngine.Object)(object)cardByName == null))
		{
			CardInfo cardInfo = (CardInfo)__0.Clone();
			cardInfo.Mods.AddRange(__0.Mods);
			cardInfo.portraitTex = cardByName.portraitTex;
			cardInfo.appearanceBehaviour = cardByName.appearanceBehaviour;
			FieldInfo fieldInfo = AccessTools.Field(typeof(CardInfo), "animatedPortrait");
			fieldInfo.SetValue(cardInfo, fieldInfo.GetValue(cardByName));
			FieldInfo fieldInfo2 = AccessTools.Field(typeof(CardInfo), "specialAbilities");
			List<SpecialTriggeredAbility> list = new List<SpecialTriggeredAbility>((List<SpecialTriggeredAbility>)fieldInfo2.GetValue(__0));
			if (!list.Contains(SpecialTriggeredAbility.TalkingCardChooser))
			{
				list.Add(SpecialTriggeredAbility.TalkingCardChooser);
			}
			fieldInfo2.SetValue(cardInfo, list);
			__0 = cardInfo;
		}
	}

	private static int Id(string name)
	{
		if (!(name == "Stoat"))
		{
			return Array.IndexOf(cards, name);
		}
		return 1;
	}

	private static bool Portrait(CardInfo __instance, GameObject ___animatedPortrait, ref GameObject __result)
	{
		if (!FirstAct || ___animatedPortrait == null || Id(((UnityEngine.Object)(object)__instance).name) < 1)
		{
			return true;
		}
		__result = ___animatedPortrait;
		return false;
	}

	private static bool Choose(TalkingCardChooser __instance)
	{
		if (!FirstAct)
		{
			return true;
		}
		PlayableCard component = __instance.GetComponent<PlayableCard>();
		if (component == null)
		{
			return true;
		}
		int num = Id(((UnityEngine.Object)(object)component.Info).name);
		if (num < 1)
		{
			return true;
		}
		if (num != live)
		{
			return false;
		}
		if (num != 1)
		{
			return true;
		}
		component.AddPermanentBehaviour<StoatTalkingCard>();
		return false;
	}

	private static bool Drawn(TalkingCard __instance, ref string __result)
	{
		if (!Battle)
		{
			return true;
		}
		PlayableCard component = __instance.GetComponent<PlayableCard>();
		if (component == null || Id(((UnityEngine.Object)(object)component.Info).name) != live)
		{
			return true;
		}
		__result = ((live == 1) ? "StoatDrawn" : ((live == 2) ? "StinkbugDrawn" : "WolfDrawn"));
		Debug.Log("[StoatEgg] " + __result);
		return false;
	}
}
