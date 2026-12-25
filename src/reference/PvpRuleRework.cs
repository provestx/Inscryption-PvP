using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using DiskCardGame;
using HarmonyLib;
using InscryptionMP;
using Microsoft.CodeAnalysis;
using UnityEngine;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: Debuggable(DebuggableAttribute.DebuggingModes.IgnoreSymbolStoreSequencePoints)]
[assembly: AssemblyVersion("0.0.0.0")]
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
[BepInPlugin("local.runpvp.rulesrework", "PVP Sync Rounds and Full Card Pool", "1.1")]
[BepInDependency("dev.sdfgh.inscryptionrunpvp", BepInDependency.DependencyFlags.HardDependency)]
public sealed class PvpRuleRework : BaseUnityPlugin
{
	private delegate void MethodSetterDelegate(object target, object value);

	private const string ModeAlt = "alternate";

	private const string ModeRandom = "random";

	private const string NetPrefix = "PVPRULE1 ";

	private static Harmony _harmony;

	private ConfigEntry<string> _cfgMode;

	private static PvpRuleRework _inst;

	private static int _mode;

	private static volatile int _hostMode;

	public static int _liveMode;

	private static bool _activeMatch;

	public static bool _localIsFirst;

	private static int _round = 1;

	private static int _combatStage;

	private static bool _inSettlement;

	private static bool _skipOpponentOnce;

	private static bool _chosenNextHostFirst;

	private static volatile int _nextFirstForRound = -1;

	private static volatile int _nextFirstIsHost = -1;

	private static volatile int _ackPendingRound = -1;

	private static volatile int _receivedAckRound = -1;

	private static string _pendingNextMessage;

	private static int _pendingNextRound = -1;

	private static float _nextResendAt;

	private static readonly System.Random Rng = new System.Random();

	private static MethodInfo _doCombatPhase;

	private static MethodInfo _lifeLossConditionsMet;

	private static PropertyInfo _turnOrderIsMine;

	private static MethodSetterDelegate _setTurnOrder;

	private static Action<bool> _setPlayerCanInitiateCombat;

	private static Type _versusModeType;

	private static PropertyInfo _inMatchProperty;

	private static Type _turnOrderType;

	private static List<CardInfo> _cachedPool;

	private static List<string> _cachedFullDeck;

	private static bool InMatchNow
	{
		get
		{
			try
			{
				return _inMatchProperty != null && (bool)_inMatchProperty.GetValue(null, null);
			}
			catch
			{
				return false;
			}
		}
	}

	private void Awake()
	{
		_inst = this;
		_cfgMode = base.Config.Bind("Rules", "FirstMode", "alternate", "Host's round-opening rule: alternate = first round random then alternate; random = random first player every round.");
		_mode = (string.Equals(_cfgMode.Value, "random", StringComparison.OrdinalIgnoreCase) ? 1 : 0);
		try
		{
			ResolveTypes();
		}
		catch (Exception ex)
		{
			base.Logger.LogError("[rules+] resolve types failed: " + ex);
		}
		try
		{
			_harmony = new Harmony("local.runpvp.rulesrework");
			PatchAll();
			base.Logger.LogInfo("[rules+] sync-round and full-pool rule plugin active; mode=" + ModeName(_mode));
		}
		catch (Exception ex2)
		{
			base.Logger.LogError("[rules+] setup failed: " + ex2);
		}
	}

	private void ResolveTypes()
	{
		_doCombatPhase = AccessTools.Method(typeof(TurnManager), "DoCombatPhase");
		_lifeLossConditionsMet = AccessTools.Method(typeof(TurnManager), "LifeLossConditionsMet");
		_turnOrderType = AccessTools.TypeByName("InscryptionMP.TurnOrder");
		_turnOrderIsMine = ((_turnOrderType == null) ? null : AccessTools.Property(_turnOrderType, "IsMyTurn"));
		MethodInfo setter = ((_turnOrderIsMine == null) ? null : _turnOrderIsMine.GetSetMethod(nonPublic: true));
		if (setter != null)
		{
			_setTurnOrder = delegate(object target, object value)
			{
				setter.Invoke(null, new object[1] { value });
			};
		}
		MethodInfo canSetter = AccessTools.PropertySetter(typeof(TurnManager), "PlayerCanInitiateCombat");
		if (canSetter != null)
		{
			_setPlayerCanInitiateCombat = delegate(bool v)
			{
				canSetter.Invoke(Singleton<TurnManager>.Instance, new object[1] { v });
			};
		}
		_versusModeType = AccessTools.TypeByName("InscryptionMP.VersusMode");
		_inMatchProperty = ((_versusModeType == null) ? null : AccessTools.Property(_versusModeType, "InMatch"));
		if (_doCombatPhase == null)
		{
			throw new Exception("TurnManager.DoCombatPhase not found");
		}
		if (_turnOrderIsMine == null || _setTurnOrder == null)
		{
			throw new Exception("TurnOrder.IsMyTurn not found");
		}
		if (_inMatchProperty == null)
		{
			throw new Exception("VersusMode.InMatch not found");
		}
	}

