using System;
using System.Collections;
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
[assembly: AssemblyVersion("0.3.1.0")]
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
public static class Dual
{
	private sealed class Battle
	{
		public bool host;

		public bool first;

		public bool random;

		public bool locked;

		public bool replay;

		public bool inside;

		public volatile int round = 1;

		public volatile int peerBell;

		public volatile int peerBoard;

		public volatile int peerDone;

		public volatile string id;

		public volatile string offer;

		public volatile string ack;

		public volatile string go;

		public volatile int next = -1;

		public string status;

		public string Tag => id + " " + round;
	}

	private static volatile Battle b;

	private static volatile bool expedition;

	private static readonly System.Random rng = new System.Random();

	private static readonly MethodInfo attack = AccessTools.Method(typeof(TurnManager), "DoCombatPhase");

	private static readonly MethodInfo upkeep = AccessTools.Method(typeof(TurnManager), "DoUpkeepPhase");

	private static readonly MethodInfo over = AccessTools.Method(typeof(TurnManager), "LifeLossConditionsMet");

	private static readonly MethodInfo can = AccessTools.PropertySetter(typeof(TurnManager), "PlayerCanInitiateCombat");

	private static readonly MethodInfo side = AccessTools.PropertySetter(typeof(TurnManager), "IsPlayerTurn");

	private static bool installed;

	private static GUIStyle hud;

	private static bool replace;

	private static void Log(string s)
	{
		Debug.Log("[dual] " + s);
	}

	public static void ResetRoom()
	{
		Fix11.Reset();
		expedition = false;
		replace = false;
	}

	public static bool Control(string line)
	{
		Fix11.Preview(line);
		if (line == null || !line.StartsWith("D11 ", StringComparison.Ordinal))
		{
			return false;
		}
		string[] array = line.Split(new char[1] { ' ' }, StringSplitOptions.None);
		if (array.Length == 3 && array[1] == "MODE")
		{
			if (!Net.IsHost && (array[2] == "0" || array[2] == "1"))
			{
				expedition = array[2] == "1";
			}
			return true;
		}
		Battle battle = b;
		if (battle == null || array.Length < 3 || array[2].Length != 32)
		{
			return true;
		}
		if (array[1] == "OPEN" && !battle.host && battle.go == null)
		{
			battle.offer = array[2];
			return true;
		}
		if (battle.id != array[2])
		{
			return true;
		}
		if (array[1] == "ACK" && battle.host)
		{
			battle.ack = array[2];
		}
		if (array[1] == "GO" && !battle.host && battle.go == null && array.Length == 4)
		{
			battle.first = array[3] == "0";
			battle.go = array[2];
		}
		if (array.Length < 4 || !int.TryParse(array[3], out var result) || result != battle.round)
		{
			return true;
		}
		switch (array[1])
		{
		case "BELL":
			if (battle.peerBell == result)
			{
				return true;
			}
			battle.peerBell = result;
			return false;
		case "BOARD":
			battle.peerBoard = result;
			break;
		case "DONE":
			if (array.Length == 5 && (!(array[4] != "0") || !(array[4] != "1")))
			{
				if (!battle.host)
				{
					battle.next = ((array[4] == "1") ? 1 : 0);
				}
				battle.peerDone = result;
			}
			break;
		}
		return true;
	}

	public static void Begin()
	{
		if (!installed)
		{
			Harmony harmony = new Harmony("local.runpvp.dual031");
			harmony.Patch(AccessTools.Method(typeof(TurnManager), "PlayerTurn"), null, new HarmonyMethod(typeof(Dual), "Wrap"));
			harmony.Patch(AccessTools.Method(typeof(TurnManager), "OnCombatBellRang"), new HarmonyMethod(typeof(Dual), "AllowBell"));
			installed = true;
		}
		b = new Battle
		{
			host = Net.IsHost,
			first = PvpRuleRework._localIsFirst,
			random = (PvpRuleRework._liveMode == 1),
			id = (Net.IsHost ? Guid.NewGuid().ToString("N") : null),
			status = "等待双方进入战斗"
		};
		TurnOrder.IsMyTurn = true;
		Log("begin host=" + b.host);
	}

	public static bool CheckOpening()
	{
		if (!TurnOrder.IsMyTurn)
		{
			Log("FAIL simultaneous placement unavailable");
		}
		return b.first;
	}

	private static bool Live(Battle x)
	{
		if (x == b)
		{
			return VersusMode.InMatch;
		}
		return false;
	}

	private static bool Lost(TurnManager tm)
	{
		return (bool)over.Invoke(tm, null);
	}

	private static bool AllowBell(TurnManager __instance)
	{
		if (VersusMode.InMatch)
		{
			if (b != null && !b.locked && Net.Connected)
			{
				return __instance.PlayerCanInitiateCombat;
			}
			return false;
		}
		return true;
	}

	private static void Wrap(TurnManager __instance, ref IEnumerator __result)
	{
		if (VersusMode.InMatch && b != null)
		{
			__result = Play(b, __instance, __result);
		}
	}

	private static IEnumerator Play(Battle x, TurnManager tm, IEnumerator original)
	{
		if (x.round == 1)
		{
			float due = -1f;
			while (Live(x) && x.go == null)
			{
				if (x.host && x.ack == x.id)
				{
					Net.Send("D11 GO " + x.id + (x.first ? " 1" : " 0"));
					x.go = x.id;
					break;
				}
				if (Time.realtimeSinceStartup >= due && Net.Connected)
				{
					if (x.host)
					{
						Net.Send("D11 OPEN " + x.id);
					}
					else if (x.offer != null)
					{
						x.id = x.offer;
						Net.Send("D11 ACK " + x.id);
					}
					due = Time.realtimeSinceStartup + 0.5f;
				}
				yield return null;
			}
		}
		if (Live(x))
		{
			x.status = ((x.round == 1) ? "准备布置" : "同步摸牌");
			side.Invoke(tm, new object[1] { false });
			yield return (IEnumerator)upkeep.Invoke(tm, new object[1] { false });
			if (Live(x))
			{
				x.status = null;
				Log("play " + x.Tag + " first=" + x.first);
				yield return original;
			}
		}
	}

	public static void Ring(string unused)
	{
		Battle battle = b;
		if (battle != null && Live(battle) && !battle.locked)
		{
			battle.locked = true;
			PlayerHand instance = Singleton<PlayerHand>.Instance;
			if (instance != null)
			{
				instance.PlayingLocked = true;
			}
			Net.Send("D11 BELL " + battle.Tag);
			Log("locked " + battle.Tag);
		}
	}

	public static bool ReadPlay(out string msg)
	{
		while (Net.TryDequeue(out msg))
		{
			if (!(msg == "END"))
			{
				if (!msg.StartsWith("D11 ", StringComparison.Ordinal))
				{
					return true;
				}
				if (b != null && msg == "D11 BELL " + b.Tag)
				{
					msg = "END";
					return true;
				}
			}
		}
		msg = null;
		return false;
	}

	public static bool Combat(TurnManager tm, bool player, ref IEnumerator result)
	{
		if (!VersusMode.InMatch || b == null || b.inside)
		{
			return true;
		}
		result = Settle(b, tm);
		return false;
	}

	private static IEnumerator Settle(Battle x, TurnManager tm)
	{
		can.Invoke(tm, new object[1] { false });
		x.status = "已锁定 · 等待对方按铃";
		while (Live(x) && (!x.locked || x.peerBell != x.round))
		{
			yield return null;
		}
		if (!Live(x))
		{
			yield break;
		}
		x.status = "双方已按铃 · 翻开对方布置";
		side.Invoke(tm, new object[1] { false });
		x.replay = true;
		try
		{
			yield return tm.Opponent.QueueNewCards(doTween: false, changeView: false);
		}
		finally
		{
			x.replay = false;
		}
		if (!Live(x))
		{
			yield break;
		}
		Net.Send("D11 BOARD " + x.Tag);
		while (Live(x) && x.peerBoard != x.round)
		{
			yield return null;
		}
		if (!Live(x))
		{
			yield break;
		}
		Log("settle " + x.Tag + " first=" + x.first);
		for (int k = 0; k < 2; k++)
		{
			if (!Live(x))
			{
				break;
			}
			if (Lost(tm))
			{
				break;
			}
			bool flag = ((k == 0) ? x.first : (!x.first));
			x.status = (flag ? "伤害结算 · 我方攻击" : "伤害结算 · 对方攻击");
			side.Invoke(tm, new object[1] { flag });
			x.inside = true;
			try
			{
				yield return (IEnumerator)attack.Invoke(tm, new object[1] { flag });
			}
			finally
			{
				x.inside = false;
			}
		}
		side.Invoke(tm, new object[1] { true });
		x.status = "回合结束";
	}

	public static bool Opponent(ref IEnumerator result)
	{
		if (!VersusMode.InMatch || b == null)
		{
			return true;
		}
		result = Finish(b, Singleton<TurnManager>.Instance);
		return false;
	}

	private static IEnumerator Finish(Battle x, TurnManager tm)
	{
		side.Invoke(tm, new object[1] { false });
		yield return Singleton<GlobalTriggerHandler>.Instance.TriggerCardsOnBoard(Trigger.TurnEnd, true, false);
		if (Live(x) && !Lost(tm))
		{
			x.status = "结算完成 · 等待双方摸牌";
			bool next = (x.random ? (rng.Next(2) == 1) : (!x.first));
			Net.Send("D11 DONE " + x.Tag + (next ? " 1" : " 0"));
			while (Live(x) && x.peerDone != x.round)
			{
				yield return null;
			}
			if (Live(x))
			{
				Log("finished " + x.Tag);
				x.first = (x.host ? next : (x.next == 0));
				x.round++;
				x.locked = false;
				TurnOrder.IsMyTurn = true;
			}
		}
	}

	public static void Hud()
	{
		Battle battle = b;
		if (battle != null && Live(battle) && Event.current.type == EventType.Repaint)
		{
			Trail.Status(battle.status ?? (battle.locked ? "已锁定 · 等待对方按铃" : ((battle.peerBell == battle.round) ? "对方已按铃 · 请完成布置" : "同时布置 · 按铃锁定")), battle.first, battle.round);
		}
	}