	private static bool IsMyTurn()
	{
		try
		{
			return _turnOrderIsMine != null && (bool)_turnOrderIsMine.GetValue(null, null);
		}
		catch
		{
			return false;
		}
	}

	private static void SetMyTurn(bool on)
	{
		if (_setTurnOrder != null)
		{
			_setTurnOrder(null, on);
		}
	}

	private static void PatchAll()
	{
		_harmony.Patch(AccessTools.PropertyGetter(typeof(MatchRules), "Announcement"), null, new HarmonyMethod(typeof(PvpRuleRework), "AnnouncementPostfix"));
		_harmony.Patch(AccessTools.Method(typeof(MatchRules), "NoteHostRules"), null, new HarmonyMethod(typeof(PvpRuleRework), "NoteHostRulesPostfix"));
		_harmony.Patch(AccessTools.Method(typeof(MatchRules), "Cycle"), new HarmonyMethod(typeof(PvpRuleRework), "CyclePrefix"));
		_harmony.Patch(AccessTools.Method(typeof(MatchRules), "ResetToDefaults"), null, new HarmonyMethod(typeof(PvpRuleRework), "ResetDefaultsPostfix"));
		_harmony.Patch(AccessTools.Method(typeof(Net), "CaptureResult"), new HarmonyMethod(typeof(PvpRuleRework), "CapturePrefix"));
		MethodInfo methodInfo = ((_turnOrderType == null) ? null : AccessTools.Method(_turnOrderType, "BeginMatch"));
		if (methodInfo != null)
		{
			_harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(PvpRuleRework), "BeginMatchPostfix"));
		}
		_harmony.Patch(_doCombatPhase, new HarmonyMethod(typeof(PvpRuleRework), "CombatPhasePrefix"));
		MethodInfo methodInfo2 = AccessTools.Method(typeof(TurnManager), "OpponentTurn");
		if (methodInfo2 != null)
		{
			_harmony.Patch(methodInfo2, new HarmonyMethod(typeof(PvpRuleRework), "OpponentTurnPrefix"));
		}
		_harmony.Patch(AccessTools.PropertyGetter(typeof(DeckStore), "Deck"), null, new HarmonyMethod(typeof(PvpRuleRework), "DeckPostfix"));
		_harmony.Patch(AccessTools.PropertyGetter(typeof(DeckStore), "IsValid"), new HarmonyMethod(typeof(PvpRuleRework), "IsValidPrefix"));
		_harmony.Patch(AccessTools.Method(typeof(DeckStore), "Save"), new HarmonyMethod(typeof(PvpRuleRework), "SavePrefix"));
		MethodInfo methodInfo3 = AccessTools.PropertyGetter(typeof(DeckStore), "MaxCards");
		if (methodInfo3 != null)
		{
			_harmony.Patch(methodInfo3, new HarmonyMethod(typeof(PvpRuleRework), "MaxCardsPrefix"));
		}
		Type type = AccessTools.TypeByName("InscryptionMP.NativeDeckBuilder");
		MethodInfo methodInfo4 = ((type == null) ? null : AccessTools.Method(type, "Open", new Type[2]
		{
			typeof(MonoBehaviour),
			typeof(bool)
		}));
		if (methodInfo4 != null)
		{
			_harmony.Patch(methodInfo4, new HarmonyMethod(typeof(PvpRuleRework), "BlockDeckEditorPrefix"));
		}
	}

	private void OnDestroy()
	{
		if (_harmony != null)
		{
			_harmony.UnpatchSelf();
		}
	}

	private static string ModeName(int m)
	{
		if (m != 1)
		{
			return "alternate";
		}
		return "random";
	}

	private static int DisplayedMode()
	{
		if (Net.Connected && !Net.IsHost)
		{
			return _hostMode;
		}
		return _mode;
	}

	private static int ModeIndex(Rules ignored)
	{
		return DisplayedMode();
	}

	private void EnsureDial()
	{
		try
		{
			FieldInfo fieldInfo = AccessTools.Field(typeof(RuleBook), "Dials");
			if (fieldInfo == null || !(fieldInfo.GetValue(null) is RuleBook.Dial[] array))
			{
				return;
			}
			RuleBook.Dial[] array2 = array;
			foreach (RuleBook.Dial dial in array2)
			{
				if (dial != null && dial.Key == "firstmode")
				{
					return;
				}
			}
			RuleBook.Dial dial2 = new RuleBook.Dial();
			dial2.Key = "firstmode";
			dial2.Label = "攻击顺序";
			dial2.Choices = new string[2] { "轮流先攻", "每轮随机先攻" };
			dial2.Note = "双方同时出牌，按铃锁定。双铃后依次攻击，轮流或随机决定先攻。";
			dial2.IndexOf = (Rules r) => ModeIndex(r);
			dial2.WithIndex = (Rules r, int num) => r;
			RuleBook.Dial value = dial2;
			Array array3 = Array.CreateInstance(typeof(RuleBook.Dial), array.Length + 1);
			Array.Copy(array, array3, array.Length);
			array3.SetValue(value, array.Length);
			fieldInfo.SetValue(null, array3);
			base.Logger.LogInfo("[rules+] added the host 'firstmode' dial to the existing rules screen");
		}
		catch (Exception ex)
		{
			base.Logger.LogWarning("[rules+] could not add firstmode dial: " + ex.Message);
		}
	}

	private static void AnnouncementPostfix(ref string __result)
	{
		if (__result != null)
		{
			__result = __result + ";firstmode=" + ModeName(_mode);
		}
	}

	private static void NoteHostRulesPostfix(string __0)
	{
		int num = 0;
		if (!string.IsNullOrEmpty(__0))
		{
			string[] array = __0.Split(new char[1] { ';' });
			foreach (string text in array)
			{
				int num2 = text.IndexOf('=');
				if (num2 > 0 && text.Substring(0, num2).Trim() == "firstmode")
				{
					num = ((text.Substring(num2 + 1).Trim() == "random") ? 1 : 0);
					break;
				}
			}
		}
		_hostMode = num;
		if (_inst != null)
		{
			_inst.Logger.LogInfo("[rules+] host first-mode: " + ModeName(num));
		}
	}

	private static bool CyclePrefix(string key, int delta, ref bool __result)
	{
		if (key != "firstmode")
		{
			return true;
		}
		try
		{
			if (!MatchRules.WeDecide)
			{
				__result = false;
				return false;
			}
			_mode = (_mode + ((delta >= 0) ? 1 : (-1)) + 2) % 2;
			if (_inst != null)
			{
				_inst._cfgMode.Value = ModeName(_mode);
			}
			MatchRules.SetCustom(on: true);
			MatchRules.Changed();
			if (_inst != null)
			{
				_inst.Logger.LogInfo("[rules+] host set first-mode to " + ModeName(_mode));
			}
			__result = true;
		}
		catch (Exception ex)
		{
			if (_inst != null)
			{
				_inst.Logger.LogWarning("[rules+] firstmode change failed: " + ex.Message);
			}
			__result = false;
		}
		return false;
	}

	private static void ResetDefaultsPostfix()
	{
		_mode = 0;
		if (_inst != null)
		{
			_inst._cfgMode.Value = ModeName(_mode);
		}
	}

	private static bool CapturePrefix(string line, ref bool __result)
	{
		if (string.IsNullOrEmpty(line) || !line.StartsWith("PVPRULE1 ", StringComparison.Ordinal))
		{
			return true;
		}
		try
		{
			string[] array = line.Split(new char[1] { ' ' });
			int result2;
			if (array.Length >= 4 && array[1] == "NEXT")
			{
				if (!int.TryParse(array[2], out var result) || (array[3] != "H" && array[3] != "G"))
				{
					__result = true;
					return false;
				}
				_nextFirstForRound = result;
				_nextFirstIsHost = ((array[3] == "H") ? 1 : 0);
				_ackPendingRound = result;
				if (_inst != null)
				{
					_inst.Logger.LogInfo("[rules+] host picked first for round " + result + ": " + ((array[3] == "H") ? "host" : "guest"));
				}
			}
			else if (array.Length >= 3 && array[1] == "ACK" && int.TryParse(array[2], out result2))
			{
				_receivedAckRound = result2;
			}
			__result = true;
			return false;
		}
		catch (Exception ex)
		{
			if (_inst != null)
			{
				_inst.Logger.LogWarning("[rules+] custom message failed: " + ex.Message);
			}
			__result = true;
			return false;
		}
	}

	private void SendNextFirst(int forRound, bool hostFirst)
	{
		_pendingNextMessage = "PVPRULE1 NEXT " + forRound + " " + (hostFirst ? "H" : "G");
		_pendingNextRound = forRound;
		_receivedAckRound = -1;
		_nextResendAt = Time.unscaledTime + 0.5f;
		try
		{
			Net.Send(_pendingNextMessage);
		}
		catch (Exception ex)
		{
			base.Logger.LogWarning("[rules+] could not send next-first: " + ex.Message);
		}
		base.Logger.LogInfo("[rules+] chose first for round " + forRound + ": " + (hostFirst ? "host" : "guest"));
	}

	private static void BeginMatchPostfix()
	{
		_activeMatch = true;
		_localIsFirst = IsMyTurn();
		_round = 1;
		_combatStage = 0;
		_inSettlement = false;
		_skipOpponentOnce = false;
		_liveMode = (Net.IsHost ? _mode : _hostMode);
		_nextFirstForRound = -1;
		_nextFirstIsHost = -1;
		_ackPendingRound = -1;
		_receivedAckRound = -1;
		_pendingNextMessage = null;
		_pendingNextRound = -1;
		if (_inst != null)
		{
			_inst.Logger.LogInfo("[rules+] round 1: local is " + (_localIsFirst ? "first" : "second") + ", mode=" + ModeName(_liveMode));
			Dual.Begin();
		}
	}

	private static IEnumerator Empty()
	{
		yield break;
	}

	private static bool CombatPhasePrefix(TurnManager __instance, bool playerIsAttacker, ref IEnumerator __result)
	{
		return Dual.Combat(__instance, playerIsAttacker, ref __result);
	}

	private static bool OpponentTurnPrefix(ref IEnumerator __result)
	{
		return Dual.Opponent(ref __result);
	}

	private static bool IsOver(TurnManager tm)
	{
		try
		{
			if (_lifeLossConditionsMet != null && (bool)_lifeLossConditionsMet.Invoke(tm, null))
			{
				return true;
			}
		}
		catch
		{
		}
		if (!tm.GameEnding)
		{
			return tm.GameEnded;
		}
		return true;
	}

	private static IEnumerator Settlement(TurnManager tm)
	{
		_inSettlement = true;
		bool localFirst = _localIsFirst;
		if (Net.IsHost)
		{
			_chosenNextHostFirst = ((_liveMode == 1) ? (Rng.Next(2) == 0) : (!localFirst));
			_inst.SendNextFirst(_round + 1, _chosenNextHostFirst);
		}
		if (localFirst)
		{
			yield return _doCombatPhase.Invoke(tm, new object[1] { true });
			if (!IsOver(tm))
			{
				yield return _doCombatPhase.Invoke(tm, new object[1] { false });
			}
		}
		else
		{
			yield return _doCombatPhase.Invoke(tm, new object[1] { false });
			if (!IsOver(tm))
			{
				yield return _doCombatPhase.Invoke(tm, new object[1] { true });
			}
		}
		if (!IsOver(tm))
		{
			int wantedRound = _round + 1;
			float started = Time.realtimeSinceStartup;
			while (!Net.IsHost && _nextFirstForRound != wantedRound && Net.Connected && Time.realtimeSinceStartup - started < 20f)
			{
				yield return null;
			}
			bool flag;
			if (Net.IsHost)
			{
				flag = _chosenNextHostFirst;
			}
			else if (_nextFirstForRound == wantedRound)
			{
				flag = _nextFirstIsHost != 1;
			}
			else
			{
				flag = !localFirst;
				if (_inst != null)
				{
					_inst.Logger.LogError("[rules+] no next-first choice from host; falling back to alternating");
				}
			}
			bool flag2 = flag != localFirst;
			SetMyTurn(flag);
			_skipOpponentOnce = flag2 && flag;
			_localIsFirst = flag;
			_round++;
			_combatStage = 0;
			if (_inst != null)
			{
				_inst.Logger.LogInfo("[rules+] round " + _round + " starts: " + (flag ? "we are first" : "peer is first") + " (" + ModeName(_liveMode) + ")" + (flag2 ? " [switched]" : ""));
			}
		}
		else
		{
			_combatStage = 0;
		}
		_inSettlement = false;
	}

	private static List<string> BuildFullDeck()
	{
		try
		{
			List<CardInfo> pool = DeckStore.Pool;
			if (pool == null || pool.Count == 0)
			{
				return null;
			}
			if (pool == _cachedPool && _cachedFullDeck != null)
			{
				return _cachedFullDeck;
			}
			HashSet<string> hashSet = new HashSet<string>();
			List<string> list = new List<string>();
			foreach (CardInfo item in pool)
			{
				if (!((UnityEngine.Object)(object)item == null) && !string.IsNullOrEmpty(((UnityEngine.Object)(object)item).name) && hashSet.Add(((UnityEngine.Object)(object)item).name))
				{
					list.Add(((UnityEngine.Object)(object)item).name);
				}
			}
			if (list.Count == 0)
			{
				return null;
			}
			_cachedPool = pool;
			_cachedFullDeck = list;
			if (_inst != null)
			{
				_inst.Logger.LogInfo("[rules+] full-act deck now has " + list.Count + " distinct cards from the current act pool");
			}
			return list;
		}
		catch (Exception ex)
		{
			if (_inst != null)
			{
				_inst.Logger.LogWarning("[rules+] pool build failed: " + ex.Message);
			}
			return null;
		}
	}

	private static void DeckPostfix(ref List<string> __result)
	{
		List<string> list = BuildFullDeck();
		if (list != null)
		{
			__result = new List<string>(list);
		}
	}

	private static bool IsValidPrefix(ref bool __result)
	{
		if (BuildFullDeck() == null)
		{
			return true;
		}
		__result = true;
		return false;
	}

	private static bool SavePrefix()
	{
		return false;
	}

	private static bool MaxCardsPrefix(ref int __result)
	{
		List<string> list = BuildFullDeck();
		if (list == null)
		{
			return true;
		}
		__result = list.Count;
		return false;
	}

	private static bool BlockDeckEditorPrefix()
	{
		try
		{
			Type type = AccessTools.TypeByName("InscryptionMP.Notice");
			MethodInfo methodInfo = ((type == null) ? null : AccessTools.Method(type, "Say", new Type[1] { typeof(string) }));
			if (methodInfo != null)
			{
				methodInfo.Invoke(null, new object[1] { "已取消编辑卡组：每章牌库固定为该章全部可用牌（每种 1 张）。" });
			}
		}
		catch
		{
		}
		if (_inst != null)
		{
			_inst.Logger.LogInfo("[rules+] deck editor blocked; the deck is the whole act pool");
		}
		return false;
	}

	private void Update()
	{
		EnsureDial();
		if (_activeMatch && !InMatchNow)
		{
			_activeMatch = false;
			_pendingNextMessage = null;
			_receivedAckRound = -1;
			_ackPendingRound = -1;
			_nextFirstForRound = -1;
		}
		try
		{
			int ackPendingRound = _ackPendingRound;
			if (ackPendingRound > 0 && Net.Connected)
			{
				_ackPendingRound = -1;
				Net.Send("PVPRULE1 ACK " + ackPendingRound);
			}
			if (Net.IsHost && _pendingNextMessage != null)
			{
				if (_pendingNextRound >= 0 && _receivedAckRound >= _pendingNextRound)
				{
					_pendingNextMessage = null;
				}
				else if (Net.Connected && Time.unscaledTime >= _nextResendAt)
				{
					_nextResendAt = Time.unscaledTime + 0.5f;
					Net.Send(_pendingNextMessage);
				}
			}
		}
		catch (Exception ex)
		{
			base.Logger.LogWarning("[rules+] network housekeeping failed: " + ex.Message);
		}
	}

	private void OnGUI()
	{
		Dual.Hud();
	}
}