	public static bool Seat(Rect r, string text, bool ready, bool clickable)
	{
		NativeInk.Label(r, expedition ? "远征" : text, RunTable.lbSmall);
		return false;
	}

	private static Rect R(float x, float y, float w, float h = 60f)
	{
		return NativeInk.RoomRect(x, y, w, h, 1f);
	}

	private static void Center(float y, string text)
	{
		NativeInk.Label(R(200f, y, 1200f, 48f), text, RunTable.lbSmall);
	}

	private static bool Tab(float x, float y, float width, string text, bool chosen, bool enabled)
	{
		return NativeInk.Act(R(x, y, width), text, chosen, enabled);
	}

	public static bool Action(float x, float y, float width, string text, bool enabled)
	{
		return RunTable.LobbyWaxButton(R(x, y, width), text, enabled);
	}

	private static void Select(bool run)
	{
		if (run != expedition)
		{
			Lobby.SetReady(ready: false);
			expedition = run;
			replace = false;
			Net.Send("D11 MODE " + (run ? "1" : "0"));
			Fix11.Publish();
		}
	}

	public static void Room(float scale)
	{
		bool flag = Net.Connected && Net.PeerVerified && Net.PeerProtocol == 12 && string.IsNullOrEmpty(Net.HandshakeError);
		bool flag2 = flag && Net.IsHost && string.IsNullOrEmpty(RunTable.pending) && !VersusMode.PendingStart;
		if (expedition && Lobby.MyReady)
		{
			Lobby.SetReady(ready: false);
		}
		if (Tab(220f, 395f, 550f, "普通模式  ·  单局对战", !expedition, flag2))
		{
			Select(run: false);
		}
		if (Tab(830f, 395f, 550f, "远征模式  ·  地图冒险", expedition, flag2))
		{
			Select(run: true);
		}
		Center(474f, (!flag) ? (Net.HandshakeError ?? "等待对手加入并确认版本") : (expedition ? "第一章  ·  基础卡组出发，战后继续探索，蜡烛耗尽结束" : "双方准备后开始一场对战，胜负判定后返回房间"));
		if (!expedition)
		{
			for (int i = 1; i <= 3; i++)
			{
				MatchAct matchAct = (MatchAct)i;
				if (Tab(235 + 220 * (i - 1), 560f, 200f, (new string[3] { "第一章", "第二章", "第三章" })[i - 1], ActInfo.Selected == matchAct, flag))
				{
					Lobby.ChooseAct(matchAct);
				}
			}
			if (Action(995f, 560f, 322f, "房间规则", enabled: true))
			{
				RunTable.lobbyStage = RunTable.LobbyStage.Rules;
			}
			Center(660f, flag ? (Lobby.Blocker ?? "同时出牌 · 双方按铃后结算") : "双方均需 1.1");
			if (Action(495f, 750f, 610f, Lobby.MyReady ? "取消普通模式准备" : ("准备普通对战  " + Lobby.ReadyCount + "/2"), flag && (Lobby.MyReady || Lobby.CanReady)))
			{
				Lobby.ToggleReady();
			}
		}
		else if (flag2)
		{
			if (Tab(455f, 555f, 220f, "短途", RunSession.PreferredLayers == 3 && RunSession.PreferredCandles == 1, enabled: true))
			{
				RunSession.PreferredCandles = 1;
				RunSession.PreferredLayers = 3;
			}
			if (Tab(690f, 555f, 220f, "标准", RunSession.PreferredLayers == 5 && RunSession.PreferredCandles == 3, enabled: true))
			{
				RunSession.PreferredCandles = 3;
				RunSession.PreferredLayers = 5;
			}
			if (Tab(925f, 555f, 220f, "长途", RunSession.PreferredLayers == 8 && RunSession.PreferredCandles == 3, enabled: true))
			{
				RunSession.PreferredCandles = 3;
				RunSession.PreferredLayers = 8;
			}
			Center(642f, RunSession.PreferredCandles + " 根蜡烛  ·  每场前 " + RunSession.PreferredLayers + " 层事件");
			if (Fix11.Panel(550f, 743f, 500f, "开始远征", enabled: true))
			{
				RunTable.StartRun(RunTable.ui, resume: false);
			}
		}
		else
		{
			Center(620f, Fix11.Guest((!string.IsNullOrEmpty(RunTable.pending)) ? "等待对方确认…" : (string.IsNullOrEmpty(RunTable.remote) ? Trail.WaitingForRun() : RunTable.remote)));
		}
		Center(845f, (!string.IsNullOrEmpty(RunTable.warning) && expedition) ? RunTable.warning : ((flag && !Net.IsHost) ? "模式由房主选择" : "1.1  ·  同时布置"));
	}

	public static bool GuestSeat(Rect P_0, string P_1, bool P_2, bool P_3)
	{
		if (!Net.Connected && Net.IsHost)
		{
			return false;
		}
		return Seat(P_0, P_1, P_2, P_3);
	}
}
