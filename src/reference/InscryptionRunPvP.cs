using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using DiskCardGame;
using GBC;
using HarmonyLib;
using Microsoft.CodeAnalysis;
using Steamworks;
using UnityEngine;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: Debuggable(DebuggableAttribute.DebuggingModes.IgnoreSymbolStoreSequencePoints)]
[assembly: TargetFramework(".NETFramework,Version=v4.7.2", FrameworkDisplayName = ".NET Framework 4.7.2")]
[assembly: AssemblyCompany("InscryptionRunPvP")]
[assembly: AssemblyConfiguration("Release")]
[assembly: AssemblyFileVersion("0.1.2.0")]
[assembly: AssemblyInformationalVersion("0.1.2")]
[assembly: AssemblyProduct("InscryptionRunPvP")]
[assembly: AssemblyTitle("InscryptionRunPvP")]
[assembly: AssemblyMetadata("AI_Assisted_Creation", "This assembly was partially or fully created with the assistance of Generative AI (e.g., Code Suggestions, Refactoring, Documentation Generation).")]
[assembly: AssemblyMetadata("AI_Model_Vendor", "Anthropic")]
[assembly: AssemblyMetadata("AI_Model", "Claude Opus 5, Claude Opus 5.5")]
[assembly: AssemblyVersion("0.1.2.0")]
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
namespace InscryptionMP
{
	public static class ActInfo
	{
		public static MatchAct Selected { get; set; } = MatchAct.Act1;

		public static MatchAct Current { get; set; } = MatchAct.Act1;

		public static string SceneFor(MatchAct act)
		{
			return act switch
			{
				MatchAct.Act2 => "GBC_CardBattle",
				MatchAct.Act3 => "Part3_Cabin",
				_ => "Part1_Cabin",
			};
		}

		public static bool AcceptsTemple(MatchAct act, CardTemple temple)
		{
			return act switch
			{
				MatchAct.Act2 => true,
				MatchAct.Act3 => temple == CardTemple.Tech,
				_ => temple == CardTemple.Nature,
			};
		}

		public static bool UsesPixelArt(MatchAct act)
		{
			return act == MatchAct.Act2;
		}

		public static bool HasFlowManager(MatchAct act)
		{
			return act != MatchAct.Act2;
		}

		public static PixelBoardSpriteSetter.BoardTheme ThemeForTemple(CardTemple temple)
		{
			return temple switch
			{
				CardTemple.Tech => PixelBoardSpriteSetter.BoardTheme.Tech,
				CardTemple.Undead => PixelBoardSpriteSetter.BoardTheme.Undead,
				CardTemple.Wizard => PixelBoardSpriteSetter.BoardTheme.Wizard,
				_ => PixelBoardSpriteSetter.BoardTheme.Nature,
			};
		}

		public static bool GrantsEnergy(MatchAct act)
		{
			return act != MatchAct.Act1;
		}

		public static bool GrantsGems(MatchAct act)
		{
			return act == MatchAct.Act2;
		}

		public static CardMetaCategory[] OfferedCategories(MatchAct act)
		{
			return act switch
			{
				MatchAct.Act2 => new CardMetaCategory[2]
				{
					CardMetaCategory.GBCPlayable,
					CardMetaCategory.GBCPack
				},
				MatchAct.Act3 => new CardMetaCategory[2]
				{
					CardMetaCategory.Part3Random,
					CardMetaCategory.Rare
				},
				_ => new CardMetaCategory[2]
				{
					CardMetaCategory.ChoiceNode,
					CardMetaCategory.Rare
				},
			};
		}

		public static string[] AlwaysOffered(MatchAct act)
		{
			return act switch
			{
				MatchAct.Act2 => new string[1] { "Squirrel" },
				MatchAct.Act3 => new string[1] { "EmptyVessel" },
				_ => new string[1] { "Squirrel" },
			};
		}

		public static string Name(MatchAct act)
		{
			return act switch
			{
				MatchAct.Act2 => "Act 2",
				MatchAct.Act3 => "Act 3",
				_ => "Act 1",
			};
		}

		public static string UiName(MatchAct act)
		{
			return act switch
			{
				MatchAct.Act2 => "第二章",
				MatchAct.Act3 => "第三章",
				_ => "第一章",
			};
		}

		public static string DeckSuffix(MatchAct act)
		{
			int num = (int)act;
			return "-act" + num;
		}
	}
	internal static class Autopilot
	{
		private static bool _scalesMoved;

		private static float _stallSince = -1f;

		private static float _stallChirp;

		public static bool Active { get; private set; }

		public static string Mode { get; private set; }

		public static string Address { get; private set; } = "127.0.0.1";

		public static int Port { get; private set; } = 27333;

		public static MatchAct Act { get; private set; } = MatchAct.Act1;

		public static string Draw { get; private set; }

		public static string RulesPayload { get; private set; }

		public static string Expect { get; private set; }

		public static float ReadyDelay { get; private set; }

		public static bool ShowPanel { get; private set; }

		public static string Leave { get; private set; }

		public static string[] Deck { get; private set; }

		public static int MaxTurns { get; private set; } = 8;

		public static int PauseTurn { get; private set; }

		public static bool QuitWhenDone { get; private set; }

		public static string Hold { get; private set; }

		private static string Env(string name)
		{
			try
			{
				string environmentVariable = Environment.GetEnvironmentVariable(name);
				return string.IsNullOrEmpty(environmentVariable) ? null : environmentVariable.Trim();
			}
			catch
			{
				return null;
			}
		}

		public static void Boot(MonoBehaviour plugin)
		{
			Mode = Env("INSCRYPTIONMP_AUTOPILOT");
			if (Mode != "host" && Mode != "join")
			{
				if (Mode != null)
				{
					InscryptionMP.Trace.Warn("[auto] unknown mode '" + Mode + "' - autopilot stays off");
				}
				return;
			}
			Active = true;
			Address = Env("INSCRYPTIONMP_AUTOPILOT_ADDR") ?? Address;
			if (int.TryParse(Env("INSCRYPTIONMP_AUTOPILOT_PORT") ?? "", out var result) && result > 0 && result < 65536)
			{
				Port = result;
			}
			if (int.TryParse(Env("INSCRYPTIONMP_AUTOPILOT_ACT") ?? "", out result) && result >= 1 && result <= 3)
			{
				Act = (MatchAct)result;
			}
			if (int.TryParse(Env("INSCRYPTIONMP_AUTOPILOT_TURNS") ?? "", out result) && result > 0)
			{
				MaxTurns = result;
			}
			if (int.TryParse(Env("INSCRYPTIONMP_AUTOPILOT_PAUSE_TURN") ?? "", out result) && result > 0)
			{
				PauseTurn = result;
			}
			Draw = Env("INSCRYPTIONMP_AUTOPILOT_DRAW");
			Hold = Env("INSCRYPTIONMP_AUTOPILOT_HOLD");
			RulesPayload = Env("INSCRYPTIONMP_AUTOPILOT_RULES");
			if (float.TryParse(Env("INSCRYPTIONMP_AUTOPILOT_READY_DELAY") ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && result2 > 0f)
			{
				ReadyDelay = result2;
			}
			Expect = Env("INSCRYPTIONMP_AUTOPILOT_EXPECT");
			QuitWhenDone = Env("INSCRYPTIONMP_AUTOPILOT_QUIT") == "1";
			ShowPanel = Env("INSCRYPTIONMP_AUTOPILOT_SHOW_PANEL") == "1";
			Leave = Env("INSCRYPTIONMP_AUTOPILOT_LEAVE");
			string text = Env("INSCRYPTIONMP_AUTOPILOT_DECK");
			if (text != null)
			{
				Deck = text.Split(new char[1] { ',' });
			}
			InscryptionMP.Trace.Info($"[auto] autopilot on: {Mode} {Address}:{Port}, {ActInfo.Name(Act)}, " + string.Format("draw={0}, turns={1}, quit={2}", Draw ?? "(unset)", MaxTurns, QuitWhenDone));
			InscryptionMP.Background.ForceOn();
			plugin.StartCoroutine(Run(plugin));
		}

		private static void Report(bool ok, string what)
		{
			if (ok)
			{
				InscryptionMP.Trace.Info("[auto] PASS " + what);
			}
			else
			{
				InscryptionMP.Trace.Error("[auto] FAIL " + what);
			}
		}

		private static IEnumerator Run(MonoBehaviour plugin)
		{
			yield return WaitForCards();
			DumpCardNames();
			ActInfo.Selected = Act;
			if (Deck != null)
			{
				InstallDeck();
			}
			CheckPool();
			if (Hold == "menu")
			{
				InscryptionMP.Trace.Info("[auto] holding on the panel with no opponent");
				MpMenu.OpenFromMenuCard();
				InscryptionMP.Trace.Info("[auto] ==== RUN OK: holding ====");
				while (true)
				{
					yield return new WaitForSeconds(5f);
				}
			}
			if (Mode == "host")
			{
				string text = RulesPayload;
				if (Draw != null)
				{
					text = ((text == null) ? "" : (text + ";")) + "custom=1;draw=" + Draw;
				}
				if (text != null)
				{
					MatchRules.Adopt(text);
				}
				Net.Host(Port);
			}
			else
			{
				Net.Join(Address, Port);
			}
			yield return WaitUntil(() => Net.Connected, 90f, "connect to the peer");
			if (!Net.Connected)
			{
				Finish(ok: false, "no connection");
				yield break;
			}
			Report(ok: true, "connected");
			Lobby.ChooseAct(Act);
			if (ShowPanel)
			{
				MpMenu.OpenFromMenuCard();
			}
			yield return WaitUntil(() => Lobby.CanReady, 60f, "the lobby to be startable");
			if (!Lobby.CanReady)
			{
				InscryptionMP.Trace.Error("[auto] lobby blocked: " + (Lobby.Blocker ?? "(no reason given)"));
				Finish(ok: false, "lobby never became startable");
				yield break;
			}
			InscryptionMP.Trace.Info("[auto] rules in effect: " + MatchRules.Effective.Encode());
			if (Hold != null)
			{
				yield return HoldStill(plugin);
				yield break;
			}
			yield return Commit(plugin);
			yield return WaitUntil(() => VersusMode.InMatch, 180f, "the match to start");
			if (!VersusMode.InMatch)
			{
				Finish(ok: false, "match never started");
				yield break;
			}
			Report(ok: true, "match started on " + ActInfo.Name(ActInfo.Current) + " with rules " + MatchRules.Live.Encode());
			InscryptionMP.Trace.Info($"[auto] at match start: game turn {Singleton<TurnManager>.Instance?.TurnNumber}, " + $"setup={Singleton<TurnManager>.Instance?.IsSetupPhase}");
			CheckRules();
			yield return PlayMatch(plugin);
			CheckTalking();
			yield return CheckLeaving();
			Finish(ok: true, "run complete");
		}

		private static IEnumerator HoldStill(MonoBehaviour plugin)
		{
			if (Hold == "deck" || Hold == "reorder")
			{
				InscryptionMP.Trace.Info("[auto] holding on the deck table");
				MpMenu.OpenDeckTable();
				yield return WaitUntil(() => NativeDeckBuilder.IsOpen, 120f, "the card table");
				yield return new WaitForSeconds(1.5f);
				NativeDeckBuilder.ToggleMode();
				yield return new WaitForSeconds(1.5f);
				NativeDeckBuilder.SelectAt(2);
				InscryptionMP.Trace.Info("[auto] deck table: card 3 selected");
				if (Hold == "reorder")
				{
					yield return CheckReordering();
				}
			}
			else if (Hold == "rules")
			{
				InscryptionMP.Trace.Info("[auto] holding on the rules screen");
				MpMenu.OpenRules();
			}
			else if (Hold == "chat")
			{
				InscryptionMP.Trace.Info("[auto] holding with the chat box open and focused");
				MpMenu.OpenChat();
			}
			else
			{
				InscryptionMP.Trace.Info("[auto] holding on the lobby panel");
				MpMenu.OpenFromMenuCard();
			}
			InscryptionMP.Trace.Info("[auto] ==== RUN OK: holding ====");
			while (true)
			{
				yield return new WaitForSeconds(5f);
			}
		}

		private static IEnumerator CheckReordering()
		{
			string card = NativeDeckBuilder.SelectedCardName;
			Report(NativeDeckBuilder.SelectedEntry == 2, "'" + card + "' starts third");
			NativeDeckBuilder.MoveSelected(-1);
			yield return new WaitForSeconds(0.4f);
			Report(NativeDeckBuilder.SelectedEntry == 1 && NativeDeckBuilder.SelectedCardName == card, "'" + card + "' moved earlier and stayed chosen");
			InscryptionMP.Trace.Info("[auto] deck now: " + string.Join(", ", DeckStore.Deck.ToArray()));
			NativeDeckBuilder.MoveSelected(-1);
			yield return new WaitForSeconds(0.4f);
			Report(NativeDeckBuilder.SelectedEntry == 0, "'" + card + "' is now first");
			NativeDeckBuilder.MoveSelected(-1);
			yield return new WaitForSeconds(0.4f);
			Report(NativeDeckBuilder.SelectedEntry == 0, "the first card cannot move earlier");
			Report(!NativeDeckBuilder.CanMoveSelected(-1), "and the button says so");
			NativeDeckBuilder.MoveSelected(1);
			yield return new WaitForSeconds(0.4f);
			Report(NativeDeckBuilder.SelectedEntry == 1, "'" + card + "' moved back to second");
			InscryptionMP.Trace.Info("[auto] deck now: " + string.Join(", ", DeckStore.Deck.ToArray()));
			NativeDeckBuilder.SelectAt(DeckStore.Deck.Count - 1);
			yield return new WaitForSeconds(0.4f);
			Report(!NativeDeckBuilder.CanMoveSelected(1), "the last card cannot move later");
			DeckStore.Load();
			InscryptionMP.Trace.Info("[auto] deck on disk: " + string.Join(", ", DeckStore.Deck.ToArray()));
			Report(DeckStore.Deck.Count > 0 && DeckStore.BaseName(DeckStore.Deck[1]) == card, "the new order was saved");
		}

		private static IEnumerator Commit(MonoBehaviour plugin)
		{
			if (ReadyDelay > 0f)
			{
				InscryptionMP.Trace.Info($"[auto] sitting in the lobby for {ReadyDelay}s before committing");
				yield return new WaitForSeconds(ReadyDelay);
			}
			float deadline = Time.realtimeSinceStartup + 120f;
			while (!VersusMode.InMatch && !VersusMode.PendingStart && Time.realtimeSinceStartup < deadline)
			{
				if (Lobby.Negotiating)
				{
					if (!Lobby.MyReady && Lobby.CanReady)
					{
						Lobby.ToggleReady();
					}
				}
				else if (Lobby.CanReady)
				{
					InscryptionMP.Trace.Info("[auto] peer can't vote - starting the old way");
					VersusMode.StartAnywhere(plugin);
				}
				yield return new WaitForSeconds(1f);
			}
		}

		private static void Finish(bool ok, string why)
		{
			InscryptionMP.Trace.Info("[auto] ==== RUN " + (ok ? "OK" : "FAILED") + ": " + why + " ====");
			if (QuitWhenDone)
			{
				InscryptionMP.Trace.Info("[auto] quitting");
				Application.Quit();
			}
		}

		private static IEnumerator WaitForCards()
		{
			float deadline = Time.realtimeSinceStartup + 120f;
			while (Time.realtimeSinceStartup < deadline)
			{
				List<CardInfo> allData = ScriptableObjectLoader<CardInfo>.AllData;
				if (allData != null && allData.Count > 0)
				{
					InscryptionMP.Trace.Info($"[auto] card database ready ({allData.Count} cards)");
					yield return new WaitForSeconds(2f);
					yield break;
				}
				yield return new WaitForSeconds(0.5f);
			}
			InscryptionMP.Trace.Error("[auto] card database never loaded");
		}

		private static void DumpCardNames()
		{
			List<CardInfo> allData = ScriptableObjectLoader<CardInfo>.AllData;
			if (allData == null)
			{
				return;
			}
			List<string> list = new List<string>();
			foreach (CardInfo item in allData)
			{
				if ((UnityEngine.Object)(object)item != null)
				{
					list.Add(((UnityEngine.Object)(object)item).name);
				}
			}
			list.Sort(StringComparer.OrdinalIgnoreCase);
			for (int i = 0; i < list.Count; i += 25)
			{
				InscryptionMP.Trace.Info($"[auto] cards {i}: " + string.Join(", ", list.GetRange(i, Math.Min(25, list.Count - i)).ToArray()));
			}
		}

		private static void CheckRules()
		{
			Rules live = MatchRules.Live;
			if (Expect != null)
			{
				Rules other = Rules.Decode(Expect);
				bool num = live.SameAs(other);
				Report(num, num ? "the match locked the rules that were asked for" : ("rules are " + live.Encode() + ", wanted " + other.Encode()));
			}
			bool flag = (Net.IsHost ? (!live.GuestFirst) : live.GuestFirst);
			Report(Dual.CheckOpening() == flag, $"simultaneous placement and correct attack priority (local first={Dual.CheckOpening()}, expected={flag})");
		}

		private static IEnumerator CheckLeaving()
		{
			if (!(Leave != "game"))
			{
				if (!VersusMode.InMatch)
				{
					InscryptionMP.Trace.Info("[auto] match already over - nothing to walk out of");
					yield break;
				}
				InscryptionMP.Trace.Info("[auto] leaving the way the pause menu does");
				MenuController.ReturnToStartScreen();
				yield return new WaitForSeconds(2.5f);
				Report(!VersusMode.InMatch, "the match ended when the game left the battle");
			}
		}

		private static void CheckTalking()
		{
			int num = 0;
			foreach (InscryptionMP.Chat.Line item in InscryptionMP.Chat.All)
			{
				if (!item.Mine && !item.System)
				{
					num++;
				}
			}
			Report(num > 0, $"heard {num} line(s) from the opponent");
		}

		private static void CheckPool()
		{
			List<CardInfo> pool = DeckStore.Pool;
			InscryptionMP.Trace.Info($"[auto] {ActInfo.Name(Act)} pool holds {pool.Count} cards");
			InscryptionMP.PixelArtCheck.AuditPool();
			string[] array = ActInfo.AlwaysOffered(Act);
			foreach (string name in array)
			{
				if (pool.Exists((CardInfo c) => (UnityEngine.Object)(object)c != null && ((UnityEngine.Object)(object)c).name == name))
				{
					Report(ok: true, "'" + name + "' is offered in the " + ActInfo.Name(Act) + " pool");
				}
				else
				{
					Report(ok: false, "'" + name + "' is missing from the " + ActInfo.Name(Act) + " pool");
				}
			}
		}

		private static void InstallDeck()
		{
			DeckStore.BackUpOnce();
			if (Deck.Length == 1 && Deck[0].Trim() == "@pool")
			{
				List<string> list = new List<string>();
				foreach (CardInfo item in DeckStore.Pool)
				{
					if (list.Count >= 10)
					{
						break;
					}
					list.Add(((UnityEngine.Object)(object)item).name);
				}
				DeckStore.Deck.Clear();
				DeckStore.Deck.AddRange(list);
				Match.Reset();
				DeckStore.Save();
				InscryptionMP.Trace.Info("[auto] deck taken from the " + ActInfo.Name(Act) + " pool: " + string.Join(", ", list.ToArray()));
				return;
			}
			List<string> list2 = new List<string>();
			string[] deck = Deck;
			for (int i = 0; i < deck.Length; i++)
			{
				string text = deck[i].Trim();
				if (text.Length != 0)
				{
					CardInfo cardInfo = Cards.ByName(DeckStore.BaseName(text));
					if ((UnityEngine.Object)(object)cardInfo == null)
					{
						Report(ok: false, "deck asks for '" + text + "', which is not a card");
					}
					else if (!DeckStore.CanUseInDeck(cardInfo, Act))
					{
						Report(ok: false, "'" + text + "' is not usable in " + ActInfo.Name(Act));
					}
					else
					{
						list2.Add(text);
					}
				}
			}
			DeckStore.Deck.Clear();
			DeckStore.Deck.AddRange(list2);
			Match.Reset();
			DeckStore.Save();
			InscryptionMP.Trace.Info("[auto] deck installed for " + ActInfo.Name(Act) + ": " + string.Join(", ", list2.ToArray()));
		}

		private static IEnumerator WaitUntil(Func<bool> done, float seconds, string what)
		{
			float deadline = Time.realtimeSinceStartup + seconds;
			float chirp = 0f;
			while (!done() && Time.realtimeSinceStartup < deadline)
			{
				if (Time.realtimeSinceStartup > chirp)
				{
					chirp = Time.realtimeSinceStartup + 5f;
					InscryptionMP.Trace.Info("[auto] waiting for " + what + "... " + $"(connected={Net.Connected}, ready={Lobby.ReadyCount}/2, " + $"match={VersusMode.InMatch}, pending={VersusMode.PendingStart})");
				}
				yield return new WaitForSeconds(0.25f);
			}
			if (!done())
			{
				InscryptionMP.Trace.Error("[auto] timed out waiting for " + what);
			}
		}

		private static IEnumerator PlayMatch(MonoBehaviour plugin)
		{
			int taken = 0;
			_scalesMoved = false;
			while (VersusMode.InMatch && taken < MaxTurns)
			{
				WatchScales();
				TurnManager instance = Singleton<TurnManager>.Instance;
				PlayerHand instance2 = Singleton<PlayerHand>.Instance;
				if (instance == null || instance2 == null || !instance.IsPlayerMainPhase || instance2.PlayingLocked || !TurnOrder.IsMyTurn)
				{
					ReportStall(instance, instance2);
					yield return new WaitForSeconds(0.25f);
					continue;
				}
				_stallSince = -1f;
				yield return new WaitForSeconds(0.6f);
				if (!VersusMode.InMatch)
				{
					break;
				}
				taken++;
				InscryptionMP.Trace.Info($"[auto] turn {taken} (game turn {Singleton<TurnManager>.Instance.TurnNumber}): " + "hand is " + HandNames() + ", " + Scales());
				if (taken == 1)
				{
					if (Singleton<TurnManager>.Instance.TurnNumber == 1)
					{
						int count = Singleton<PlayerHand>.Instance.CardsInHand.Count;
						int startingHand = MatchRules.Live.StartingHand;
						Report(count == startingHand, $"opening hand is {count}, rule says {startingHand}");
					}
					InscryptionMP.Chat.Say("turn 1 from " + (Net.IsHost ? "the host" : "the guest"));
					InscryptionMP.Chat.Emote(0);
				}
				yield return PlayWhatWeCan();
				if (!VersusMode.InMatch)
				{
					break;
				}
				if (taken == PauseTurn)
				{
					InscryptionMP.Trace.Info($"[auto] turn {taken}: parked - waiting for END TURN to be pressed");
					yield return WaitUntil(() => !TurnOrder.IsMyTurn || !VersusMode.InMatch, 600f, "someone to press END TURN");
					Report(!TurnOrder.IsMyTurn || !VersusMode.InMatch, "END TURN passed the turn");
					if (!TurnOrder.IsMyTurn)
					{
						continue;
					}
				}
				InscryptionMP.Trace.Info($"[auto] turn {taken}: ringing the bell");
				Singleton<TurnManager>.Instance.OnCombatBellRang();
				yield return WaitUntil(() => !TurnOrder.IsMyTurn || !VersusMode.InMatch, 120f, "the turn to pass to the peer");
			}
			InscryptionMP.Trace.Info(string.Format("[auto] played {0} turn(s); match {1}", taken, VersusMode.InMatch ? "still running" : "over") + ((VersusMode.LastResult == null) ? "" : (" - " + VersusMode.LastResult)));
			if (_scalesMoved)
			{
				Report(ok: true, "combat reached the scales");
			}
			else if (VersusMode.LastResult != null)
			{
				InscryptionMP.Trace.Info("[auto] match ended before any damage - combat check skipped");
			}
			else
			{
				Report(ok: false, "combat reached the scales");
			}
			Report(InscryptionMP.ScaleSync.Corrections == 0, $"the two scales never disagreed ({InscryptionMP.ScaleSync.Corrections} correction(s))");
		}

		private static void ReportStall(TurnManager tm, PlayerHand hand)
		{
			if (!TurnOrder.IsMyTurn || tm == null)
			{
				_stallSince = -1f;
				return;
			}
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (_stallSince < 0f)
			{
				_stallSince = realtimeSinceStartup;
				_stallChirp = realtimeSinceStartup + 15f;
			}
			else if (!(realtimeSinceStartup < _stallChirp))
			{
				_stallChirp = realtimeSinceStartup + 10f;
				GlobalTriggerHandler instance = Singleton<GlobalTriggerHandler>.Instance;
				ViewManager instance2 = Singleton<ViewManager>.Instance;
				InscryptionMP.Trace.Warn($"[auto] stalled {realtimeSinceStartup - _stallSince:0}s on our turn: game turn {tm.TurnNumber}, " + $"playerTurn={tm.IsPlayerTurn}, phase={tm.PlayerPhase}, setup={tm.IsSetupPhase}, " + $"ending={tm.GameEnding}, upkeep={tm.IsPlayerUpkeep}, " + $"stack={((instance != null) ? instance.StackSize : (-1))}, " + $"handLocked={hand != null && hand.PlayingLocked}, " + "view=" + ((instance2 != null) ? (instance2.CurrentView.ToString() + "/" + instance2.Controller.LockState) : "-"));
			}
		}

		private static void WatchScales()
		{
			LifeManager instance = Singleton<LifeManager>.Instance;
			if (instance != null && instance.Balance != 0)
			{
				_scalesMoved = true;
			}
		}

		private static string Scales()
		{
			LifeManager instance = Singleton<LifeManager>.Instance;
			if (instance == null)
			{
				return "no scales";
			}
			return $"balance {instance.Balance}, {instance.DamageUntilPlayerWin} to win " + $"(post at {MatchRules.Live.DamageToWin})";
		}

		private static string HandNames()
		{
			PlayerHand instance = Singleton<PlayerHand>.Instance;
			if (instance == null || instance.CardsInHand == null || instance.CardsInHand.Count == 0)
			{
				return "(empty)";
			}
			List<string> list = new List<string>();
			foreach (PlayableCard item in instance.CardsInHand)
			{
				list.Add((item == null || (UnityEngine.Object)(object)item.Info == null) ? "?" : ((UnityEngine.Object)(object)item.Info).name);
			}
			return string.Join(", ", list.ToArray());
		}

		private static IEnumerator PlayWhatWeCan()
		{
			BoardManager board = Singleton<BoardManager>.Instance;
			PlayerHand hand = Singleton<PlayerHand>.Instance;
			ResourcesManager res = Singleton<ResourcesManager>.Instance;
			if (board == null || hand == null)
			{
				yield break;
			}
			for (int round = 0; round < 6; round++)
			{
				PlayableCard pick = null;
				List<PlayableCard> list = null;
				foreach (PlayableCard item in new List<PlayableCard>(hand.CardsInHand))
				{
					if (!(item == null) && !((UnityEngine.Object)(object)item.Info == null) && (item.Info.GemsCost == null || item.Info.GemsCost.Count <= 0) && (!(res != null) || item.Info.BonesCost <= res.PlayerBones) && (!(res != null) || item.EnergyCost <= res.PlayerEnergy))
					{
						List<PlayableCard> list2 = FodderFor(board, item);
						if (list2 != null && (pick == null || Worth(item) > Worth(pick)))
						{
							pick = item;
							list = list2;
						}
					}
				}
				if (pick == null)
				{
					break;
				}
				foreach (PlayableCard item2 in list)
				{
					InscryptionMP.Trace.Info($"[auto] sacrificing {((UnityEngine.Object)(object)item2.Info).name} in slot {item2.Slot.Index} for {((UnityEngine.Object)(object)pick.Info).name}");
					board.SacrificesMadeThisTurn++;
					yield return item2.Sacrifice();
					yield return new WaitForSeconds(0.2f);
				}
				CardSlot slot = null;
				foreach (CardSlot item3 in board.PlayerSlotsCopy)
				{
					if (item3 != null && item3.Card == null)
					{
						slot = item3;
						break;
					}
				}
				if (!(slot == null))
				{
					if (res != null && pick.Info.BonesCost > 0)
					{
						yield return res.SpendBones(pick.Info.BonesCost);
					}
					if (res != null && pick.EnergyCost > 0)
					{
						yield return res.SpendEnergy(pick.EnergyCost);
					}
					InscryptionMP.Trace.Info($"[auto] playing {((UnityEngine.Object)(object)pick.Info).name} into slot {slot.Index}");
					yield return hand.PlayCardOnSlot(pick, slot);
					yield return new WaitForSeconds(0.35f);
					continue;
				}
				break;
			}
		}

		private static int Worth(PlayableCard card)
		{
			return card.Attack * 3 + card.Health;
		}

		private static List<PlayableCard> FodderFor(BoardManager board, PlayableCard card)
		{
			List<PlayableCard> list = new List<PlayableCard>();
			bool flag = false;
			foreach (CardSlot item in board.PlayerSlotsCopy)
			{
				if (!(item == null))
				{
					if (item.Card == null)
					{
						flag = true;
					}
					else if (!item.Card.Dead)
					{
						list.Add(item.Card);
					}
				}
			}
			int bloodCost = card.Info.BloodCost;
			if (bloodCost == 0)
			{
				if (!flag)
				{
					return null;
				}
				return new List<PlayableCard>();
			}
			if (list.Count < bloodCost)
			{
				return null;
			}
			list.Sort((PlayableCard a, PlayableCard b) => Worth(a).CompareTo(Worth(b)));
			List<PlayableCard> range = list.GetRange(0, bloodCost);
			int num = 0;
			foreach (PlayableCard item2 in range)
			{
				num += Worth(item2);
			}
			if (num > Worth(card))
			{
				return null;
			}
			return range;
		}
	}
	[HarmonyPatch]
	internal static class AutopilotDraw
	{
		[HarmonyPatch(typeof(CardDrawPiles3D), "ChooseDraw", new Type[] { typeof(int) })]
		[HarmonyPrefix]
		private static bool DrawWithoutClicking(CardDrawPiles3D __instance, ref IEnumerator __result)
		{
			if (!InscryptionMP.Autopilot.Active || !VersusMode.InMatch)
			{
				return true;
			}
			__result = Take(__instance);
			return false;
		}

		private static IEnumerator Take(CardDrawPiles3D piles)
		{
			if (piles.Deck != null && piles.Deck.CardsInDeck > 0)
			{
				InscryptionMP.Trace.Info("[auto] draw phase: taking from the deck");
				yield return piles.DrawCardFromDeck();
			}
			else
			{
				InscryptionMP.Trace.Info("[auto] draw phase: deck is out, taking from the side pile");
				yield return piles.DrawFromSidePile();
			}
		}
	}
	internal static class Background
	{
		private static bool _known;

		private static bool _original;

		private static bool _wanted;

		private static bool _pinned;

		private static float _nextBeat;

		public static void Tick()
		{
			Remember();
			bool flag = _pinned || Net.Running || Net.Connected || VersusMode.InMatch;
			if (flag && !Application.runInBackground)
			{
				Application.runInBackground = true;
			}
			if (flag != _wanted)
			{
				_wanted = flag;
				if (!flag)
				{
					Application.runInBackground = _original;
				}
				InscryptionMP.Trace.Info(flag ? "[focus] keeping the game awake while there is an opponent to keep up with" : $"[focus] no opponent - back to the game's own setting ({_original})");
			}
			Heartbeat();
		}

		private static void Remember()
		{
			if (!_known)
			{
				_original = Application.runInBackground;
				_known = true;
				InscryptionMP.Trace.Info($"[focus] the game runs in the background by default: {_original}");
			}
		}

		public static void ForceOn()
		{
			Remember();
			_pinned = true;
			_wanted = true;
			Application.runInBackground = true;
			InscryptionMP.Trace.Info("[focus] pinned awake for the autopilot");
		}

		private static void Heartbeat()
		{
			if (InscryptionMP.Autopilot.Active && !(Time.realtimeSinceStartup < _nextBeat))
			{
				_nextBeat = Time.realtimeSinceStartup + 5f;
				InscryptionMP.Trace.Info($"[focus] frame {Time.frameCount}, focused={Application.isFocused}, " + $"background={Application.runInBackground}");
			}
		}
	}
	internal sealed class CardArtExporter : MonoBehaviour
	{
		private const string Command = "--mp-export-cards";

		private const string DevVariable = "INSCRYPTIONMP_DEV";

		private bool _running;

		private bool _automatic;

		private string _requestedDirectory;

		internal static bool Wanted()
		{
			if (Environment.GetEnvironmentVariable("INSCRYPTIONMP_DEV") == "1")
			{
				return true;
			}
			string[] commandLineArgs = Environment.GetCommandLineArgs();
			for (int i = 0; i < commandLineArgs.Length; i++)
			{
				if (commandLineArgs[i].StartsWith("--mp-export-cards", StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
			return false;
		}

		private void Awake()
		{
			string[] commandLineArgs = Environment.GetCommandLineArgs();
			foreach (string text in commandLineArgs)
			{
				if (text.Equals("--mp-export-cards", StringComparison.OrdinalIgnoreCase))
				{
					_automatic = true;
					_requestedDirectory = DefaultDirectory();
					break;
				}
				string text2 = "--mp-export-cards=";
				if (text.StartsWith(text2, StringComparison.OrdinalIgnoreCase))
				{
					_automatic = true;
					_requestedDirectory = text.Substring(text2.Length).Trim(new char[1] { '"' });
					break;
				}
			}
			if (_automatic)
			{
				StartCoroutine(BeginWhenReady());
			}
		}

		private void Update()
		{
			if (!_running && Input.GetKeyDown(KeyCode.F6))
			{
				_requestedDirectory = DefaultDirectory();
				StartCoroutine(BeginWhenReady());
			}
		}

		private static string DefaultDirectory()
		{
			return Path.Combine(Paths.GameRootPath, "BepInEx", "card-export");
		}

		private IEnumerator BeginWhenReady()
		{
			if (_running)
			{
				yield break;
			}
			_running = true;
			InscryptionMP.Trace.Info("[export] card export requested");
			Notice.Busy("正在准备第一章卡牌渲染器…");
			if (Singleton<CardSpawner>.Instance == null || Singleton<CardRenderCamera>.Instance == null)
			{
				VersusMode.LoadTableOnly();
			}
			float deadline = Time.realtimeSinceStartup + 45f;
			while ((Singleton<CardSpawner>.Instance == null || Singleton<CardRenderCamera>.Instance == null) && Time.realtimeSinceStartup < deadline)
			{
				yield return null;
			}
			if (Singleton<CardSpawner>.Instance == null || Singleton<CardRenderCamera>.Instance == null)
			{
				Fail("等待第一章卡牌渲染器超过 45 秒。");
				yield break;
			}
			yield return ExportAll(_requestedDirectory);
			if (_automatic)
			{
				if (VersusMode.LoadedTableForDeck)
				{
					VersusMode.LeaveDeckTable();
				}
				yield return new WaitForSecondsRealtime(2f);
				Application.Quit();
			}
		}

		private IEnumerator ExportAll(string root)
		{
			int exported = 0;
			int failed = 0;
			MatchAct previousAct = ActInfo.Selected;
			StringBuilder manifest = new StringBuilder("act,id,display_name,file,width,height\r\n");
			try
			{
				Directory.CreateDirectory(root);
				string[] files = Directory.GetFiles(root, "*.png", SearchOption.AllDirectories);
				for (int i = 0; i < files.Length; i++)
				{
					File.Delete(files[i]);
				}
				MatchAct[] array = new MatchAct[2]
				{
					MatchAct.Act2,
					MatchAct.Act3
				};
				for (int j = 0; j < array.Length; j++)
				{
					MatchAct act = (ActInfo.Selected = array[j]);
					string actFolder = Path.Combine(root, (act == MatchAct.Act2) ? "Act 2" : "Act 3");
					Directory.CreateDirectory(actFolder);
					List<CardInfo> list = PoolFor(act);
					HashSet<string> duplicateDisplayNames = new HashSet<string>(from g in list.GroupBy((CardInfo c) => c.DisplayedNameLocalized ?? "", StringComparer.OrdinalIgnoreCase)
						where g.Count() > 1
						select g.Key, StringComparer.OrdinalIgnoreCase);
					InscryptionMP.Trace.Info($"[export] {ActInfo.Name(act)}: rendering {list.Count} cards");
					foreach (CardInfo info in list)
					{
						PlayableCard card = null;
						try
						{
							card = CardSpawner.SpawnPlayableCard(info.Clone() as CardInfo);
						}
						catch (Exception ex)
						{
							failed++;
							InscryptionMP.Trace.Warn("[export] " + ActInfo.Name(act) + " '" + ((UnityEngine.Object)(object)info)?.name + "' could not spawn: " + ex.Message);
						}
						if (card == null)
						{
							continue;
						}
						Texture initialFace = card.StatsLayer.GetTexture(front: true);
						Texture texture = initialFace;
						int frames = 0;
						while ((object)texture == initialFace && frames++ < 120)
						{
							yield return new WaitForEndOfFrame();
							texture = card.StatsLayer.GetTexture(front: true);
						}
						try
						{
							if ((object)texture == initialFace)
							{
								throw new TimeoutException("renderer did not assign a new face texture within 120 frames");
							}
							Texture2D texture2D = ReadableCopy(texture);
							if (texture2D == null)
							{
								throw new InvalidOperationException("renderer returned no face texture");
							}
							string text = info.DisplayedNameLocalized;
							if (duplicateDisplayNames.Contains(text ?? ""))
							{
								text = text + " [" + ((UnityEngine.Object)(object)info).name + "]";
							}
							string text2 = SafeFileName(text, ((UnityEngine.Object)(object)info).name) + ".png";
							File.WriteAllBytes(Path.Combine(actFolder, text2), texture2D.EncodeToPNG());
							manifest.Append(Csv(ActInfo.Name(act))).Append(',').Append(Csv(((UnityEngine.Object)(object)info).name))
								.Append(',')
								.Append(Csv(info.DisplayedNameLocalized))
								.Append(',')
								.Append(Csv(((act == MatchAct.Act2) ? "Act 2/" : "Act 3/") + text2))
								.Append(',')
								.Append(texture2D.width)
								.Append(',')
								.Append(texture2D.height)
								.Append("\r\n");
							UnityEngine.Object.Destroy(texture2D);
							exported++;
						}
						catch (Exception ex2)
						{
							failed++;
							InscryptionMP.Trace.Warn("[export] " + ActInfo.Name(act) + " '" + ((UnityEngine.Object)(object)info)?.name + "' failed: " + ex2.Message);
						}
						UnityEngine.Object.Destroy(card.gameObject);
					}
				}
				File.WriteAllText(Path.Combine(root, "manifest.csv"), manifest.ToString(), Encoding.UTF8);
				File.WriteAllText(Path.Combine(root, "README.txt"), "Inscryption Online - Act 2 and Act 3 cards on Act 1 card stock\r\n\r\nThese PNG files are exported from the game's own runtime card renderer.\r\nAct 2 pixel portraits are fitted into the Act 1 portrait frame by the mod.\r\nAct 3 portraits are rendered on the same Act 1 card stock.\r\n\r\nEnergy costs use a numbered battery mark. Mox costs use the familiar orange circle, green triangle, and blue diamond.\r\n\r\nThe folders contain the cards available in Inscryption Online's Act 2 and Act 3 deck builders.\r\nFor personal, non-commercial fan use only. Inscryption and its artwork belong to Daniel Mullins Games.\r\n", Encoding.UTF8);
				File.WriteAllText(Path.Combine(root, "export-complete.txt"), $"Exported: {exported}\r\nFailed: {failed}\r\nGenerated: {DateTime.UtcNow:O}\r\n", Encoding.UTF8);
				InscryptionMP.Trace.Info($"[export] complete: {exported} cards, {failed} failed -> {root}");
				if (failed == 0)
				{
					Notice.Good($"已导出 {exported} 张卡牌。");
				}
				else
				{
					Notice.Bad($"已导出 {exported} 张卡牌，{failed} 张失败。请查看 mp-trace.log。");
				}
			}
			finally
			{
				InscryptionMP.CardArtExporter cardArtExporter = this;
				ActInfo.Selected = previousAct;
				cardArtExporter._running = false;
			}
		}

		private static List<CardInfo> PoolFor(MatchAct act)
		{
			HashSet<CardMetaCategory> offered = new HashSet<CardMetaCategory>(ActInfo.OfferedCategories(act));
			HashSet<string> always = new HashSet<string>(ActInfo.AlwaysOffered(act));
			return (from c in ScriptableObjectLoader<CardInfo>.AllData ?? new List<CardInfo>()
				where (UnityEngine.Object)(object)c != null && DeckStore.CanUseInDeck(c, act) && (always.Contains(((UnityEngine.Object)(object)c).name) || (c.metaCategories != null && c.metaCategories.Any(offered.Contains)))
				orderby c.DisplayedNameLocalized, ((UnityEngine.Object)(object)c).name
				select c).ToList();
		}

		private static Texture2D ReadableCopy(Texture source)
		{
			if (source == null)
			{
				return null;
			}
			RenderTexture active = RenderTexture.active;
			RenderTexture renderTexture = null;
			try
			{
				renderTexture = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
				Graphics.Blit(source, renderTexture);
				RenderTexture.active = renderTexture;
				Texture2D texture2D = new Texture2D(source.width, source.height, TextureFormat.RGBA32, mipChain: false);
				texture2D.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
				texture2D.Apply();
				return texture2D;
			}
			finally
			{
				RenderTexture.active = active;
				if (renderTexture != null)
				{
					RenderTexture.ReleaseTemporary(renderTexture);
				}
			}
		}

		private static string SafeFileName(string displayName, string id)
		{
			string text = (string.IsNullOrWhiteSpace(displayName) ? id : displayName);
			char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
			foreach (char oldChar in invalidFileNameChars)
			{
				text = text.Replace(oldChar, '_');
			}
			text = text.Trim().TrimEnd(new char[1] { '.' });
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
			return id;
		}

		private static string Csv(string value)
		{
			return "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
		}

		private void Fail(string message)
		{
			_running = false;
			InscryptionMP.Trace.Error("[export] " + message);
			Notice.Bad("卡牌导出失败，请查看 mp-trace.log。");
			try
			{
				Directory.CreateDirectory(_requestedDirectory);
				File.WriteAllText(Path.Combine(_requestedDirectory, "export-failed.txt"), message);
			}
			catch
			{
			}
			if (_automatic)
			{
				Application.Quit();
			}
		}
	}
	[HarmonyPatch]
	internal static class CardRenderFallbacks
	{
		private static class CrossActCostSprite
		{
			private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

			private static readonly string[][] Digits = new string[10][]
			{
				new string[5] { "111", "101", "101", "101", "111" },
				new string[5] { "010", "110", "010", "010", "111" },
				new string[5] { "110", "001", "111", "100", "111" },
				new string[5] { "110", "001", "111", "001", "110" },
				new string[5] { "101", "101", "111", "001", "001" },
				new string[5] { "111", "100", "110", "001", "110" },
				new string[5] { "011", "100", "111", "101", "111" },
				new string[5] { "111", "001", "010", "010", "010" },
				new string[5] { "111", "101", "111", "101", "111" },
				new string[5] { "111", "101", "111", "001", "110" }
			};

			public static Sprite ForEnergy(int cost, Sprite template)
			{
				string key = "energy:" + cost;
				if (Cache.TryGetValue(key, out var value))
				{
					return value;
				}
				float ppu;
				Vector2 pivot;
				Texture2D texture2D = Blank(template, out ppu, out pivot);
				if (texture2D == null)
				{
					return null;
				}
				Color32 color = new Color32(24, 65, 82, byte.MaxValue);
				int num = Mathf.Max(1, Mathf.Min(texture2D.width, texture2D.height) / 18);
				int num2 = num * 11;
				int num3 = num * 13;
				int num4 = (texture2D.width - num2) / 2;
				int num5 = (texture2D.height - num3) / 2;
				Line(texture2D, num4, num5, num4 + num2, num5, num, color);
				Line(texture2D, num4, num5 + num3, num4 + num2, num5 + num3, num, color);
				Line(texture2D, num4, num5, num4, num5 + num3, num, color);
				Line(texture2D, num4 + num2, num5, num4 + num2, num5 + num3, num, color);
				Fill(texture2D, num4 + num2 / 3, num5 + num3, num2 / 3, num * 2, color);
				DrawNumber(texture2D, Mathf.Clamp(cost, 0, 99), num4 + num2 / 2, num5 + num3 / 2, num, color);
				return Store(key, texture2D, ppu, pivot);
			}

			public static Sprite ForGems(List<GemType> gems, Sprite template)
			{
				string key = "gems:" + string.Join("-", gems);
				if (Cache.TryGetValue(key, out var value))
				{
					return value;
				}
				float ppu;
				Vector2 pivot;
				Texture2D texture2D = Blank(template, out ppu, out pivot);
				if (texture2D == null)
				{
					return null;
				}
				int num = Mathf.Max(1, gems.Count);
				int num2 = texture2D.width / num;
				int num3 = Mathf.Max(3, Mathf.Min(num2, texture2D.height) / 3);
				int thickness = Mathf.Max(1, num3 / 5);
				int num4 = texture2D.height / 2;
				for (int i = 0; i < num; i++)
				{
					int num5 = num2 * i + num2 / 2;
					Color32 color = GemColor(gems[i]);
					switch (gems[i])
					{
					case GemType.Green:
						Line(texture2D, num5, num4 + num3, num5 - num3, num4 - num3, thickness, color);
						Line(texture2D, num5 - num3, num4 - num3, num5 + num3, num4 - num3, thickness, color);
						Line(texture2D, num5 + num3, num4 - num3, num5, num4 + num3, thickness, color);
						break;
					case GemType.Blue:
						Line(texture2D, num5, num4 + num3, num5 - num3, num4, thickness, color);
						Line(texture2D, num5 - num3, num4, num5, num4 - num3, thickness, color);
						Line(texture2D, num5, num4 - num3, num5 + num3, num4, thickness, color);
						Line(texture2D, num5 + num3, num4, num5, num4 + num3, thickness, color);
						break;
					default:
						Circle(texture2D, num5, num4, num3, thickness, color);
						break;
					}
				}
				return Store(key, texture2D, ppu, pivot);
			}

			private static Texture2D Blank(Sprite template, out float ppu, out Vector2 pivot)
			{
				int num = ((template == null) ? 64 : Mathf.Max(16, (int)template.rect.width));
				int num2 = ((template == null) ? 64 : Mathf.Max(16, (int)template.rect.height));
				ppu = ((template == null) ? 100f : template.pixelsPerUnit);
				pivot = ((template == null) ? new Vector2(0.5f, 0.5f) : new Vector2(template.pivot.x / template.rect.width, template.pivot.y / template.rect.height));
				Texture2D texture2D = new Texture2D(num, num2, TextureFormat.RGBA32, mipChain: false);
				texture2D.name = "mp_cross_act_cost";
				texture2D.filterMode = FilterMode.Point;
				Color32[] pixels = new Color32[num * num2];
				texture2D.SetPixels32(pixels);
				return texture2D;
			}

			private static Sprite Store(string key, Texture2D tex, float ppu, Vector2 pivot)
			{
				tex.Apply();
				Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), pivot, ppu);
				sprite.name = "mp_" + key.Replace(':', '_');
				Cache[key] = sprite;
				return sprite;
			}

			private static Color32 GemColor(GemType gem)
			{
				return gem switch
				{
					GemType.Green => new Color32(43, 128, 58, byte.MaxValue),
					GemType.Blue => new Color32(31, 89, 142, byte.MaxValue),
					_ => new Color32(185, 82, 28, byte.MaxValue),
				};
			}

			private static void DrawNumber(Texture2D tex, int value, int cx, int cy, int scale, Color32 color)
			{
				string text = value.ToString();
				int num = 3 * scale;
				int num2 = text.Length * num + (text.Length - 1) * scale;
				int num3 = cx - num2 / 2;
				int num4 = cy - 5 * scale / 2;
				for (int i = 0; i < text.Length; i++)
				{
					string[] array = Digits[text[i] - 48];
					for (int j = 0; j < array.Length; j++)
					{
						for (int k = 0; k < array[j].Length; k++)
						{
							if (array[j][k] == '1')
							{
								Fill(tex, num3 + i * (num + scale) + k * scale, num4 + (4 - j) * scale, scale, scale, color);
							}
						}
					}
				}
			}

			private static void Circle(Texture2D tex, int cx, int cy, int radius, int thickness, Color32 color)
			{
				int num = Mathf.Max(0, radius - thickness);
				int num2 = radius * radius;
				int num3 = num * num;
				for (int i = -radius; i <= radius; i++)
				{
					for (int j = -radius; j <= radius; j++)
					{
						int num4 = j * j + i * i;
						if (num4 <= num2 && num4 >= num3)
						{
							Pixel(tex, cx + j, cy + i, color);
						}
					}
				}
			}

			private static void Line(Texture2D tex, int x0, int y0, int x1, int y1, int thickness, Color32 color)
			{
				int num = Mathf.Abs(x1 - x0);
				int num2 = ((x0 < x1) ? 1 : (-1));
				int num3 = -Mathf.Abs(y1 - y0);
				int num4 = ((y0 < y1) ? 1 : (-1));
				int num5 = num + num3;
				while (true)
				{
					Fill(tex, x0 - thickness / 2, y0 - thickness / 2, thickness, thickness, color);
					if (x0 != x1 || y0 != y1)
					{
						int num6 = 2 * num5;
						if (num6 >= num3)
						{
							num5 += num3;
							x0 += num2;
						}
						if (num6 <= num)
						{
							num5 += num;
							y0 += num4;
						}
						continue;
					}
					break;
				}
			}

			private static void Fill(Texture2D tex, int x, int y, int width, int height, Color32 color)
			{
				for (int i = y; i < y + height; i++)
				{
					for (int j = x; j < x + width; j++)
					{
						Pixel(tex, j, i, color);
					}
				}
			}

			private static void Pixel(Texture2D tex, int x, int y, Color32 color)
			{
				if (x >= 0 && x < tex.width && y >= 0 && y < tex.height)
				{
					tex.SetPixel(x, y, color);
				}
			}
		}

		private static Vector2 _referenceSize = Vector2.zero;

		private static readonly Dictionary<Sprite, Sprite> Rescaled = new Dictionary<Sprite, Sprite>();

		private static readonly Dictionary<Sprite, Texture> BakedIcons = new Dictionary<Sprite, Texture>();

		[HarmonyPatch(typeof(Card), "SetInfo")]
		[HarmonyPrefix]
		private static void SubstitutePixelPortrait(CardInfo info)
		{
			if ((UnityEngine.Object)(object)info == null)
			{
				return;
			}
			if (info.portraitTex != null)
			{
				if (_referenceSize == Vector2.zero)
				{
					_referenceSize = info.portraitTex.bounds.size;
				}
				if (VersusMode.VersusContext)
				{
					ClampOversizedPortrait(info);
				}
			}
			else if (ActInfo.UsesPixelArt(ActInfo.Selected) && !(info.pixelPortrait == null))
			{
				Sprite sprite = ScaleToPortraitSlot(info.pixelPortrait);
				if (sprite != null)
				{
					info.portraitTex = sprite;
				}
			}
		}

		private static void ClampOversizedPortrait(CardInfo info)
		{
			if (_referenceSize == Vector2.zero)
			{
				return;
			}
			Vector2 vector = info.portraitTex.bounds.size;
			if (!(vector.x <= _referenceSize.x * 1.05f) || !(vector.y <= _referenceSize.y * 1.05f))
			{
				Sprite sprite = ScaleToPortraitSlot(info.portraitTex);
				if (!(sprite == null))
				{
					InscryptionMP.Trace.Info($"[art] '{((UnityEngine.Object)(object)info).name}' portrait {vector.x:0.00}x{vector.y:0.00} overflows the " + $"{_referenceSize.x:0.00}x{_referenceSize.y:0.00} slot - shrunk to fit");
					info.portraitTex = sprite;
				}
			}
		}

		private static void LearnReferenceSize()
		{
			string[] array = new string[4] { "Squirrel", "Stoat", "Wolf", "Bullfrog" };
			foreach (string text in array)
			{
				CardInfo cardInfo = Cards.ByName(text);
				if (!(cardInfo?.portraitTex == null))
				{
					_referenceSize = cardInfo.portraitTex.bounds.size;
					InscryptionMP.Trace.Info($"[art] portrait slot measured from {text}: {_referenceSize.x:0.00}x{_referenceSize.y:0.00}");
					break;
				}
			}
		}

		private static Sprite ScaleToPortraitSlot(Sprite source)
		{
			if (Rescaled.TryGetValue(source, out var value))
			{
				return value;
			}
			if (_referenceSize == Vector2.zero)
			{
				LearnReferenceSize();
			}
			if (_referenceSize == Vector2.zero)
			{
				InscryptionMP.Trace.Warn("[art] no reference portrait yet - leaving '" + source.name + "' blank");
				return null;
			}
			try
			{
				Rect rect = source.rect;
				float num = Mathf.Max(rect.width / _referenceSize.x, rect.height / _referenceSize.y);
				if (num <= 0f)
				{
					return source;
				}
				Sprite sprite = Sprite.Create(source.texture, rect, new Vector2(0.5f, 0.5f), num);
				sprite.name = source.name + "_mp_scaled";
				Rescaled[source] = sprite;
				InscryptionMP.Trace.Info($"[art] scaled '{source.name}' {rect.width}x{rect.height} -> " + $"{sprite.bounds.size.x:0.00}x{sprite.bounds.size.y:0.00} (slot {_referenceSize.x:0.00}x{_referenceSize.y:0.00})");
				return sprite;
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Warn("[art] could not rescale '" + source.name + "': " + ex.Message);
				return source;
			}
		}

		[HarmonyPatch(typeof(AbilityIconInteractable), "LoadIcon")]
		[HarmonyPostfix]
		private static void SubstitutePixelSigil(AbilityInfo ability, ref Texture __result)
		{
			if (!(__result != null) && !(ability == null) && VersusMode.VersusContext && !(ability.pixelIcon == null))
			{
				Texture texture = BakeSprite(ability.pixelIcon);
				if (texture != null)
				{
					__result = texture;
				}
			}
		}

		private static Texture BakeSprite(Sprite source)
		{
			if (BakedIcons.TryGetValue(source, out var value))
			{
				return value;
			}
			RenderTexture renderTexture = null;
			RenderTexture active = RenderTexture.active;
			try
			{
				Rect rect = source.rect;
				int num = Mathf.Max(1, (int)rect.width);
				int num2 = Mathf.Max(1, (int)rect.height);
				renderTexture = RenderTexture.GetTemporary(num, num2, 0);
				Graphics.Blit(source.texture, renderTexture);
				RenderTexture.active = renderTexture;
				Texture2D texture = source.texture;
				Rect source2 = new Rect(rect.x / (float)texture.width * (float)num, rect.y / (float)texture.height * (float)num2, rect.width / (float)texture.width * (float)num, rect.height / (float)texture.height * (float)num2);
				Texture2D texture2D = new Texture2D(Mathf.Max(1, (int)source2.width), Mathf.Max(1, (int)source2.height), TextureFormat.RGBA32, mipChain: false);
				texture2D.ReadPixels(source2, 0, 0);
				texture2D.Apply();
				texture2D.filterMode = FilterMode.Point;
				texture2D.name = source.name + "_mp_baked";
				BakedIcons[source] = texture2D;
				return texture2D;
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Warn("[art] could not bake sigil '" + source.name + "': " + ex.Message);
				BakedIcons[source] = null;
				return null;
			}
			finally
			{
				RenderTexture.active = active;
				if (renderTexture != null)
				{
					RenderTexture.ReleaseTemporary(renderTexture);
				}
			}
		}

		[HarmonyPatch(typeof(CardDisplayer), "GetCostSpriteForCard")]
		[HarmonyPrefix]
		private static bool ClampCostSprite(CardDisplayer __instance, CardInfo card, ref Sprite __result)
		{
			if ((UnityEngine.Object)(object)card == null)
			{
				return true;
			}
			Sprite[] array = AccessTools.Field(typeof(CardDisplayer), "costTextures")?.GetValue(__instance) as Sprite[];
			Sprite template = ((array != null && array.Length != 0) ? array[0] : null);
			if (card.BonesCost > 0)
			{
				if (!(AccessTools.Field(typeof(CardDisplayer), "boneCostTextures")?.GetValue(__instance) is Sprite[] array2) || array2.Length == 0)
				{
					return true;
				}
				if (card.BonesCost - 1 < array2.Length)
				{
					return true;
				}
				__result = array2[^1];
				return false;
			}
			if (card.GemsCost != null && card.GemsCost.Count > 0)
			{
				__result = CrossActCostSprite.ForGems(card.GemsCost, template);
				return __result == null;
			}
			if (card.EnergyCost > 0)
			{
				__result = CrossActCostSprite.ForEnergy(card.EnergyCost, template);
				return __result == null;
			}
			if (array == null || array.Length == 0)
			{
				return true;
			}
			if (card.BloodCost < array.Length)
			{
				return true;
			}
			__result = array[^1];
			return false;
		}
	}
	public static class Cards
	{
		public static CardInfo ByName(string name)
		{
			if (string.IsNullOrEmpty(name))
			{
				return null;
			}
			try
			{
				List<CardInfo> allData = ScriptableObjectLoader<CardInfo>.AllData;
				if (allData == null)
				{
					return null;
				}
				CardInfo cardInfo = allData.Find((CardInfo x) => (UnityEngine.Object)(object)x != null && ((UnityEngine.Object)(object)x).name == name);
				return ((UnityEngine.Object)(object)cardInfo == null) ? null : (cardInfo.Clone() as CardInfo);
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Warn("[cards] lookup of '" + name + "' failed: " + ex.Message);
				return null;
			}
		}

		public static bool Exists(string name)
		{
			return (UnityEngine.Object)(object)ByName(name) != null;
		}
	}
	internal static class Chat
	{
		internal struct Line
		{
			public string Who;

			public string Text;

			public float At;

			public bool Mine;

			public bool System;
		}

		public static readonly string[] Emotes = new string[6] { "祝你好运！", "打得好。", "稍等一下…", "抱歉！", "轮到你了。", "精彩的一局。" };

		public const int MaxLength = 120;

		private const int Keep = 60;

		private static readonly List<Line> Lines = new List<Line>();

		private static readonly ConcurrentQueue<Line> Waiting = new ConcurrentQueue<Line>();

		public static IList<Line> All => Lines;

		public static int Count => Lines.Count;

		public static Line? Latest
		{
			get
			{
				if (Lines.Count != 0)
				{
					return Lines[Lines.Count - 1];
				}
				return null;
			}
		}

		private static float Now => Time.realtimeSinceStartup;

		public static void Pump()
		{
			Line result;
			while (Waiting.TryDequeue(out result))
			{
				Add(result);
			}
		}

		private static void Add(Line line)
		{
			Lines.Add(line);
			if (Lines.Count > 60)
			{
				Lines.RemoveRange(0, Lines.Count - 60);
			}
		}

		internal static string Clean(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return "";
			}
			StringBuilder stringBuilder = new StringBuilder(text.Length);
			foreach (char c in text)
			{
				if (c == '\n' || c == '\r' || c == '\t')
				{
					stringBuilder.Append(' ');
				}
				else if (!char.IsControl(c) && !char.IsSurrogate(c))
				{
					UnicodeCategory unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
					if (unicodeCategory != UnicodeCategory.Format && unicodeCategory != UnicodeCategory.PrivateUse && unicodeCategory != UnicodeCategory.OtherNotAssigned)
					{
						stringBuilder.Append(c);
					}
				}
			}
			string text2 = stringBuilder.ToString().Trim();
			if (text2.Length <= 120)
			{
				return text2;
			}
			return text2.Substring(0, 120);
		}

		public static bool Say(string text)
		{
			string text2 = Clean(text);
			if (text2.Length == 0)
			{
				return false;
			}
			Add(new Line
			{
				Who = Player.LocalName,
				Text = text2,
				At = Now,
				Mine = true
			});
			Net.Send(Protocol.ChatLine(text2));
			return true;
		}

		public static bool Emote(int index)
		{
			if (index < 0 || index >= Emotes.Length)
			{
				return false;
			}
			if (!Net.Connected)
			{
				return false;
			}
			Add(new Line
			{
				Who = Player.LocalName,
				Text = Emotes[index],
				At = Now,
				Mine = true
			});
			Net.Send(Protocol.EmoteLine(index));
			return true;
		}

		public static void NoteIncoming(string text)
		{
			string text2 = Clean(text);
			if (text2.Length != 0)
			{
				Waiting.Enqueue(new Line
				{
					Who = Player.PeerName,
					Text = text2,
					At = Now
				});
				InscryptionMP.Trace.Info("[chat] " + Player.PeerName + ": " + text2);
			}
		}

		public static void NoteEmote(int index)
		{
			if (index < 0 || index >= Emotes.Length)
			{
				InscryptionMP.Trace.Warn($"[chat] peer sent emote {index}, which we don't have");
			}
			else
			{
				NoteIncoming(Emotes[index]);
			}
		}

		public static void Note(string text)
		{
			Add(new Line
			{
				Who = "",
				Text = text,
				At = Now,
				System = true
			});
		}

		public static Line? Fresh(float seconds)
		{
			Line? latest = Latest;
			if (!latest.HasValue || latest.Value.System)
			{
				return null;
			}
			if (!(Now - latest.Value.At <= seconds))
			{
				return null;
			}
			return latest;
		}

		public static void Clear()
		{
			Lines.Clear();
			Line result;
			while (Waiting.TryDequeue(out result))
			{
			}
		}
	}
	public static class Player
	{
		private static string _peer;

		private static ConfigEntry<string> _chosen;

		private const int MaxName = 24;

		public static string LocalName
		{
			get
			{
				try
				{
					string name = ((_chosen == null) ? null : InscryptionMP.Chat.Clean(_chosen.Value));
					if (Readable(name))
					{
						return Trim(name);
					}
					if (SteamTransport.Available)
					{
						string name2 = InscryptionMP.Chat.Clean(SteamFriends.GetPersonaName());
						if (Readable(name2))
						{
							return Trim(name2);
						}
					}
				}
				catch (Exception ex)
				{
					InscryptionMP.Trace.Warn("[player] could not read a name: " + ex.Message);
				}
				if (!Net.Running && !Net.Connected)
				{
					return "玩家";
				}
				if (!Net.IsHost)
				{
					return "客人";
				}
				return "房主";
			}
		}

		public static string PeerName
		{
			get
			{
				if (!string.IsNullOrEmpty(_peer))
				{
					return _peer;
				}
				return "对手";
			}
		}

		public static bool PeerNamed => !string.IsNullOrEmpty(_peer);

		public static void Bind(ConfigEntry<string> entry)
		{
			_chosen = entry;
		}

		private static string Trim(string name)
		{
			if (name.Length <= 24)
			{
				return name;
			}
			return name.Substring(0, 24);
		}

		private static bool Readable(string name)
		{
			if (string.IsNullOrEmpty(name))
			{
				return false;
			}
			for (int i = 0; i < name.Length; i++)
			{
				if (char.IsLetterOrDigit(name[i]))
				{
					return true;
				}
			}
			return false;
		}

		public static void NotePeerName(string name)
		{
			string name2 = InscryptionMP.Chat.Clean(name);
			if (!Readable(name2))
			{
				InscryptionMP.Trace.Warn("[player] the opponent's name has nothing readable in it - keeping '" + PeerName + "'");
				return;
			}
			_peer = Trim(name2);
			InscryptionMP.Trace.Info("[player] opponent is " + _peer);
		}

		public static void ForgetPeer()
		{
			_peer = null;
		}
	}
	[HarmonyPatch]
	internal static class DamageTrace
	{
		[HarmonyPatch(typeof(LifeManager), "ShowDamageSequence")]
		[HarmonyPrefix]
		private static void LogDamage(int damage, int numWeights, bool toPlayer)
		{
			if (VersusMode.InMatch)
			{
				string arg = (toPlayer ? "player" : "opponent");
				InscryptionMP.Trace.Info($"[dmg] {damage} to {arg} (weights {numWeights})  " + "mine [" + Describe(playerSide: true) + "]  theirs [" + Describe(playerSide: false) + "]");
			}
		}

		private static string Describe(bool playerSide)
		{
			BoardManager instance = Singleton<BoardManager>.Instance;
			if (instance == null)
			{
				return "no board";
			}
			List<CardSlot> list = (playerSide ? instance.PlayerSlotsCopy : instance.OpponentSlotsCopy);
			if (list == null)
			{
				return "no slots";
			}
			string[] array = new string[list.Count];
			for (int i = 0; i < list.Count; i++)
			{
				PlayableCard playableCard = ((list[i] != null) ? list[i].Card : null);
				array[i] = (((UnityEngine.Object)(object)playableCard?.Info == null) ? "-" : $"{((UnityEngine.Object)(object)playableCard.Info).name}({playableCard.Attack}/{playableCard.Health})");
			}
			return string.Join(" ", array);
		}
	}
	[HarmonyPatch]
	internal static class Dealing
	{
		private static bool Ours => VersusMode.InMatch;

		private static Rules Now => MatchRules.Live;

		[HarmonyPatch(typeof(CardDrawPiles), "NumDrawPhaseDraws", MethodType.Getter)]
		[HarmonyPrefix]
		private static bool DrawsPerTurnFlat(ref int __result)
		{
			if (!Ours)
			{
				return true;
			}
			__result = Now.DrawsPerTurn;
			return false;
		}

		[HarmonyPatch(typeof(CardDrawPiles3D), "NumDrawPhaseDraws", MethodType.Getter)]
		[HarmonyPrefix]
		private static bool DrawsPerTurn3D(ref int __result)
		{
			if (!Ours)
			{
				return true;
			}
			__result = Now.DrawsPerTurn;
			return false;
		}

		[HarmonyPatch(typeof(CardDrawPiles3D), "DrawOpeningHand")]
		[HarmonyPrefix]
		private static bool OpeningHand3D(CardDrawPiles3D __instance, List<CardInfo> fixedHand, ref IEnumerator __result)
		{
			Fix11.Opening(__instance);
			if (!Ours)
			{
				return true;
			}
			__result = StoatEgg.Opening(Deal3D(__instance, fixedHand));
			return false;
		}

		private static IEnumerator Deal3D(CardDrawPiles3D piles, List<CardInfo> fixedHand)
		{
			List<CardInfo> dealt = new List<CardInfo>();
			CardPile pile = AccessTools.Field(typeof(CardDrawPiles3D), "pile")?.GetValue(piles) as CardPile;
			CardPile cardPile = AccessTools.Field(typeof(CardDrawPiles3D), "sidePile")?.GetValue(piles) as CardPile;
			if (piles.SideDeck != null && piles.SideDeck.CardsInDeck > 0)
			{
				if (cardPile != null)
				{
					cardPile.Draw();
				}
				yield return piles.DrawFromSidePile();
				PlayerHand instance = Singleton<PlayerHand>.Instance;
				if (instance != null && instance.CardsInHand.Count > 0)
				{
					dealt.Add(instance.CardsInHand[0].Info);
				}
			}
			if (fixedHand != null)
			{
				dealt.AddRange(fixedHand.FindAll((CardInfo x) => (UnityEngine.Object)(object)x != null));
			}
			int num = StoatEgg.ReserveSlot(Now.StartingHand);
			InscryptionMP.Trace.Info($"[deal] opening hand of {num}, {dealt.Count} of it from the side pile");
			List<CardInfo> fairHand = piles.Deck.GetFairHand(num, includeTier0Card: false, dealt);
			foreach (CardInfo item in fairHand)
			{
				if (piles.Deck.HasCard(item))
				{
					if (pile != null)
					{
						pile.Draw();
					}
					yield return piles.DrawCardFromDeck(item);
				}
			}
		}

		[HarmonyPatch(typeof(PixelCardDrawPiles), "DrawOpeningHand")]
		[HarmonyPrefix]
		private static bool OpeningHandPixel(PixelCardDrawPiles __instance, List<CardInfo> fixedHand, ref IEnumerator __result)
		{
			if (!Ours)
			{
				return true;
			}
			__result = DealPixel(__instance, fixedHand);
			return false;
		}

		private static IEnumerator DealPixel(PixelCardDrawPiles piles, List<CardInfo> fixedHand)
		{
			int want = Now.StartingHand;
			List<CardInfo> hand = ((fixedHand == null || fixedHand.Count == 0) ? piles.Deck.GetFairHand(want) : fixedHand);
			InscryptionMP.Trace.Info($"[deal] GBC opening hand of {want}");
			for (int i = 0; i < want; i++)
			{
				if (i < hand.Count)
				{
					yield return piles.DrawCardFromDeck(hand[i]);
				}
				else
				{
					yield return piles.DrawCardFromDeck();
				}
			}
		}

		[HarmonyPatch(typeof(TurnManager), "SetupPhase")]
		[HarmonyPostfix]
		private static IEnumerator StartingResources(IEnumerator __result)
		{
			while (__result.MoveNext())
			{
				yield return __result.Current;
			}
			if (!Ours)
			{
				yield break;
			}
			int startingBones = Now.StartingBones;
			if (startingBones > 0)
			{
				ResourcesManager instance = Singleton<ResourcesManager>.Instance;
				if (instance == null)
				{
					InscryptionMP.Trace.Warn("[deal] no resources manager - starting bones not given");
					yield break;
				}
				InscryptionMP.Trace.Info($"[deal] starting the match with {startingBones} bone(s)");
				yield return instance.AddBones(startingBones);
			}
		}
	}
	public static class DeckCode
	{
		public const string Prefix = "IODECK1-";

		public const int MaxEntries = 200;

		public static string Encode(MatchAct act, IList<string> entries)
		{
			string s = string.Join("\n", new List<string>(entries).ToArray());
			string text = Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd(new char[1] { '=' }).Replace('+', '-')
				.Replace('/', '_');
			int num = (int)act;
			return "IODECK1-" + num + "-" + text;
		}

		public static bool TryDecode(string code, out MatchAct act, out List<string> entries)
		{
			act = MatchAct.Act1;
			entries = null;
			if (string.IsNullOrEmpty(code))
			{
				return false;
			}
			code = code.Trim();
			if (!code.StartsWith("IODECK1-", StringComparison.Ordinal))
			{
				return false;
			}
			string text = code.Substring("IODECK1-".Length);
			if (text.IndexOf('-') != 1 || !int.TryParse(text.Substring(0, 1), out var result))
			{
				return false;
			}
			if (!Enum.IsDefined(typeof(MatchAct), result))
			{
				return false;
			}
			string text2 = text.Substring(2).Replace('-', '+').Replace('_', '/');
			switch (text2.Length % 4)
			{
			case 1:
				return false;
			case 2:
				text2 += "==";
				break;
			case 3:
				text2 += "=";
				break;
			}
			string text3;
			try
			{
				text3 = Encoding.UTF8.GetString(Convert.FromBase64String(text2));
			}
			catch (FormatException)
			{
				return false;
			}
			List<string> list = new List<string>();
			string[] array = text3.Split(new char[1] { '\n' });
			for (int i = 0; i < array.Length; i++)
			{
				string text4 = array[i].Trim();
				if (text4.Length != 0)
				{
					if (text4.IndexOf(' ') >= 0)
					{
						return false;
					}
					list.Add(text4);
				}
			}
			if (list.Count == 0 || list.Count > 200)
			{
				return false;
			}
			act = (MatchAct)result;
			entries = list;
			return true;
		}
	}
	[HarmonyPatch]
	internal static class DeckOverride
	{
		[HarmonyPatch(typeof(CardDrawPiles3D), "DeckData", MethodType.Getter)]
		[HarmonyPrefix]
		private static bool DeckData3D(ref List<CardInfo> __result)
		{
			return Serve(ref __result);
		}

		[HarmonyPatch(typeof(PixelCardDrawPiles), "DeckData", MethodType.Getter)]
		[HarmonyPrefix]
		private static bool DeckDataPixel(ref List<CardInfo> __result)
		{
			return Serve(ref __result);
		}

		private static bool Serve(ref List<CardInfo> __result)
		{
			if (!Match.Active)
			{
				return true;
			}
			__result = Match.Deck;
			InscryptionMP.Trace.Info($"[deck] serving versus deck ({__result.Count} cards) instead of save deck");
			return false;
		}
	}
	public static class DeckStore
	{
		public const int MinCards = 6;

		private static readonly string[] NoSigils = new string[0];

		private static readonly string[] Act1Starter = new string[10] { "Stoat", "Stoat", "Bullfrog", "Bullfrog", "Wolf", "Wolf", "Adder", "Squirrel", "Squirrel", "Squirrel" };

		private const int StarterSize = 10;

		private static List<string> _deck;

		private static List<CardInfo> _pool;

		private static MatchAct _cachedFor = MatchAct.Act1;

		private static readonly Dictionary<MatchAct, int> Counts = new Dictionary<MatchAct, int>();

		public static int MaxCards => MatchRules.Effective.MaxDeck;

		public static int MaxAddedSigils => MatchRules.Effective.SigilsPerCard;

		public static string Path => System.IO.Path.Combine(Paths.ConfigPath ?? ".", "inscryptionmp-deck" + ActInfo.DeckSuffix(ActInfo.Selected) + ".txt");

		public static List<string> Deck
		{
			get
			{
				EnsureAct();
				if (_deck == null)
				{
					Load();
				}
				return _deck;
			}
		}

		public static bool IsValid
		{
			get
			{
				if (Deck.Count >= 6)
				{
					return Deck.Count <= MaxCards;
				}
				return false;
			}
		}

		public static List<CardInfo> Pool
		{
			get
			{
				EnsureAct();
				if (_pool != null)
				{
					return _pool;
				}
				try
				{
					List<CardInfo> obj = ScriptableObjectLoader<CardInfo>.AllData ?? new List<CardInfo>();
					_pool = (from c in obj.Where(IsOfferedInPool)
						orderby c.BloodCost + c.BonesCost, c.DisplayedNameEnglish
						select c).ToList();
					InscryptionMP.Trace.Info(string.Format(arg1: obj.Count((CardInfo c) => (UnityEngine.Object)(object)c != null && !IsOfferedInPool(c)), format: "[deck] card pool: {0} cards ({1} excluded as unrenderable here)", arg0: _pool.Count));
					LogPlayableButUnoffered(obj);
				}
				catch (Exception ex)
				{
					InscryptionMP.Trace.Error("[deck] pool build failed: " + ex.Message);
					_pool = new List<CardInfo>();
				}
				return _pool;
			}
		}

		public static string BaseName(string entry)
		{
			if (string.IsNullOrEmpty(entry))
			{
				return entry;
			}
			int num = entry.IndexOf(':');
			if (num >= 0)
			{
				return entry.Substring(0, num);
			}
			return entry;
		}

		public static string[] SigilsOf(string entry)
		{
			if (string.IsNullOrEmpty(entry))
			{
				return NoSigils;
			}
			int num = entry.IndexOf(':');
			if (num < 0 || num == entry.Length - 1)
			{
				return NoSigils;
			}
			return entry.Substring(num + 1).Split(new char[1] { ',' });
		}

		public static string MakeEntry(string name, IList<string> sigils)
		{
			if (sigils == null || sigils.Count == 0)
			{
				return name;
			}
			return name + ":" + string.Join(",", sigils.ToArray());
		}

		public static void SetSigils(int index, IList<string> sigils)
		{
			if (index >= 0 && index < Deck.Count)
			{
				Deck[index] = MakeEntry(BaseName(Deck[index]), sigils);
				Match.Reset();
				Save();
			}
		}

		public static List<string> StarterFor(MatchAct act)
		{
			if (act == MatchAct.Act1)
			{
				return new List<string>(Act1Starter);
			}
			List<CardInfo> list = Pool.Take(5).ToList();
			if (list.Count == 0)
			{
				InscryptionMP.Trace.Warn("[deck] " + ActInfo.Name(act) + " pool is empty - no starter deck to build");
				return new List<string>();
			}
			List<string> list2 = new List<string>();
			while (list2.Count < 10)
			{
				foreach (CardInfo item in list)
				{
					if (list2.Count >= 10)
					{
						break;
					}
					list2.Add(((UnityEngine.Object)(object)item).name);
				}
			}
			InscryptionMP.Trace.Info($"[deck] built a {list2.Count}-card starter for {ActInfo.Name(act)} from its pool");
			return list2;
		}

		public static void EnsureAct()
		{
			if (_cachedFor != ActInfo.Selected)
			{
				_cachedFor = ActInfo.Selected;
				_deck = null;
				_pool = null;
				Match.Reset();
				InscryptionMP.Trace.Info("[deck] switched to " + ActInfo.Name(_cachedFor) + " deck and pool");
			}
		}

		public static int CountFor(MatchAct act)
		{
			if (act == ActInfo.Selected)
			{
				return Deck.Count;
			}
			if (Counts.TryGetValue(act, out var value))
			{
				return value;
			}
			value = CountOnDisk(act);
			Counts[act] = value;
			return value;
		}

		public static int CountOnDisk(MatchAct act)
		{
			try
			{
				string path = PathFor(act);
				if (!File.Exists(path))
				{
					return -1;
				}
				int num = 0;
				string[] array = File.ReadAllLines(path);
				for (int i = 0; i < array.Length; i++)
				{
					string text = array[i].Trim();
					if (text.Length > 0 && !text.StartsWith("#"))
					{
						num++;
					}
				}
				return num;
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Warn("[deck] could not count the " + ActInfo.Name(act) + " deck: " + ex.Message);
				return -1;
			}
		}

		public static string PathFor(MatchAct act)
		{
			return System.IO.Path.Combine(Paths.ConfigPath ?? ".", "inscryptionmp-deck" + ActInfo.DeckSuffix(act) + ".txt");
		}

		public static void Load()
		{
			try
			{
				if (File.Exists(Path))
				{
					_deck = (from l in File.ReadAllLines(Path)
						select l.Trim() into l
						where l.Length > 0 && !l.StartsWith("#")
						select l).ToList();
					InscryptionMP.Trace.Info($"[deck] loaded {_deck.Count} cards from disk");
					PruneUnrenderable();
				}
				else
				{
					_deck = StarterFor(ActInfo.Selected);
					InscryptionMP.Trace.Info("[deck] no saved deck for " + ActInfo.Name(ActInfo.Selected) + " - using starter");
					if (_deck.Count == 0)
					{
						_cachedFor = (MatchAct)0;
					}
				}
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Error("[deck] load failed: " + ex.Message);
				_deck = StarterFor(ActInfo.Selected);
			}
		}

		public static void PruneUnrenderable()
		{
			if (_deck == null)
			{
				return;
			}
			List<string> list = new List<string>();
			List<string> list2 = new List<string>();
			foreach (string item in _deck)
			{
				CardInfo cardInfo = Cards.ByName(BaseName(item));
				if ((UnityEngine.Object)(object)cardInfo != null && CanUseInDeck(cardInfo))
				{
					list.Add(item);
				}
				else
				{
					list2.Add(item);
				}
			}
			if (list2.Count != 0)
			{
				_deck = list;
				InscryptionMP.Trace.Warn(string.Format("[deck] ignoring {0} card(s) not usable in {1}: {2}", list2.Count, ActInfo.Name(ActInfo.Selected), string.Join(", ", list2)));
			}
		}

		public static void BackUpOnce()
		{
			try
			{
				string path = Path;
				string text = path + ".pre-autopilot";
				if (File.Exists(path) && !File.Exists(text))
				{
					File.Copy(path, text);
					InscryptionMP.Trace.Info("[deck] kept the existing " + ActInfo.Name(ActInfo.Selected) + " deck at " + text);
				}
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Warn("[deck] could not keep a copy of the deck: " + ex.Message);
			}
		}

		public static void Save()
		{
			try
			{
				File.WriteAllLines(Path, Deck.ToArray());
				Counts.Clear();
				InscryptionMP.Trace.Info($"[deck] saved {Deck.Count} cards");
			}
			catch (Exception ex)
			{
				Notice.Bad("无法保存卡组：" + ex.Message);
				InscryptionMP.Trace.Error("[deck] save failed: " + ex.Message);
			}
		}

		public static bool Add(string cardName)
		{
			if (Deck.Count >= MaxCards)
			{
				return false;
			}
			Deck.Add(cardName);
			Match.Reset();
			return true;
		}

		public static bool Move(int index, int delta)
		{
			int num = index + delta;
			if (index < 0 || index >= Deck.Count)
			{
				return false;
			}
			if (num < 0 || num >= Deck.Count)
			{
				return false;
			}
			string item = Deck[index];
			Deck.RemoveAt(index);
			Deck.Insert(num, item);
			Match.Reset();
			Save();
			return true;
		}

		public static void RemoveAt(int index)
		{
			if (index >= 0 && index < Deck.Count)
			{
				Deck.RemoveAt(index);
				Match.Reset();
				Save();
			}
		}

		public static void Remove(string cardName)
		{
			Deck.Remove(cardName);
			Match.Reset();
		}

		public static int CountOf(string cardName)
		{
			return Deck.Count((string c) => BaseName(c) == cardName);
		}

		public static int ReplaceWith(IList<string> entries)
		{
			List<string> list = new List<string>();
			foreach (string entry in entries)
			{
				CardInfo cardInfo = Cards.ByName(BaseName(entry));
				if ((UnityEngine.Object)(object)cardInfo != null && CanUseInDeck(cardInfo) && list.Count < MaxCards)
				{
					list.Add(entry);
				}
			}
			try
			{
				if (File.Exists(Path))
				{
					File.Copy(Path, Path + ".before-import", overwrite: true);
				}
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Warn("[deck] could not back up the deck before importing: " + ex.Message);
			}
			EnsureAct();
			_deck = list;
			Match.Reset();
			Save();
			int num = entries.Count - list.Count;
			InscryptionMP.Trace.Info($"[deck] imported {list.Count} card(s) into {ActInfo.Name(ActInfo.Selected)}, left out {num}");
			return num;
		}

		public static void ResetToStarter()
		{
			_deck = StarterFor(ActInfo.Selected);
			Match.Reset();
		}

		public static bool CanUseInDeck(CardInfo c)
		{
			return CanUseInDeck(c, ActInfo.Selected);
		}

		public static bool CanUseInDeck(CardInfo c, MatchAct act)
		{
			if ((UnityEngine.Object)(object)c == null)
			{
				return false;
			}
			if (!ActInfo.AcceptsTemple(act, c.temple))
			{
				return false;
			}
			if (ActInfo.UsesPixelArt(act))
			{
				if (c.pixelPortrait == null)
				{
					return false;
				}
			}
			else if (c.portraitTex == null)
			{
				return false;
			}
			if (c.EnergyCost > 0 && !ActInfo.GrantsEnergy(act))
			{
				return false;
			}
			if (c.GemsCost != null && c.GemsCost.Count > 0 && !ActInfo.GrantsGems(act))
			{
				return false;
			}
			return true;
		}

		public static bool IsOfferedInPool(CardInfo c)
		{
			if (!CanUseInDeck(c))
			{
				return false;
			}
			string[] array = ActInfo.AlwaysOffered(ActInfo.Selected);
			foreach (string text in array)
			{
				if (((UnityEngine.Object)(object)c).name == text)
				{
					return true;
				}
			}
			if (c.metaCategories == null)
			{
				return false;
			}
			CardMetaCategory[] array2 = ActInfo.OfferedCategories(ActInfo.Selected);
			foreach (CardMetaCategory item in array2)
			{
				if (c.metaCategories.Contains(item))
				{
					return true;
				}
			}
			return false;
		}

		public static void LogPlayableButUnoffered(List<CardInfo> all)
		{
			List<string> list = (from c in all
				where (UnityEngine.Object)(object)c != null && CanUseInDeck(c) && !IsOfferedInPool(c)
				select ((UnityEngine.Object)(object)c).name into n
				orderby n
				select n).ToList();
			if (list.Count != 0)
			{
				string text = string.Join(", ", list.Take(60).ToArray());
				if (list.Count > 60)
				{
					text += $", ... (+{list.Count - 60} more)";
				}
				InscryptionMP.Trace.Info($"[deck] playable here but not offered ({list.Count}): {text}");
			}
		}
	}
	[HarmonyPatch]
	internal static class DrawOrder
	{
		private static bool InOrder
		{
			get
			{
				if (VersusMode.InMatch)
				{
					return MatchRules.Live.Draw == CardDraw.InOrder;
				}
				return false;
			}
		}

		[HarmonyPatch(typeof(Deck), "Draw", new Type[] { typeof(CardInfo) })]
		[HarmonyPrefix]
		private static bool TopOfDeck(Deck __instance, CardInfo specificCard, ref CardInfo __result)
		{
			if (!InOrder)
			{
				return true;
			}
			List<CardInfo> cards = __instance.Cards;
			if (cards == null || cards.Count == 0)
			{
				return true;
			}
			if ((UnityEngine.Object)(object)specificCard != null && cards.Contains(specificCard))
			{
				return true;
			}
			__result = cards[0];
			cards.RemoveAt(0);
			InscryptionMP.Trace.Info($"[draw] top of deck: {((UnityEngine.Object)(object)__result).name} ({cards.Count} left)");
			return false;
		}

		[HarmonyPatch(typeof(Deck), "GetFairHand", new Type[]
		{
			typeof(int),
			typeof(bool),
			typeof(List<CardInfo>)
		})]
		[HarmonyPrefix]
		private static bool OpeningHandInOrder(Deck __instance, int numCards, List<CardInfo> existingHand, ref List<CardInfo> __result)
		{
			if (!InOrder)
			{
				return true;
			}
			List<CardInfo> list = new List<CardInfo>();
			if (existingHand != null)
			{
				list.AddRange(existingHand);
			}
			foreach (CardInfo card in __instance.Cards)
			{
				if (list.Count >= numCards)
				{
					break;
				}
				if (existingHand == null || !existingHand.Contains(card))
				{
					list.Add(card);
				}
			}
			__result = list;
			InscryptionMP.Trace.Info("[draw] opening hand in deck order: " + Describe(list));
			return false;
		}

		internal static string Describe(IList<CardInfo> cards)
		{
			if (cards == null || cards.Count == 0)
			{
				return "(none)";
			}
			string[] array = new string[cards.Count];
			for (int i = 0; i < cards.Count; i++)
			{
				array[i] = (((UnityEngine.Object)(object)cards[i] == null) ? "?" : ((UnityEngine.Object)(object)cards[i]).name);
			}
			return string.Join(", ", array);
		}
	}
	[HarmonyPatch]
	internal static class LatchSync
	{
		private const float ChoiceTimeout = 30f;

		private static PlayableCard _latcher;

		private static bool _inFallback;

		private static readonly MethodInfo VanillaAi = AccessTools.Method(typeof(Latch), "AISelectTarget");

		[HarmonyPatch(typeof(Latch), "OnPreDeathAnimation")]
		[HarmonyPrefix]
		private static void NoteWhoseLatcher(Latch __instance)
		{
			_latcher = ((__instance != null) ? __instance.GetComponent<PlayableCard>() : null);
		}

		[HarmonyPatch(typeof(PlayableCard), "AddTemporaryMod")]
		[HarmonyPostfix]
		private static void TellPeerWhereWeLatched(PlayableCard __instance, CardModificationInfo mod)
		{
			if (mod != null && mod.fromLatch && VersusMode.InMatch && Net.Connected && Net.PeerSpeaksV3 && !(__instance == null) && !(_latcher == null) && !_latcher.OpponentCard)
			{
				CardSlot slot = __instance.Slot;
				if (!(slot == null))
				{
					InscryptionMP.Trace.Info("[latch] we latched onto " + Name(__instance) + " in " + string.Format("{0} slot {1} - telling the peer", slot.IsPlayerSlot ? "our" : "their", slot.Index));
					Net.Send(Protocol.LatchTarget(slot.IsPlayerSlot, slot.Index));
				}
			}
		}

		[HarmonyPatch(typeof(Latch), "AISelectTarget")]
		[HarmonyPrefix]
		private static bool UsePeersChoice(Latch __instance, List<CardSlot> validTargets, Action<CardSlot> chosenCallback, ref IEnumerator __result)
		{
			if (_inFallback)
			{
				return true;
			}
			if (!VersusMode.InMatch)
			{
				return true;
			}
			__result = TakePeersChoice(__instance, validTargets, chosenCallback);
			return false;
		}

		private static IEnumerator TakePeersChoice(Latch latch, List<CardSlot> validTargets, Action<CardSlot> chosenCallback)
		{
			if (!Net.PeerSpeaksV3)
			{
				InscryptionMP.Trace.Info("[latch] peer is on an older protocol - letting the AI choose");
				yield return RunVanillaAi(latch, validTargets, chosenCallback);
				yield break;
			}
			InscryptionMP.Trace.Info("[latch] waiting for the peer to say where they latched");
			float deadline = Time.realtimeSinceStartup + 30f;
			bool arrived = false;
			bool theirSide = false;
			int index = -1;
			while (Time.realtimeSinceStartup < deadline)
			{
				if (Net.TryTakeLatch(out theirSide, out index))
				{
					arrived = true;
					break;
				}
				if (!VersusMode.InMatch)
				{
					yield break;
				}
				yield return new WaitForEndOfFrame();
			}
			if (!arrived)
			{
				InscryptionMP.Trace.Warn("[latch] peer never said - letting the AI choose");
				yield return RunVanillaAi(latch, validTargets, chosenCallback);
				yield break;
			}
			CardSlot cardSlot = Resolve(theirSide, index);
			if (cardSlot == null || cardSlot.Card == null || !validTargets.Contains(cardSlot))
			{
				InscryptionMP.Trace.Warn("[latch] peer latched onto a slot we can't use " + string.Format("({0} {1}) - letting the AI choose", theirSide ? "their" : "our", index));
				yield return RunVanillaAi(latch, validTargets, chosenCallback);
			}
			else
			{
				InscryptionMP.Trace.Info("[latch] peer latched onto " + Name(cardSlot.Card) + " in " + string.Format("{0} slot {1}", theirSide ? "their" : "our", index));
				chosenCallback(cardSlot);
				yield return new WaitForSeconds(0.1f);
			}
		}

		private static CardSlot Resolve(bool sendersOwnSide, int index)
		{
			BoardManager instance = Singleton<BoardManager>.Instance;
			if (instance == null)
			{
				return null;
			}
			List<CardSlot> list = (sendersOwnSide ? instance.OpponentSlotsCopy : instance.PlayerSlotsCopy);
			if (list == null || index < 0 || index >= list.Count)
			{
				return null;
			}
			return list[index];
		}

		private static IEnumerator RunVanillaAi(Latch latch, List<CardSlot> validTargets, Action<CardSlot> chosenCallback)
		{
			if (VanillaAi == null || latch == null)
			{
				yield break;
			}
			IEnumerator enumerator = null;
			_inFallback = true;
			try
			{
				enumerator = VanillaAi.Invoke(latch, new object[2] { validTargets, chosenCallback }) as IEnumerator;
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Error("[latch] could not run the vanilla AI: " + ex.Message);
			}
			finally
			{
				_inFallback = false;
			}
			if (enumerator != null)
			{
				yield return enumerator;
			}
		}

		private static string Name(PlayableCard card)
		{
			if (!((UnityEngine.Object)(object)card?.Info != null))
			{
				return "a card";
			}
			return ((UnityEngine.Object)(object)card.Info).name;
		}
	}
	public static class Lobby
	{
		private static volatile int _peerAct;

		private static volatile bool _peerReady;

		private static volatile bool _myReady;

		private static volatile bool _announcePending;

		private static int _announcedAt;

		private const int ReannounceMs = 2000;

		public static MatchAct? PeerAct
		{
			get
			{
				int peerAct = _peerAct;
				if (peerAct != 0)
				{
					return (MatchAct)peerAct;
				}
				return null;
			}
		}

		public static MatchAct MyAct => ActInfo.Selected;

		public static bool MyReady => _myReady;

		public static bool PeerReady => _peerReady;

		public static bool Negotiating
		{
			get
			{
				if (!Net.Connected)
				{
					return false;
				}
				if (PeerAct.HasValue)
				{
					return true;
				}
				return Net.PeerSpeaksV4;
			}
		}

		public static bool ActAgreed
		{
			get
			{
				if (PeerAct.HasValue)
				{
					return PeerAct.Value == MyAct;
				}
				return false;
			}
		}

		public static int ReadyCount => (MyReady ? 1 : 0) + (PeerReady ? 1 : 0);

		public static bool BothReady
		{
			get
			{
				if (MyReady)
				{
					return PeerReady;
				}
				return false;
			}
		}

		public static string Blocker
		{
			get
			{
				if (Net.HandshakeError != null)
				{
					return "双方需要使用相同版本的本模组。";
				}
				if (!Net.Connected)
				{
					return "还没有连接到对手。";
				}
				if (!DeckStore.IsValid)
				{
					return "你的" + ActInfo.UiName(MyAct) + "卡组需要 " + 6 + "-" + DeckStore.MaxCards + " 张牌。";
				}
				if (!Negotiating)
				{
					return null;
				}
				if (!PeerAct.HasValue)
				{
					return "等待对手选择章节。";
				}
				if (!ActAgreed)
				{
					return "对方想玩" + ActInfo.UiName(PeerAct.Value) + "——需要选择同一章节才能开始。";
				}
				return null;
			}
		}

		public static bool CanReady
		{
			get
			{
				if (Net.Connected)
				{
					return Blocker == null;
				}
				return false;
			}
		}

		public static int VotesFor(MatchAct act)
		{
			int num = ((MyAct == act) ? 1 : 0);
			if (PeerAct.HasValue && PeerAct.Value == act)
			{
				num++;
			}
			return num;
		}

		public static void ChooseAct(MatchAct act)
		{
			bool num = ActInfo.Selected != act;
			ActInfo.Selected = act;
			SteamTransport.PublishSelectedAct();
			if (num && MyReady)
			{
				SetReady(ready: false);
			}
			_announcePending = true;
		}

		public static void ToggleReady()
		{
			if (MyReady || CanReady)
			{
				SetReady(!MyReady);
			}
		}

		public static void SetReady(bool ready)
		{
			if (_myReady != ready)
			{
				_myReady = ready;
				_announcePending = true;
				InscryptionMP.Trace.Info("[lobby] we are " + (ready ? "ready" : "no longer ready"));
			}
		}

		public static void NotePeerAct(MatchAct act)
		{
			_peerAct = (int)act;
			InscryptionMP.Trace.Info("[lobby] opponent wants " + ActInfo.Name(act));
			if (!ActAgreed && MyReady)
			{
				SetReady(ready: false);
			}
		}

		public static void NotePeerReady(bool ready)
		{
			_peerReady = ready;
			InscryptionMP.Trace.Info("[lobby] opponent is " + (ready ? "ready" : "no longer ready"));
		}

		public static void NoteRulesChanged()
		{
			_announcePending = true;
			if (MyReady || _peerReady)
			{
				SetReady(ready: false);
				_peerReady = false;
				InscryptionMP.Trace.Info("[lobby] match rules changed - both players are no longer ready");
			}
		}

		public static void ResetForNewPeer()
		{
			Dual.ResetRoom();
			_peerAct = 0;
			_peerReady = false;
			_myReady = false;
			_announcePending = true;
			MatchRules.ForgetPeer();
			Player.ForgetPeer();
			InscryptionMP.Chat.Clear();
			VersusMode.ForgetLastResult();
		}

		public static void Reset()
		{
			ResetForNewPeer();
		}

		public static void NoteMatchStarting()
		{
			_myReady = false;
			_peerReady = false;
		}

		public static void Tick(MonoBehaviour host)
		{
			if (!Net.Connected || VersusMode.InMatch || VersusMode.PendingStart || RunSession.Active)
			{
				return;
			}
			bool flag = !PeerAct.HasValue && Net.PeerSpeaksV4 && Environment.TickCount - _announcedAt > 2000;
			if (_announcePending || flag)
			{
				_announcePending = false;
				_announcedAt = Environment.TickCount;
				Net.Send(Protocol.Vote(MyAct));
				Net.Send(Protocol.Ready(MyReady));
				if (Net.IsHost)
				{
					string announcement = MatchRules.Announcement;
					if (announcement != null)
					{
						Net.Send(announcement);
					}
				}
			}
			if (Net.IsHost && Negotiating && ActAgreed && BothReady)
			{
				InscryptionMP.Trace.Info("[lobby] both players are ready - starting the match");
				VersusMode.StartAnywhere(host);
			}
		}
	}
	public static class Match
	{
		private static List<CardInfo> _cache;

		public static bool Active => VersusMode.InMatch;

		public static List<CardInfo> Deck
		{
			get
			{
				if (RunSession.IsRunBattle)
				{
					return RunSession.BuildBattleDeck();
				}
				if (_cache != null)
				{
					return new List<CardInfo>(_cache);
				}
				List<CardInfo> list = new List<CardInfo>();
				foreach (string item in DeckStore.Deck)
				{
					string text = DeckStore.BaseName(item);
					CardInfo cardInfo = Cards.ByName(text);
					if ((UnityEngine.Object)(object)cardInfo == null)
					{
						InscryptionMP.Trace.Warn("[match] card '" + text + "' did not resolve - skipping");
					}
					else if (!DeckStore.CanUseInDeck(cardInfo, ActInfo.Current))
					{
						InscryptionMP.Trace.Warn("[match] '" + text + "' can't be drawn in " + ActInfo.Name(ActInfo.Current) + " - leaving it out");
					}
					else
					{
						string[] array = DeckStore.SigilsOf(item);
						if (array.Length != 0)
						{
							cardInfo = WithSigils(cardInfo, array);
						}
						list.Add(cardInfo);
					}
				}
				InscryptionMP.Trace.Info($"[match] built versus deck with {list.Count} cards, in order: " + InscryptionMP.DrawOrder.Describe(list));
				_cache = list;
				return new List<CardInfo>(_cache);
			}
		}

		private static CardInfo WithSigils(CardInfo info, string[] sigils)
		{
			CardInfo cardInfo = info.Clone() as CardInfo;
			if ((UnityEngine.Object)(object)cardInfo == null)
			{
				return info;
			}
			CardModificationInfo cardModificationInfo = new CardModificationInfo
			{
				singletonId = "inscryptionmp-deck-sigils"
			};
			List<string> list = new List<string>();
			foreach (string text in sigils)
			{
				if (!Enum.IsDefined(typeof(Ability), text))
				{
					InscryptionMP.Trace.Warn("[match] '" + ((UnityEngine.Object)(object)info).name + "' asks for unknown sigil '" + text + "' - ignoring");
				}
				else
				{
					Ability item = (Ability)Enum.Parse(typeof(Ability), text);
					if (!cardInfo.Abilities.Contains(item))
					{
						cardModificationInfo.abilities.Add(item);
						list.Add(text);
					}
				}
			}
			if (cardModificationInfo.abilities.Count == 0)
			{
				return info;
			}
			cardInfo.Mods.Add(cardModificationInfo);
			InscryptionMP.Trace.Info("[match] " + ((UnityEngine.Object)(object)info).name + " carries added sigil(s): " + string.Join(", ", list.ToArray()));
			return cardInfo;
		}

		public static void Reset()
		{
			_cache = null;
		}
	}
	public enum MatchAct
	{
		Act1 = 1,
		Act2,
		Act3
	}
	[HarmonyPatch]
	internal static class MatchEnd
	{
		[HarmonyPatch(typeof(TurnManager), "TransitionToNextGameState")]
		[HarmonyPrefix]
		private static bool InterceptEnd(TurnManager __instance)
		{
			if (!VersusMode.InMatch)
			{
				return true;
			}
			VersusMode.Finish(__instance, __instance.PlayerWon, "战斗已结束");
			return false;
		}

		[HarmonyPatch(typeof(TurnManager), "CleanupPhase")]
		[HarmonyPostfix]
		private static IEnumerator EndWithoutFlowManager(IEnumerator __result, TurnManager __instance)
		{
			while (__result.MoveNext())
			{
				yield return __result.Current;
			}
			if (VersusMode.InMatch && !ActInfo.HasFlowManager(ActInfo.Current))
			{
				InscryptionMP.Trace.Info("[end] no flow manager in this act - finishing the match here");
				VersusMode.Finish(__instance, __instance.PlayerWon, "战斗已结束");
			}
		}
	}
	[HarmonyPatch]
	internal static class MatchLock
	{
		[HarmonyPatch(typeof(GameFlowManager), "TransitionToFirstPerson")]
		[HarmonyPrefix]
		private static bool BlockStandingUp()
		{
			if (!VersusMode.InMatch)
			{
				return true;
			}
			return false;
		}

		[HarmonyPatch(typeof(Part1GameFlowManager), "SceneSpecificInitialization")]
		[HarmonyPrefix]
		private static bool SkipPart1SceneIntro()
		{
			if (!VersusMode.InMatch && !VersusMode.PendingStart)
			{
				return true;
			}
			ItemsManager instance = Singleton<ItemsManager>.Instance;
			if (instance != null)
			{
				instance.SetSlotsAtEdge(atEdge: true, immediate: true);
			}
			ExplorableAreaManager instance2 = Singleton<ExplorableAreaManager>.Instance;
			if (instance2 != null)
			{
				instance2.SetHangingLightShadowStrength(0.5f, 0f);
			}
			InscryptionMP.Trace.Info("[lock] skipping Part 1 scene intro - a match is starting");
			return false;
		}

		[HarmonyPatch(typeof(Part3GameFlowManager), "SceneSpecificInitialization")]
		[HarmonyPrefix]
		private static bool SkipPart3SceneIntro()
		{
			if (!VersusMode.InMatch && !VersusMode.PendingStart)
			{
				return true;
			}
			InscryptionMP.Trace.Info("[lock] skipping Part 3 scene intro - a match is starting");
			return false;
		}

		[HarmonyPatch(typeof(GameFlowManager), "TransitionTo")]
		[HarmonyPrefix]
		private static bool BlockInternalTransition(GameState gameState, ref IEnumerator __result)
		{
			if (!VersusMode.InMatch && !VersusMode.PendingStart)
			{
				return true;
			}
			if (gameState == GameState.CardBattle)
			{
				return true;
			}
			InscryptionMP.Trace.Warn($"[lock] blocked internal transition to {gameState} during a match");
			__result = Nothing();
			return false;
		}

		[HarmonyPatch(typeof(MenuController), "ReturnToStartScreen")]
		[HarmonyPrefix]
		private static void LeavingByTheOtherDoor()
		{
			VersusMode.NoteLeftByGame("游戏已返回标题画面");
		}

		private static IEnumerator Nothing()
		{
			yield break;
		}

		[HarmonyPatch(typeof(GameFlowManager), "TransitionToGameState")]
		[HarmonyPrefix]
		private static bool BlockStateChange(GameState gameState)
		{
			if (!VersusMode.InMatch)
			{
				return true;
			}
			if (gameState == GameState.CardBattle)
			{
				return true;
			}
			InscryptionMP.Trace.Warn($"[lock] blocked transition to {gameState} during match");
			return false;
		}
	}
	public static class MatchRules
	{
		private static ConfigEntry<string> _saved;

		public static Rules _desired = Rules.Default;

		private static Rules? _fromHost;

		public static Rules _live = Rules.Default;

		public static Rules Desired => _desired;

		public static bool WeDecide
		{
			get
			{
				if (Net.Connected)
				{
					return Net.IsHost;
				}
				return true;
			}
		}

		public static bool CustomOn => Effective.Custom;

		public static bool DowngradedForPeer
		{
			get
			{
				if (Net.Connected && Net.IsHost && !Net.PeerSpeaksV5)
				{
					return _desired.Custom;
				}
				return false;
			}
		}

		public static Rules Effective
		{
			get
			{
				if (RunSession.Active)
				{
					return Fix11.Expedition(Rules.Default);
				}
				Rules result = (_desired.Custom ? _desired : Keeping(Rules.Default, _desired.Custom));
				if (!Net.Connected)
				{
					return result;
				}
				if (!Net.PeerSpeaksV5)
				{
					return Rules.Default;
				}
				if (Net.IsHost)
				{
					return result;
				}
				return _fromHost ?? Rules.Default;
			}
		}

		public static Rules Live
		{
			get
			{
				if (!VersusMode.InMatch)
				{
					return Effective;
				}
				return _live;
			}
		}

		public static string Announcement
		{
			get
			{
				if (!Net.PeerSpeaksV5)
				{
					return null;
				}
				return StoatEgg.Announce(Protocol.RulesLine(Effective.Encode()));
			}
		}

		public static void Bind(ConfigEntry<string> entry)
		{
			_saved = entry;
			_desired = Rules.Decode(entry.Value);
			InscryptionMP.Trace.Info("[rules] loaded: " + _desired.Encode());
		}

		public static void Adopt(string payload)
		{
			if (WeDecide)
			{
				_desired = Rules.Decode(payload);
				InscryptionMP.Trace.Info("[rules] adopted: " + _desired.Encode());
				Changed();
			}
		}

		public static Rules Keeping(Rules b, bool custom)
		{
			b.Custom = custom;
			return b;
		}

		public static void Lock()
		{
			_live = Effective;
			InscryptionMP.Trace.Info("[rules] match locked to " + _live.Encode());
		}

		public static void SetCustom(bool on)
		{
			if (WeDecide && _desired.Custom != on)
			{
				_desired.Custom = on;
				InscryptionMP.Trace.Info("[rules] custom rules " + (on ? "on" : "off"));
				Changed();
			}
		}

		public static bool Cycle(string key, int delta)
		{
			if (!WeDecide)
			{
				return false;
			}
			RuleBook.Dial dial = RuleBook.Find(key);
			if (dial == null)
			{
				return false;
			}
			int num = dial.Choices.Length;
			int num2 = (dial.IndexOf(_desired) + delta % num + num) % num;
			_desired = dial.WithIndex(_desired, num2);
			_desired.Custom = true;
			InscryptionMP.Trace.Info("[rules] " + dial.Label + " is now " + dial.Choices[num2]);
			Changed();
			return true;
		}

		public static void ResetToDefaults()
		{
			if (WeDecide)
			{
				bool custom = _desired.Custom;
				_desired = Keeping(Rules.Default, custom);
				InscryptionMP.Trace.Info("[rules] reset to the game's own rules");
				StoatEgg.Reset();
				Changed();
			}
		}

		public static void Changed()
		{
			Persist();
			Lobby.NoteRulesChanged();
		}

		public static void Persist()
		{
			try
			{
				if (_saved != null)
				{
					_saved.Value = _desired.Encode();
				}
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Warn("[rules] could not save: " + ex.Message);
			}
		}

		public static void NoteHostRules(string payload)
		{
			StoatEgg.Receive(payload);
			Rules rules = Rules.Decode(payload);
			if (Net.Connected && Net.IsHost)
			{
				InscryptionMP.Trace.Warn("[rules] ignoring rules from a peer while hosting");
				return;
			}
			bool num = !_fromHost.HasValue || !_fromHost.Value.SameAs(rules);
			_fromHost = rules;
			if (num)
			{
				InscryptionMP.Trace.Info("[rules] host set: " + rules.Encode());
				Lobby.NoteRulesChanged();
			}
		}

		public static void ForgetPeer()
		{
			StoatEgg.Forget();
			_fromHost = null;
		}
	}
	[HarmonyPatch]
	internal static class MatchSeed
	{
		private static readonly System.Random Dice = new System.Random();

		public static int Current { get; private set; }

		public static void Roll()
		{
			Current = Dice.Next(1, 1000000);
			InscryptionMP.Trace.Info($"[seed] this match deals from seed offset {Current}");
		}

		[HarmonyPatch(typeof(SaveFile), "GetCurrentRandomSeed")]
		[HarmonyPostfix]
		private static void PerMatch(ref int __result)
		{
			if (VersusMode.InMatch)
			{
				__result += Current;
			}
		}
	}
	[HarmonyPatch]
	internal static class MatchSummary
	{
		private static int _ourPlays;

		private static int _theirPlays;

		private static int? _finalBalance;

		private static float _startedAt;

		public static string Text { get; private set; }

		public static void Begin()
		{
			_ourPlays = (_theirPlays = 0);
			_finalBalance = null;
			_startedAt = Time.realtimeSinceStartup;
		}

		public static void NotePlay(bool mine)
		{
			if (mine)
			{
				_ourPlays++;
			}
			else
			{
				_theirPlays++;
			}
		}

		public static void End(bool weWon, string reason)
		{
			LifeManager instance = Singleton<LifeManager>.Instance;
			TurnManager instance2 = Singleton<TurnManager>.Instance;
			int num = Mathf.Max(1, Mathf.RoundToInt((Time.realtimeSinceStartup - _startedAt) / 60f));
			List<string> list = new List<string>();
			if (instance2 != null && instance2.TurnNumber > 0)
			{
				list.Add("第 " + instance2.TurnNumber + " 回合");
			}
			list.Add(num + " 分钟");
			if (_finalBalance.HasValue || instance != null)
			{
				int num2 = _finalBalance ?? instance.Balance;
				list.Add("天秤 " + ((num2 > 0) ? ("+" + num2) : num2.ToString()) + " / " + MatchRules.Live.DamageToWin);
			}
			list.Add("出牌 " + _ourPlays + " - " + _theirPlays);
			Text = string.Join("   ", list.ToArray());
			if (InscryptionMP.ScaleSync.Corrections > 0)
			{
				Text = Text + "\n天秤重新同步了 " + InscryptionMP.ScaleSync.Corrections + " 次——详情见日志";
			}
			InscryptionMP.Trace.Info("[summary] " + (weWon ? "won" : "lost") + " (" + reason + "): " + Text.Replace("\n", " | "));
		}

		public static void Forget()
		{
			Text = null;
		}

		[HarmonyPatch(typeof(LifeManager), "CleanUp")]
		[HarmonyPrefix]
		private static void KeepFinalScale(LifeManager __instance)
		{
			if (VersusMode.InMatch && __instance != null)
			{
				_finalBalance = __instance.Balance;
			}
		}
	}
	[HarmonyPatch]
	internal static class MenuCardEntry
	{
		private const string CardName = "InscryptionMP_MultiplayerCard";

		private static MenuCard _card;

		[HarmonyPatch(typeof(MenuController), "Start")]
		[HarmonyPostfix]
		private static void AddCard(MenuController __instance)
		{
			InscryptionMP.Trace.Info("[menucard] MenuController.Start - queueing card");
			__instance.StartCoroutine(AddCardWhenReady(__instance));
		}

		[HarmonyPatch(typeof(MenuController), "TweenInCards")]
		[HarmonyPrefix]
		private static void AddBeforeTween(MenuController __instance)
		{
			InscryptionMP.Trace.Info("[menucard] TweenInCards - ensuring our card exists");
			Build(__instance);
		}

		private static IEnumerator AddCardWhenReady(MenuController controller)
		{
			yield return null;
			Build(controller);
		}

		private static void Build(MenuController controller)
		{
			try
			{
				if (!IsTitleScreen(controller))
				{
					return;
				}
				if (AccessTools.Field(typeof(MenuController), "cards")?.GetValue(controller) is List<MenuCard> { Count: not 0 } list)
				{
					if (!list.Exists((MenuCard c) => c != null && c.name == "InscryptionMP_MultiplayerCard"))
					{
						DropHiddenAscensionCard(list);
						InscryptionMP.Trace.Info("[menucard] row: " + Describe(list));
						MenuCard menuCard = PickTemplate(list);
						if (!(menuCard == null))
						{
							MenuCard menuCard2 = UnityEngine.Object.Instantiate(menuCard, menuCard.transform.parent);
							menuCard2.name = "InscryptionMP_MultiplayerCard";
							Vector3 vector = NextPosition(list);
							menuCard2.transform.localPosition = vector;
							menuCard2.ReInitPosition(vector);
							Retitle(menuCard2, "双人对战");
							TintBorder(menuCard2, new Color(0.95f, 0.35f, 0.28f));
							GiveDistinctArt(menuCard2, list);
							list.Add(menuCard2);
							_card = menuCard2;
							CentreRow(list);
							InscryptionMP.Trace.Info("[menucard] added the multiplayer card at x=" + vector.x.ToString("0.00"));
						}
					}
				}
				else
				{
					InscryptionMP.Trace.Warn("[menucard] no menu cards to clone from");
				}
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Error("[menucard] could not add the card: " + ex.Message);
			}
		}

		private static bool IsTitleScreen(MenuController controller)
		{
			PauseMenu instance = PauseMenu.instance;
			if (instance != null)
			{
				MenuController menuController = AccessTools.Field(typeof(PauseMenu), "menuController")?.GetValue(instance) as MenuController;
				if (menuController != null && menuController == controller)
				{
					InscryptionMP.Trace.Info("[menucard] that controller is the pause menu - leaving it alone");
					return false;
				}
			}
			if (AccessTools.Field(typeof(MenuController), "cards")?.GetValue(controller) is List<MenuCard> list && list.Exists((MenuCard c) => c != null && (c.MenuAction == MenuAction.Concede || c.MenuAction == MenuAction.ReturnToStartMenu)))
			{
				InscryptionMP.Trace.Info("[menucard] that row concedes or exits a run - not the title screen");
				return false;
			}
			return true;
		}

		private static void DropHiddenAscensionCard(List<MenuCard> cards)
		{
			if (!StoryEventsData.EventCompleted(StoryEvent.ChapterSelectUnlocked))
			{
				int num = cards.RemoveAll((MenuCard c) => c != null && c.MenuAction == MenuAction.EnterAscension);
				if (num > 0)
				{
					InscryptionMP.Trace.Info("[menucard] ignoring " + num + " locked ascension card(s)");
				}
			}
		}

		private static string Describe(List<MenuCard> cards)
		{
			StringBuilder stringBuilder = new StringBuilder();
			foreach (MenuCard card in cards)
			{
				if (!(card == null))
				{
					stringBuilder.Append(card.MenuAction).Append("@").Append(card.transform.localPosition.x.ToString("0.00"))
						.Append(" ");
				}
			}
			return stringBuilder.ToString();
		}

		private static float RowPitch(List<MenuCard> cards)
		{
			List<float> list = new List<float>();
			foreach (MenuCard card in cards)
			{
				if (card != null)
				{
					list.Add(card.transform.localPosition.x);
				}
			}
			list.Sort();
			float num = float.MaxValue;
			for (int i = 1; i < list.Count; i++)
			{
				float num2 = list[i] - list[i - 1];
				if (num2 > 0.05f && num2 < num)
				{
					num = num2;
				}
			}
			if (num != float.MaxValue)
			{
				return num;
			}
			return 1.2f;
		}

		private static MenuCard PickTemplate(List<MenuCard> cards)
		{
			MenuCard menuCard = null;
			foreach (MenuCard card in cards)
			{
				if (!(card == null) && !card.IsAscensionCard && !card.Locked)
				{
					if (card.MenuAction == MenuAction.Options)
					{
						return card;
					}
					if (menuCard == null)
					{
						menuCard = card;
					}
				}
			}
			if (menuCard == null)
			{
				InscryptionMP.Trace.Warn("[menucard] no suitable card to clone");
			}
			return menuCard;
		}

		private static Vector3 NextPosition(List<MenuCard> cards)
		{
			MenuCard menuCard = null;
			float num = float.MinValue;
			foreach (MenuCard card in cards)
			{
				if (!(card == null))
				{
					float x = card.transform.localPosition.x;
					if (x > num)
					{
						num = x;
						menuCard = card;
					}
				}
			}
			if (menuCard == null)
			{
				return Vector3.zero;
			}
			Vector3 localPosition = menuCard.transform.localPosition;
			return new Vector3(localPosition.x + RowPitch(cards), localPosition.y, localPosition.z);
		}

		private static void Retitle(MenuCard card, string title)
		{
			Set(card, "titleSprite", null);
			Set(card, "lockedTitleSprite", null);
			Set(card, "titleText", title);
			Set(card, "titleLocId", "");
			Set(card, "permanentlyLocked", false);
			Set(card, "lockBeforeStoryEvent", false);
			Set(card, "lockAfterStoryEvent", false);
			Set(card, "isAscensionCard", false);
		}

		private static void TintBorder(MenuCard card, Color c)
		{
			Set(card, "defaultBorderColor", c);
			card.SetBorderColor(c);
		}

		private static void TintFace(MenuCard card, Color tint)
		{
			SpriteRenderer[] componentsInChildren = card.GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
			StringBuilder stringBuilder = new StringBuilder();
			SpriteRenderer[] array = componentsInChildren;
			foreach (SpriteRenderer spriteRenderer in array)
			{
				if (!(spriteRenderer == null))
				{
					stringBuilder.Append(spriteRenderer.name).Append(" | ");
					if (!spriteRenderer.name.ToLowerInvariant().Contains("border"))
					{
						spriteRenderer.color = tint;
					}
				}
			}
			InscryptionMP.Trace.Info($"[menucard] renderers: {stringBuilder}");
		}

		private static void CentreRow(List<MenuCard> cards)
		{
			if (cards.Count < 2)
			{
				return;
			}
			float num = (0f - RowPitch(cards)) * 0.5f;
			foreach (MenuCard card in cards)
			{
				if (!(card == null))
				{
					Vector3 localPosition = card.transform.localPosition;
					localPosition.x += num;
					card.transform.localPosition = localPosition;
					card.ReInitPosition(localPosition);
				}
			}
			InscryptionMP.Trace.Info($"[menucard] recentred the row by {num:0.00}");
		}

		private static void GiveDistinctArt(MenuCard clone, List<MenuCard> cards)
		{
			SpriteRenderer component = clone.GetComponent<SpriteRenderer>();
			if (component == null)
			{
				return;
			}
			List<string> list = new List<string>();
			foreach (MenuCard card in cards)
			{
				if (!(card == null))
				{
					SpriteRenderer component2 = card.GetComponent<SpriteRenderer>();
					if (component2?.sprite != null)
					{
						list.Add(component2.sprite.name);
					}
				}
			}
			string[] array = new string[2] { "menucard_concede", "menucard_library" };
			Sprite sprite = null;
			Sprite sprite2 = null;
			StringBuilder stringBuilder = new StringBuilder();
			Sprite[] array2 = Resources.FindObjectsOfTypeAll<Sprite>();
			foreach (Sprite sprite3 in array2)
			{
				if (sprite3 == null || !sprite3.name.StartsWith("menucard_") || sprite3.name.Contains("_greyed") || sprite3.name.Contains("_flash"))
				{
					continue;
				}
				stringBuilder.Append(sprite3.name).Append(" | ");
				if (!list.Contains(sprite3.name))
				{
					if (Array.IndexOf(array, sprite3.name) == 0)
					{
						sprite = sprite3;
						break;
					}
					if (sprite == null && Array.IndexOf(array, sprite3.name) > 0)
					{
						sprite = sprite3;
					}
					if (sprite2 == null)
					{
						sprite2 = sprite3;
					}
				}
			}
			if (sprite == null)
			{
				sprite = sprite2;
			}
			InscryptionMP.Trace.Info($"[menucard] menucard sprites: {stringBuilder}");
			if (sprite == null)
			{
				InscryptionMP.Trace.Warn("[menucard] no unused card art - tinting instead");
				TintFace(clone, new Color(1f, 0.66f, 0.16f));
				return;
			}
			Sprite sprite4 = InscryptionMP.VersusCardArt.Build(sprite);
			component.sprite = sprite4 ?? sprite;
			component.color = ((sprite4 != null) ? Color.white : new Color(0.72f, 0.2f, 0.16f));
			InscryptionMP.Trace.Info("[menucard] using '" + sprite.name + "' as the card face");
		}

		private static void Set(MenuCard card, string field, object value)
		{
			FieldInfo fieldInfo = AccessTools.Field(typeof(MenuCard), field);
			if (fieldInfo == null)
			{
				InscryptionMP.Trace.Warn("[menucard] MenuCard." + field + " not found");
			}
			else
			{
				fieldInfo.SetValue(card, value);
			}
		}

		[HarmonyPatch(typeof(MenuController), "OnCardReachedSlot")]
		[HarmonyPrefix]
		private static bool InterceptOurCard(MenuController __instance, MenuCard card)
		{
			if (card == null || _card == null || card != _card)
			{
				return true;
			}
			InscryptionMP.Trace.Info("[menucard] multiplayer card slotted - opening the panel");
			try
			{
				AccessTools.Property(typeof(MenuController), "DoingCardTransition")?.SetValue(__instance, false, null);
				__instance.ResetToDefaultState();
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Error("[menucard] could not restore the menu: " + ex.Message);
			}
			MpMenu.OpenFromMenuCard();
			return false;
		}
	}
	public class MpMenu : MonoBehaviour
	{
		public enum Page
		{
			Home,
			Online,
			Local,
			Deck,
			Rules,
			Run
		}

		internal static string Ip = "127.0.0.1";

		internal static string PortText = 27333.ToString();

		private const float PanelW = 560f;

		public float _measuredH = 300f;

		public float _barH = 110f;

		public bool _open;

		public bool _matchWasActive;

		public Page _page;

		public string _draft = "";

		public Vector2 _chatScroll;

		public string _explaining;

		public Rect _rect;

		public Vector2 _lobbyScroll;

		public GUIStyle _chip;

		public GUIStyle _label;

		public GUIStyle _dim;

		public GUIStyle _header;

		public GUIStyle _section;

		public GUIStyle _field;

		public GUIStyle _button;

		public GUIStyle _small;

		public GUIStyle _primary;

		public GUIStyle _quiet;

		public GUIStyle _warn;

		public GUIStyle _resultText;

		public GUIStyle _good;

		public GUIStyle _busy;

		public GUIStyle _close;

		public GUIStyle _pageLabel;

		public GUIStyle _countLabel;

		public GUIStyle _version;

		public GUIStyle _seat;

		public GUIStyle _seatState;

		public GUIStyle _seatReady;

		public GUIStyle _chatLine;

		public GUIStyle _chatMine;

		public GUIStyle _chatSystem;

		public GUIStyle _chatHead;

		public GUIStyle _scoreName;

		public GUIStyle _scoreNum;

		public GUIStyle _scoreTurn;

		public GUIStyle _arrow;

		public GUIStyle _dialValue;

		public GUIStyle _vote;

		public GUIStyle _voteBoth;

		public GUIStyle _chipState;

		public GUIStyle _chipInfo;

		public Texture2D _panelBg;

		public Texture2D _chipBg;

		public Texture2D _accent;

		private static readonly Color Ink = new Color(0.055f, 0.048f, 0.042f, 0.97f);

		private static readonly Color InkSoft = new Color(0.105f, 0.092f, 0.078f, 1f);

		private static readonly Color Bone = new Color(0.93f, 0.9f, 0.83f, 1f);

		private static readonly Color BoneDim = new Color(0.6f, 0.57f, 0.51f, 1f);

		private static readonly Color BoneFaint = new Color(0.4f, 0.38f, 0.35f, 1f);

		private static readonly Color Gold = new Color(0.84f, 0.64f, 0.28f, 1f);

		public static readonly Color GoldSoft = new Color(0.84f, 0.64f, 0.28f, 0.28f);

		private static readonly Color Rust = new Color(0.72f, 0.34f, 0.26f, 1f);

		private static readonly Color Moss = new Color(0.45f, 0.74f, 0.36f, 1f);

		private static Font _gameFont;

		private static bool _fontSearched;

		private const float ScoreBarW = 640f;

		public float _barScale = 2f;

		public readonly List<string> _said = new List<string>();

		public float _orderH = 60f;

		private const float MaxScale = 2f;

		private const float MinScale = 0.8f;

		public float _panelScale = 2f;

		public float _viewScale = 2f;

		private const float CardBarW = 860f;

		private const float Pad = 24f;

		private const float Gap = 14f;

		private const float Section = 22f;

		private const float ButtonRowHeight = 44f;

		private const float ChatW = 330f;

		private const float ChatLogH = 132f;

		public bool _chatOpen;

		public int _chatSeen;

		public bool _refocusChat;

		private static MpMenu _instance;

		public Vector2 _runDeckScroll;

		public bool _runWasConnected;

		public static int ParsedPort
		{
			get
			{
				if (!int.TryParse(PortText, out var result) || result <= 0 || result >= 65536)
				{
					return 27333;
				}
				return result;
			}
		}

		public static bool ChatHasFocus { get; set; }

		public bool Unread => InscryptionMP.Chat.Count > _chatSeen;

		public void Update()
		{
			InscryptionMP.Background.Tick();
			InscryptionMP.Chat.Pump();
			SteamTransport.Poll();
			EmoteKeys();
			if (Input.GetKeyDown(KeyCode.F7) && (!RunSession.Active || VersusMode.InMatch || VersusMode.PendingStart))
			{
				if (NativeDeckBuilder.IsOpen)
				{
					NativeDeckBuilder.Close();
				}
				else
				{
					_open = !_open;
				}
			}
			if (Input.GetKeyDown(KeyCode.F8) && !RunSession.Active)
			{
				if (Lobby.Negotiating)
				{
					Lobby.ToggleReady();
				}
				else
				{
					VersusMode.StartAnywhere(this);
				}
			}
			if (Input.GetKeyDown(KeyCode.F12))
			{
				if (RunSession.Active)
				{
					if (VersusMode.InMatch || VersusMode.PendingStart)
					{
						VersusMode.Abort(this);
					}
					else
					{
						RunSession.Leave();
					}
				}
				else
				{
					VersusMode.Abort(this);
				}
			}
			VersusMode.TickPendingStart(this);
			NativeDeckBuilder.TickPendingOpen(this);
			Lobby.Tick(this);
			RunSession.Tick(this);
			RunAuto.Tick(this);
			if (_open && !NativeDeckBuilder.IsOpen && !VersusMode.InMatch && !Net.Connected && !Net.Running)
			{
				SteamTransport.AutoRefresh();
			}
			bool flag = VersusMode.InMatch || VersusMode.PendingStart;
			if (flag && !_matchWasActive)
			{
				_open = false;
			}
			_matchWasActive = flag;
			if (Net.PendingStartRequest.HasValue)
			{
				MatchAct value = Net.PendingStartRequest.Value;
				Net.PendingStartRequest = null;
				if (!VersusMode.InMatch && !VersusMode.PendingStart)
				{
					ActInfo.Current = value;
					ActInfo.Selected = value;
					InscryptionMP.Trace.Info("[versus] peer started a " + ActInfo.Name(value) + " match - joining");
					VersusMode.StartAnywhere(this, tellPeer: false);
				}
			}
			if (Trail.WaitForCleanup(Net.PendingResult).HasValue)
			{
				bool value2 = Net.PendingResult.Value;
				Net.PendingResult = null;
				if (VersusMode.InMatch)
				{
					VersusMode.Finish(this, value2, "对手已提交结果");
				}
			}
			if (VersusMode.InMatch && !VersusMode.PendingStart && Singleton<TurnManager>.Instance == null)
			{
				VersusMode.NoteLeftByGame("已离开战斗场景");
			}
			if (VersusMode.InMatch && !Net.Connected)
			{
				VersusMode.NoteDisconnected();
			}
			if (VersusMode.InMatch && Net.Connected && VersusMode.Suspended)
			{
				VersusMode.NoteReconnected();
			}
			VersusMode.TickSuspension(this);
			RunUiTick();
		}

		public void EmoteKeys()
		{
			if (NativeDeckBuilder.IsOpen || ChatHasFocus || !Net.Connected || !VersusMode.InMatch)
			{
				return;
			}
			for (int i = 0; i < InscryptionMP.Chat.Emotes.Length; i++)
			{
				if (Input.GetKeyDown((KeyCode)(49 + i)) || Input.GetKeyDown((KeyCode)(257 + i)))
				{
					InscryptionMP.Chat.Emote(i);
					break;
				}
			}
		}

		public void Frame(Rect r, Color c, float t = 1f)
		{
			Color color = GUI.color;
			GUI.color = c;
			GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), Texture2D.whiteTexture);
			GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), Texture2D.whiteTexture);
			GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), Texture2D.whiteTexture);
			GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), Texture2D.whiteTexture);
			GUI.color = color;
		}

		public static Texture2D Solid(Color c)
		{
			Texture2D texture2D = new Texture2D(1, 1);
			texture2D.SetPixel(0, 0, c);
			texture2D.Apply();
			texture2D.hideFlags = HideFlags.HideAndDontSave;
			return texture2D;
		}

		public static Font ChineseOsFont()
		{
			return NativeInk.Body();
		}

		public static Font GameFont()
		{
			return NativeInk.Body();
		}

		public void ApplyFont()
		{
			Font font = GameFont();
			if (font == null)
			{
				return;
			}
			GUIStyle[] array = new GUIStyle[34]
			{
				_chip, _label, _dim, _small, _header, _section, _field, _button, _primary, _quiet,
				_warn, _good, _busy, _close, _resultText, _chipState, _chipInfo, _pageLabel, _countLabel, _vote,
				_voteBoth, _version, _seat, _seatState, _seatReady, _chatLine, _chatMine, _chatSystem, _chatHead, _arrow,
				_dialValue, _scoreName, _scoreNum, _scoreTurn
			};
			foreach (GUIStyle gUIStyle in array)
			{
				if (gUIStyle != null)
				{
					gUIStyle.font = font;
					if (!font.dynamic)
					{
						gUIStyle.fontSize = 0;
					}
				}
			}
		}

		public void EnsureStyles()
		{
			if (_chip != null)
			{
				return;
			}
			_panelBg = Solid(Ink);
			_chipBg = Solid(new Color(Ink.r, Ink.g, Ink.b, 0.93f));
			_accent = Solid(Gold);
			GUIStyle gUIStyle = NativeInk.Copy(GUI.skin.label);
			gUIStyle.fontSize = 17;
			gUIStyle.normal.textColor = Bone;
			_label = gUIStyle;
			GUIStyle gUIStyle2 = NativeInk.Copy(_label);
			gUIStyle2.fontSize = 16;
			gUIStyle2.normal.textColor = BoneDim;
			_dim = gUIStyle2;
			GUIStyle gUIStyle3 = NativeInk.Copy(_label);
			gUIStyle3.fontSize = 14;
			gUIStyle3.normal.textColor = BoneDim;
			_small = gUIStyle3;
			_chip = NativeInk.Copy(_label);
			GUIStyle gUIStyle4 = NativeInk.Copy(GUI.skin.label);
			gUIStyle4.fontSize = 24;
			gUIStyle4.fontStyle = FontStyle.Bold;
			gUIStyle4.padding = new RectOffset(0, 0, 0, 0);
			gUIStyle4.normal.textColor = Bone;
			_header = gUIStyle4;
			GUIStyle gUIStyle5 = NativeInk.Copy(GUI.skin.label);
			gUIStyle5.fontSize = 13;
			gUIStyle5.fontStyle = FontStyle.Bold;
			gUIStyle5.padding = new RectOffset(0, 0, 0, 4);
			gUIStyle5.normal.textColor = Gold;
			_section = gUIStyle5;
			GUIStyle gUIStyle6 = NativeInk.Copy(GUI.skin.textField);
			gUIStyle6.fontSize = 17;
			gUIStyle6.padding = new RectOffset(10, 10, 8, 8);
			gUIStyle6.normal.textColor = Bone;
			gUIStyle6.normal.background = Solid(InkSoft);
			gUIStyle6.focused.textColor = Color.white;
			gUIStyle6.focused.background = Solid(new Color(0.16f, 0.14f, 0.12f, 1f));
			_field = gUIStyle6;
			GUIStyle gUIStyle7 = NativeInk.Copy(GUI.skin.button);
			gUIStyle7.fontSize = 16;
			gUIStyle7.padding = new RectOffset(14, 14, 10, 10);
			gUIStyle7.normal.textColor = Bone;
			gUIStyle7.normal.background = Solid(InkSoft);
			gUIStyle7.hover.textColor = Color.white;
			gUIStyle7.hover.background = Solid(new Color(0.17f, 0.15f, 0.12f, 1f));
			gUIStyle7.active.textColor = Gold;
			gUIStyle7.active.background = Solid(new Color(0.22f, 0.19f, 0.15f, 1f));
			_button = gUIStyle7;
			GUIStyle gUIStyle8 = NativeInk.Copy(_button);
			gUIStyle8.fontSize = 17;
			gUIStyle8.fontStyle = FontStyle.Bold;
			gUIStyle8.normal.textColor = new Color(0.1f, 0.08f, 0.05f);
			gUIStyle8.normal.background = Solid(Gold);
			gUIStyle8.hover.textColor = new Color(0.06f, 0.05f, 0.03f);
			gUIStyle8.hover.background = Solid(new Color(0.95f, 0.74f, 0.36f, 1f));
			gUIStyle8.active.textColor = Color.black;
			gUIStyle8.active.background = Solid(new Color(1f, 0.83f, 0.48f, 1f));
			_primary = gUIStyle8;
			GUIStyle gUIStyle9 = NativeInk.Copy(_button);
			gUIStyle9.fontSize = 14;
			gUIStyle9.padding = new RectOffset(10, 10, 7, 7);
			gUIStyle9.normal.textColor = BoneDim;
			gUIStyle9.normal.background = Solid(new Color(0.085f, 0.075f, 0.065f, 1f));
			gUIStyle9.hover.textColor = Bone;
			gUIStyle9.hover.background = Solid(new Color(0.14f, 0.125f, 0.105f, 1f));
			_quiet = gUIStyle9;
			GUIStyle gUIStyle10 = NativeInk.Copy(_quiet);
			gUIStyle10.fontSize = 15;
			gUIStyle10.fontStyle = FontStyle.Bold;
			gUIStyle10.normal.textColor = Rust;
			gUIStyle10.normal.background = Solid(new Color(0.13f, 0.07f, 0.06f, 1f));
			gUIStyle10.hover.textColor = Color.white;
			gUIStyle10.hover.background = Solid(new Color(0.45f, 0.16f, 0.12f, 1f));
			_close = gUIStyle10;
			GUIStyle gUIStyle11 = NativeInk.Copy(_label);
			gUIStyle11.alignment = TextAnchor.MiddleCenter;
			gUIStyle11.fontStyle = FontStyle.Bold;
			gUIStyle11.padding = new RectOffset(0, 0, 0, 0);
			gUIStyle11.margin = new RectOffset(0, 0, 0, 0);
			gUIStyle11.normal.textColor = Bone;
			_pageLabel = gUIStyle11;
			GUIStyle gUIStyle12 = NativeInk.Copy(_pageLabel);
			gUIStyle12.alignment = TextAnchor.MiddleRight;
			_countLabel = gUIStyle12;
			GUIStyle gUIStyle13 = NativeInk.Copy(_label);
			gUIStyle13.fontSize = 17;
			gUIStyle13.wordWrap = false;
			_seat = gUIStyle13;
			GUIStyle gUIStyle14 = NativeInk.Copy(_label);
			gUIStyle14.fontSize = 14;
			gUIStyle14.fontStyle = FontStyle.Bold;
			gUIStyle14.alignment = TextAnchor.MiddleRight;
			gUIStyle14.wordWrap = false;
			gUIStyle14.normal.textColor = BoneFaint;
			_seatState = gUIStyle14;
			GUIStyle gUIStyle15 = NativeInk.Copy(_seatState);
			gUIStyle15.normal.textColor = Gold;
			_seatReady = gUIStyle15;
			GUIStyle gUIStyle16 = NativeInk.Copy(GUI.skin.label);
			gUIStyle16.fontSize = 17;
			gUIStyle16.wordWrap = false;
			gUIStyle16.padding = new RectOffset(0, 0, 0, 0);
			gUIStyle16.normal.textColor = Bone;
			_scoreName = gUIStyle16;
			GUIStyle gUIStyle17 = NativeInk.Copy(_scoreName);
			gUIStyle17.fontSize = 22;
			gUIStyle17.fontStyle = FontStyle.Bold;
			_scoreNum = gUIStyle17;
			GUIStyle gUIStyle18 = NativeInk.Copy(_scoreName);
			gUIStyle18.fontSize = 19;
			gUIStyle18.fontStyle = FontStyle.Bold;
			gUIStyle18.alignment = TextAnchor.MiddleCenter;
			_scoreTurn = gUIStyle18;
			GUIStyle gUIStyle19 = NativeInk.Copy(GUI.skin.label);
			gUIStyle19.fontSize = 13;
			gUIStyle19.fontStyle = FontStyle.Bold;
			gUIStyle19.alignment = TextAnchor.MiddleLeft;
			gUIStyle19.wordWrap = false;
			gUIStyle19.padding = new RectOffset(2, 2, 0, 0);
			gUIStyle19.normal.textColor = Gold;
			gUIStyle19.hover.textColor = Bone;
			_chatHead = gUIStyle19;
			GUIStyle gUIStyle20 = NativeInk.Copy(_small);
			gUIStyle20.fontSize = 14;
			gUIStyle20.wordWrap = true;
			gUIStyle20.normal.textColor = Bone;
			_chatLine = gUIStyle20;
			GUIStyle gUIStyle21 = NativeInk.Copy(_chatLine);
			gUIStyle21.normal.textColor = BoneDim;
			_chatMine = gUIStyle21;
			GUIStyle gUIStyle22 = NativeInk.Copy(_chatLine);
			gUIStyle22.fontStyle = FontStyle.Italic;
			gUIStyle22.normal.textColor = BoneFaint;
			_chatSystem = gUIStyle22;
			GUIStyle gUIStyle23 = NativeInk.Copy(_button);
			gUIStyle23.fontSize = 15;
			gUIStyle23.padding = new RectOffset(0, 0, 8, 8);
			gUIStyle23.alignment = TextAnchor.MiddleCenter;
			_arrow = gUIStyle23;
			GUIStyle gUIStyle24 = NativeInk.Copy(_label);
			gUIStyle24.fontSize = 16;
			gUIStyle24.fontStyle = FontStyle.Bold;
			gUIStyle24.alignment = TextAnchor.MiddleCenter;
			gUIStyle24.wordWrap = false;
			gUIStyle24.normal.textColor = Bone;
			_dialValue = gUIStyle24;
			GUIStyle gUIStyle25 = NativeInk.Copy(_small);
			gUIStyle25.alignment = TextAnchor.MiddleRight;
			gUIStyle25.wordWrap = false;
			_version = gUIStyle25;
			GUIStyle gUIStyle26 = NativeInk.Copy(GUI.skin.label);
			gUIStyle26.fontSize = 12;
			gUIStyle26.fontStyle = FontStyle.Bold;
			gUIStyle26.alignment = TextAnchor.UpperCenter;
			gUIStyle26.padding = new RectOffset(0, 0, 2, 0);
			gUIStyle26.normal.textColor = BoneFaint;
			_vote = gUIStyle26;
			GUIStyle gUIStyle27 = NativeInk.Copy(_vote);
			gUIStyle27.normal.textColor = Gold;
			_voteBoth = gUIStyle27;
			GUIStyle gUIStyle28 = NativeInk.Copy(_small);
			gUIStyle28.normal.textColor = Rust;
			_warn = gUIStyle28;
			GUIStyle gUIStyle29 = NativeInk.Copy(_small);
			gUIStyle29.normal.textColor = Gold;
			_good = gUIStyle29;
			GUIStyle gUIStyle30 = NativeInk.Copy(_small);
			gUIStyle30.normal.textColor = BoneDim;
			_busy = gUIStyle30;
			GUIStyle gUIStyle31 = NativeInk.Copy(_label);
			gUIStyle31.fontSize = 18;
			gUIStyle31.fontStyle = FontStyle.Bold;
			gUIStyle31.normal.textColor = Gold;
			_resultText = gUIStyle31;
			GUIStyle gUIStyle32 = NativeInk.Copy(GUI.skin.label);
			gUIStyle32.fontSize = 21;
			gUIStyle32.fontStyle = FontStyle.Bold;
			gUIStyle32.padding = new RectOffset(0, 0, 0, 0);
			gUIStyle32.normal.textColor = Bone;
			_chipState = gUIStyle32;
			GUIStyle gUIStyle33 = NativeInk.Copy(GUI.skin.label);
			gUIStyle33.fontSize = 15;
			gUIStyle33.padding = new RectOffset(0, 0, 0, 0);
			gUIStyle33.normal.textColor = BoneDim;
			_chipInfo = gUIStyle33;
			GUIStyle[] array = new GUIStyle[14]
			{
				_countLabel, _pageLabel, _section, _chipState, _chipInfo, _vote, _voteBoth, _header, _label, _dim,
				_seat, _seatState, _seatReady, _dialValue
			};
			foreach (GUIStyle gUIStyle34 in array)
			{
				if (gUIStyle34 != null)
				{
					gUIStyle34.wordWrap = false;
				}
			}
			ApplyFont();
		}

		public void OnGUI()
		{
			EnsureStyles();
			if (NativeDeckBuilder.IsOpen)
			{
				_viewScale = FitWidth(908f);
				Matrix4x4 matrix = GUI.matrix;
				GUI.matrix = Matrix4x4.Scale(new Vector3(_viewScale, _viewScale, 1f));
				DrawCardViewHint();
				GUI.matrix = matrix;
				DrawChatWindow();
				DrawCursor();
			}
			else if (!_open)
			{
				Matrix4x4 matrix2 = GUI.matrix;
				if (VersusMode.InMatch)
				{
					_barScale = FitWidth(700f);
					GUI.matrix = Matrix4x4.Scale(new Vector3(_barScale, _barScale, 1f));
					DrawScoreBar();
				}
				else
				{
					float num = FitWidth(460f);
					GUI.matrix = Matrix4x4.Scale(new Vector3(num, num, 1f));
					DrawChip();
				}
				GUI.matrix = matrix2;
				DrawChatWindow();
				DrawCursor();
			}
			else
			{
				_panelScale = FitScale(608f, _measuredH + 28f);
				float num2 = (float)Screen.width / _panelScale;
				float num3 = (float)Screen.height / _panelScale;
				_rect = new Rect((num2 - 560f) * 0.5f, (num3 - _measuredH) * 0.5f, 560f, _measuredH);
				NativeInk.Backdrop();
				Matrix4x4 matrix3 = GUI.matrix;
				GUI.matrix = Matrix4x4.Scale(new Vector3(_panelScale, _panelScale, 1f));
				GUI.BeginGroup(_rect);
				DrawWindow(0);
				GUI.EndGroup();
				GUI.matrix = matrix3;
				DrawChatWindow();
				DrawCursor();
			}
		}

		public Color StateColour()
		{
			if (VersusMode.Suspended)
			{
				return Rust;
			}
			if (VersusMode.InMatch)
			{
				if (!TurnOrder.IsMyTurn)
				{
					return BoneDim;
				}
				return Gold;
			}
			if (Net.Connected)
			{
				return Bone;
			}
			if (Net.Running)
			{
				return BoneDim;
			}
			return BoneFaint;
		}

		public static string StateText()
		{
			if (VersusMode.Suspended)
			{
				return "对手已离开";
			}
			if (VersusMode.InMatch)
			{
				if (!TurnOrder.IsMyTurn)
				{
					return "已锁定";
				}
				return "共同布置";
			}
			if (Net.Connected)
			{
				if (!Lobby.Negotiating)
				{
					return "已连接";
				}
				return "大厅中  " + Lobby.ReadyCount + "/2";
			}
			if (Net.Running)
			{
				if (!Net.IsHost)
				{
					return "连接中";
				}
				return "创建大厅中";
			}
			return "离线";
		}

		public static string DetailText()
		{
			if (VersusMode.Suspended)
			{
				return "在 " + Mathf.CeilToInt(VersusMode.SuspendedSecondsLeft) + " 秒内重连可保留对战";
			}
			if (VersusMode.InMatch)
			{
				return ScalesText();
			}
			if (Net.Connected)
			{
				if (!Lobby.Negotiating)
				{
					return "按 F7 开始对战";
				}
				if (Lobby.BothReady)
				{
					return "正在开始…";
				}
				if (Lobby.MyReady)
				{
					return "等待对手准备";
				}
				return Lobby.Blocker ?? ("按 F7 开始" + ActInfo.UiName(Lobby.MyAct) + "对战");
			}
			if (Net.Running)
			{
				if (!Net.IsHost)
				{
					return null;
				}
				return "等待对手加入";
			}
			return "按 F7 查找对局";
		}

		public static string ScalesText()
		{
			LifeManager instance = Singleton<LifeManager>.Instance;
			if (instance == null)
			{
				return null;
			}
			int balance = instance.Balance;
			return ((balance == 0) ? "天平持平" : ((balance > 0) ? ("你领先 " + balance) : ("对手领先 " + -balance))) + "，还差 " + instance.DamageUntilPlayerWin + " 点赢下本场";
		}

		public void DrawScoreBar()
		{
			if (Trail.Bar(Player.LocalName, Player.PeerName, MatchRules.Live.DamageToWin, CanEndTurn(), VersusMode.Suspended))
			{
				Singleton<TurnManager>.Instance.OnCombatBellRang();
			}
		}

		public static bool CanEndTurn()
		{
			if (!VersusMode.InMatch || VersusMode.Suspended || !TurnOrder.IsMyTurn)
			{
				return false;
			}
			TurnManager instance = Singleton<TurnManager>.Instance;
			PlayerHand instance2 = Singleton<PlayerHand>.Instance;
			if (instance != null && instance.PlayerCanInitiateCombat && instance2 != null)
			{
				return !instance2.ChoosingSlot;
			}
			return false;
		}

		public void Side(Rect r, string name, int lead, int goal, bool rightAligned)
		{
			Color textColor = ((lead > 0) ? Moss : ((lead < 0) ? Rust : BoneDim));
			string text = ((lead > 0) ? ("+" + lead) : lead.ToString());
			GUIStyle gUIStyle = NativeInk.Copy(_scoreNum);
			gUIStyle.alignment = TextAnchor.MiddleRight;
			gUIStyle.normal.textColor = textColor;
			GUIStyle style = gUIStyle;
			GUIStyle gUIStyle2 = NativeInk.Copy(_scoreName);
			gUIStyle2.alignment = TextAnchor.MiddleLeft;
			gUIStyle2.normal.textColor = BoneDim;
			GUIStyle style2 = gUIStyle2;
			GUIStyle gUIStyle3 = NativeInk.Copy(_scoreName);
			gUIStyle3.alignment = (rightAligned ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
			GUIStyle style3 = gUIStyle3;
			float num = (rightAligned ? r.x : (r.xMax - 86f));
			GUI.Label(new Rect(num, r.y, 46f, r.height), text, style);
			GUI.Label(new Rect(num + 46f + 4f, r.y, 36f, r.height), "/ " + goal, style2);
			GUI.Label(new Rect(rightAligned ? (r.x + 86f + 10f) : r.x, r.y, r.width - 86f - 10f, r.height), name, style3);
		}

		public void DrawChip()
		{
			string text = StateText();
			string text2 = DetailText();
			bool num = Notice.Visible && !Echoes(Notice.Text, text2) && !Echoes(Notice.Text, text);
			GUIStyle gUIStyle = NativeInk.Copy(_chipState);
			gUIStyle.normal.textColor = StateColour();
			GUIStyle gUIStyle2 = gUIStyle;
			Vector2 vector = gUIStyle2.CalcSize(new GUIContent(text));
			Vector2 vector2 = (string.IsNullOrEmpty(text2) ? Vector2.zero : _chipInfo.CalcSize(new GUIContent(text2)));
			Vector2 vector3 = (num ? NoticeStyle().CalcSize(new GUIContent(Notice.Text)) : Vector2.zero);
			float width = Mathf.Max(Mathf.Max(vector.x, Mathf.Max(vector2.x, vector3.x)) + 32f, 200f);
			float num2 = 24f + vector.y;
			if (vector2.y > 0f)
			{
				num2 += 6f + vector2.y;
			}
			if (num)
			{
				num2 += 6f + vector3.y;
			}
			Rect rect = new Rect(14f, 14f, width, num2);
			GUI.DrawTexture(rect, _chipBg);
			Frame(rect, GoldSoft);
			float x = rect.x + 16f;
			float num3 = rect.y + 12f;
			float width2 = rect.width - 32f;
			GUI.Label(new Rect(x, num3, width2, vector.y), text, gUIStyle2);
			num3 += vector.y + 6f;
			if (vector2.y > 0f)
			{
				GUI.Label(new Rect(x, num3, width2, vector2.y), text2, _chipInfo);
				num3 += vector2.y + 6f;
			}
			if (num)
			{
				GUI.Label(new Rect(x, num3, width2, vector3.y), Notice.Text, NoticeStyle());
			}
		}

		public GUIStyle NoticeStyle()
		{
			return StyleFor(Notice.Kind);
		}

		public GUIStyle StyleFor(NoticeKind kind)
		{
			return kind switch
			{
				NoticeKind.Bad => _warn,
				NoticeKind.Good => _good,
				NoticeKind.Busy => _busy,
				_ => _small,
			};
		}

		public void Say(string text, GUIStyle style)
		{
			if (!string.IsNullOrEmpty(text) && !AlreadySaid(text))
			{
				_said.Add(text);
				GUILayout.Label(text, style);
			}
		}

		public static string Bare(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return "";
			}
			StringBuilder stringBuilder = new StringBuilder(text.Length);
			foreach (char c in text)
			{
				if (char.IsLetterOrDigit(c))
				{
					stringBuilder.Append(char.ToLowerInvariant(c));
				}
			}
			return stringBuilder.ToString();
		}

		public static bool Echoes(string a, string b)
		{
			string text = Bare(a);
			string text2 = Bare(b);
			if (text.Length == 0 || text2.Length == 0)
			{
				return false;
			}
			if (text == text2)
			{
				return true;
			}
			if (text2.Length >= 8 && text.Contains(text2))
			{
				return true;
			}
			if (text.Length >= 8)
			{
				return text2.Contains(text);
			}
			return false;
		}

		public bool AlreadySaid(string text)
		{
			foreach (string item in _said)
			{
				if (Echoes(text, item))
				{
					return true;
				}
			}
			return false;
		}

		public void DrawNotice()
		{
			if (Notice.Visible && !AlreadySaid(Notice.Text))
			{
				GUILayout.Space(6f);
				GUILayout.Label(Notice.Text, NoticeStyle());
			}
		}

		public void DrawCursor()
		{
		}

		public void DrawCursor(Rect _unused)
		{
		}

		public void DrawCardViewHint()
		{
			if (NativeInk.DeckEscape())
			{
				NativeDeckBuilder.Close();
				return;
			}
			bool poolMode = NativeDeckBuilder.PoolMode;
			bool sigilMode = NativeDeckBuilder.SigilMode;
			bool hasSelection = NativeDeckBuilder.HasSelection;
			string label = (sigilMode ? ("为 " + RunSession.DisplayName(NativeDeckBuilder.SigilCardName) + " 添加印记") : (poolMode ? "点击加牌 · 自动保存 · Esc 返回" : (hasSelection ? (RunSession.DisplayName(NativeDeckBuilder.SelectedCardName) + " 已选中") : "点击卡牌进行选择")));
			string label2 = (sigilMode ? NativeDeckBuilder.SigilBudget : $"卡组 {DeckStore.Deck.Count}/{DeckStore.MaxCards}");
			Rect r = new Rect(((float)Screen.width / _viewScale - 860f) * 0.5f, 12f, 860f, _barH);
			NativeInk.Legacy(r, _panelBg);
			NativeInk.NoPanelFrame(this, r, GoldSoft, 1f);
			GUILayout.BeginArea(new Rect(r.x + 14f, r.y + 14f, r.width - 28f, 400f));
			GUILayout.BeginVertical();
			GUILayout.BeginHorizontal();
			NativeInk.DeckLabel(label, _section, new GUILayoutOption[1] { GUILayout.ExpandWidth(expand: false) });
			GUILayout.FlexibleSpace();
			NativeInk.DeckLabel(label2, _countLabel, new GUILayoutOption[1] { GUILayout.Width(240f) });
			GUILayout.EndHorizontal();
			GUILayout.Space(4f);
			GUILayout.BeginHorizontal();
			if (NativeInk.DeckExit("上一页", _button, new GUILayoutOption[1] { GUILayout.Width(80f) }))
			{
				NativeDeckBuilder.PrevPage();
			}
			GUILayout.Space(12f);
			NativeInk.DeckLabel($"{NativeDeckBuilder.Page + 1} / {NativeDeckBuilder.PageCount}", _pageLabel, new GUILayoutOption[2]
			{
				GUILayout.Width(90f),
				GUILayout.Height(44f)
			});
			GUILayout.Space(12f);
			if (NativeInk.DeckExit("下一页", _button, new GUILayoutOption[1] { GUILayout.Width(80f) }))
			{
				NativeDeckBuilder.NextPage();
			}
			GUILayout.FlexibleSpace();
			if (sigilMode)
			{
				if (NativeInk.DeckExit("返回卡组", _button, new GUILayoutOption[1] { GUILayout.Width(160f) }))
				{
					NativeDeckBuilder.ExitSigilMode();
				}
				GUILayout.Space(8f);
				if (NativeInk.DeckExit("移除卡牌", _quiet, new GUILayoutOption[1] { GUILayout.Width(160f) }))
				{
					NativeDeckBuilder.RemoveTargetCard();
				}
			}
			else if (!poolMode && hasSelection)
			{
				if (NativeInk.DeckExit("添加印记", _primary, new GUILayoutOption[1] { GUILayout.Width(140f) }))
				{
					NativeDeckBuilder.EditSelectedSigils();
				}
				GUILayout.Space(8f);
				if (NativeInk.DeckExit("删除卡牌", _quiet, new GUILayoutOption[1] { GUILayout.Width(140f) }))
				{
					NativeDeckBuilder.DeleteSelected();
				}
				GUILayout.Space(8f);
				if (NativeInk.DeckExit("取消", _quiet, new GUILayoutOption[1] { GUILayout.Width(100f) }))
				{
					NativeDeckBuilder.ClearSelection();
				}
			}
			else if (!poolMode)
			{
				if (NativeInk.DeckExit("浏览全部卡牌", _button, new GUILayoutOption[1] { GUILayout.Width(190f) }))
				{
					NativeDeckBuilder.ToggleMode();
				}
			}
			else if (NativeInk.DeckExit("查看我的卡组", _button, new GUILayoutOption[1] { GUILayout.Width(190f) }))
			{
				NativeDeckBuilder.ToggleMode();
			}
			GUILayout.FlexibleSpace();
			if (NativeInk.DeckExit("退出", _button, new GUILayoutOption[1] { GUILayout.Width(90f) }))
			{
				NativeDeckBuilder.Close();
			}
			GUILayout.EndHorizontal();
			GUILayout.EndVertical();
			if (Event.current.type == EventType.Repaint)
			{
				_barH = GUILayoutUtility.GetLastRect().yMax + 28f;
			}
			GUILayout.EndArea();
			if (!poolMode && DeckStore.Deck.Count == 0)
			{
				Rect r2 = new Rect(((float)Screen.width - 400f) * 0.5f, r.yMax + 16f, 400f, 30f);
				NativeInk.Legacy(r2, _panelBg);
				GUI.Label(new Rect(r2.x + 10f, r2.y + 5f, r2.width, r2.height), "卡组为空", _chip);
			}
			if (!poolMode && !sigilMode && hasSelection)
			{
				DrawOrderBar();
			}
		}

		public void DrawOrderBar()
		{
			float num = (float)Screen.width / _viewScale;
			float num2 = (float)Screen.height / _viewScale;
			Rect rect = new Rect((num - 780f) * 0.5f, num2 - _orderH - 18f, 780f, _orderH);
			GUI.DrawTexture(rect, _panelBg);
			Frame(rect, GoldSoft);
			GUILayout.BeginArea(new Rect(rect.x + 12f, rect.y + 12f, rect.width - 24f, 300f));
			GUILayout.BeginVertical();
			GUILayout.BeginHorizontal();
			GUILayout.Label("抽牌位置   " + NativeDeckBuilder.SelectedPosition, _section, GUILayout.Width(210f));
			GUI.enabled = NativeDeckBuilder.CanMoveSelected(-1);
			if (NativeInk.Option("前移", _quiet, new GUILayoutOption[1] { GUILayout.Width(150f) }))
			{
				NativeDeckBuilder.MoveSelected(-1);
			}
			GUILayout.Space(8f);
			GUI.enabled = NativeDeckBuilder.CanMoveSelected(1);
			if (NativeInk.Option("后移", _quiet, new GUILayoutOption[1] { GUILayout.Width(150f) }))
			{
				NativeDeckBuilder.MoveSelected(1);
			}
			GUI.enabled = true;
			GUILayout.Space(14f);
			GUILayout.Label((MatchRules.Effective.Draw == CardDraw.InOrder) ? "将按此顺序抽到" : "仅在“按顺序抽牌”时生效", _small, GUILayout.Width(200f));
			GUILayout.EndHorizontal();
			GUILayout.EndVertical();
			if (Event.current.type == EventType.Repaint)
			{
				_orderH = GUILayoutUtility.GetLastRect().yMax + 24f;
			}
			GUILayout.EndArea();
		}

		public void DrawWindow(int id)
		{
			Rect r = new Rect(0f, 0f, 560f, _measuredH);
			NativeInk.Legacy(r, _panelBg);
			NativeInk.NoPanelFrame(this, r, GoldSoft, 1f);
			NativeInk.NoPanelFrame(this, new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f), new Color(1f, 1f, 1f, 0.04f), 1f);
			_said.Clear();
			GUILayout.BeginArea(new Rect(24f, 24f, 512f, _measuredH));
			GUILayout.BeginVertical();
			DrawTitle();
			if (VersusMode.InMatch)
			{
				DrawMatchScreen();
			}
			else if (_page == Page.Run && RunSession.Active)
			{
				DrawRunScreen();
			}
			else if (_page == Page.Rules)
			{
				DrawRulesScreen();
			}
			else if (_page == Page.Deck)
			{
				DrawDeckScreen();
			}
			else if (_page == Page.Online)
			{
				DrawOnlineScreen();
			}
			else if (_page == Page.Local)
			{
				DrawLocalScreen();
			}
			else if (Net.Connected)
			{
				DrawLobbyScreen();
			}
			else
			{
				DrawHomeScreen();
			}
			DrawNotice();
			GUILayout.Space(14f);
			GUILayout.Label((!RunSession.Active) ? (Lobby.Negotiating ? "F7 菜单     F8 准备     F12 中止" : "F7 菜单     F8 开始对战     F12 中止") : (VersusMode.InMatch ? "F7 菜单     F12 中止对战" : "事件选择中锁定 F7     F12 离开本局"), _small);
			GUILayout.EndVertical();
			if (Event.current.type == EventType.Repaint)
			{
				_measuredH = GUILayoutUtility.GetLastRect().yMax + 48f;
			}
			GUILayout.EndArea();
		}

		public static float FitWidth(float w)
		{
			return Mathf.Clamp(Mathf.Min(1.12f, (float)Screen.width / Mathf.Max(1f, w)), 0.35f, 1.12f);
		}

		public static float FitScale(float w, float h)
		{
			float b = Mathf.Min((float)Screen.width / Mathf.Max(1f, w), (float)Screen.height / Mathf.Max(1f, h));
			return Mathf.Clamp(Mathf.Min(1.25f, b), 0.35f, 1.25f);
		}

		public void DrawTitle()
		{
			GUILayout.BeginHorizontal();
			GUILayout.Label(RunSession.Active ? "牌桌" : "牌桌", _header);
			GUILayout.FlexibleSpace();
			GUILayout.Label("", _version, GUILayout.Width(70f));
			GUILayout.Space(8f);
			if (NativeInk.Option("X", _close, new GUILayoutOption[2]
			{
				GUILayout.Width(30f),
				GUILayout.Height(24f)
			}))
			{
				_open = false;
			}
			GUILayout.EndHorizontal();
			GUILayout.Space(10f);
			Rule();
			GUILayout.Space(6f);
		}

		public void Rule()
		{
			Rect rect = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(expand: true));
			Color color = GUI.color;
			GUI.color = GoldSoft;
			GUI.DrawTexture(rect, Texture2D.whiteTexture);
			GUI.color = color;
		}

		public bool MenuItem(string label, string caption, bool primary = false)
		{
			bool result = NativeInk.Option(label, primary ? _primary : _button, new GUILayoutOption[1] { GUILayout.Height(39f) });
			GUILayout.Space(3f);
			GUILayout.Label(caption, _small);
			GUILayout.Space(14f);
			return result;
		}

		public bool InfoRow(string label, string value, string action)
		{
			float width = 300f;
			GUILayout.BeginHorizontal();
			GUILayout.Label(label, _section, GUILayout.Width(78f));
			GUILayout.Label(value, _label, GUILayout.Width(width));
			GUILayout.FlexibleSpace();
			bool result = NativeInk.Option(action, _button, new GUILayoutOption[2]
			{
				GUILayout.Width(118f),
				GUILayout.Height(32f)
			});
			GUILayout.EndHorizontal();
			GUILayout.Space(8f);
			return result;
		}

		public void BackRow(string title)
		{
			GUILayout.BeginHorizontal();
			GUILayout.Label(title, _section);
			GUILayout.FlexibleSpace();
			if (NativeInk.Option("返回", _quiet, new GUILayoutOption[1] { GUILayout.Width(90f) }))
			{
				_page = Page.Home;
			}
			GUILayout.EndHorizontal();
			GUILayout.Space(14f);
		}

		public static string DeckSummary()
		{
			int count = DeckStore.Deck.Count;
			return ActInfo.UiName(ActInfo.Selected) + "  ·  " + count + " 张" + (DeckStore.IsValid ? "" : ("   （需要 " + 6 + "-" + DeckStore.MaxCards + " 张）"));
		}

		public void DrawHomeScreen()
		{
			if (Net.HandshakeError != null)
			{
				DrawHandshakeError();
				return;
			}
			if (Net.Running && !Net.Connected)
			{
				DrawWaitingSection();
				return;
			}
			bool available = SteamTransport.Available;
			if (MenuItem("在线联机", available ? "Steam 大厅" : "Steam 未运行，请改用本地/直连。", available))
			{
				_page = Page.Online;
			}
			if (MenuItem("本地/直连", "IP 与端口", !available))
			{
				_page = Page.Local;
			}
			if (MenuItem("编辑普通卡组", DeckSummary()))
			{
				_page = Page.Deck;
			}
			if (MenuItem("普通模式规则", MatchRules.Effective.Custom ? ("自定义  -  " + MatchRules.Effective.Summary()) : "普通模式 · 单局对战"))
			{
				_page = Page.Rules;
			}
			GUILayout.BeginHorizontal();
			GUILayout.FlexibleSpace();
			if (NativeInk.Option("打开日志目录", _quiet, new GUILayoutOption[1] { GUILayout.Width(170f) }))
			{
				InscryptionMP.Trace.OpenFolder();
			}
			GUILayout.EndHorizontal();
		}

		public void DrawOnlineScreen()
		{
			BackRow("在线联机");
			if (Net.Running && !Net.Connected)
			{
				DrawWaitingSection();
			}
			else if (!SteamTransport.Available)
			{
				Say("Steam 未运行，无法创建或查找大厅。", _warn);
				GUILayout.Space(14f);
				if (NativeInk.Option("改用本地/直连", _button, new GUILayoutOption[1] { GUILayout.Height(38f) }))
				{
					_page = Page.Local;
				}
			}
			else
			{
				DrawFindSection();
			}
		}

		public void DrawLocalScreen()
		{
			BackRow("本地/直连");
			if (Net.Running && !Net.Connected)
			{
				DrawWaitingSection();
				return;
			}
			Say("加入时填写房主 IP 和端口", _small);
			GUILayout.Space(14f);
			GUILayout.BeginHorizontal();
			Ip = GUILayout.TextField(Ip, _field);
			GUILayout.Label(":", _label, GUILayout.Width(8f));
			PortText = GUILayout.TextField(PortText, _field, GUILayout.Width(70f));
			GUILayout.EndHorizontal();
			GUILayout.Space(14f);
			GUILayout.BeginHorizontal();
			if (NativeInk.Option("创建主机", _primary, new GUILayoutOption[1] { GUILayout.Height(40f) }))
			{
				Net.Host(ParsedPort);
			}
			GUILayout.Space(8f);
			if (NativeInk.Option("加入", _primary, new GUILayoutOption[1] { GUILayout.Height(40f) }))
			{
				Net.Join(Ip, ParsedPort);
			}
			GUILayout.EndHorizontal();
		}

		public void DrawDeckScreen()
		{
			BackRow("章节与卡组");
			DrawDeckSection();
		}

		public void DrawWaitingSection()
		{
			bool active = SteamTransport.Active;
			GUILayout.BeginHorizontal();
			Say(active ? SteamTransport.Status : Net.StatusLine, StyleFor((!active) ? NoticeKind.Busy : SteamTransport.StatusKind));
			GUILayout.FlexibleSpace();
			if (NativeInk.Option("取消", _quiet, new GUILayoutOption[1] { GUILayout.Width(100f) }))
			{
				Net.Shutdown();
			}
			GUILayout.EndHorizontal();
			if (active && SteamTransport.IsHost)
			{
				Say("对方点“查找大厅”，在列表里选择你的名字。", _small);
			}
		}

		public void DrawFindSection()
		{
			GUILayout.BeginHorizontal();
			if (NativeInk.Option("创建大厅", _primary, new GUILayoutOption[1] { GUILayout.Height(40f) }))
			{
				SteamTransport.HostLobby();
			}
			GUILayout.Space(8f);
			GUI.enabled = !SteamTransport.BusySearching;
			if (NativeInk.Option(SteamTransport.BusySearching ? "搜索中…" : "查找大厅", _primary, new GUILayoutOption[1] { GUILayout.Height(40f) }))
			{
				SteamTransport.RefreshLobbies();
			}
			GUI.enabled = true;
			GUILayout.EndHorizontal();
			GUILayout.Space(6f);
			Say(SteamTransport.Status, StyleFor(SteamTransport.StatusKind));
			if (SteamTransport.Lobbies.Count == 0)
			{
				return;
			}
			GUILayout.Space(6f);
			_lobbyScroll = GUILayout.BeginScrollView(_lobbyScroll, GUILayout.Height(96f));
			foreach (KeyValuePair<CSteamID, string> item in new List<KeyValuePair<CSteamID, string>>(SteamTransport.Lobbies))
			{
				if (NativeInk.Option(item.Value, _button, Array.Empty<GUILayoutOption>()))
				{
					SteamTransport.JoinLobby(item.Key);
				}
			}
			GUILayout.EndScrollView();
		}

		public void DrawDeckSection()
		{
			GUILayout.Label("章节", _section);
			float width = 165.33333f;
			MatchAct[] array = new MatchAct[3]
			{
				MatchAct.Act1,
				MatchAct.Act2,
				MatchAct.Act3
			};
			GUILayout.BeginHorizontal();
			MatchAct[] array2 = array;
			foreach (MatchAct matchAct in array2)
			{
				if (matchAct != MatchAct.Act1)
				{
					GUILayout.Space(8f);
				}
				bool flag = ActInfo.Selected == matchAct;
				int num = DeckStore.CountFor(matchAct);
				if (NativeInk.Option((num < 0) ? ActInfo.UiName(matchAct) : (ActInfo.UiName(matchAct) + "   " + num + " 张"), flag ? _primary : _button, new GUILayoutOption[2]
				{
					GUILayout.Width(width),
					GUILayout.Height(38f)
				}))
				{
					Lobby.ChooseAct(matchAct);
				}
			}
			GUILayout.EndHorizontal();
			if (Lobby.Negotiating)
			{
				GUILayout.BeginHorizontal();
				array2 = array;
				foreach (MatchAct matchAct2 in array2)
				{
					if (matchAct2 != MatchAct.Act1)
					{
						GUILayout.Space(8f);
					}
					int num2 = Lobby.VotesFor(matchAct2);
					GUILayout.Label(num2 switch
					{
						0 => "",
						2 => "双方",
						_ => (Lobby.MyAct == matchAct2) ? "你" : "对方",
					}, (num2 == 2) ? _voteBoth : _vote, GUILayout.Width(width));
				}
				GUILayout.EndHorizontal();
				GUILayout.Space(2f);
				if (Lobby.ActAgreed)
				{
					Say(ActInfo.UiName(Lobby.MyAct) + " 已达成一致 · 2/2", _good);
				}
				else if (Lobby.PeerAct.HasValue)
				{
					Say("对方想玩" + ActInfo.UiName(Lobby.PeerAct.Value) + "", _warn);
				}
				else
				{
					Say("等待对手选择章节…", _busy);
				}
			}
			GUILayout.Space(14f);
			if (NativeInk.Option("打开构筑桌   （" + DeckStore.Deck.Count + "/" + DeckStore.MaxCards + " 张）", _primary, new GUILayoutOption[1] { GUILayout.Height(40f) }))
			{
				OpenCardView();
			}
			GUILayout.Space(8f);
			GUILayout.BeginHorizontal();
			if (NativeInk.Option("复制卡组代码", _quiet, new GUILayoutOption[1] { GUILayout.Height(32f) }))
			{
				CopyDeckCode();
			}
			GUILayout.Space(8f);
			if (NativeInk.Option("粘贴卡组代码", _quiet, new GUILayoutOption[1] { GUILayout.Height(32f) }))
			{
				PasteDeckCode();
			}
			GUILayout.EndHorizontal();
			if (!DeckStore.IsValid)
			{
				Say("卡组需要 " + 6 + "-" + DeckStore.MaxCards + " 张牌。", _warn);
			}
			if (NativeDeckBuilder.LastError != null)
			{
				Say(NativeDeckBuilder.LastError, _warn);
			}
		}

		public static void CopyDeckCode()
		{
			GUIUtility.systemCopyBuffer = DeckCode.Encode(ActInfo.Selected, DeckStore.Deck);
			Notice.Good("已复制" + ActInfo.UiName(ActInfo.Selected) + "卡组代码，可以发给朋友。");
		}

		public static void PasteDeckCode()
		{
			if (!DeckCode.TryDecode(GUIUtility.systemCopyBuffer, out var act, out var entries))
			{
				Notice.Bad("请先复制一个卡组代码——它以 IODECK1- 开头。");
				return;
			}
			if (act != ActInfo.Selected)
			{
				Lobby.ChooseAct(act);
			}
			int num = DeckStore.ReplaceWith(entries);
			if (num == 0)
			{
				Notice.Good("已载入 " + entries.Count + " 张牌的" + ActInfo.UiName(act) + "卡组。");
			}
			else
			{
				Notice.Bad("已载入" + ActInfo.UiName(act) + "卡组，但有 " + num + " 张牌被忽略：它们不适用于该章节或超出卡组上限。");
			}
		}

		public void DrawRulesScreen()
		{
			bool weDecide = MatchRules.WeDecide;
			Rules effective = MatchRules.Effective;
			BackRow(weDecide ? "设置普通模式规则" : "房主的规则");
			float width = 282f;
			RuleBook.Dial[] dials = RuleBook.Dials;
			foreach (RuleBook.Dial dial in dials)
			{
				GUILayout.BeginHorizontal();
				GUILayout.Label(dial.Label, _dim, GUILayout.Width(150f));
				GUI.enabled = weDecide;
				if (NativeInk.Option("<", _arrow, new GUILayoutOption[2]
				{
					GUILayout.Width(34f),
					GUILayout.Height(30f)
				}))
				{
					MatchRules.Cycle(dial.Key, -1);
					_explaining = dial.Key;
				}
				GUILayout.Space(6f);
				GUILayout.Label(dial.TextOf(effective), _dialValue, GUILayout.Width(width), GUILayout.Height(30f));
				GUILayout.Space(6f);
				if (NativeInk.Option(">", _arrow, new GUILayoutOption[2]
				{
					GUILayout.Width(34f),
					GUILayout.Height(30f)
				}))
				{
					MatchRules.Cycle(dial.Key, 1);
					_explaining = dial.Key;
				}
				GUI.enabled = true;
				GUILayout.EndHorizontal();
				GUILayout.Space(2f);
			}
			GUILayout.Space(14f);
			RuleBook.Dial dial2 = ((_explaining == null) ? null : RuleBook.Find(_explaining));
			GUILayout.Label((dial2 != null) ? dial2.Note : "同时布置，双铃结算", _small);
			if (!weDecide)
			{
				GUILayout.Space(14f);
				Say("规则由房主设置", _busy);
				return;
			}
			GUILayout.Space(14f);
			GUILayout.BeginHorizontal();
			if (NativeInk.Option("恢复游戏默认规则", _quiet, new GUILayoutOption[1] { GUILayout.Height(34f) }))
			{
				MatchRules.ResetToDefaults();
				_explaining = null;
			}
			GUILayout.Space(8f);
			if (NativeInk.Option("完成", _primary, new GUILayoutOption[2]
			{
				GUILayout.Width(120f),
				GUILayout.Height(34f)
			}))
			{
				_page = Page.Home;
			}
			GUILayout.EndHorizontal();
			if (!effective.Custom)
			{
				GUILayout.Space(4f);
				Say("使用默认规则", _warn);
			}
		}

		public void DrawLobbyScreen()
		{
			GUILayout.BeginHorizontal();
			GUILayout.Label("大厅", _section);
			GUILayout.FlexibleSpace();
			if (NativeInk.Option("离开", _quiet, new GUILayoutOption[1] { GUILayout.Width(100f) }))
			{
				Net.Shutdown();
				_page = Page.Home;
			}
			GUILayout.EndHorizontal();
			if (Net.HandshakeError != null)
			{
				GUILayout.Space(14f);
				DrawHandshakeError();
				return;
			}
			GUILayout.Space(8f);
			DrawSeats();
			if (VersusMode.LastResult != null)
			{
				GUILayout.Space(14f);
				Say(VersusMode.LastResult, _resultText);
				if (InscryptionMP.MatchSummary.Text != null)
				{
					Say(InscryptionMP.MatchSummary.Text, _small);
				}
			}
			GUILayout.Space(9f);
			string value = ActInfo.UiName(ActInfo.Selected) + ((!Lobby.Negotiating) ? "" : (Lobby.ActAgreed ? "  -  双方已同意" : (Lobby.PeerAct.HasValue ? ("  -  对方想要" + ActInfo.UiName(Lobby.PeerAct.Value)) : "  -  等待对方")));
			if (InfoRow("章节", value, "更改"))
			{
				_page = Page.Deck;
			}
			if (InfoRow("普通卡组", DeckSummary(), "编辑"))
			{
				OpenCardView();
			}
			Rules effective = MatchRules.Effective;
			if (InfoRow("普通规则", effective.Custom ? "自定义" : "游戏默认规则", MatchRules.WeDecide ? "更改" : "查看全部"))
			{
				_explaining = null;
				_page = Page.Rules;
			}
			if (effective.Custom && !effective.IsVanilla)
			{
				GUILayout.Space(-4f);
				Say(effective.Summary(), _good);
				GUILayout.Space(8f);
			}
			if (MatchRules.DowngradedForPeer)
			{
				Say("对方版本较旧，无法接收普通模式规则——本场使用默认规则。", _warn);
			}
			GUILayout.Space(9f);
			DrawRunLobbyEntry();
			GUILayout.Space(9f);
			DrawReadyButton();
		}

		public void DrawSeats()
		{
			Seat(Net.IsHost ? Player.LocalName : Player.PeerName, host: true, Net.IsHost ? Lobby.MyReady : Lobby.PeerReady, Net.IsHost);
			Seat(Net.IsHost ? Player.PeerName : Player.LocalName, host: false, Net.IsHost ? Lobby.PeerReady : Lobby.MyReady, !Net.IsHost);
		}

		public void Seat(string name, bool host, bool ready, bool you)
		{
			GUILayout.BeginHorizontal();
			GUILayout.Label((ready ? "*  " : "-  ") + name + (host ? "   （房主）" : "") + (you ? "   · 你" : ""), _seat);
			GUILayout.FlexibleSpace();
			GUILayout.Label(ready ? "已准备" : "未准备", ready ? _seatReady : _seatState, GUILayout.Width(110f));
			GUILayout.EndHorizontal();
		}

		public void DrawChatWindow()
		{
			if (!Net.Connected)
			{
				return;
			}
			float num = FitWidth(390f);
			Matrix4x4 matrix = GUI.matrix;
			GUI.matrix = Matrix4x4.Scale(new Vector3(num, num, 1f));
			float num2 = (float)Screen.width / num;
			float num3 = (float)Screen.height / num;
			float num4 = (_chatOpen ? 172f : (-10f));
			float num5 = 30f + num4 + 10f;
			float num6 = (_chatOpen ? 330f : 86f);
			Rect rect = new Rect(num2 - num6 - 16f, num3 - num5 - 16f, num6, num5);
			GUI.DrawTexture(rect, _chipBg);
			Frame(rect, (Unread && !_chatOpen) ? Gold : GoldSoft);
			string text = (_chatOpen ? "聊天" : (Unread ? ("聊天 " + (InscryptionMP.Chat.Count - _chatSeen) + "") : "聊天"));
			if (GUI.Button(new Rect(rect.x + 10f, rect.y + 0f, rect.width - 20f, 30f), text + (_chatOpen ? "   -" : " +"), Trail.ChatStyle(_chatHead)))
			{
				_chatOpen = !_chatOpen;
				if (_chatOpen)
				{
					_chatSeen = InscryptionMP.Chat.Count;
				}
			}
			if (!_chatOpen)
			{
				GUI.matrix = matrix;
				return;
			}
			_chatSeen = InscryptionMP.Chat.Count;
			GUILayout.BeginArea(new Rect(rect.x + 10f, rect.y + 30f + 5f, rect.width - 20f, num4));
			_chatScroll = GUILayout.BeginScrollView(_chatScroll, GUILayout.Height(132f));
			if (InscryptionMP.Chat.Count == 0)
			{
				GUILayout.Label(VersusMode.InMatch ? ("按 1-" + InscryptionMP.Chat.Emotes.Length + " 直接发送快捷语。") : "打个招呼。", _chatSystem);
			}
			else
			{
				foreach (InscryptionMP.Chat.Line item in InscryptionMP.Chat.All)
				{
					GUIStyle style = (item.System ? _chatSystem : (item.Mine ? _chatMine : _chatLine));
					GUILayout.Label(item.System ? item.Text : (item.Who + ":  " + item.Text), style);
				}
			}
			GUILayout.EndScrollView();
			GUILayout.Space(4f);
			bool flag = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter) && GUI.GetNameOfFocusedControl() == "mp-chat";
			if (flag)
			{
				Event.current.Use();
			}
			GUILayout.BeginHorizontal();
			GUI.SetNextControlName("mp-chat");
			_draft = GUILayout.TextField(_draft, 120, _field);
			GUILayout.Space(6f);
			bool num7 = NativeInk.Option("发送", _button, new GUILayoutOption[1] { GUILayout.Width(72f) });
			GUILayout.EndHorizontal();
			GUILayout.EndArea();
			ChatHasFocus = GUI.GetNameOfFocusedControl() == "mp-chat";
			if (num7 || flag)
			{
				if (InscryptionMP.Chat.Say(_draft))
				{
					_draft = "";
					GUIUtility.keyboardControl = 0;
					_refocusChat = true;
				}
				_chatSeen = InscryptionMP.Chat.Count;
			}
			if (_refocusChat && Event.current.type == EventType.Repaint)
			{
				_refocusChat = false;
				GUI.FocusControl("mp-chat");
			}
			GUI.matrix = matrix;
		}

		public void DrawReadyButton()
		{
			GUILayout.Label("普通模式 · 单局对战", _section);
			Say("双方准备后开战", _small);
			bool flag = VersusMode.PendingStart || NativeDeckBuilder.PendingOpen;
			if (!Lobby.Negotiating)
			{
				string label = (flag ? "正在开始…" : ((VersusMode.LastResult != null) ? "再来一局" : "开始普通对战"));
				GUI.enabled = DeckStore.IsValid && !flag;
				if (NativeInk.Option(label, _primary, new GUILayoutOption[1] { GUILayout.Height(52f) }))
				{
					VersusMode.StartAnywhere(this);
				}
				GUI.enabled = true;
				GUILayout.Space(4f);
				Say("对方版本较旧——任意一方都可以开始，双方会一起进入。", _small);
				return;
			}
			string blocker = Lobby.Blocker;
			string label2 = ((flag || Lobby.BothReady) ? "正在开始…" : (Lobby.MyReady ? ("等待对手   " + Lobby.ReadyCount + "/2") : ("准备   " + Lobby.ReadyCount + "/2")));
			GUI.enabled = !flag && (Lobby.MyReady || blocker == null);
			if (NativeInk.Option(label2, Lobby.MyReady ? _button : _primary, new GUILayoutOption[1] { GUILayout.Height(52f) }))
			{
				Lobby.ToggleReady();
			}
			GUI.enabled = true;
			GUILayout.Space(4f);
			if (blocker != null)
			{
				Say(blocker, _warn);
			}
			else if (Lobby.MyReady)
			{
				Say("再按一次取消准备。", _small);
			}
			else
			{
				Say("", _small);
			}
		}

		public void DrawMatchScreen()
		{
			GUILayout.Label(TurnOrder.IsMyTurn ? "共同布置" : "已锁定", TurnOrder.IsMyTurn ? _resultText : _label);
			GUILayout.Label(ActInfo.UiName(ActInfo.Current) + "  -  " + Net.StatusLine, _small);
			if (!MatchRules.Live.IsVanilla)
			{
				GUILayout.Space(4f);
				GUILayout.Label(MatchRules.Live.Summary(), _good);
			}
			if (VersusMode.Suspended)
			{
				GUILayout.Space(14f);
				GUILayout.Label("对手已断开连接", _section);
				GUILayout.Label("保留对局 " + Mathf.CeilToInt(VersusMode.SuspendedSecondsLeft) + " 秒。", _small);
				GUILayout.Label("对方重新启动并入局后即可继续，进度不会丢失。", _small);
			}
			GUILayout.Space(14f);
			if (NativeInk.Option(VersusMode.Suspended ? "放弃等待" : "中止对局", _button, new GUILayoutOption[1] { GUILayout.Height(34f) }))
			{
				VersusMode.Abort(this);
			}
		}

		public void DrawHandshakeError()
		{
			GUILayout.Label("版本不兼容", _section);
			GUILayout.Label(Net.HandshakeError, _warn);
			GUILayout.Label("双方需要使用相同版本的本模组。", _small);
		}

		public static void OpenChat()
		{
			if (!(_instance == null))
			{
				_instance._chatOpen = true;
				_instance._refocusChat = true;
			}
		}

		public static void OpenRules()
		{
			if (!(_instance == null))
			{
				_instance._open = true;
				_instance._page = Page.Rules;
			}
		}

		public static void OpenDeckTable()
		{
			if (!(_instance == null))
			{
				_instance.OpenCardView();
			}
		}

		public static void OpenFromMenuCard()
		{
			if (_instance == null)
			{
				InscryptionMP.Trace.Warn("[menu] no panel instance to open");
			}
			else
			{
				_instance._open = true;
			}
		}

		public void Awake()
		{
			_instance = this;
		}

		public void OnDestroy()
		{
			if (_instance == this)
			{
				_instance = null;
			}
		}

		public void OpenCardView()
		{
			_open = false;
			if (NativeDeckBuilder.Available)
			{
				NativeDeckBuilder.Open(this, poolMode: true);
				return;
			}
			NativeDeckBuilder.PendingOpen = true;
			VersusMode.LoadTableOnly();
		}

		public void RunUiTick()
		{
			bool connected = Net.Connected;
			if (connected && !_runWasConnected && (_page == Page.Online || _page == Page.Local))
			{
				_page = Page.Home;
			}
			_runWasConnected = connected;
			if (RunSession.ShowUi)
			{
				_open = true;
				_page = Page.Run;
			}
			else if (!RunSession.Active && _page == Page.Run)
			{
				_page = Page.Home;
			}
		}

		public void DrawRunLobbyEntry()
		{
			GUILayout.Label("远征模式 · 第一章", _section);
			Say("每位玩家初始拥有 " + RunSession.PreferredCandles + " 根蜡烛，每场强制对战前有 " + RunSession.PreferredLayers + " 个事件层。输掉一场熄灭一根蜡烛；先归零的玩家输掉本局。", _small);
			if (Net.IsHost)
			{
				GUILayout.BeginHorizontal();
				GUILayout.Label("蜡烛数", _small, GUILayout.Width(150f));
				GUILayout.FlexibleSpace();
				if (NativeInk.Option("<", _quiet, new GUILayoutOption[1] { GUILayout.Width(36f) }))
				{
					RunSession.CycleCandles(-1);
				}
				GUILayout.Label(RunSession.PreferredCandles.ToString(), _label, GUILayout.Width(36f));
				if (NativeInk.Option(">", _quiet, new GUILayoutOption[1] { GUILayout.Width(36f) }))
				{
					RunSession.CycleCandles(1);
				}
				GUILayout.EndHorizontal();
				GUILayout.BeginHorizontal();
				GUILayout.Label("每场地图层数", _small, GUILayout.Width(200f));
				GUILayout.FlexibleSpace();
				if (NativeInk.Option("<", _quiet, new GUILayoutOption[1] { GUILayout.Width(36f) }))
				{
					RunSession.CycleLayers(-1);
				}
				GUILayout.Label(RunSession.PreferredLayers.ToString(), _label, GUILayout.Width(36f));
				if (NativeInk.Option(">", _quiet, new GUILayoutOption[1] { GUILayout.Width(36f) }))
				{
					RunSession.CycleLayers(1);
				}
				GUILayout.EndHorizontal();
				GUILayout.Space(4f);
				if (NativeInk.Option("开始远征", _primary, new GUILayoutOption[1] { GUILayout.Height(42f) }) && RunSession.HostStart(this))
				{
					_page = Page.Run;
				}
			}
			else
			{
				Say("等待房主开始双人构筑模式。", _small);
			}
		}

		public void DrawRunScreen()
		{
			if (!RunSession.Active)
			{
				return;
			}
			GUILayout.BeginHorizontal();
			GUILayout.Label("远征模式 · 第一章", _section);
			GUILayout.FlexibleSpace();
			if (NativeInk.Option("离开", _quiet, new GUILayoutOption[1] { GUILayout.Width(90f) }))
			{
				RunSession.Leave();
				_page = Page.Home;
			}
			GUILayout.EndHorizontal();
			GUILayout.BeginHorizontal();
			GUILayout.Label("你  " + CandleText(RunSession.MyCandles), (RunSession.MyCandles > 0) ? _label : _warn);
			GUILayout.FlexibleSpace();
			GUILayout.Label("对手  " + CandleText(RunSession.OpponentCandles), (RunSession.OpponentCandles > 0) ? _label : _warn);
			GUILayout.EndHorizontal();
			int num = RunSession.BattleNumber;
			if (RunSession.Phase == RunPhase.PostBattle || RunSession.Phase == RunPhase.Finished)
			{
				num = Math.Max(1, RunSession.BattleNumber - 1);
			}
			GUILayout.Label("第 " + num + " 场  ·  事件层 " + (RunSession.LayerIndex + 1) + "/" + RunSession.LayersPerBattle, _small);
			if (!Net.Connected)
			{
				Say("对手已断开连接，本局无法继续。", _warn);
				if (NativeInk.Option("离开本局", _quiet, new GUILayoutOption[1] { GUILayout.Height(34f) }))
				{
					RunSession.Leave();
					_page = Page.Home;
				}
				return;
			}
			switch (RunSession.Phase)
			{
			case RunPhase.WaitingForNode:
				GUILayout.Space(10f);
				Say("等待房主发送下一个事件层…", _small);
				break;
			case RunPhase.EventPick:
				DrawRunEventPick();
				break;
			case RunPhase.EventResolve:
				DrawRunEventResolve();
				break;
			case RunPhase.WaitingNext:
				GUILayout.Space(10f);
				Say("你的事件已结算。", _small);
				if (RunSession.OpponentEventDone)
				{
					Say("双方事件均已结算，等待下一个事件层…", _small);
				}
				else
				{
					Say("等待对手结算其事件…", _small);
				}
				break;
			case RunPhase.AwaitingBattleStart:
				GUILayout.Space(10f);
				Say("已抵达对战节点，等待对手抵达…", _good);
				break;
			case RunPhase.PostBattle:
				DrawRunPostBattle();
				break;
			case RunPhase.Finished:
				DrawRunFinished();
				break;
			default:
				GUILayout.Space(10f);
				Say("等待中…", _small);
				break;
			}
		}

		public static string CandleText(int count)
		{
			return count + " 根蜡烛";
		}

		public void DrawRunEventPick()
		{
			GUILayout.Space(6f);
			Say("选择一个事件。双方同时选择，并各自结算自己的那一份效果。", _small);
			if (RunSession.Nodes == null)
			{
				return;
			}
			for (int i = 0; i < RunSession.Nodes.Length; i++)
			{
				RunEventNode runEventNode = RunSession.Nodes[i];
				if (runEventNode != null)
				{
					GUILayout.Space(4f);
					GUILayout.Label(runEventNode.Title, _section);
					GUILayout.Label(runEventNode.Blurb, _small);
					GUI.enabled = !RunSession.MyPickMade && RunSession.CanChooseNode(i);
					if (NativeInk.Option("选择 " + runEventNode.Title, _primary, new GUILayoutOption[1] { GUILayout.Height(36f) }))
					{
						RunSession.ChooseNode(i);
					}
					GUI.enabled = true;
					if (!RunSession.CanChooseNode(i) && !RunSession.MyPickMade)
					{
						Say((runEventNode.Type == RunEventType.Scavenge) ? "卡组已满，此事件不可选。" : "至少需要两张牌才能使用此事件。", _warn);
					}
				}
			}
			if (RunSession.MyPickMade)
			{
				RunEventNode myNode = RunSession.MyNode;
				Say("你选择了 " + ((myNode != null) ? myNode.Title : "?") + "，等待对手…", _good);
			}
			else if (RunSession.OpponentPickMade)
			{
				Say("对手已选择。", _small);
			}
		}

		public void DrawRunEventResolve()
		{
			GUILayout.Space(6f);
			RunEventNode myNode = RunSession.MyNode;
			RunEventNode opponentNode = RunSession.OpponentNode;
			Say("你选择了 " + ((myNode != null) ? myNode.Title : "?") + "，对手选择了 " + ((opponentNode != null) ? opponentNode.Title : "?") + "。", _small);
			if (myNode == null)
			{
				return;
			}
			switch (myNode.Type)
			{
			case RunEventType.Scavenge:
			{
				GUILayout.Space(4f);
				Say("选择一张牌加入卡组。", _label);
				GUI.enabled = RunSession.Deck.Count < 20;
				for (int i = 0; i < myNode.Offers.Length; i++)
				{
					if (NativeInk.Option(RunSession.DisplayName(myNode.Offers[i]), _button, new GUILayoutOption[1] { GUILayout.Height(34f) }))
					{
						RunSession.ResolveScavenge(i);
						break;
					}
				}
				GUI.enabled = true;
				if (RunSession.Deck.Count >= 20)
				{
					Say("卡组已满。", _warn);
				}
				break;
			}
			case RunEventType.Campfire:
				DrawRunCampfire();
				break;
			case RunEventType.Graveyard:
			{
				GUILayout.Space(4f);
				Say("选择一张牌从卡组移除。", _label);
				int? num = RunDeckChoice();
				if (num.HasValue)
				{
					RunSession.ResolveGraveyard(num.Value);
				}
				break;
			}
			}
		}

		public void DrawRunCampfire()
		{
			if (!RunSession.SelectedCampCard.HasValue)
			{
				GUILayout.Space(4f);
				Say("选择一张牌进行强化。", _label);
				int? num = RunDeckChoice();
				if (num.HasValue)
				{
					RunSession.SelectCampfireCard(num.Value);
				}
				return;
			}
			int value = RunSession.SelectedCampCard.Value;
			if (value < 0 || value >= RunSession.Deck.Count)
			{
				RunSession.SelectCampfireCard(-1);
				return;
			}
			RunCard runCard = RunSession.Deck[value];
			GUILayout.Space(4f);
			Say("强化 " + runCard.Describe() + "：", _label);
			GUILayout.BeginHorizontal();
			if (NativeInk.Option("+1 攻击", _primary, new GUILayoutOption[1] { GUILayout.Height(38f) }))
			{
				RunSession.ResolveCampfire(attack: true);
			}
			if (NativeInk.Option("+2 生命", _primary, new GUILayoutOption[1] { GUILayout.Height(38f) }))
			{
				RunSession.ResolveCampfire(attack: false);
			}
			if (NativeInk.Option("换一张牌", _quiet, new GUILayoutOption[1] { GUILayout.Height(38f) }))
			{
				RunSession.SelectCampfireCard(-1);
			}
			GUILayout.EndHorizontal();
		}

		public int? RunDeckChoice()
		{
			int? result = null;
			_runDeckScroll = GUILayout.BeginScrollView(_runDeckScroll, GUILayout.Height(200f));
			for (int i = 0; i < RunSession.Deck.Count; i++)
			{
				if (NativeInk.Option(RunSession.Deck[i].Describe(), _button, new GUILayoutOption[1] { GUILayout.Height(30f) }) && !result.HasValue)
				{
					result = i;
				}
			}
			GUILayout.EndScrollView();
			return result;
		}

		public void DisplayRunDeck()
		{
			GUILayout.Space(4f);
			GUILayout.Label("你的卡组（" + RunSession.Deck.Count + "）", _section);
			_runDeckScroll = GUILayout.BeginScrollView(_runDeckScroll, GUILayout.Height(140f));
			for (int i = 0; i < RunSession.Deck.Count; i++)
			{
				GUILayout.Label(RunSession.Deck[i].Describe(), _small);
			}
			GUILayout.EndScrollView();
		}

		public void DrawRunPostBattle()
		{
			GUILayout.Space(6f);
			Say(RunSession.LastBattleWon ? "你赢了这场对战。" : "你输了这场对战。", RunSession.LastBattleWon ? _good : _warn);
			Say("蜡烛：你 " + RunSession.MyCandles + "，对手 " + RunSession.OpponentCandles + "。", _small);
			GUILayout.Space(6f);
			if (!RunSession.MyContinueMade)
			{
				if (NativeInk.Option("继续", _primary, new GUILayoutOption[1] { GUILayout.Height(42f) }))
				{
					RunSession.RequestContinue();
				}
			}
			else
			{
				Say(Net.IsHost ? "等待对手继续…" : "等待下一场…", _small);
			}
			DisplayRunDeck();
		}

		public void DrawRunFinished()
		{
			GUILayout.Space(6f);
			bool flag = RunSession.MyCandles > 0 && RunSession.OpponentCandles == 0;
			Say(flag ? "你赢下了这局构筑模式。" : "你输掉了这局构筑模式。", flag ? _resultText : _warn);
			Say("最终蜡烛：你 " + RunSession.MyCandles + "，对手 " + RunSession.OpponentCandles + "。", _small);
			DisplayRunDeck();
			GUILayout.Space(8f);
			if (NativeInk.Option("返回大厅", _primary, new GUILayoutOption[1] { GUILayout.Height(40f) }))
			{
				RunSession.Leave();
				_page = Page.Home;
			}
		}
	}
	public static class NativeDeckBuilder
	{
		private static readonly List<Ability> PageSigils = new List<Ability>();

		public const int PageSize = 10;

		private static bool _refresh;

		public static bool IsOpen { get; set; }

		public static bool PoolMode { get; set; }

		public static int SigilTarget { get; set; } = -1;

		public static bool SigilMode => SigilTarget >= 0;

		public static int SelectedEntry { get; set; } = -1;

		public static bool HasSelection
		{
			get
			{
				if (SelectedEntry >= 0)
				{
					return SelectedEntry < DeckStore.Deck.Count;
				}
				return false;
			}
		}

		public static string SelectedCardName
		{
			get
			{
				if (!HasSelection)
				{
					return "";
				}
				return DeckStore.BaseName(DeckStore.Deck[SelectedEntry]);
			}
		}

		public static string SelectedPosition
		{
			get
			{
				if (!HasSelection)
				{
					return "";
				}
				return SelectedEntry + 1 + " / " + DeckStore.Deck.Count;
			}
		}

		public static string SigilCardName
		{
			get
			{
				if (!SigilMode || SigilTarget >= DeckStore.Deck.Count)
				{
					return "";
				}
				return DeckStore.BaseName(DeckStore.Deck[SigilTarget]);
			}
		}

		public static string LastError { get; set; }

		public static int Page { get; set; }

		public static int PageCount
		{
			get
			{
				int num = SourceCount();
				if (num > 0)
				{
					return (num + 10 - 1) / 10;
				}
				return 1;
			}
		}

		public static bool Available => Singleton<DeckReviewSequencer>.Instance != null;

		public static SelectableCardArray Array
		{
			get
			{
				DeckReviewSequencer instance = Singleton<DeckReviewSequencer>.Instance;
				if (instance == null)
				{
					return null;
				}
				return AccessTools.Field(typeof(DeckReviewSequencer), "cardArray")?.GetValue(instance) as SelectableCardArray;
			}
		}

		public static bool PendingOpen { get; set; }

		public static string SigilBudget
		{
			get
			{
				if (!SigilMode || SigilTarget >= DeckStore.Deck.Count)
				{
					return "";
				}
				string entry = DeckStore.Deck[SigilTarget];
				int num = PrintedSigils(DeckStore.BaseName(entry)) + DeckStore.SigilsOf(entry).Length;
				return $"印记 {num}/{DeckStore.MaxAddedSigils}";
			}
		}

		public static void SelectAt(int index)
		{
			if (index >= 0 && index < DeckStore.Deck.Count)
			{
				SelectedEntry = index;
				Page = index / 10;
				_refresh = true;
			}
		}

		public static void ClearSelection()
		{
			SelectedEntry = -1;
			_refresh = true;
		}

		public static void EditSelectedSigils()
		{
			if (HasSelection)
			{
				EnterSigilMode(SelectedEntry);
			}
		}

		public static bool CanMoveSelected(int delta)
		{
			if (HasSelection && SelectedEntry + delta >= 0)
			{
				return SelectedEntry + delta < DeckStore.Deck.Count;
			}
			return false;
		}

		public static void MoveSelected(int delta)
		{
			if (HasSelection && DeckStore.Move(SelectedEntry, delta))
			{
				SelectedEntry += delta;
				Page = SelectedEntry / 10;
				_refresh = true;
				InscryptionMP.Trace.Info($"[deckui] moved {SelectedCardName} to position {SelectedEntry + 1}");
			}
		}

		public static void DeleteSelected()
		{
			if (HasSelection)
			{
				string selectedCardName = SelectedCardName;
				DeckStore.RemoveAt(SelectedEntry);
				Notice.Say($"已移除 {RunSession.DisplayName(selectedCardName)}（剩余 {DeckStore.Deck.Count} 张）。");
				InscryptionMP.Trace.Info($"[deckui] removed {selectedCardName} ({DeckStore.Deck.Count} cards)");
				ClearSelection();
			}
		}

		public static void EnterSigilMode(int deckIndex)
		{
			SigilTarget = deckIndex;
			Page = 0;
			_refresh = true;
		}

		public static void ExitSigilMode()
		{
			SigilTarget = -1;
			SelectedEntry = -1;
			Page = 0;
			_refresh = true;
		}

		public static void NextPage()
		{
			Page = (Page + 1) % PageCount;
			_refresh = true;
		}

		public static void PrevPage()
		{
			Page = (Page - 1 + PageCount) % PageCount;
			_refresh = true;
		}

		public static void ToggleMode()
		{
			PoolMode = !PoolMode;
			SelectedEntry = -1;
			Page = 0;
			_refresh = true;
		}

		public static int SourceCount()
		{
			if (SigilMode)
			{
				return SigilPool.For(ActInfo.Selected).Count;
			}
			if (!PoolMode)
			{
				return DeckStore.Deck.Count;
			}
			return DeckStore.Pool.Count;
		}

		public static void TickPendingOpen(MonoBehaviour host)
		{
			if (PendingOpen && !IsOpen && Available)
			{
				GameFlowManager instance = Singleton<GameFlowManager>.Instance;
				if (!(instance == null) && !instance.Transitioning)
				{
					PendingOpen = false;
					Notice.ClearIfBusy();
					InscryptionMP.Trace.Info("[deckui] table ready - opening card view");
					Open(host, poolMode: true);
				}
			}
		}

		public static void Open(MonoBehaviour host, bool poolMode)
		{
			if (!IsOpen)
			{
				if (VersusMode.InMatch)
				{
					LastError = "请先完成对战，再编辑卡组。";
					Notice.Bad("请先完成对战，再编辑卡组。");
					return;
				}
				if (!Available)
				{
					LastError = "牌桌视图需要第一章的场景——请先加载牌桌。";
					Notice.Bad("牌桌尚未加载。");
					return;
				}
				if (Array == null)
				{
					LastError = "无法访问卡牌阵列";
					InscryptionMP.Trace.Error("[deckui] " + LastError);
					return;
				}
				LastError = null;
				PoolMode = poolMode;
				Page = 0;
				_refresh = false;
				host.StartCoroutine(Loop(host));
			}
		}

		public static void Close()
		{
			IsOpen = false;
		}

		public static IEnumerator Loop(MonoBehaviour host)
		{
			IsOpen = true;
			InscryptionMP.Trace.Info("[deckui] opening card view (" + (PoolMode ? "pool" : "deck") + ")");
			ViewManager views = Singleton<ViewManager>.Instance;
			GameFlowManager instance = Singleton<GameFlowManager>.Instance;
			ViewLockState prevLock = ViewLockState.Unlocked;
			GameMap instance2 = Singleton<GameMap>.Instance;
			if (instance2 != null && instance != null && instance.CurrentGameState == GameState.Map)
			{
				InscryptionMP.Trace.Info("[deckui] hiding map");
				views.Controller.SwitchToControlMode(ViewController.ControlMode.MapNoDeckReview);
				yield return instance2.HideMapSequence();
				yield return new WaitForSeconds(0.2f);
			}
			TableProps.HidePlayerMarker();
			if (views != null)
			{
				prevLock = views.Controller.LockState;
				views.SwitchToView(View.MapDeckReview);
				views.Controller.LockState = ViewLockState.Locked;
			}
			yield return new WaitForSeconds(0.3f);
			while (IsOpen)
			{
				_refresh = false;
				if (Page >= PageCount)
				{
					Page = 0;
				}
				List<CardInfo> cards = BuildList();
				if (cards.Count == 0)
				{
					yield return new WaitUntil(() => _refresh || !IsOpen);
					continue;
				}
				SweepStrandedCards();
				SelectableCard picked = null;
				yield return Array.SelectCardFrom(new List<CardInfo>(cards), null, delegate(SelectableCard c)
				{
					picked = c;
				}, () => !IsOpen || _refresh);
				if (!IsOpen)
				{
					break;
				}
				if (_refresh)
				{
					continue;
				}
				if (picked == null)
				{
					break;
				}
				if (SigilMode)
				{
					int num = cards.FindIndex((CardInfo c) => c == picked.Info);
					if (num >= 0 && num < PageSigils.Count)
					{
						ToggleSigil(PageSigils[num]);
					}
					yield return CleanUpPicked(picked);
					continue;
				}
				string text = (((UnityEngine.Object)(object)picked.Info != null) ? ((UnityEngine.Object)(object)picked.Info).name : null);
				if (string.IsNullOrEmpty(text))
				{
					continue;
				}
				if (PoolMode)
				{
					if (DeckStore.Add(text))
					{
						InscryptionMP.Trace.Info($"[deckui] added {text} ({DeckStore.Deck.Count} cards)");
					}
					else
					{
						Notice.Bad($"卡组已满，最多 {DeckStore.MaxCards} 张。");
						InscryptionMP.Trace.Info("[deckui] deck full - " + text + " not added");
					}
				}
				else
				{
					int num2 = cards.FindIndex((CardInfo c) => c == picked.Info);
					int num3 = ((num2 >= 0) ? (Page * 10 + num2) : (-1));
					if (num3 >= 0 && num3 < DeckStore.Deck.Count)
					{
						SelectedEntry = num3;
						Notice.Say("已选中 " + RunSession.DisplayName(text) + "——可以添加印记或删除。");
						yield return CleanUpPicked(picked);
						continue;
					}
					InscryptionMP.Trace.Warn("[deckui] could not place the clicked " + text + " in the deck");
				}
				DeckStore.Save();
				if (picked != null)
				{
					UnityEngine.Object.Destroy(picked.gameObject);
				}
				yield return new WaitForSeconds(0.15f);
			}
			IsOpen = false;
			if (views != null)
			{
				views.SwitchToView(View.Default);
				views.Controller.LockState = prevLock;
			}
			InscryptionMP.Trace.Info("[deckui] closed card view");
			if (VersusMode.LoadedTableForDeck && !VersusMode.InMatch)
			{
				yield return new WaitForSeconds(0.35f);
				VersusMode.LeaveDeckTable();
			}
			else
			{
				TableProps.RestorePlayerMarker();
			}
		}

		public static void SweepStrandedCards()
		{
			SelectableCard[] array = UnityEngine.Object.FindObjectsOfType<SelectableCard>();
			if (array == null || array.Length == 0)
			{
				return;
			}
			SelectableCard[] array2 = array;
			foreach (SelectableCard selectableCard in array2)
			{
				if (selectableCard != null)
				{
					UnityEngine.Object.Destroy(selectableCard.gameObject);
				}
			}
			InscryptionMP.Trace.Info($"[deckui] cleared {array.Length} card(s) left over from the last page");
		}

		public static IEnumerator CleanUpPicked(SelectableCard picked)
		{
			if (picked != null)
			{
				UnityEngine.Object.Destroy(picked.gameObject);
			}
			yield return new WaitForSeconds(0.15f);
		}

		public static void RemoveTargetCard()
		{
			if (SigilTarget >= 0 && SigilTarget < DeckStore.Deck.Count)
			{
				string text = DeckStore.BaseName(DeckStore.Deck[SigilTarget]);
				DeckStore.RemoveAt(SigilTarget);
				Notice.Say($"已移除 {RunSession.DisplayName(text)}（剩余 {DeckStore.Deck.Count} 张）。");
				InscryptionMP.Trace.Info($"[deckui] removed {text} ({DeckStore.Deck.Count} cards)");
				ExitSigilMode();
			}
		}

		public static int PrintedSigils(string cardName)
		{
			CardInfo cardInfo = Cards.ByName(cardName);
			if (cardInfo?.Abilities != null)
			{
				return cardInfo.Abilities.Count;
			}
			return 0;
		}

		public static void ToggleSigil(Ability ability)
		{
			if (SigilTarget < 0 || SigilTarget >= DeckStore.Deck.Count)
			{
				return;
			}
			string entry = DeckStore.Deck[SigilTarget];
			string text = DeckStore.BaseName(entry);
			List<string> list = new List<string>(DeckStore.SigilsOf(entry));
			string item = ability.ToString();
			if (list.Contains(item))
			{
				list.Remove(item);
				Notice.Say(RunSession.DisplayName(text) + "：移除了 " + SigilPool.DisplayName(ability));
			}
			else
			{
				if (PrintedSigils(text) + list.Count >= DeckStore.MaxAddedSigils)
				{
					int num = PrintedSigils(text);
					Notice.Bad((num > 0) ? $"{RunSession.DisplayName(text)} 已有 {num + list.Count} 个印记（其中 {num} 个是自带的），请先移除一个。" : $"{RunSession.DisplayName(text)} 已经有 {DeckStore.MaxAddedSigils} 个额外印记，请先移除一个。");
					return;
				}
				list.Add(item);
				Notice.Good(RunSession.DisplayName(text) + "：添加了 " + SigilPool.DisplayName(ability));
			}
			DeckStore.SetSigils(SigilTarget, list);
			_refresh = true;
		}

		public static List<CardInfo> BuildList()
		{
			PageSigils.Clear();
			if (SigilMode)
			{
				return BuildSigilPage();
			}
			List<CardInfo> list = new List<CardInfo>();
			if (PoolMode)
			{
				list.AddRange(DeckStore.Pool);
			}
			else
			{
				foreach (string item in DeckStore.Deck)
				{
					CardInfo cardInfo = Cards.ByName(DeckStore.BaseName(item));
					if (!((UnityEngine.Object)(object)cardInfo == null))
					{
						list.Add(Preview(cardInfo, DeckStore.SigilsOf(item)));
					}
				}
			}
			int num = Page * 10;
			if (num >= list.Count)
			{
				Page = 0;
				num = 0;
			}
			int count = Mathf.Min(10, list.Count - num);
			return list.GetRange(num, count);
		}

		public static List<CardInfo> BuildSigilPage()
		{
			List<CardInfo> list = new List<CardInfo>();
			if (SigilTarget < 0 || SigilTarget >= DeckStore.Deck.Count)
			{
				return list;
			}
			string entry = DeckStore.Deck[SigilTarget];
			CardInfo cardInfo = Cards.ByName(DeckStore.BaseName(entry));
			if ((UnityEngine.Object)(object)cardInfo == null)
			{
				return list;
			}
			List<string> collection = new List<string>(DeckStore.SigilsOf(entry));
			List<Ability> list2 = SigilPool.For(ActInfo.Selected);
			int num = Page * 10;
			if (num >= list2.Count)
			{
				Page = 0;
				num = 0;
			}
			int num2 = Mathf.Min(10, list2.Count - num);
			for (int i = num; i < num + num2; i++)
			{
				Ability item = list2[i];
				List<string> list3 = new List<string>(collection);
				if (!list3.Contains(item.ToString()))
				{
					list3.Add(item.ToString());
				}
				list.Add(Preview(cardInfo, list3.ToArray()));
				PageSigils.Add(item);
			}
			return list;
		}

		public static CardInfo Preview(CardInfo info, string[] sigils)
		{
			CardInfo cardInfo = info.Clone() as CardInfo;
			if ((UnityEngine.Object)(object)cardInfo == null)
			{
				return info;
			}
			CardModificationInfo cardModificationInfo = new CardModificationInfo
			{
				singletonId = "inscryptionmp-preview"
			};
			foreach (string value in sigils)
			{
				if (Enum.IsDefined(typeof(Ability), value))
				{
					Ability item = (Ability)Enum.Parse(typeof(Ability), value);
					if (!cardInfo.Abilities.Contains(item))
					{
						cardModificationInfo.abilities.Add(item);
					}
				}
			}
			if (cardModificationInfo.abilities.Count > 0)
			{
				cardInfo.Mods.Add(cardModificationInfo);
			}
			return cardInfo;
		}
	}
	public static class Net
	{
		public const int DefaultPort = 27333;

		private static TcpListener _listener;

		private static TcpClient _client;

		private static StreamWriter _writer;

		private static Thread _thread;

		private static volatile bool _running;

		private static volatile int _generation;

		private static readonly object Gate = new object();

		private static readonly ConcurrentQueue<string> Inbox = new ConcurrentQueue<string>();

		private static readonly ConcurrentDictionary<int, int[]> Aims = new ConcurrentDictionary<int, int[]>();

		private static readonly ConcurrentQueue<string> Latches = new ConcurrentQueue<string>();

		public static bool TcpIsHost { get; set; }

		public static bool IsHost
		{
			get
			{
				if (!UseSteam)
				{
					return TcpIsHost;
				}
				return SteamTransport.IsHost;
			}
		}

		public static bool TcpConnected { get; set; }

		public static bool Running
		{
			get
			{
				if (!_running)
				{
					return SteamTransport.Active;
				}
				return true;
			}
		}

		public static bool Connected
		{
			get
			{
				if (!SteamTransport.Connected)
				{
					return TcpConnected;
				}
				return true;
			}
		}

		public static bool UseSteam
		{
			get
			{
				if (!SteamTransport.Connected)
				{
					if (SteamTransport.Active)
					{
						return !TcpConnected;
					}
					return false;
				}
				return true;
			}
		}

		public static bool? PendingResult { get; set; }

		public static string HandshakeError { get; set; }

		public static bool PeerVerified { get; set; }

		public static int PeerProtocol { get; set; } = 12;

		public static bool PeerSpeaksV3 => PeerProtocol >= 3;

		public static bool PeerSpeaksV4 => PeerProtocol >= 4;

		public static bool PeerSpeaksV5 => PeerProtocol >= 5;

		public static MatchAct? PendingStartRequest { get; set; }

		public static bool Reconnecting { get; set; }

		public static string StatusLine
		{
			get
			{
				if (UseSteam)
				{
					return "Steam：" + SteamTransport.Status;
				}
				if (TcpConnected)
				{
					if (!TcpIsHost)
					{
						return "已连接（客机）";
					}
					return "已连接（房主）";
				}
				if (_running)
				{
					if (!TcpIsHost)
					{
						return "连接中…";
					}
					return "主机等待中——等待对手";
				}
				return "离线";
			}
		}

		public static bool Current(int gen)
		{
			return _generation == gen;
		}

		public static void ShutdownTcp()
		{
			lock (Gate)
			{
				StopTcp();
			}
		}

		public static void StopTcp()
		{
			_generation++;
			_running = false;
			TcpConnected = false;
			try
			{
				_writer?.Dispose();
			}
			catch
			{
			}
			try
			{
				_client?.Close();
			}
			catch
			{
			}
			try
			{
				_listener?.Stop();
			}
			catch
			{
			}
			_writer = null;
			_client = null;
			_listener = null;
			string result;
			while (Inbox.TryDequeue(out result))
			{
			}
		}

		public static void Host(int port = 27333)
		{
			if (SteamTransport.Active)
			{
				InscryptionMP.Trace.Info("[net] leaving Steam lobby to host directly");
				SteamTransport.Shutdown();
			}
			lock (Gate)
			{
				if (_running)
				{
					InscryptionMP.Trace.Info("[net] already " + (Connected ? "connected" : "hosting") + " - ignoring");
					return;
				}
				Shutdown();
				TcpIsHost = true;
				_running = true;
				int gen = _generation;
				_thread = new Thread((ThreadStart)delegate
				{
					HostLoop(port, gen);
				})
				{
					IsBackground = true,
					Name = "InscryptionMP-Host"
				};
				_thread.Start();
			}
			InscryptionMP.Trace.Info($"[net] hosting on port {port}, waiting for peer...");
		}

		public static void Join(string host, int port = 27333)
		{
			if (SteamTransport.Active)
			{
				InscryptionMP.Trace.Info("[net] leaving Steam lobby to join directly");
				SteamTransport.Shutdown();
			}
			lock (Gate)
			{
				if (_running)
				{
					InscryptionMP.Trace.Info("[net] already " + (Connected ? "connected" : "connecting") + " - ignoring");
					return;
				}
				Shutdown();
				TcpIsHost = false;
				_running = true;
				int gen = _generation;
				_thread = new Thread((ThreadStart)delegate
				{
					JoinLoop(host, port, gen);
				})
				{
					IsBackground = true,
					Name = "InscryptionMP-Client"
				};
				_thread.Start();
			}
			InscryptionMP.Trace.Info($"[net] connecting to {host}:{port}...");
		}

		public static void HostLoop(int port, int gen)
		{
			TcpListener tcpListener = null;
			try
			{
				tcpListener = new TcpListener(IPAddress.Any, port);
				tcpListener.Server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, optionValue: true);
				tcpListener.Start();
				lock (Gate)
				{
					if (!Current(gen))
					{
						tcpListener.Stop();
						return;
					}
					_listener = tcpListener;
				}
				while (Current(gen) && _running)
				{
					TcpClient client = tcpListener.AcceptTcpClient();
					InscryptionMP.Trace.Info("[net] peer connected.");
					Pump(client, gen);
					lock (Gate)
					{
						if (!Current(gen))
						{
							break;
						}
						TcpConnected = false;
					}
					if (_running)
					{
						InscryptionMP.Trace.Warn("[net] peer dropped - listening again");
						continue;
					}
					break;
				}
			}
			catch (Exception ex)
			{
				if (Current(gen) && _running)
				{
					InscryptionMP.Trace.Error("[net] host error: " + ex.Message);
				}
			}
			finally
			{
				try
				{
					tcpListener?.Stop();
				}
				catch
				{
				}
				lock (Gate)
				{
					if (Current(gen))
					{
						TcpConnected = false;
						_running = false;
					}
				}
			}
		}

		public static void JoinLoop(string host, int port, int gen)
		{
			try
			{
				while (Current(gen) && _running)
				{
					try
					{
						TcpClient tcpClient = new TcpClient();
						lock (Gate)
						{
							if (!Current(gen))
							{
								tcpClient.Close();
								break;
							}
							_client = tcpClient;
						}
						tcpClient.Connect(host, port);
						InscryptionMP.Trace.Info("[net] connected to host.");
						Pump(tcpClient, gen);
						lock (Gate)
						{
							if (!Current(gen))
							{
								break;
							}
							TcpConnected = false;
						}
					}
					catch (Exception ex)
					{
						if (!Current(gen) || !_running)
						{
							break;
						}
						if (!Reconnecting)
						{
							Notice.Bad($"无法连接到 {host}:{port}——{ex.Message}");
						}
						InscryptionMP.Trace.Warn("[net] connect failed (" + ex.Message + ") - retrying");
					}
					if (Current(gen) && _running && Reconnecting)
					{
						Thread.Sleep(2000);
						continue;
					}
					break;
				}
			}
			catch (Exception ex2)
			{
				if (Current(gen) && _running)
				{
					InscryptionMP.Trace.Error("[net] join error: " + ex2.Message);
				}
			}
			finally
			{
				lock (Gate)
				{
					if (Current(gen))
					{
						TcpConnected = false;
						_running = false;
					}
				}
			}
		}

		public static void Pump(TcpClient client, int gen)
		{
			NetworkStream stream = client.GetStream();
			StreamWriter streamWriter = new StreamWriter(stream)
			{
				AutoFlush = true,
				NewLine = "\n"
			};
			lock (Gate)
			{
				if (!Current(gen))
				{
					try
					{
						streamWriter.Dispose();
					}
					catch
					{
					}
					try
					{
						client.Close();
						return;
					}
					catch
					{
						return;
					}
				}
				_client = client;
				_writer = streamWriter;
				TcpConnected = true;
			}
			SendHello();
			using StreamReader streamReader = new StreamReader(stream);
			string text;
			while (Current(gen) && _running && (text = streamReader.ReadLine()) != null)
			{
				text = text.Trim();
				if (text.Length != 0)
				{
					InscryptionMP.Trace.Info("[net] <- " + text);
					if (!CaptureResult(text))
					{
						Inbox.Enqueue(text);
					}
				}
			}
		}

		[MethodImpl(MethodImplOptions.Synchronized)]
		public static void Send(string msg)
		{
			if (UseSteam)
			{
				SteamTransport.Send(msg);
				return;
			}
			if (!TcpConnected || _writer == null)
			{
				InscryptionMP.Trace.Warn("[net] dropped (not connected): " + msg);
				return;
			}
			try
			{
				_writer.WriteLine(msg);
				InscryptionMP.Trace.Info("[net] -> " + msg);
			}
			catch (ObjectDisposedException)
			{
				InscryptionMP.Trace.Warn("[net] dropped (connection closed): " + msg);
			}
			catch (Exception ex2)
			{
				InscryptionMP.Trace.Error("[net] send failed: " + ex2.Message);
			}
		}

		public static bool TryTakeAim(int attackerSlot, out int[] targets)
		{
			return Aims.TryRemove(attackerSlot, out targets);
		}

		public static void ClearAims()
		{
			int count = Aims.Count;
			Aims.Clear();
			if (count > 0)
			{
				InscryptionMP.Trace.Info($"[sniper] discarded {count} unused aim(s)");
			}
			ClearLatches();
		}

		public static bool TryTakeLatch(out bool sendersOwnSide, out int slotIndex)
		{
			sendersOwnSide = false;
			slotIndex = -1;
			if (!Latches.TryDequeue(out var result))
			{
				return false;
			}
			return Protocol.TryParseLatch(result, out sendersOwnSide, out slotIndex);
		}

		public static void ClearLatches()
		{
			int count = Latches.Count;
			string result;
			while (Latches.TryDequeue(out result))
			{
			}
			if (count > 0)
			{
				InscryptionMP.Trace.Info($"[latch] discarded {count} unused target(s)");
			}
		}

		public static bool CaptureResult(string line)
		{
			if (Dual.Control(line))
			{
				return true;
			}
			if (RunSession.CaptureMessage(line))
			{
				return true;
			}
			if (Protocol.TryParseAim(line, out var attackerSlot, out var targets))
			{
				Aims[attackerSlot] = targets;
				return true;
			}
			if (Protocol.TryParseLatch(line, out var _, out var _))
			{
				Latches.Enqueue(line);
				return true;
			}
			if (Protocol.TryParseStart(line, out var act))
			{
				PendingStartRequest = act;
				return true;
			}
			if (Protocol.TryParseVote(line, out var act2))
			{
				Lobby.NotePeerAct(act2);
				return true;
			}
			if (Protocol.TryParseReady(line, out var ready))
			{
				Lobby.NotePeerReady(ready);
				return true;
			}
			if (Protocol.TryParseRules(line, out var payload))
			{
				MatchRules.NoteHostRules(payload);
				return true;
			}
			if (Protocol.TryParseName(line, out var name))
			{
				Player.NotePeerName(name);
				return true;
			}
			if (Protocol.TryParseChat(line, out var text))
			{
				InscryptionMP.Chat.NoteIncoming(text);
				return true;
			}
			if (Protocol.TryParseEmote(line, out var index))
			{
				InscryptionMP.Chat.NoteEmote(index);
				return true;
			}
			if (line == "OVER WON")
			{
				PendingResult = true;
				return true;
			}
			if (line == "OVER LOST")
			{
				PendingResult = false;
				return true;
			}
			if (Protocol.TryParseHello(line, out var protocolVersion, out var modVersion))
			{
				PeerProtocol = protocolVersion;
				if (protocolVersion != 12)
				{
					HandshakeError = "对方使用模组 " + modVersion + "，双方都需要 1.1（协议 12）";
					InscryptionMP.Trace.Error($"[net] {HandshakeError} (protocol {protocolVersion}, ours {12})");
					Notice.Bad("对手需要把模组更新到 1.1。");
					PeerVerified = false;
				}
				else
				{
					PeerVerified = true;
					HandshakeError = null;
					if (protocolVersion < 12)
					{
						InscryptionMP.Trace.Info($"[net] peer speaks protocol {protocolVersion}; dropping to it");
						Notice.Say("对手使用的是模组 " + modVersion + "——将以旧版协议继续，部分新功能不可用。");
					}
					else
					{
						InscryptionMP.Trace.Info("[net] peer verified - mod " + modVersion + ", protocol " + protocolVersion);
					}
				}
				return true;
			}
			return false;
		}

		public static void SendHello()
		{
			HandshakeError = null;
			PeerVerified = false;
			Lobby.ResetForNewPeer();
			RunSession.OnPeerHello();
			Send(Protocol.Hello);
			Send(Protocol.NameLine(Player.LocalName));
		}

		public static void FlushInbox()
		{
			int num = 0;
			string result;
			while (Inbox.TryDequeue(out result))
			{
				num++;
			}
			num += SteamTransport.FlushInbox();
			ClearAims();
			if (num > 0)
			{
				InscryptionMP.Trace.Warn($"[net] dropped {num} stale message(s) from the last match");
			}
		}

		public static bool TryDequeue(out string msg)
		{
			if (UseSteam)
			{
				return SteamTransport.TryDequeue(out msg);
			}
			return Inbox.TryDequeue(out msg);
		}

		public static void Shutdown()
		{
			if (SteamTransport.Active)
			{
				SteamTransport.Shutdown();
			}
			lock (Gate)
			{
				StopTcp();
			}
			PendingResult = null;
			PendingStartRequest = null;
			HandshakeError = null;
			PeerVerified = false;
			PeerProtocol = 12;
			Lobby.Reset();
			RunSession.OnConnectionClosed();
		}
	}
	public class NetworkOpponent : Opponent
	{
		private const string SyncModId = "inscryptionmp-sync";

		protected override string BlueprintSubfolderName => "";

		public override bool QueueFirstCardBeforePlayer => false;

		public override IEnumerator QueueNewCards(bool doTween = true, bool changeView = true)
		{
			InscryptionMP.Trace.Info("[opp] waiting for peer's turn...");
			PeerState.TheirTurnBegins();
			ViewManager views = Singleton<ViewManager>.Instance;
			ViewLockState previousLock = ViewLockState.Locked;
			if (views != null)
			{
				previousLock = views.Controller.LockState;
				views.SwitchToView(View.Default);
				views.Controller.LockState = ViewLockState.Unlocked;
			}
			try
			{
				while (true)
				{
					if (Dual.ReadPlay(out var msg))
					{
						if (msg == "END")
						{
							InscryptionMP.Trace.Info("[opp] peer ended turn.");
							yield break;
						}
						if (Protocol.TryParseSacrifice(msg, out var slotIndex))
						{
							yield return SacrificePeerCard(slotIndex);
							continue;
						}
						if (Protocol.TryParseBoard(msg, out var slots))
						{
							yield return ReconcileBoard(slots);
							continue;
						}
						if (Protocol.TryParseState(msg, out var hand, out var bones, out var sacrifices))
						{
							PeerState.Note(hand, bones, sacrifices);
							yield return null;
							continue;
						}
						if (Protocol.TryParseScale(msg, out var balance))
						{
							yield return InscryptionMP.ScaleSync.Reconcile(Trail.Balance(balance));
							continue;
						}
						if (Protocol.TryParsePlay(msg, out var cardName, out var slotIndex2))
						{
							yield return PlacePeerCard(cardName, slotIndex2);
						}
					}
					if (!VersusMode.InMatch)
					{
						break;
					}
					if (!Net.Connected)
					{
						VersusMode.NoteDisconnected();
					}
					yield return new WaitForEndOfFrame();
				}
				InscryptionMP.Trace.Info("[opp] match ended while waiting");
			}
			finally
			{
				if (views != null)
				{
					views.Controller.LockState = previousLock;
				}
			}
		}

		private IEnumerator PlacePeerCard(string cardName, int slotIndex)
		{
			CardInfo cardInfo = Cards.ByName(cardName);
			if ((UnityEngine.Object)(object)cardInfo == null)
			{
				InscryptionMP.Trace.Error("[opp] unknown card '" + cardName + "' - skipping");
				yield break;
			}
			BoardManager instance = Singleton<BoardManager>.Instance;
			List<CardSlot> opponentSlotsCopy = instance.OpponentSlotsCopy;
			if (slotIndex < 0 || slotIndex >= opponentSlotsCopy.Count)
			{
				InscryptionMP.Trace.Error($"[opp] slot {slotIndex} out of range - skipping");
				yield break;
			}
			CardSlot cardSlot = opponentSlotsCopy[slotIndex];
			if (cardSlot.Card != null)
			{
				InscryptionMP.Trace.Info($"[opp] slot {slotIndex} occupied - replacing");
				RemoveCard(cardSlot);
			}
			InscryptionMP.Trace.Info($"[opp] placing peer card '{cardName}' in opponent slot {slotIndex}");
			InscryptionMP.MatchSummary.NotePlay(mine: false);
			yield return instance.CreateCardInSlot(cardInfo, cardSlot);
			yield return new WaitForSeconds(0.15f);
		}

		private IEnumerator ReconcileBoard(string[] slotNames)
		{
			BoardManager board = Singleton<BoardManager>.Instance;
			if (board == null)
			{
				yield break;
			}
			List<CardSlot> slots = board.OpponentSlotsCopy;
			int count = Mathf.Min(slotNames.Length, slots.Count);
			for (int i = 0; i < count; i++)
			{
				Protocol.SlotState wanted = Protocol.DecodeSlot(slotNames[i]);
				CardSlot slot = slots[i];
				string text = ((slot.Card != null && (UnityEngine.Object)(object)slot.Card.Info != null) ? ((UnityEngine.Object)(object)slot.Card.Info).name : "-");
				if (!(wanted.Name == text))
				{
					if (slot.Card != null)
					{
						InscryptionMP.Trace.Info($"[opp] reconcile: clearing slot {i} ({text})");
						yield return RemoveCardAnimated(slot);
					}
					if (!wanted.IsEmpty)
					{
						CardInfo cardInfo = Cards.ByName(wanted.Name);
						if ((UnityEngine.Object)(object)cardInfo == null)
						{
							InscryptionMP.Trace.Error("[opp] reconcile: unknown card '" + wanted.Name + "'");
							continue;
						}
						InscryptionMP.Trace.Info($"[opp] reconcile: slot {i} -> {wanted.Name}");
						yield return board.CreateCardInSlot(cardInfo, slot);
						yield return new WaitForSeconds(0.05f);
					}
				}
				if (!wanted.IsEmpty && slot.Card != null)
				{
					MatchStats(slot.Card, wanted, i);
				}
			}
		}

		private void MatchStats(PlayableCard card, Protocol.SlotState wanted, int slotIndex)
		{
			if (!wanted.HasStats)
			{
				return;
			}
			int num = wanted.Attack - Trail.SyncAttack(card);
			int num2 = wanted.Health - card.Health;
			List<Ability> list = MissingSigils(card, wanted.Sigils);
			if (num == 0 && num2 == 0 && list.Count == 0)
			{
				return;
			}
			CardModificationInfo cardModificationInfo = card.TemporaryMods?.Find((CardModificationInfo m) => m.singletonId == "inscryptionmp-sync");
			if (cardModificationInfo == null)
			{
				cardModificationInfo = new CardModificationInfo
				{
					singletonId = "inscryptionmp-sync"
				};
			}
			cardModificationInfo.attackAdjustment += num;
			cardModificationInfo.healthAdjustment += num2;
			foreach (Ability item in list)
			{
				cardModificationInfo.abilities.Add(item);
			}
			card.AddTemporaryMod(cardModificationInfo);
			card.OnStatsChanged();
			string arg = ((list.Count == 0) ? "" : (", gained " + string.Join(", ", list)));
			InscryptionMP.Trace.Info($"[opp] slot {slotIndex} {wanted.Name}: corrected to {wanted.Attack}/{wanted.Health} " + $"(atk {num:+#;-#;0}, hp {num2:+#;-#;0}{arg})");
		}

		private static List<Ability> MissingSigils(PlayableCard card, string[] wanted)
		{
			Trail.ApplyFan(card, wanted);
			List<Ability> list = new List<Ability>();
			if (wanted == null || wanted.Length == 0)
			{
				return list;
			}
			foreach (string text in wanted)
			{
				if (!Enum.IsDefined(typeof(Ability), text))
				{
					InscryptionMP.Trace.Warn("[opp] unknown sigil '" + text + "' from peer - ignoring");
					continue;
				}
				Ability ability = (Ability)Enum.Parse(typeof(Ability), text);
				if (!card.HasAbility(ability) && !list.Contains(ability))
				{
					list.Add(ability);
				}
			}
			return list;
		}

		private IEnumerator SacrificePeerCard(int slotIndex)
		{
			BoardManager instance = Singleton<BoardManager>.Instance;
			if (instance == null)
			{
				yield break;
			}
			List<CardSlot> opponentSlotsCopy = instance.OpponentSlotsCopy;
			if (slotIndex >= 0 && slotIndex < opponentSlotsCopy.Count)
			{
				PlayableCard card = opponentSlotsCopy[slotIndex].Card;
				if (card == null)
				{
					InscryptionMP.Trace.Warn($"[opp] sacrifice: slot {slotIndex} already empty");
					yield break;
				}
				InscryptionMP.Trace.Info($"[opp] peer sacrificed slot {slotIndex}");
				PeerState.NoteSacrifice();
				yield return card.Sacrifice();
			}
		}

		private static IEnumerator RemoveCardAnimated(CardSlot slot)
		{
			PlayableCard card = slot.Card;
			if (!(card == null))
			{
				yield return card.Die(wasSacrifice: false, null, playSound: false);
			}
		}

		private static void RemoveCard(CardSlot slot)
		{
			PlayableCard card = slot.Card;
			if (!(card == null))
			{
				card.UnassignFromSlot();
				card.ExitBoard(0.2f, Vector3.zero);
			}
		}

		protected override bool CanOfferSurrender()
		{
			return false;
		}
	}
	internal static class NoItems
	{
		internal static void StripFrom(RunState run)
		{
			if (run?.consumables != null && run.consumables.Count != 0)
			{
				InscryptionMP.Trace.Info($"[items] dropping {run.consumables.Count} consumable(s) from the match run: " + string.Join(", ", run.consumables.ToArray()));
				run.consumables.Clear();
			}
		}
	}
	public enum NoticeKind
	{
		Info,
		Busy,
		Good,
		Bad
	}
	public static class Notice
	{
		private const int FadeMs = 7000;

		private const int FadeMsBad = 20000;

		private static volatile int _setAt;

		public static string Text { get; set; }

		public static NoticeKind Kind { get; set; }

		public static bool Visible
		{
			get
			{
				if (string.IsNullOrEmpty(Text))
				{
					return false;
				}
				if (Kind == NoticeKind.Busy)
				{
					return true;
				}
				int num = ((Kind == NoticeKind.Bad) ? 20000 : 7000);
				return Environment.TickCount - _setAt < num;
			}
		}

		public static void Say(string text)
		{
			Set(text, NoticeKind.Info);
		}

		public static void Busy(string text)
		{
			Set(text, NoticeKind.Busy);
		}

		public static void Good(string text)
		{
			Set(text, NoticeKind.Good);
		}

		public static void Bad(string text)
		{
			Set(text, NoticeKind.Bad);
			InscryptionMP.Trace.Warn("[ui] " + text);
		}

		public static void Clear()
		{
			Text = null;
			Kind = NoticeKind.Info;
		}

		public static void ClearIfBusy()
		{
			if (Kind == NoticeKind.Busy)
			{
				Clear();
			}
		}

		public static void Set(string text, NoticeKind kind)
		{
			Text = text;
			Kind = kind;
			_setAt = Environment.TickCount;
		}
	}
	[HarmonyPatch]
	internal static class OpponentInjector
	{
		[HarmonyPatch(typeof(Opponent), "SpawnOpponent")]
		[HarmonyPostfix]
		private static void Swap(ref Opponent __result, EncounterData encounterData)
		{
			if (VersusMode.InMatch && !(__result == null))
			{
				GameObject gameObject = __result.gameObject;
				InscryptionMP.Trace.Info("[inject] replacing " + __result.GetType().Name + " with NetworkOpponent");
				UnityEngine.Object.DestroyImmediate(__result);
				NetworkOpponent networkOpponent = gameObject.AddComponent<NetworkOpponent>();
				networkOpponent.NumLives = networkOpponent.StartingLives;
				networkOpponent.TurnPlan = new List<List<CardInfo>>();
				networkOpponent.Difficulty = 0;
				__result = networkOpponent;
			}
		}
	}
	[HarmonyPatch]
	internal static class OwnerOnly
	{
		private static readonly HashSet<Type> Whole = new HashSet<Type>
		{
			typeof(DrawVesselOnHit),
			typeof(GemsDraw),
			typeof(Loot),
			typeof(Tutor),
			typeof(DrawNewHand),
			typeof(QuadrupleBones),
			typeof(GainBattery),
			typeof(OpponentBones),
			typeof(BoneDigger),
			typeof(Morsel),
			typeof(RandomConsumable)
		};

		private static bool Applies => VersusMode.InMatch;

		private static bool IsTheirs(TriggerReceiver receiver)
		{
			PlayableCard playableCard = ((receiver != null) ? receiver.GetComponent<PlayableCard>() : null);
			if (playableCard != null)
			{
				return playableCard.OpponentCard;
			}
			return false;
		}

		[HarmonyPatch(typeof(GlobalTriggerHandler), "ReceiverRespondsToTrigger")]
		[HarmonyPostfix]
		private static void QuietForTheirCards(Trigger trigger, TriggerReceiver receiver, ref bool __result)
		{
			if (__result && Applies && !(receiver == null) && Whole.Contains(receiver.GetType()) && IsTheirs(receiver))
			{
				__result = false;
				InscryptionMP.Trace.Info($"[owner] {receiver.GetType().Name} on their card - their client handles it ({trigger})");
			}
		}

		[HarmonyPatch(typeof(DrawCreatedCard), "CreateDrawnCard")]
		[HarmonyPrefix]
		private static bool NoCardForUs(DrawCreatedCard __instance, ref IEnumerator __result)
		{
			if (!Applies || !IsTheirs(__instance))
			{
				return true;
			}
			InscryptionMP.Trace.Info("[owner] " + __instance.GetType().Name + " on their card - no card for our hand");
			__result = Nothing();
			return false;
		}

		private static IEnumerator Nothing()
		{
			yield break;
		}
	}
	[HarmonyPatch]
	public static class PeerState
	{
		public static bool Known { get; set; }

		public static int Hand { get; set; }

		public static int Bones { get; set; }

		public static int Sacrifices { get; set; }

		public static void Reset()
		{
			Known = false;
			Hand = (Bones = (Sacrifices = 0));
		}

		public static void Note(int hand, int bones, int sacrifices)
		{
			Known = true;
			Hand = hand;
			Bones = bones;
			Sacrifices = sacrifices;
			InscryptionMP.Trace.Info($"[peer] hand {hand}, bones {bones}, sacrifices this turn {sacrifices}");
		}

		public static void TheirTurnBegins()
		{
			Sacrifices = 0;
		}

		public static void NoteSacrifice()
		{
			Sacrifices++;
		}

		public static string OurLine()
		{
			PlayerHand instance = Singleton<PlayerHand>.Instance;
			ResourcesManager instance2 = Singleton<ResourcesManager>.Instance;
			BoardManager instance3 = Singleton<BoardManager>.Instance;
			return Protocol.State((instance != null && instance.CardsInHand != null) ? instance.CardsInHand.Count : 0, (instance2 != null) ? instance2.PlayerBones : 0, (instance3 != null) ? instance3.SacrificesMadeThisTurn : 0);
		}

		public static bool Theirs(Component behaviour)
		{
			if (!VersusMode.InMatch || !Known || behaviour == null)
			{
				return false;
			}
			PlayableCard component = behaviour.GetComponent<PlayableCard>();
			if (component != null)
			{
				return component.OpponentCard;
			}
			return false;
		}

		[HarmonyPatch(typeof(PlayableCard), "Die")]
		[HarmonyPrefix]
		public static void TheirBonesForADeath(PlayableCard __instance)
		{
			if (!VersusMode.InMatch || __instance == null || __instance.Dead || __instance.Slot == null)
			{
				return;
			}
			if (__instance.OpponentCard)
			{
				if (!__instance.InOpponentQueue)
				{
					Bones += ((!__instance.HasAbility(Ability.QuadrupleBones)) ? 1 : 4);
				}
				return;
			}
			BoardManager instance = Singleton<BoardManager>.Instance;
			if (instance == null)
			{
				return;
			}
			foreach (CardSlot item in instance.OpponentSlotsCopy)
			{
				if (item.Card != null && !item.Card.Dead && item.Card.HasAbility(Ability.OpponentBones))
				{
					Bones++;
				}
			}
		}

		[HarmonyPatch(typeof(CardsInHand), "GetStatValues")]
		[HarmonyPostfix]
		public static void TheirHand(CardsInHand __instance, ref int[] __result)
		{
			if (Theirs(__instance))
			{
				__result = new int[2] { Hand, 0 };
			}
		}

		[HarmonyPatch(typeof(Lammergeier), "GetStatValues")]
		[HarmonyPostfix]
		public static void TheirBones(Lammergeier __instance, ref int[] __result)
		{
			if (Theirs(__instance))
			{
				__result = new int[2]
				{
					Mathf.FloorToInt((float)Bones / 2f),
					0
				};
			}
		}

		[HarmonyPatch(typeof(SacrificesThisTurn), "GetStatValues")]
		[HarmonyPostfix]
		public static void TheirSacrifices(SacrificesThisTurn __instance, ref int[] __result)
		{
			if (Theirs(__instance))
			{
				__result = new int[2] { Sacrifices, 0 };
			}
		}

		[HarmonyPatch(typeof(BellProximity), "GetStatValues")]
		[HarmonyPostfix]
		public static void BellOnItsOwnSide(BellProximity __instance, ref int[] __result)
		{
			if (!VersusMode.InMatch || __instance == null)
			{
				return;
			}
			PlayableCard component = __instance.GetComponent<PlayableCard>();
			BoardManager instance = Singleton<BoardManager>.Instance;
			if (!(component == null) && component.OpponentCard && !(component.Slot == null) && !(instance == null))
			{
				List<CardSlot> opponentSlotsCopy = instance.OpponentSlotsCopy;
				int index = component.Slot.Index;
				int num = 0;
				if (index > 0 && IsChime(opponentSlotsCopy[index - 1].Card))
				{
					num++;
				}
				if (index < opponentSlotsCopy.Count - 2 && IsChime(opponentSlotsCopy[index + 1].Card))
				{
					num++;
				}
				__result = new int[2]
				{
					opponentSlotsCopy.Count - index + num,
					0
				};
			}
		}

		public static bool IsChime(PlayableCard card)
		{
			if (card != null && (UnityEngine.Object)(object)card.Info != null)
			{
				return ((UnityEngine.Object)(object)card.Info).name.Equals("DausBell");
			}
			return false;
		}
	}
	[HarmonyPatch]
	internal static class PixelArtCheck
	{
		private static readonly HashSet<string> Reported = new HashSet<string>();

		[HarmonyPatch(typeof(PixelCardDisplayer), "DisplayInfo")]
		[HarmonyPrefix]
		private static void NoteMissingArt(CardRenderInfo renderInfo)
		{
			if (VersusMode.VersusContext)
			{
				CardInfo cardInfo = renderInfo?.baseInfo;
				if (!((UnityEngine.Object)(object)cardInfo == null) && !(cardInfo.pixelPortrait != null) && Reported.Add(((UnityEngine.Object)(object)cardInfo).name))
				{
					InscryptionMP.Trace.Warn("[art] '" + ((UnityEngine.Object)(object)cardInfo).name + "' has no pixel portrait - it will draw blank here (3D portrait: " + ((cardInfo.portraitTex == null) ? "also missing" : "present") + ")");
				}
			}
		}

		internal static void AuditPool()
		{
			if (!ActInfo.UsesPixelArt(ActInfo.Selected))
			{
				return;
			}
			List<string> list = new List<string>();
			foreach (CardInfo item in DeckStore.Pool)
			{
				if ((UnityEngine.Object)(object)item != null && item.pixelPortrait == null)
				{
					list.Add(((UnityEngine.Object)(object)item).name);
				}
			}
			if (list.Count == 0)
			{
				InscryptionMP.Trace.Info("[art] every card in the Act 2 pool has pixel art");
			}
			else
			{
				InscryptionMP.Trace.Error($"[art] {list.Count} card(s) offered for Act 2 with no pixel art: " + string.Join(", ", list.ToArray()));
			}
		}
	}
	[HarmonyPatch]
	internal static class PixelSigilOverflow
	{
		private static bool _reported;

		[HarmonyPatch(typeof(PixelCardAbilityIcons), "DisplayAbilities", new Type[]
		{
			typeof(List<Ability>),
			typeof(PlayableCard)
		})]
		[HarmonyPrefix]
		private static void ClampToAvailableLayouts(PixelCardAbilityIcons __instance, ref List<Ability> abilities)
		{
			if (abilities != null && abilities.Count != 0 && AccessTools.Field(typeof(PixelCardAbilityIcons), "abilityIconGroups")?.GetValue(__instance) is List<GameObject> { Count: not 0 } list)
			{
				if (!_reported)
				{
					_reported = true;
					InscryptionMP.Trace.Info($"[act2] the pixel card can lay out at most {list.Count} sigil(s)");
				}
				if (abilities.Count > list.Count)
				{
					List<Ability> range = abilities.GetRange(0, list.Count);
					InscryptionMP.Trace.Warn($"[act2] card has {abilities.Count} sigils but only {list.Count} fit - " + "showing " + string.Join(", ", range));
					abilities = range;
				}
			}
		}
	}
	[BepInPlugin("dev.sdfgh.inscryptionrunpvp", "InscryptionRunPvP", "1.1")]
	public class Plugin : BaseUnityPlugin
	{
		public const string Guid = "dev.sdfgh.inscryptionrunpvp";

		public const string Name = "InscryptionRunPvP";

		public const string Version = "0.1.2";

		internal static ManualLogSource Log;

		internal static MonoBehaviour Runner;

		private Harmony _harmony;

		private void Awake()
		{
			Log = base.Logger;
			Runner = this;
			InscryptionMP.Trace.Init();
			Application.logMessageReceived += delegate(string condition, string stack, LogType type)
			{
				if (type == LogType.Exception || type == LogType.Error)
				{
					InscryptionMP.Trace.Error($"[unity] {type}: {condition} || {stack}");
				}
			};
			Log.LogInfo("=====================================");
			Log.LogInfo("InscryptionRunPvP v1.1 loaded. [原生地图版]");
			Log.LogInfo("Unity: " + Application.unityVersion);
			Log.LogInfo("=====================================");
			_harmony = new Harmony("dev.sdfgh.inscryptionrunpvp");
			_harmony.PatchAll(typeof(Plugin).Assembly);
			Log.LogInfo("已应用 Harmony 补丁。");
			base.gameObject.AddComponent<MpMenu>();
			if (InscryptionMP.CardArtExporter.Wanted())
			{
				base.gameObject.AddComponent<InscryptionMP.CardArtExporter>();
				Log.LogInfo("已启用开发用卡牌导出功能，按 F6 导出卡池。");
			}
			Log.LogInfo("按 F7 打开双人菜单，F8 开始对战，F12 退出。");
			Log.LogInfo("构筑对战：连接对手后，在大厅开始构筑。");
			MatchRules.Bind(base.Config.Bind("Match", "Rules", Rules.Default.Encode(), "房主的自定义规则。可在菜单中调整，设置会保留至下次启动。draw=random 使用原版发牌方式，draw=order 按牌库顺序抽牌。"));
			Player.Bind(base.Config.Bind("Match", "Name", "", "大厅昵称。留空时使用 Steam 昵称，无法获取时显示房主或客人。"));
			InscryptionMP.Autopilot.Boot(this);
			ConfigEntry<bool> configEntry = base.Config.Bind("Dev", "AutoRun", defaultValue: false, "开发选项。自动主持直连构筑对战并处理事件，仅供 tools/run-peer.py 测试，正常游玩请关闭。");
			ConfigEntry<bool> configEntry2 = base.Config.Bind("Dev", "AutoRunQuit", defaultValue: false, "开发选项。自动构筑对战结束后关闭游戏。");
			ConfigEntry<string> configEntry3 = base.Config.Bind("Dev", "AutoRunBattleResult", "win", "开发选项。自动对战结果可设为 win（胜）、lose（负）或 alternate（交替）。");
			RunAuto.Boot(this, configEntry.Value, configEntry2.Value, configEntry3.Value);
			if (base.Config.Bind("Dev", "AutoHost", defaultValue: false, "启动游戏时自动开启直连主机。默认关闭，正常游玩时请从菜单手动创建主机。").Value)
			{
				InscryptionMP.Trace.Info("[boot] AutoHost enabled - hosting immediately.");
				Net.Host();
			}
		}

		private void OnDestroy()
		{
			_harmony?.UnpatchSelf();
		}

		private void OnApplicationQuit()
		{
			if (VersusMode.InMatch)
			{
				Net.Send("OVER WON");
			}
			Net.Shutdown();
		}
	}
	[HarmonyPatch]
	internal static class Probe
	{
		[HarmonyPatch(typeof(TurnManager), "OnCombatBellRang")]
		[HarmonyPostfix]
		private static void BellRang()
		{
			if (VersusMode.InMatch)
			{
				InscryptionMP.Trace.Info($"[probe] bell rang - local player ended turn {Singleton<TurnManager>.Instance?.TurnNumber}");
			}
		}
	}
	public static class Protocol
	{
		public struct SlotState
		{
			public string Name;

			public int Attack;

			public int Health;

			public string[] Sigils;

			public bool HasStats;

			public bool IsEmpty
			{
				get
				{
					if (!string.IsNullOrEmpty(Name))
					{
						return Name == "-";
					}
					return true;
				}
			}
		}

		public const string EndTurn = "END";

		public const int Version = 12;

		public const int MinCompatible = 12;

		public const string HelloPrefix = "HELLO ";

		public const string StartPrefix = "START ";

		public const string VotePrefix = "VOTE ";

		public const string ReadyPrefix = "READY ";

		public const string RulesPrefix = "RULES ";

		public const string NamePrefix = "NAME ";

		public const string ChatPrefix = "CHAT ";

		public const string EmotePrefix = "EMOTE ";

		public const string SacrificePrefix = "SAC ";

		public const string BoardPrefix = "BOARD ";

		public const string EmptySlot = "-";

		private static readonly string[] EmptySigils = new string[0];

		public const string AimPrefix = "AIM ";

		public const string LatchPrefix = "LATCH ";

		public const string YouWon = "OVER WON";

		public const string YouLost = "OVER LOST";

		public const string ScalePrefix = "SCALE ";

		public const string StatePrefix = "STATE ";

		public const string RunStartPrefix = "RUNSTART ";

		public const string RunNodePrefix = "RUNNODE ";

		public const string RunPickPrefix = "RUNPICK ";

		public const string RunReadyPrefix = "RUNREADY ";

		public const string RunContinuePrefix = "RUNCONT ";

		public const string RunQuit = "RUNQUIT";

		public static string Hello => "HELLO " + 12 + " 1.1";

		public static bool TryParseHello(string msg, out int protocolVersion, out string modVersion)
		{
			protocolVersion = 0;
			modVersion = "?";
			if (msg == null || !msg.StartsWith("HELLO "))
			{
				return false;
			}
			string[] array = msg.Substring("HELLO ".Length).Split(new char[1] { ' ' });
			if (array.Length < 1 || !int.TryParse(array[0], out protocolVersion))
			{
				return false;
			}
			if (array.Length > 1)
			{
				modVersion = array[1];
			}
			return true;
		}

		public static string StartMatch(MatchAct act)
		{
			int num = (int)act;
			return "START " + num;
		}

		public static bool TryParseStart(string msg, out MatchAct act)
		{
			act = MatchAct.Act1;
			if (msg == null || !msg.StartsWith("START "))
			{
				return false;
			}
			if (!int.TryParse(msg.Substring("START ".Length), out var result))
			{
				return false;
			}
			if (result < 1 || result > 3)
			{
				return false;
			}
			act = (MatchAct)result;
			return true;
		}

		public static string Vote(MatchAct act)
		{
			int num = (int)act;
			return "VOTE " + num;
		}

		public static bool TryParseVote(string msg, out MatchAct act)
		{
			act = MatchAct.Act1;
			if (msg == null || !msg.StartsWith("VOTE "))
			{
				return false;
			}
			if (!int.TryParse(msg.Substring("VOTE ".Length), out var result))
			{
				return false;
			}
			if (result < 1 || result > 3)
			{
				return false;
			}
			act = (MatchAct)result;
			return true;
		}

		public static string Ready(bool ready)
		{
			return "READY " + (ready ? "1" : "0");
		}

		public static bool TryParseReady(string msg, out bool ready)
		{
			ready = false;
			if (msg == null || !msg.StartsWith("READY "))
			{
				return false;
			}
			string text = msg.Substring("READY ".Length).Trim();
			if (text != "0" && text != "1")
			{
				return false;
			}
			ready = text == "1";
			return true;
		}

		public static string RulesLine(string payload)
		{
			return "RULES " + payload;
		}

		public static bool TryParseRules(string msg, out string payload)
		{
			payload = null;
			if (msg == null || !msg.StartsWith("RULES "))
			{
				return false;
			}
			payload = msg.Substring("RULES ".Length).Trim();
			return true;
		}

		public static string NameLine(string name)
		{
			return "NAME " + name;
		}

		public static bool TryParseName(string msg, out string name)
		{
			name = null;
			if (msg == null || !msg.StartsWith("NAME "))
			{
				return false;
			}
			name = msg.Substring("NAME ".Length).Trim();
			return name.Length > 0;
		}

		public static string ChatLine(string text)
		{
			return "CHAT " + text;
		}

		public static bool TryParseChat(string msg, out string text)
		{
			text = null;
			if (msg == null || !msg.StartsWith("CHAT "))
			{
				return false;
			}
			text = msg.Substring("CHAT ".Length);
			return text.Length > 0;
		}

		public static string EmoteLine(int index)
		{
			return "EMOTE " + index;
		}

		public static bool TryParseEmote(string msg, out int index)
		{
			index = -1;
			if (msg != null && msg.StartsWith("EMOTE "))
			{
				return int.TryParse(msg.Substring("EMOTE ".Length).Trim(), out index);
			}
			return false;
		}

		public static string Sacrifice(int slotIndex)
		{
			return "SAC " + slotIndex;
		}

		public static bool TryParseSacrifice(string msg, out int slotIndex)
		{
			slotIndex = -1;
			if (msg != null && msg.StartsWith("SAC "))
			{
				return int.TryParse(msg.Substring("SAC ".Length), out slotIndex);
			}
			return false;
		}

		public static string EncodeSlot(string name, int attack, int health, string[] sigils = null)
		{
			if (string.IsNullOrEmpty(name) || name == "-")
			{
				return "-";
			}
			string text = name + ":" + attack + "/" + health;
			if (sigils != null && sigils.Length != 0)
			{
				text = text + ":" + string.Join(",", sigils);
			}
			return text;
		}

		public static SlotState DecodeSlot(string token)
		{
			SlotState result = new SlotState
			{
				Name = "-",
				Sigils = EmptySigils
			};
			if (string.IsNullOrEmpty(token) || token == "-")
			{
				return result;
			}
			string[] array = token.Split(new char[1] { ':' });
			result.Name = array[0];
			if (array.Length > 1)
			{
				string[] array2 = array[1].Split(new char[1] { '/' });
				if (array2.Length == 2 && int.TryParse(array2[0], out var result2) && int.TryParse(array2[1], out var result3))
				{
					result.Attack = result2;
					result.Health = result3;
					result.HasStats = true;
				}
			}
			if (array.Length > 2 && array[2].Length > 0)
			{
				result.Sigils = array[2].Split(new char[1] { ',' });
			}
			return result;
		}

		public static string Board(string[] encodedSlots)
		{
			return "BOARD " + string.Join("|", encodedSlots);
		}

		public static bool TryParseBoard(string msg, out string[] slots)
		{
			slots = null;
			if (msg == null || !msg.StartsWith("BOARD "))
			{
				return false;
			}
			slots = msg.Substring("BOARD ".Length).Split(new char[1] { '|' });
			return true;
		}

		public static string Aim(int attackerSlot, int[] targets)
		{
			return "AIM " + attackerSlot + " " + string.Join(",", Array.ConvertAll(targets, (int t) => t.ToString()));
		}

		public static bool TryParseAim(string msg, out int attackerSlot, out int[] targets)
		{
			attackerSlot = -1;
			targets = null;
			if (msg == null || !msg.StartsWith("AIM "))
			{
				return false;
			}
			string[] array = msg.Substring("AIM ".Length).Split(new char[1] { ' ' });
			if (array.Length != 2 || !int.TryParse(array[0], out attackerSlot))
			{
				return false;
			}
			string[] array2 = array[1].Split(new char[1] { ',' });
			List<int> list = new List<int>();
			string[] array3 = array2;
			for (int i = 0; i < array3.Length; i++)
			{
				if (int.TryParse(array3[i], out var result))
				{
					list.Add(result);
				}
			}
			if (list.Count == 0)
			{
				return false;
			}
			targets = list.ToArray();
			return true;
		}

		public static string LatchTarget(bool sendersOwnSide, int slotIndex)
		{
			return "LATCH " + (sendersOwnSide ? "P" : "O") + " " + slotIndex;
		}

		public static bool TryParseLatch(string msg, out bool sendersOwnSide, out int slotIndex)
		{
			sendersOwnSide = false;
			slotIndex = -1;
			if (msg == null || !msg.StartsWith("LATCH "))
			{
				return false;
			}
			string[] array = msg.Substring("LATCH ".Length).Split(new char[1] { ' ' });
			if (array.Length != 2)
			{
				return false;
			}
			if (array[0] != "P" && array[0] != "O")
			{
				return false;
			}
			if (!int.TryParse(array[1], out slotIndex))
			{
				return false;
			}
			sendersOwnSide = array[0] == "P";
			return true;
		}

		public static string Scale(int balance)
		{
			return "SCALE " + balance;
		}

		public static bool TryParseScale(string msg, out int balance)
		{
			balance = 0;
			if (msg != null && msg.StartsWith("SCALE "))
			{
				return int.TryParse(msg.Substring("SCALE ".Length).Trim(), out balance);
			}
			return false;
		}

		public static string State(int hand, int bones, int sacrifices)
		{
			return "STATE " + hand + " " + bones + " " + sacrifices;
		}

		public static bool TryParseState(string msg, out int hand, out int bones, out int sacrifices)
		{
			hand = (bones = (sacrifices = 0));
			if (msg == null || !msg.StartsWith("STATE "))
			{
				return false;
			}
			string[] array = msg.Substring("STATE ".Length).Trim().Split(new char[1] { ' ' });
			if (array.Length == 3 && int.TryParse(array[0], out hand) && hand >= 0 && int.TryParse(array[1], out bones) && bones >= 0 && int.TryParse(array[2], out sacrifices))
			{
				return sacrifices >= 0;
			}
			return false;
		}

		public static string Play(string cardName, int slotIndex)
		{
			return $"PLAY {cardName} {slotIndex}";
		}

		public static bool TryParsePlay(string msg, out string cardName, out int slotIndex)
		{
			cardName = null;
			slotIndex = -1;
			if (msg == null || !msg.StartsWith("PLAY "))
			{
				return false;
			}
			string[] array = msg.Split(new char[1] { ' ' });
			if (array.Length != 3)
			{
				return false;
			}
			if (!int.TryParse(array[2], out slotIndex))
			{
				return false;
			}
			cardName = array[1];
			return true;
		}

		public static bool IsRunMessage(string msg)
		{
			if (msg != null)
			{
				if (!(msg == "RUNQUIT") && !msg.StartsWith("RUNSTART ") && !msg.StartsWith("RUNNODE ") && !msg.StartsWith("RUNPICK ") && !msg.StartsWith("RUNREADY "))
				{
					return msg.StartsWith("RUNCONT ");
				}
				return true;
			}
			return false;
		}

		public static string RunStartLine(int candles, int layers)
		{
			return "RUNSTART " + candles + " " + layers;
		}

		public static bool TryParseRunStart(string msg, out int candles, out int layers)
		{
			candles = (layers = 0);
			if (msg == null || !msg.StartsWith("RUNSTART "))
			{
				return false;
			}
			string[] array = msg.Substring("RUNSTART ".Length).Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (array.Length == 2 && int.TryParse(array[0], out candles))
			{
				return int.TryParse(array[1], out layers);
			}
			return false;
		}

		public static string RunNodeLine(int battle, int layer, string nodeA, string nodeB)
		{
			return "RUNNODE " + battle + " " + layer + " " + nodeA + " " + nodeB;
		}

		public static bool TryParseRunNode(string msg, out int battle, out int layer, out string nodeA, out string nodeB)
		{
			battle = (layer = 0);
			nodeA = (nodeB = null);
			if (msg == null || !msg.StartsWith("RUNNODE "))
			{
				return false;
			}
			string[] array = msg.Substring("RUNNODE ".Length).Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (array.Length != 4 || !int.TryParse(array[0], out battle) || !int.TryParse(array[1], out layer))
			{
				return false;
			}
			nodeA = array[2];
			nodeB = array[3];
			if (nodeA.Length > 0)
			{
				return nodeB.Length > 0;
			}
			return false;
		}

		public static string RunPickLine(int battle, int layer, int nodeIndex)
		{
			return "RUNPICK " + battle + " " + layer + " " + nodeIndex;
		}

		public static bool TryParseRunPick(string msg, out int battle, out int layer, out int nodeIndex)
		{
			battle = (layer = (nodeIndex = -1));
			if (msg == null || !msg.StartsWith("RUNPICK "))
			{
				return false;
			}
			string[] array = msg.Substring("RUNPICK ".Length).Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (array.Length == 3 && int.TryParse(array[0], out battle) && int.TryParse(array[1], out layer))
			{
				return int.TryParse(array[2], out nodeIndex);
			}
			return false;
		}

		public static string RunReadyLine(int battle, int layer)
		{
			return "RUNREADY " + battle + " " + layer;
		}

		public static bool TryParseRunReady(string msg, out int battle, out int layer)
		{
			battle = (layer = -1);
			if (msg == null || !msg.StartsWith("RUNREADY "))
			{
				return false;
			}
			string[] array = msg.Substring("RUNREADY ".Length).Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (array.Length == 2 && int.TryParse(array[0], out battle))
			{
				return int.TryParse(array[1], out layer);
			}
			return false;
		}

		public static string RunContinueLine(int battle)
		{
			return "RUNCONT " + battle;
		}

		public static bool TryParseRunContinue(string msg, out int battle)
		{
			battle = -1;
			if (msg == null || !msg.StartsWith("RUNCONT "))
			{
				return false;
			}
			string[] array = msg.Substring("RUNCONT ".Length).Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			if (array.Length == 1)
			{
				return int.TryParse(array[0], out battle);
			}
			return false;
		}
	}
	public static class RuleBook
	{
		public sealed class Dial
		{
			public string Key;

			public string Label;

			public string[] Choices;

			public string Note;

			public Func<Rules, int> IndexOf;

			public Func<Rules, int, Rules> WithIndex;

			public string TextOf(Rules r)
			{
				int num = IndexOf(r);
				if (num < 0 || num >= Choices.Length)
				{
					return "?";
				}
				return Choices[num];
			}
		}

		private static readonly int[] WinValues = new int[4] { 3, 5, 7, 10 };

		private static readonly int[] HandValues = new int[4] { 3, 4, 5, 6 };

		private static readonly int[] DrawValues = new int[2] { 1, 2 };

		private static readonly int[] DeckValues = new int[4] { 10, 20, 30, 40 };

		private static readonly int[] SigilValues = new int[3] { 2, 3, 4 };

		private static readonly int[] BoneValues = new int[4] { 0, 1, 2, 3 };

		public static readonly Dial[] Dials = StoatEgg.AddDial(new Dial[9]
		{
			new Dial
			{
				Key = "draw",
				Label = "抽牌顺序",
				Choices = new string[2] { "随机", "按顺序" },
				Note = "按顺序：从牌库顶按你构筑卡组的顺序抽牌。",
				IndexOf = (Rules r) => (r.Draw == CardDraw.InOrder) ? 1 : 0,
				WithIndex = delegate(Rules r, int i)
				{
					r.Draw = ((i == 1) ? CardDraw.InOrder : CardDraw.Random);
					return r;
				}
			},
			new Dial
			{
				Key = "win",
				Label = "获胜伤害",
				Choices = new string[4] { "3", "5", "7", "10" },
				Note = "天秤需要倾斜到多少点才能获胜；游戏默认是 5。",
				IndexOf = (Rules r) => Nearest(WinValues, r.DamageToWin),
				WithIndex = delegate(Rules r, int i)
				{
					r.DamageToWin = WinValues[i];
					return r;
				}
			},
			new Dial
			{
				Key = "hand",
				Label = "起手牌数",
				Choices = new string[4] { "3", "4", "5", "6" },
				Note = "第一回合前抽到的牌数，包含侧牌堆提供的牌。",
				IndexOf = (Rules r) => Nearest(HandValues, r.StartingHand),
				WithIndex = delegate(Rules r, int i)
				{
					r.StartingHand = HandValues[i];
					return r;
				}
			},
			new Dial
			{
				Key = "draws",
				Label = "每回合抽牌",
				Choices = new string[2] { "1", "2" },
				Note = "每个自己的回合开始时抽几张牌。",
				IndexOf = (Rules r) => Nearest(DrawValues, r.DrawsPerTurn),
				WithIndex = delegate(Rules r, int i)
				{
					r.DrawsPerTurn = DrawValues[i];
					return r;
				}
			},
			new Dial
			{
				Key = "deck",
				Label = "卡组上限",
				Choices = new string[4] { "10", "20", "30", "40" },
				Note = "卡组最多能容纳的牌数，双方都必须满足。",
				IndexOf = (Rules r) => Nearest(DeckValues, r.MaxDeck),
				WithIndex = delegate(Rules r, int i)
				{
					r.MaxDeck = DeckValues[i];
					return r;
				}
			},
			new Dial
			{
				Key = "sigils",
				Label = "单卡印记上限",
				Choices = new string[3] { "2", "3", "4" },
				Note = "包含卡牌自带的印记；第二章取前两个印记。",
				IndexOf = (Rules r) => Nearest(SigilValues, r.SigilsPerCard),
				WithIndex = delegate(Rules r, int i)
				{
					r.SigilsPerCard = SigilValues[i];
					return r;
				}
			},
			new Dial
			{
				Key = "side",
				Label = "侧牌堆",
				Choices = new string[3] { "标准", "蜜蜂", "无" },
				Note = "第一章为松鼠，第三章为空容器；蜜蜂是 1/1 且具飞行。",
				IndexOf = (Rules r) => (int)r.Side,
				WithIndex = delegate(Rules r, int i)
				{
					r.Side = (SidePile)i;
					return r;
				}
			},
			new Dial
			{
				Key = "first",
				Label = "首轮先攻",
				Choices = new string[2] { "房主", "对手" },
				Note = "仅决定首轮攻击次序，双方同时出牌。",
				IndexOf = (Rules r) => r.GuestFirst ? 1 : 0,
				WithIndex = delegate(Rules r, int i)
				{
					r.GuestFirst = i == 1;
					return r;
				}
			},
			new Dial
			{
				Key = "bones",
				Label = "初始骨头",
				Choices = new string[4] { "0", "1", "2", "3" },
				Note = "打第一张牌前拥有的骨头数；第三章使用能量。",
				IndexOf = (Rules r) => Nearest(BoneValues, r.StartingBones),
				WithIndex = delegate(Rules r, int i)
				{
					r.StartingBones = BoneValues[i];
					return r;
				}
			}
		});

		public static int Nearest(int[] values, int value)
		{
			int num = 0;
			for (int i = 1; i < values.Length; i++)
			{
				if (Math.Abs(values[i] - value) < Math.Abs(values[num] - value))
				{
					num = i;
				}
			}
			return num;
		}

		public static Dial Find(string key)
		{
			Dial[] dials = Dials;
			foreach (Dial dial in dials)
			{
				if (dial.Key == key)
				{
					return dial;
				}
			}
			return null;
		}
	}
	[HarmonyPatch]
	internal static class RuleBookFallbacks
	{
		private static readonly AbilityMetaCategory[] RulebookCategories = new AbilityMetaCategory[4]
		{
			AbilityMetaCategory.Part1Rulebook,
			AbilityMetaCategory.Part3Rulebook,
			AbilityMetaCategory.GrimoraRulebook,
			AbilityMetaCategory.MagnificusRulebook
		};

		[HarmonyPatch(typeof(RuleBookInfo), "AbilityShouldBeAdded")]
		[HarmonyPostfix]
		private static void WidenAbilities(int abilityIndex, ref bool __result)
		{
			if (__result || !VersusMode.VersusContext)
			{
				return;
			}
			AbilityInfo info = AbilitiesUtil.GetInfo((Ability)abilityIndex);
			if (info == null || info.metaCategories == null)
			{
				return;
			}
			AbilityMetaCategory[] rulebookCategories = RulebookCategories;
			foreach (AbilityMetaCategory item in rulebookCategories)
			{
				if (info.metaCategories.Contains(item))
				{
					__result = true;
					return;
				}
			}
			if (!string.IsNullOrEmpty(info.rulebookName))
			{
				__result = true;
			}
		}

		[HarmonyPatch(typeof(RuleBookInfo), "StatIconShouldBeAdded")]
		[HarmonyPostfix]
		private static void WidenStatIcons(int iconIndex, ref bool __result)
		{
			if (__result || !VersusMode.VersusContext)
			{
				return;
			}
			StatIconInfo iconInfo = StatIconInfo.GetIconInfo((SpecialStatIcon)iconIndex);
			if (iconInfo == null || iconInfo.metaCategories == null)
			{
				return;
			}
			AbilityMetaCategory[] rulebookCategories = RulebookCategories;
			foreach (AbilityMetaCategory item in rulebookCategories)
			{
				if (iconInfo.metaCategories.Contains(item))
				{
					__result = true;
					break;
				}
			}
		}

		[HarmonyPatch(typeof(RuleBookController), "OpenToAbilityPage")]
		[HarmonyPrefix]
		private static bool GuardMissingPage(RuleBookController __instance, string abilityName)
		{
			if (!VersusMode.VersusContext)
			{
				return true;
			}
			if (!(AccessTools.Property(typeof(RuleBookController), "PageData")?.GetValue(__instance) is List<RuleBookPageInfo> list))
			{
				return true;
			}
			if (list.Exists((RuleBookPageInfo x) => x.abilityPage && x.pageId == abilityName))
			{
				return true;
			}
			InscryptionMP.Trace.Warn("[rulebook] no page for '" + abilityName + "' - not flipping to a wrong one");
			return false;
		}
	}
	public enum CardDraw
	{
		Random,
		InOrder
	}
	public enum SidePile
	{
		Standard,
		Bees,
		None
	}
	public struct Rules
	{
		public bool Custom;

		public CardDraw Draw;

		public int DamageToWin;

		public int StartingHand;

		public int DrawsPerTurn;

		public int MaxDeck;

		public int SigilsPerCard;

		public SidePile Side;

		public bool GuestFirst;

		public int StartingBones;

		public static Rules Default => new Rules
		{
			Custom = false,
			Draw = CardDraw.Random,
			DamageToWin = 5,
			StartingHand = 4,
			DrawsPerTurn = 1,
			MaxDeck = 20,
			SigilsPerCard = 2,
			Side = SidePile.Standard,
			GuestFirst = false,
			StartingBones = 0
		};

		public bool IsVanilla
		{
			get
			{
				Rules other = Default;
				other.Custom = Custom;
				return SameAs(other);
			}
		}

		public string DrawName
		{
			get
			{
				if (Draw != CardDraw.InOrder)
				{
					return "随机";
				}
				return "按顺序";
			}
		}

		public string SideName => Side switch
		{
			SidePile.Bees => "蜜蜂",
			SidePile.None => "无",
			_ => "标准",
		};

		public string Encode()
		{
			return "custom=" + (Custom ? "1" : "0") + ";draw=" + ((Draw == CardDraw.InOrder) ? "order" : "random") + ";win=" + DamageToWin + ";hand=" + StartingHand + ";draws=" + DrawsPerTurn + ";deck=" + MaxDeck + ";sigils=" + SigilsPerCard + ";side=" + SideKey(Side) + ";first=" + (GuestFirst ? "guest" : "host") + ";bones=" + StartingBones;
		}

		public static Rules Decode(string payload)
		{
			Rules result = Default;
			if (string.IsNullOrEmpty(payload))
			{
				return result;
			}
			string[] array = payload.Split(new char[1] { ';' });
			foreach (string text in array)
			{
				int num = text.IndexOf('=');
				if (num > 0)
				{
					string text2 = text.Substring(0, num).Trim();
					string text3 = text.Substring(num + 1).Trim();
					switch (text2)
					{
					case "custom":
						result.Custom = text3 == "1";
						break;
					case "draw":
						result.Draw = ((text3 == "order") ? CardDraw.InOrder : CardDraw.Random);
						break;
					case "win":
						result.DamageToWin = Clamp(text3, result.DamageToWin, 1, 50);
						break;
					case "hand":
						result.StartingHand = Clamp(text3, result.StartingHand, 1, 10);
						break;
					case "draws":
						result.DrawsPerTurn = Clamp(text3, result.DrawsPerTurn, 1, 3);
						break;
					case "deck":
						result.MaxDeck = Clamp(text3, result.MaxDeck, 6, 60);
						break;
					case "sigils":
						result.SigilsPerCard = Clamp(text3, result.SigilsPerCard, 1, 6);
						break;
					case "side":
						result.Side = SideFrom(text3, result.Side);
						break;
					case "first":
						result.GuestFirst = text3 == "guest";
						break;
					case "bones":
						result.StartingBones = Clamp(text3, result.StartingBones, 0, 10);
						break;
					}
				}
			}
			return result;
		}

		public static int Clamp(string raw, int fallback, int min, int max)
		{
			if (!int.TryParse(raw, out var result))
			{
				return fallback;
			}
			if (result >= min)
			{
				if (result <= max)
				{
					return result;
				}
				return max;
			}
			return min;
		}

		public static string SideKey(SidePile side)
		{
			return side switch
			{
				SidePile.Bees => "bees",
				SidePile.None => "none",
				_ => "standard",
			};
		}

		public static SidePile SideFrom(string value, SidePile fallback)
		{
			return value switch
			{
				"bees" => SidePile.Bees,
				"none" => SidePile.None,
				"standard" => SidePile.Standard,
				_ => fallback,
			};
		}

		public bool SameAs(Rules other)
		{
			if (Custom == other.Custom && Draw == other.Draw && DamageToWin == other.DamageToWin && StartingHand == other.StartingHand && DrawsPerTurn == other.DrawsPerTurn && MaxDeck == other.MaxDeck && SigilsPerCard == other.SigilsPerCard && Side == other.Side && GuestFirst == other.GuestFirst)
			{
				return StartingBones == other.StartingBones;
			}
			return false;
		}

		public string ShortSummary(int show = 2)
		{
			if (IsVanilla)
			{
				return "游戏默认规则";
			}
			List<string> list = Changes();
			if (list.Count <= show)
			{
				return string.Join("  /  ", list.ToArray());
			}
			List<string> range = list.GetRange(0, show);
			range.Add("另有 " + (list.Count - show) + " 项");
			return string.Join("  /  ", range.ToArray());
		}

		public string Summary()
		{
			if (IsVanilla)
			{
				return "游戏默认规则。";
			}
			return string.Join("  /  ", Changes().ToArray());
		}

		private List<string> Changes()
		{
			List<string> list = new List<string>();
			Rules rules = Default;
			if (Draw != rules.Draw)
			{
				list.Add("抽牌：" + DrawName);
			}
			if (DamageToWin != rules.DamageToWin)
			{
				list.Add(DamageToWin + " 点获胜");
			}
			if (StartingHand != rules.StartingHand)
			{
				list.Add("起手 " + StartingHand + " 张");
			}
			if (DrawsPerTurn != rules.DrawsPerTurn)
			{
				list.Add("每回合抽 " + DrawsPerTurn + " 张");
			}
			if (MaxDeck != rules.MaxDeck)
			{
				list.Add("卡组上限 " + MaxDeck + " 张");
			}
			if (SigilsPerCard != rules.SigilsPerCard)
			{
				list.Add("单卡最多 " + SigilsPerCard + " 个印记");
			}
			if (Side != rules.Side)
			{
				list.Add("侧牌堆：" + SideName);
			}
			if (GuestFirst != rules.GuestFirst)
			{
				list.Add("对手先手");
			}
			if (StartingBones != rules.StartingBones)
			{
				list.Add("初始骨头 " + StartingBones);
			}
			return list;
		}
	}
	public static class DeckLimits
	{
		public const int Min = 6;

		public const int Ceiling = 60;
	}
	public static class RunAuto
	{
		private static bool _active;

		private static bool _quitWhenDone;

		private static bool _hosted;

		private static bool _finishedLogged;

		private static bool _quitRequested;

		private static string _battleResult = "win";

		private static float _battleSince;

		private static float _postBattleSince;

		private static float _finishedAt;

		public static bool Active => _active;

		public static void Boot(MonoBehaviour plugin, bool autoRun, bool quitWhenDone, string battleResult)
		{
			if (autoRun)
			{
				_active = true;
				_quitWhenDone = quitWhenDone;
				_battleResult = (string.IsNullOrEmpty(battleResult) ? "win" : battleResult.Trim().ToLowerInvariant());
				InscryptionMP.Trace.Info("[runauto] enabled (Dev/AutoRun), battle result=" + _battleResult);
				InscryptionMP.Background.ForceOn();
				plugin.StartCoroutine(HostFlow(plugin));
			}
		}

		public static IEnumerator HostFlow(MonoBehaviour plugin)
		{
			float deadline = Time.realtimeSinceStartup + 120f;
			while (Time.realtimeSinceStartup < deadline)
			{
				List<CardInfo> allData = ScriptableObjectLoader<CardInfo>.AllData;
				if (allData != null && allData.Count > 0)
				{
					break;
				}
				yield return new WaitForSeconds(0.5f);
			}
			yield return new WaitForSeconds(1.5f);
			if (_hosted)
			{
				yield break;
			}
			_hosted = true;
			Net.Host();
			InscryptionMP.Trace.Info("[runauto] hosting on " + 27333 + ", waiting for the scripted peer");
			deadline = Time.realtimeSinceStartup + 120f;
			while ((!Net.Connected || !Net.PeerVerified) && Time.realtimeSinceStartup < deadline)
			{
				yield return new WaitForSeconds(0.25f);
			}
			if (!Net.Connected || !Net.PeerVerified)
			{
				InscryptionMP.Trace.Error("[runauto] no verified peer connected");
				yield break;
			}
			yield return new WaitForSeconds(1f);
			if (!RunSession.Active && !VersusMode.InMatch && !VersusMode.PendingStart)
			{
				if (RunSession.HostStart(plugin))
				{
					InscryptionMP.Trace.Info("[runauto] host started the Run");
				}
				else
				{
					InscryptionMP.Trace.Error("[runauto] RunSession.HostStart refused");
				}
			}
		}

		public static void Tick(MonoBehaviour host)
		{
			if (!_active || !Net.IsHost || !RunSession.Active)
			{
				return;
			}
			if (VersusMode.InMatch && RunSession.IsRunBattle)
			{
				if (!(Singleton<TurnManager>.Instance == null))
				{
					if (_battleSince <= 0f)
					{
						_battleSince = Time.realtimeSinceStartup;
					}
					if (Time.realtimeSinceStartup - _battleSince > 3f)
					{
						bool flag = ShouldWinBattle();
						InscryptionMP.Trace.Info(string.Format("[runauto] finishing battle {0} as {1}", RunSession.BattleNumber, flag ? "win" : "loss"));
						VersusMode.Finish(host, flag, "run autopilot");
					}
				}
				return;
			}
			_battleSince = 0f;
			if (RunSession.Phase == RunPhase.Finished)
			{
				if (!_finishedLogged)
				{
					_finishedLogged = true;
					_finishedAt = Time.realtimeSinceStartup;
					InscryptionMP.Trace.Info($"[runauto] RUN FINISHED candles you {RunSession.MyCandles} " + $"/ them {RunSession.OpponentCandles}; deck: {RunSession.DeckSummary()}");
				}
				if (_quitWhenDone && !_quitRequested && Time.realtimeSinceStartup - _finishedAt > 3f)
				{
					_quitRequested = true;
					InscryptionMP.Trace.Info("[runauto] quitting");
					Application.Quit();
				}
				return;
			}
			_finishedLogged = false;
			if (RunSession.Phase == RunPhase.EventPick && !RunSession.MyPickMade && RunSession.Nodes != null)
			{
				int num = ChooseEvent();
				if (num >= 0)
				{
					InscryptionMP.Trace.Info("[runauto] choosing " + RunSession.Nodes[num].Title);
					RunSession.ChooseNode(num);
				}
			}
			else if (RunSession.Phase == RunPhase.EventResolve)
			{
				RunEventNode myNode = RunSession.MyNode;
				if (myNode == null)
				{
					return;
				}
				switch (myNode.Type)
				{
				case RunEventType.Scavenge:
					if (RunSession.Deck.Count < 20)
					{
						RunSession.ResolveScavenge(0);
					}
					break;
				case RunEventType.Campfire:
					if (!RunSession.SelectedCampCard.HasValue)
					{
						RunSession.SelectCampfireCard(0);
					}
					else
					{
						RunSession.ResolveCampfire(attack: true);
					}
					break;
				case RunEventType.Graveyard:
					if (RunSession.Deck.Count > 1)
					{
						RunSession.ResolveGraveyard(0);
					}
					break;
				}
			}
			else if (RunSession.Phase == RunPhase.PostBattle)
			{
				if (_postBattleSince <= 0f)
				{
					_postBattleSince = Time.realtimeSinceStartup;
				}
				if (!RunSession.MyContinueMade && Time.realtimeSinceStartup - _postBattleSince > 3f)
				{
					InscryptionMP.Trace.Info("[runauto] continuing after the battle");
					RunSession.RequestContinue();
				}
			}
			else
			{
				_postBattleSince = 0f;
			}
		}

		public static int ChooseEvent()
		{
			bool flag = (RunSession.LayerIndex & 1) == 0;
			int num = -1;
			for (int i = 0; i < RunSession.Nodes.Length; i++)
			{
				if (RunSession.CanChooseNode(i))
				{
					RunEventNode runEventNode = RunSession.Nodes[i];
					if (num < 0)
					{
						num = i;
					}
					if (runEventNode != null && runEventNode.Type == RunEventType.Scavenge == flag)
					{
						return i;
					}
				}
			}
			return num;
		}

		public static bool ShouldWinBattle()
		{
			string battleResult = _battleResult;
			if (!(battleResult == "lose"))
			{
				if (battleResult == "alternate")
				{
					return (RunSession.BattleNumber & 1) == 1;
				}
				return true;
			}
			return false;
		}
	}
	public enum RunPhase
	{
		Idle,
		WaitingForNode,
		EventPick,
		EventResolve,
		WaitingNext,
		AwaitingBattleStart,
		InBattle,
		PostBattle,
		Finished
	}
	public enum RunEventType
	{
		Scavenge,
		Campfire,
		Graveyard
	}
	public sealed class RunCard
	{
		public string Name;

		public int AttackBonus;

		public int HealthBonus;

		public string Describe()
		{
			string text = RunSession.DisplayName(Name);
			if (AttackBonus == 0 && HealthBonus == 0)
			{
				return text;
			}
			return text + " (" + ((AttackBonus >= 0) ? "+" : "") + AttackBonus + "/" + ((HealthBonus >= 0) ? "+" : "") + HealthBonus + ")";
		}
	}
	public sealed class RunEventNode
	{
		public RunEventType Type;

		public string[] Offers = new string[0];

		public string Title
		{
			get
			{
				if (Type == (RunEventType)3)
				{
					return "菌学家";
				}
				return Type switch
				{
					RunEventType.Scavenge => "拾荒",
					RunEventType.Campfire => "篝火",
					_ => "墓地",
				};
			}
		}

		public string Blurb
		{
			get
			{
				if (Type == (RunEventType)3)
				{
					return "将两张同名牌合为一张，攻击与生命相加。";
				}
				return Type switch
				{
					RunEventType.Scavenge => "加入一张牌到你的卡组：" + string.Join(" / ", Offers.Select(RunSession.DisplayName).ToArray()),
					RunEventType.Campfire => "选择你的一张牌：使其获得 +1 攻击或 +2 生命。",
					_ => "从你的卡组中移除一张牌。",
				};
			}
		}

		public string Encode()
		{
			return Type switch
			{
				RunEventType.Scavenge => "scavenge:" + string.Join(",", Offers.Select(Uri.EscapeDataString).ToArray()),
				RunEventType.Campfire => "campfire",
				_ => "graveyard",
			};
		}

		public static RunEventNode Decode(string token)
		{
			if (string.IsNullOrEmpty(token))
			{
				return null;
			}
			int num = token.IndexOf(':');
			string text = ((num < 0) ? token : token.Substring(0, num));
			string text2 = ((num < 0) ? "" : token.Substring(num + 1));
			switch (text)
			{
			case "scavenge":
			{
				string[] array = (from s in text2.Split(new char[1] { ',' })
					select Uri.UnescapeDataString(s)).ToArray();
				if (array.Length != 3)
				{
					return null;
				}
				return new RunEventNode
				{
					Type = RunEventType.Scavenge,
					Offers = array
				};
			}
			case "campfire":
				return new RunEventNode
				{
					Type = RunEventType.Campfire
				};
			case "graveyard":
				return new RunEventNode
				{
					Type = RunEventType.Graveyard
				};
			default:
				return null;
			}
		}
	}
	public static class RunSession
	{
		public const int DefaultCandles = 3;

		public const int DefaultEventLayers = 5;

		public const int MaxEventLayers = 8;

		public const int MaxDeckCards = 20;

		private static readonly string[] Starter = new string[4] { "Stinkbug_Talking", "Wolf_Talking", "Stoat", "Bullfrog" };

		private static readonly string[] OfferExclusions = new string[3] { "Squirrel", "Rabbit", "Ijiraq_UnlockScreen" };

		private static readonly ConcurrentQueue<string> Incoming = new ConcurrentQueue<string>();

		private static readonly System.Random Dice = new System.Random();

		private static readonly Dictionary<string, string> DisplayNames = new Dictionary<string, string>();

		private static List<RunCard> _deck = new List<RunCard>();

		public static RunEventNode[] _nodes;

		private static int? _myPick;

		private static int? _peerPick;

		private static bool _myEventDone;

		private static bool _peerEventDone;

		private static bool _myContinue;

		private static bool _peerContinue;

		private static int? _campCardIndex;

		private static bool _lastBattleWon;

		private static float _uiAvailableAt;

		public static bool Active { get; set; }

		public static RunPhase Phase { get; set; } = RunPhase.Idle;

		public static bool IsHost => Net.IsHost;

		public static int MyCandles { get; set; }

		public static int OpponentCandles { get; set; }

		public static int BattleNumber { get; set; } = 1;

		public static int LayerIndex { get; set; }

		public static int LayersPerBattle { get; set; } = 5;

		public static int PreferredCandles { get; set; } = 3;

		public static int PreferredLayers { get; set; } = 5;

		public static bool IsRunBattle { get; set; }

		public static IList<RunCard> Deck => _deck;

		public static RunEventNode[] Nodes => _nodes;

		public static int? MyPick => _myPick;

		public static int? OpponentPick => _peerPick;

		public static bool MyPickMade => _myPick.HasValue;

		public static bool OpponentPickMade => _peerPick.HasValue;

		public static bool MyEventDone => _myEventDone;

		public static bool OpponentEventDone => _peerEventDone;

		public static bool MyContinueMade => _myContinue;

		public static bool OpponentContinueMade => _peerContinue;

		public static bool LastBattleWon => _lastBattleWon;

		public static int? SelectedCampCard => _campCardIndex;

		public static bool ShowUi
		{
			get
			{
				if (Active && Phase != RunPhase.InBattle && !VersusMode.InMatch && !VersusMode.PendingStart)
				{
					return Time.realtimeSinceStartup >= _uiAvailableAt;
				}
				return false;
			}
		}

		public static bool ReadyForBattle
		{
			get
			{
				if (Active && Phase == RunPhase.AwaitingBattleStart)
				{
					return !IsRunBattle;
				}
				return false;
			}
		}

		public static RunEventNode MyNode
		{
			get
			{
				if (_nodes == null || !_myPick.HasValue)
				{
					return null;
				}
				int value = _myPick.Value;
				if (value < 0 || value >= _nodes.Length)
				{
					return null;
				}
				return _nodes[value];
			}
		}

		public static RunEventNode OpponentNode
		{
			get
			{
				if (_nodes == null || !_peerPick.HasValue)
				{
					return null;
				}
				int value = _peerPick.Value;
				if (value < 0 || value >= _nodes.Length)
				{
					return null;
				}
				return _nodes[value];
			}
		}

		public static bool CaptureMessage(string line)
		{
			if (!Protocol.IsRunMessage(line))
			{
				return false;
			}
			Incoming.Enqueue(line);
			return true;
		}

		public static void OnPeerHello()
		{
			Incoming.Enqueue("RUNRESET");
		}

		public static void OnConnectionClosed()
		{
			Incoming.Enqueue("RUNRESET");
		}

		public static bool HostStart(MonoBehaviour host)
		{
			if (!Net.Connected)
			{
				Notice.Bad("还没有连接到对手。");
				return false;
			}
			if (!Net.IsHost)
			{
				Notice.Bad("只有房主可以开始构筑模式。");
				return false;
			}
			if (!Net.PeerVerified)
			{
				Notice.Bad("对手的模组还在握手，请稍等片刻。");
				return false;
			}
			if (Net.HandshakeError != null)
			{
				Notice.Bad("双方需要使用相同版本的构筑模式。");
				return false;
			}
			if (VersusMode.InMatch || VersusMode.PendingStart)
			{
				Notice.Bad("已有对局正在开始。");
				return false;
			}
			if (Active)
			{
				Notice.Say("已经有一局构筑模式在进行。");
				return false;
			}
			string result;
			while (Incoming.TryDequeue(out result))
			{
			}
			int preferredCandles = PreferredCandles;
			int preferredLayers = PreferredLayers;
			InitLocal(preferredCandles, preferredLayers);
			Lobby.NoteMatchStarting();
			InscryptionMP.Trace.Info($"[run] starting a run: {preferredCandles} candles, {preferredLayers} event layers per battle");
			Net.Send(Protocol.RunStartLine(preferredCandles, preferredLayers));
			SendNextNode();
			return true;
		}

		public static void CycleCandles(int delta)
		{
			PreferredCandles = Wrap(PreferredCandles + delta, 1, 5);
		}

		public static void CycleLayers(int delta)
		{
			PreferredLayers = Wrap(PreferredLayers + delta, 3, 8);
		}

		public static int Wrap(int value, int min, int max)
		{
			if (value < min)
			{
				return max;
			}
			if (value > max)
			{
				return min;
			}
			return value;
		}

		public static void Leave()
		{
			if (Active)
			{
				Net.Send("RUNQUIT");
				InscryptionMP.Trace.Info("[run] leaving the run");
				ClearLocal();
			}
		}

		public static void ClearLocal()
		{
			Active = false;
			Phase = RunPhase.Idle;
			IsRunBattle = false;
			MyCandles = 0;
			OpponentCandles = 0;
			BattleNumber = 1;
			LayerIndex = 0;
			LayersPerBattle = 5;
			_deck = new List<RunCard>();
			_nodes = null;
			_myPick = null;
			_peerPick = null;
			_myEventDone = false;
			_peerEventDone = false;
			_myContinue = false;
			_peerContinue = false;
			_campCardIndex = null;
			_lastBattleWon = false;
			_uiAvailableAt = 0f;
		}

		public static void InitLocal(int candles, int layers)
		{
			Active = true;
			Phase = RunPhase.WaitingForNode;
			IsRunBattle = false;
			MyCandles = Math.Max(1, Math.Min(5, candles));
			OpponentCandles = MyCandles;
			LayersPerBattle = Math.Max(3, Math.Min(8, layers));
			BattleNumber = 1;
			LayerIndex = 0;
			_nodes = null;
			_myPick = null;
			_peerPick = null;
			_myEventDone = false;
			_peerEventDone = false;
			_myContinue = false;
			_peerContinue = false;
			_campCardIndex = null;
			_lastBattleWon = false;
			_uiAvailableAt = 0f;
			_deck = new List<RunCard>();
			string[] starter = Starter;
			foreach (string text in starter)
			{
				if ((UnityEngine.Object)(object)Cards.ByName(text) == null)
				{
					InscryptionMP.Trace.Warn("[run] starter card '" + text + "' did not resolve");
				}
				_deck.Add(new RunCard
				{
					Name = text
				});
			}
			ActInfo.Selected = MatchAct.Act1;
			ActInfo.Current = MatchAct.Act1;
			Match.Reset();
			InscryptionMP.Trace.Info($"[run] initialised on this client: {MyCandles} candles, " + $"{LayersPerBattle} event layers, deck {DeckSummary()}");
		}

		public static void Tick(MonoBehaviour host)
		{
			string result;
			while (Incoming.TryDequeue(out result))
			{
				Handle(result);
			}
			if (Active)
			{
				if (IsRunBattle && VersusMode.InMatch && Phase != RunPhase.InBattle)
				{
					Phase = RunPhase.InBattle;
				}
				if (Net.IsHost && Net.Connected)
				{
					HostAdvance(host);
				}
			}
		}

		public static void Handle(string line)
		{
			int candles;
			int layers;
			if (line == "RUNRESET")
			{
				if (Active)
				{
					InscryptionMP.Trace.Warn("[run] connection changed - ending the run");
					ClearLocal();
				}
			}
			else if (line == "RUNQUIT")
			{
				if (Active)
				{
					InscryptionMP.Trace.Info("[run] opponent left the run");
					ClearLocal();
				}
			}
			else if (Protocol.TryParseRunStart(line, out candles, out layers))
			{
				if (!Net.IsHost && !Active && !VersusMode.InMatch && !VersusMode.PendingStart)
				{
					InitLocal(candles, layers);
					InscryptionMP.Trace.Info("[run] host started the run");
				}
			}
			else
			{
				if (!Active)
				{
					return;
				}
				int battle2;
				int layer2;
				int nodeIndex;
				int battle3;
				int layer3;
				int battle4;
				if (Protocol.TryParseRunNode(line, out var battle, out var layer, out var nodeA, out var nodeB))
				{
					if (!Net.IsHost)
					{
						RunEventNode runEventNode = RunEventNode.Decode(nodeA);
						RunEventNode runEventNode2 = RunEventNode.Decode(nodeB);
						if (runEventNode == null || runEventNode2 == null)
						{
							InscryptionMP.Trace.Error("[run] could not decode the events the host sent");
							return;
						}
						BattleNumber = battle;
						LayerIndex = layer;
						_nodes = new RunEventNode[2] { runEventNode, runEventNode2 };
						_myPick = null;
						_peerPick = null;
						_myEventDone = false;
						_peerEventDone = false;
						_myContinue = false;
						_campCardIndex = null;
						Phase = RunPhase.EventPick;
						InscryptionMP.Trace.Info($"[run] battle {battle}, event layer {layer + 1}: " + runEventNode.Title + " / " + runEventNode2.Title);
					}
				}
				else if (Protocol.TryParseRunPick(line, out battle2, out layer2, out nodeIndex))
				{
					if (battle2 != BattleNumber || layer2 != LayerIndex)
					{
						InscryptionMP.Trace.Warn("[run] pick for a layer that is no longer current - ignoring");
					}
					else if (nodeIndex >= 0 && nodeIndex <= 7)
					{
						_peerPick = nodeIndex;
						if (Phase == RunPhase.EventPick && _myPick.HasValue)
						{
							EnterResolve();
						}
					}
				}
				else if (Protocol.TryParseRunReady(line, out battle3, out layer3))
				{
					if (battle3 == BattleNumber && layer3 == LayerIndex)
					{
						_peerEventDone = true;
						InscryptionMP.Trace.Info("[run] opponent finished their event");
					}
				}
				else if (Protocol.TryParseRunContinue(line, out battle4) && Net.IsHost)
				{
					_peerContinue = true;
					InscryptionMP.Trace.Info($"[run] opponent is ready after battle {battle4}");
				}
			}
		}

		public static void ChooseNode(int nodeIndex)
		{
			if (Active && Phase == RunPhase.EventPick && !_myPick.HasValue && CanChooseNode(nodeIndex))
			{
				_myPick = nodeIndex;
				Net.Send(Protocol.RunPickLine(BattleNumber, LayerIndex, nodeIndex));
				InscryptionMP.Trace.Info("[run] chose " + _nodes[nodeIndex].Title + "; waiting for the opponent's pick");
				if (_peerPick.HasValue)
				{
					EnterResolve();
				}
			}
		}

		public static bool CanChooseNode(int nodeIndex)
		{
			if (!Active || Phase != RunPhase.EventPick || _nodes == null)
			{
				return false;
			}
			if (nodeIndex < 0 || nodeIndex >= _nodes.Length)
			{
				return false;
			}
			RunEventNode runEventNode = _nodes[nodeIndex];
			if (runEventNode == null)
			{
				return false;
			}
			if (runEventNode.Type == RunEventType.Scavenge && _deck.Count >= 20)
			{
				return false;
			}
			if (runEventNode.Type == RunEventType.Graveyard && _deck.Count <= 1)
			{
				return false;
			}
			return true;
		}

		public static void EnterResolve()
		{
			if (Phase == RunPhase.EventPick && _myPick.HasValue && _peerPick.HasValue)
			{
				Phase = RunPhase.EventResolve;
				_campCardIndex = null;
				InscryptionMP.Trace.Info("[run] both picked - you: " + MyNode?.Title + ", opponent: " + OpponentNode?.Title);
			}
		}

		public static bool ResolveScavenge(int offerIndex)
		{
			if (Phase != RunPhase.EventResolve)
			{
				return false;
			}
			RunEventNode myNode = MyNode;
			if (myNode == null || myNode.Type != RunEventType.Scavenge)
			{
				return false;
			}
			if (offerIndex < 0 || offerIndex >= myNode.Offers.Length)
			{
				return false;
			}
			if (_deck.Count >= 20)
			{
				Notice.Bad($"你的卡组已达 {20} 张上限。");
				return false;
			}
			string text = myNode.Offers[offerIndex];
			_deck.Add(new RunCard
			{
				Name = text
			});
			InscryptionMP.Trace.Info("[run] scavenged " + text + "; deck now " + DeckSummary());
			CompleteEvent();
			return true;
		}

		public static void SelectCampfireCard(int deckIndex)
		{
			if (Phase == RunPhase.EventResolve)
			{
				if (deckIndex < 0 || deckIndex >= _deck.Count)
				{
					_campCardIndex = null;
				}
				else
				{
					_campCardIndex = deckIndex;
				}
			}
		}

		public static bool ResolveCampfire(bool attack)
		{
			if (Phase != RunPhase.EventResolve || !_campCardIndex.HasValue)
			{
				return false;
			}
			RunEventNode myNode = MyNode;
			if (myNode == null || myNode.Type != RunEventType.Campfire)
			{
				return false;
			}
			if (_campCardIndex.Value < 0 || _campCardIndex.Value >= _deck.Count)
			{
				return false;
			}
			RunCard runCard = _deck[_campCardIndex.Value];
			if (attack)
			{
				runCard.AttackBonus++;
			}
			else
			{
				runCard.HealthBonus += 2;
			}
			InscryptionMP.Trace.Info("[run] campfire made " + runCard.Describe());
			CompleteEvent();
			return true;
		}

		public static bool ResolveGraveyard(int deckIndex)
		{
			if (Phase != RunPhase.EventResolve)
			{
				return false;
			}
			RunEventNode myNode = MyNode;
			if (myNode == null || myNode.Type != RunEventType.Graveyard)
			{
				return false;
			}
			if (deckIndex < 0 || deckIndex >= _deck.Count)
			{
				return false;
			}
			if (_deck.Count <= 1)
			{
				Notice.Bad("至少要保留一张牌。");
				return false;
			}
			string name = _deck[deckIndex].Name;
			_deck.RemoveAt(deckIndex);
			_campCardIndex = null;
			InscryptionMP.Trace.Info("[run] removed " + name + "; deck now " + DeckSummary());
			CompleteEvent();
			return true;
		}

		public static void CompleteEvent()
		{
			_myEventDone = true;
			_campCardIndex = null;
			Net.Send(Protocol.RunReadyLine(BattleNumber, LayerIndex));
			Phase = ((LayerIndex + 1 >= LayersPerBattle) ? RunPhase.AwaitingBattleStart : RunPhase.WaitingNext);
			InscryptionMP.Trace.Info($"[run] event complete ({Phase}); waiting for the opponent");
		}

		public static void NoteBattleStarting()
		{
			if (Active)
			{
				IsRunBattle = true;
				Phase = RunPhase.InBattle;
				_myPick = null;
				_peerPick = null;
				_myEventDone = false;
				_peerEventDone = false;
				_myContinue = false;
				_peerContinue = false;
				_campCardIndex = null;
				_nodes = null;
				Match.Reset();
				InscryptionMP.Trace.Info($"[run] battle {BattleNumber} starting; deck in order: {DeckSummary()}");
			}
		}

		public static void NoteBattleFinished(bool playerWon)
		{
			if (Active && IsRunBattle)
			{
				IsRunBattle = false;
				_lastBattleWon = playerWon;
				if (playerWon)
				{
					OpponentCandles = Math.Max(0, OpponentCandles - 1);
				}
				else
				{
					MyCandles = Math.Max(0, MyCandles - 1);
				}
				_nodes = null;
				_myPick = null;
				_peerPick = null;
				_myEventDone = false;
				_peerEventDone = false;
				_campCardIndex = null;
				BattleNumber++;
				LayerIndex = 0;
				_uiAvailableAt = Time.realtimeSinceStartup + 1.8f;
				Phase = ((MyCandles <= 0 || OpponentCandles <= 0) ? RunPhase.Finished : RunPhase.PostBattle);
				InscryptionMP.Trace.Info("[run] battle finished (" + (playerWon ? "won" : "lost") + "); " + $"candles you {MyCandles} / them {OpponentCandles}; phase {Phase}");
			}
		}

		public static void NoteBattleForfeited()
		{
			if (Active && IsRunBattle)
			{
				InscryptionMP.Trace.Info("[run] battle forfeited");
				NoteBattleFinished(playerWon: false);
			}
		}

		public static void RequestContinue()
		{
			if (Active && Phase == RunPhase.PostBattle && !_myContinue)
			{
				_myContinue = true;
				if (!Net.IsHost)
				{
					Net.Send(Protocol.RunContinueLine(BattleNumber - 1));
					InscryptionMP.Trace.Info("[run] told the host we are ready for the next battle");
				}
				else
				{
					InscryptionMP.Trace.Info("[run] host is ready for the next battle");
				}
			}
		}

		public static List<CardInfo> BuildBattleDeck()
		{
			List<CardInfo> list = new List<CardInfo>();
			foreach (RunCard item in _deck)
			{
				CardInfo cardInfo = Cards.ByName(item.Name);
				if ((UnityEngine.Object)(object)cardInfo == null)
				{
					InscryptionMP.Trace.Warn("[run] card '" + item.Name + "' did not resolve for battle");
					continue;
				}
				if (item.AttackBonus != 0 || item.HealthBonus != 0)
				{
					CardModificationInfo cardModificationInfo = new CardModificationInfo
					{
						singletonId = "inscryption-run-event"
					};
					cardModificationInfo.attackAdjustment = item.AttackBonus;
					cardModificationInfo.healthAdjustment = item.HealthBonus;
					cardInfo.Mods.Add(cardModificationInfo);
				}
				list.Add(cardInfo);
			}
			InscryptionMP.Trace.Info($"[run] battle deck built with {list.Count} cards: {InscryptionMP.DrawOrder.Describe(list)}");
			return list;
		}

		public static string DeckSummary()
		{
			if (_deck.Count == 0)
			{
				return "（空）";
			}
			return string.Join(", ", _deck.Select((RunCard c) => c.Describe()).ToArray());
		}

		public static string DisplayName(string name)
		{
			if (string.IsNullOrEmpty(name))
			{
				return "?";
			}
			if (DisplayNames.TryGetValue(name, out var value))
			{
				return value;
			}
			try
			{
				CardInfo cardInfo = Cards.ByName(name);
				if ((UnityEngine.Object)(object)cardInfo != null && !string.IsNullOrEmpty(cardInfo.DisplayedNameLocalized))
				{
					value = cardInfo.DisplayedNameLocalized;
				}
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Warn("[run] could not read the display name of '" + name + "': " + ex.Message);
			}
			if (string.IsNullOrEmpty(value))
			{
				value = name;
			}
			DisplayNames[name] = value;
			return value;
		}

		public static void HostAdvance(MonoBehaviour host)
		{
			if (Phase == RunPhase.WaitingNext || Phase == RunPhase.AwaitingBattleStart)
			{
				if (_myEventDone && _peerEventDone)
				{
					_myEventDone = false;
					_peerEventDone = false;
					if (LayerIndex + 1 < LayersPerBattle)
					{
						LayerIndex++;
						SendNextNode();
						return;
					}
					_myPick = null;
					_peerPick = null;
					_campCardIndex = null;
					_uiAvailableAt = 0f;
					InscryptionMP.Trace.Info($"[run] events done - starting forced battle {BattleNumber}");
					VersusMode.StartAnywhere(host);
				}
			}
			else if (Phase == RunPhase.PostBattle && _myContinue && _peerContinue)
			{
				if (MyCandles <= 0 || OpponentCandles <= 0)
				{
					Phase = RunPhase.Finished;
					return;
				}
				LayerIndex = 0;
				SendNextNode();
			}
		}

		public static void SendNextNode()
		{
			_nodes = GenerateLayer(Dice);
			_myPick = null;
			_peerPick = null;
			_myEventDone = false;
			_peerEventDone = false;
			_myContinue = false;
			_peerContinue = false;
			_campCardIndex = null;
			Phase = RunPhase.EventPick;
			Net.Send(Protocol.RunNodeLine(BattleNumber, LayerIndex, _nodes[0].Encode(), _nodes[1].Encode()));
			InscryptionMP.Trace.Info($"[run] sent layer {LayerIndex + 1}/{LayersPerBattle} of battle {BattleNumber}: " + _nodes[0].Title + " / " + _nodes[1].Title);
		}

		public static RunEventNode[] GenerateLayer(System.Random rng)
		{
			RunEventNode runEventNode = new RunEventNode
			{
				Type = RunEventType.Scavenge,
				Offers = RandomOffers(rng, 3)
			};
			RunEventNode runEventNode2 = new RunEventNode
			{
				Type = ((rng.Next(2) == 0) ? RunEventType.Campfire : RunEventType.Graveyard)
			};
			if (rng.Next(2) == 0)
			{
				return new RunEventNode[2] { runEventNode, runEventNode2 };
			}
			return new RunEventNode[2] { runEventNode2, runEventNode };
		}

		public static string[] RandomOffers(System.Random rng, int count)
		{
			List<string> list = new List<string>();
			try
			{
				List<CardInfo> pool = DeckStore.Pool;
				if (pool != null)
				{
					foreach (CardInfo item2 in pool)
					{
						if (!((UnityEngine.Object)(object)item2 == null) && !string.IsNullOrEmpty(((UnityEngine.Object)(object)item2).name) && !OfferExclusions.Contains(((UnityEngine.Object)(object)item2).name) && !list.Contains(((UnityEngine.Object)(object)item2).name))
						{
							list.Add(((UnityEngine.Object)(object)item2).name);
						}
					}
				}
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Warn("[run] could not read the card pool: " + ex.Message);
			}
			string[] starter = Starter;
			foreach (string item in starter)
			{
				if (!list.Contains(item))
				{
					list.Add(item);
				}
			}
			for (int num = list.Count - 1; num > 0; num--)
			{
				int index = rng.Next(num + 1);
				string value = list[num];
				list[num] = list[index];
				list[index] = value;
			}
			return list.Take(count).ToArray();
		}
	}
	internal static class ScaleSync
	{
		public static int Corrections { get; private set; }

		public static void Reset()
		{
			Corrections = 0;
		}

		public static IEnumerator Reconcile(int theirBalance)
		{
			LifeManager life = Singleton<LifeManager>.Instance;
			if (life == null)
			{
				yield break;
			}
			int wanted = -theirBalance;
			int num = wanted - life.Balance;
			if (num == 0)
			{
				InscryptionMP.Trace.Info($"[scale] agreed at {life.Balance}");
				yield break;
			}
			Corrections++;
			InscryptionMP.Trace.Warn($"[scale] we had {life.Balance}, peer has {wanted} for us - moving {num:+#;-#}");
			if (num > 0)
			{
				yield return life.ShowDamageSequence(num, num, toPlayer: false);
			}
			else
			{
				yield return life.ShowDamageSequence(-num, -num, toPlayer: true);
			}
			if (life.Balance != wanted)
			{
				InscryptionMP.Trace.Error($"[scale] still {life.Balance} after correcting towards {wanted}");
			}
		}
	}
	[HarmonyPatch]
	internal static class SideDeck
	{
		private const int Size = 10;

		private static List<CardInfo> TenOf(string cardName)
		{
			List<CardInfo> list = new List<CardInfo>();
			for (int i = 0; i < 10; i++)
			{
				CardInfo cardInfo = Cards.ByName(cardName);
				if ((UnityEngine.Object)(object)cardInfo != null)
				{
					list.Add(cardInfo);
				}
			}
			if (list.Count == 0)
			{
				InscryptionMP.Trace.Error("[side] could not build a side pile of '" + cardName + "'");
			}
			return list;
		}

		private static string CardFor(string standard)
		{
			switch (MatchRules.Live.Side)
			{
			case SidePile.None:
				return null;
			case SidePile.Bees:
				if (!(standard == "Squirrel"))
				{
					return standard;
				}
				return "Bee";
			default:
				return standard;
			}
		}

		[HarmonyPatch(typeof(Part1CardDrawPiles), "SideDeckData", MethodType.Getter)]
		[HarmonyPrefix]
		private static bool Squirrels(ref List<CardInfo> __result)
		{
			if (!VersusMode.VersusContext)
			{
				return true;
			}
			string text = CardFor("Squirrel");
			__result = ((text == null) ? new List<CardInfo>() : TenOf(text));
			InscryptionMP.Trace.Info(string.Format("[side] versus: {0} x {1}, whatever the save says", __result.Count, text ?? "nothing"));
			return false;
		}

		[HarmonyPatch(typeof(Part3CardDrawPiles), "SideDeckData", MethodType.Getter)]
		[HarmonyPrefix]
		private static bool Vessels(ref List<CardInfo> __result)
		{
			if (!VersusMode.VersusContext)
			{
				return true;
			}
			string text = CardFor("EmptyVessel");
			__result = ((text == null) ? new List<CardInfo>() : TenOf(text));
			InscryptionMP.Trace.Info(string.Format("[side] versus: {0} x {1}, no gems and no mods", __result.Count, text ?? "nothing"));
			return false;
		}

		[HarmonyPatch(typeof(Part1CardDrawPiles), "UpdateSidePileFigurine")]
		[HarmonyPrefix]
		private static bool KeepTheSquirrelFigurine()
		{
			if (!VersusMode.VersusContext)
			{
				return true;
			}
			InscryptionMP.Trace.Info("[side] versus: leaving the squirrel figurine in place");
			return false;
		}
	}
	public static class SigilPool
	{
		private static List<Ability> _cache;

		private static MatchAct _cachedFor;

		public static List<Ability> For(MatchAct act)
		{
			if (_cache != null && _cachedFor == act)
			{
				return _cache;
			}
			List<Ability> list = new List<Ability>();
			try
			{
				foreach (Ability value in Enum.GetValues(typeof(Ability)))
				{
					if (value != Ability.None)
					{
						AbilityInfo info = AbilitiesUtil.GetInfo(value);
						if (!(info == null) && !string.IsNullOrEmpty(info.rulebookName) && CanBeGrafted(info, act) && CanBeDrawn(info, act))
						{
							list.Add(value);
						}
					}
				}
				list.Sort((Ability a, Ability b) => string.Compare(AbilitiesUtil.GetInfo(a).rulebookName, AbilitiesUtil.GetInfo(b).rulebookName, StringComparison.OrdinalIgnoreCase));
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Error("[sigils] could not build the pool: " + ex.Message);
			}
			InscryptionMP.Trace.Info($"[sigils] {list.Count} sigils available in {ActInfo.Name(act)}");
			_cache = list;
			_cachedFor = act;
			return list;
		}

		public static bool CanBeGrafted(AbilityInfo info, MatchAct act)
		{
			if (info.metaCategories == null)
			{
				return false;
			}
			if (act == MatchAct.Act3)
			{
				if (!info.metaCategories.Contains(AbilityMetaCategory.Part3Modular))
				{
					return info.metaCategories.Contains(AbilityMetaCategory.Part3BuildACard);
				}
				return true;
			}
			return info.metaCategories.Contains(AbilityMetaCategory.Part1Modular);
		}

		public static bool CanBeDrawn(AbilityInfo info, MatchAct act)
		{
			if (ActInfo.UsesPixelArt(act))
			{
				return info.pixelIcon != null;
			}
			if (info.pixelIcon != null)
			{
				return true;
			}
			return AbilitiesUtil.LoadAbilityIcon(info.ability.ToString()) != null;
		}

		public static string DisplayName(Ability ability)
		{
			AbilityInfo info = AbilitiesUtil.GetInfo(ability);
			if (!(info == null) && !string.IsNullOrEmpty(info.rulebookName))
			{
				return Localization.Translate(info.rulebookName);
			}
			return ability.ToString();
		}

		public static void Reset()
		{
			_cache = null;
			_cachedFor = (MatchAct)0;
		}
	}
	[HarmonyPatch]
	internal static class SilenceDialogue
	{
		[HarmonyPatch(typeof(TextDisplayer), "PlayDialogueEvent")]
		[HarmonyPrefix]
		private static bool SkipDialogueEvent(ref IEnumerator __result, string eventId)
		{
			if (!VersusMode.InMatch)
			{
				return true;
			}
			InscryptionMP.Trace.Info("[quiet] suppressed dialogue '" + eventId + "'");
			__result = Nothing();
			return false;
		}

		[HarmonyPatch(typeof(TextDisplayer), "ShowUntilInput")]
		[HarmonyPrefix]
		private static bool SkipShowUntilInput(ref IEnumerator __result)
		{
			if (!VersusMode.InMatch)
			{
				return true;
			}
			__result = Nothing();
			return false;
		}

		[HarmonyPatch(typeof(TextDisplayer), "ShowThenClear")]
		[HarmonyPrefix]
		private static bool SkipShowThenClear(ref IEnumerator __result)
		{
			if (!VersusMode.InMatch)
			{
				return true;
			}
			__result = Nothing();
			return false;
		}

		[HarmonyPatch(typeof(TextBox), "ShowUntilInput")]
		[HarmonyPrefix]
		private static bool SkipGbcMessage(ref IEnumerator __result, string message)
		{
			if (!VersusMode.InMatch)
			{
				return true;
			}
			InscryptionMP.Trace.Info("[quiet] suppressed GBC message: " + message);
			__result = Nothing();
			return false;
		}

		[HarmonyPatch(typeof(TextBox), "EnterSpeaker")]
		[HarmonyPrefix]
		private static bool SkipGbcSpeaker()
		{
			if (!VersusMode.InMatch)
			{
				return true;
			}
			InscryptionMP.Trace.Info("[quiet] kept a GBC speaker off the board");
			return false;
		}

		private static IEnumerator Nothing()
		{
			yield break;
		}
	}
	[HarmonyPatch]
	internal static class SniperSync
	{
		private const float AimTimeout = 30f;

		[HarmonyPatch(typeof(CombatPhaseManager), "SlotAttackSequence")]
		[HarmonyPrefix]
		private static bool ReplaceForSniper(CombatPhaseManager __instance, CardSlot slot, ref IEnumerator __result)
		{
			if (!VersusMode.InMatch)
			{
				return true;
			}
			if (slot == null || slot.Card == null)
			{
				return true;
			}
			if (!slot.Card.HasAbility(Ability.Sniper))
			{
				return true;
			}
			__result = SniperAttack(__instance, slot);
			return false;
		}

		private static IEnumerator SniperAttack(CombatPhaseManager combat, CardSlot slot)
		{
			PlayableCard card = slot.Card;
			BoardManager board = Singleton<BoardManager>.Instance;
			ViewManager views = Singleton<ViewManager>.Instance;
			List<CardSlot> targetSide = (card.OpponentCard ? board.PlayerSlotsCopy : board.OpponentSlotsCopy);
			int numAttacks = (card.HasTriStrike() ? 3 : ((!card.HasAbility(Ability.SplitStrike)) ? 1 : 2));
			List<CardSlot> chosen = new List<CardSlot>();
			if (card.OpponentCard)
			{
				if (Net.PeerSpeaksV3)
				{
					yield return WaitForPeerAim(slot.Index, numAttacks, targetSide, chosen);
				}
				else
				{
					InscryptionMP.Trace.Info("[sniper] peer is on an older protocol - using the slot opposite");
					if (slot.Index >= 0 && slot.Index < targetSide.Count)
					{
						chosen.Add(targetSide[slot.Index]);
					}
				}
			}
			else
			{
				yield return AimLocally(combat, slot, targetSide, numAttacks, chosen);
				if (Net.PeerSpeaksV3)
				{
					int[] array = new int[chosen.Count];
					for (int i = 0; i < chosen.Count; i++)
					{
						array[i] = targetSide.IndexOf(chosen[i]);
					}
					Net.Send(Protocol.Aim(slot.Index, array));
				}
			}
			if (views != null)
			{
				views.SwitchToView(board.CombatView);
			}
			foreach (CardSlot item in chosen)
			{
				yield return combat.SlotAttackSlot(slot, item, (chosen.Count > 1) ? 0.1f : 0f);
			}
		}

		private static IEnumerator AimLocally(CombatPhaseManager combat, CardSlot slot, List<CardSlot> targetSide, int numAttacks, List<CardSlot> chosen)
		{
			BoardManager board = Singleton<BoardManager>.Instance;
			ViewManager views = Singleton<ViewManager>.Instance;
			if (views != null)
			{
				views.SwitchToView(board.CombatView);
				views.Controller.SwitchToControlMode(board.ChoosingSlotViewMode);
				views.Controller.LockState = ViewLockState.Unlocked;
			}
			for (int i = 0; i < numAttacks; i++)
			{
				yield return board.ChooseTarget(targetSide, targetSide, delegate(CardSlot s)
				{
					chosen.Add(s);
				}, null, null, () => false, CursorType.Target);
			}
			if (views != null)
			{
				views.Controller.SwitchToControlMode(board.DefaultViewMode);
				views.Controller.LockState = ViewLockState.Locked;
			}
		}

		private static IEnumerator WaitForPeerAim(int attackerSlot, int numAttacks, List<CardSlot> targetSide, List<CardSlot> chosen)
		{
			InscryptionMP.Trace.Info($"[sniper] waiting for peer to aim their card in slot {attackerSlot}");
			float deadline = Time.realtimeSinceStartup + 30f;
			int[] targets = null;
			while (Time.realtimeSinceStartup < deadline && !Net.TryTakeAim(attackerSlot, out targets))
			{
				if (!VersusMode.InMatch)
				{
					yield break;
				}
				yield return new WaitForEndOfFrame();
			}
			if (targets == null)
			{
				InscryptionMP.Trace.Warn($"[sniper] no aim from peer for slot {attackerSlot} - falling back to the slot opposite");
				if (attackerSlot >= 0 && attackerSlot < targetSide.Count)
				{
					chosen.Add(targetSide[attackerSlot]);
				}
				yield break;
			}
			int[] array = targets;
			foreach (int num in array)
			{
				if (num < 0 || num >= targetSide.Count)
				{
					InscryptionMP.Trace.Warn($"[sniper] peer aimed at slot {num}, which doesn't exist here - ignoring");
				}
				else
				{
					chosen.Add(targetSide[num]);
				}
			}
			InscryptionMP.Trace.Info(string.Format("[sniper] peer aimed slot {0} at {1}", attackerSlot, string.Join(", ", targets)));
		}
	}
	[HarmonyPatch]
	internal static class IjiraqUndisguised
	{
		private static bool Applies
		{
			get
			{
				if (!VersusMode.VersusContext)
				{
					return NativeDeckBuilder.IsOpen;
				}
				return true;
			}
		}

		[HarmonyPatch(typeof(Shapeshifter), "OnShownInDeckReview")]
		[HarmonyPrefix]
		private static bool DeckReview()
		{
			return !Applies;
		}

		[HarmonyPatch(typeof(Shapeshifter), "OnShownForCardChoiceNode")]
		[HarmonyPrefix]
		private static bool CardChoice()
		{
			return !Applies;
		}

		[HarmonyPatch(typeof(Shapeshifter), "OnShownForCardSelect")]
		[HarmonyPrefix]
		private static bool CardSelect(ref IEnumerator __result)
		{
			if (!Applies)
			{
				return true;
			}
			__result = Nothing();
			return false;
		}

		[HarmonyPatch(typeof(Shapeshifter), "OnSelectedForDeckTrial")]
		[HarmonyPrefix]
		private static bool DeckTrial(ref IEnumerator __result)
		{
			if (!Applies)
			{
				return true;
			}
			__result = Nothing();
			return false;
		}

		private static IEnumerator Nothing()
		{
			yield break;
		}
	}
	[HarmonyPatch]
	internal static class DausOwnBells
	{
		[HarmonyPatch(typeof(Daus), "RespondsToOtherCardDealtDamage")]
		[HarmonyPostfix]
		private static void OwnSideOnly(Daus __instance, PlayableCard attacker, PlayableCard target, ref bool __result)
		{
			if (!__result || !VersusMode.InMatch || __instance == null)
			{
				return;
			}
			PlayableCard component = __instance.GetComponent<PlayableCard>();
			if (!(component == null) && !(attacker == null) && !(target == null))
			{
				bool num = target.OpponentCard == component.OpponentCard;
				bool flag = attacker.OpponentCard != component.OpponentCard;
				if (!(num && flag))
				{
					__result = false;
					InscryptionMP.Trace.Info("[daus] ignoring " + ((UnityEngine.Object)(object)attacker.Info)?.name + " hitting " + ((UnityEngine.Object)(object)target.Info)?.name + " - not Daus's bell to answer");
				}
			}
		}
	}
	public static class SteamTransport
	{
		private class PropertyInfoCache
		{
			private readonly PropertyInfo _prop;

			public PropertyInfoCache()
			{
				Type type = AccessTools.TypeByName("SteamManager");
				_prop = ((type == null) ? null : AccessTools.Property(type, "Initialized"));
				if (_prop == null)
				{
					InscryptionMP.Trace.Warn("[steam] SteamManager.Initialized not found");
				}
			}

			public bool Read()
			{
				if (_prop == null)
				{
					return false;
				}
				object value = _prop.GetValue(null, null);
				bool flag = default(bool);
				int num;
				if (value is bool)
				{
					flag = (bool)value;
					num = 1;
				}
				else
				{
					num = 0;
				}
				return (byte)((uint)num & (flag ? 1u : 0u)) != 0;
			}
		}

		private const string LobbyKey = "inscryption_mp";

		private const string LobbyValue = "1";

		private const string LobbyHostKey = "host_name";

		private const string LobbyActKey = "act";

		private static PropertyInfoCache _initCache;

		private static CSteamID _lobby;

		private static CSteamID _peer;

		private static Callback<LobbyCreated_t> _cbCreated;

		private static Callback<LobbyEnter_t> _cbEntered;

		private static Callback<P2PSessionRequest_t> _cbSession;

		private static Callback<LobbyChatUpdate_t> _cbChatUpdate;

		private static CallResult<LobbyMatchList_t> _crList;

		private static bool _quietSearch;

		private static int _lastSearchAt;

		private const int AutoRefreshMs = 5000;

		private static int _searchStartedAt;

		private const int SearchTimeoutMs = 10000;

		private static readonly ConcurrentQueue<string> Inbox = new ConcurrentQueue<string>();

		private static readonly StringBuilder RecvBuffer = new StringBuilder();

		public static readonly List<KeyValuePair<CSteamID, string>> Lobbies = new List<KeyValuePair<CSteamID, string>>();

		public static bool Available
		{
			get
			{
				try
				{
					if (_initCache == null)
					{
						_initCache = new PropertyInfoCache();
					}
					return _initCache.Read();
				}
				catch (Exception ex)
				{
					InscryptionMP.Trace.Warn("[steam] availability check failed: " + ex.Message);
					return false;
				}
			}
		}

		public static bool Active { get; private set; }

		public static bool Connected { get; private set; }

		public static bool IsHost { get; private set; }

		public static string Status { get; private set; } = "空闲";

		public static NoticeKind StatusKind { get; private set; } = NoticeKind.Info;

		public static bool Searching { get; private set; }

		public static bool BusySearching
		{
			get
			{
				if (Searching)
				{
					return !_quietSearch;
				}
				return false;
			}
		}

		private static void SetStatus(string text, NoticeKind kind = NoticeKind.Info)
		{
			Status = text;
			StatusKind = kind;
		}

		private static void EnsureCallbacks()
		{
			if (_cbCreated == null)
			{
				_cbCreated = Callback<LobbyCreated_t>.Create(OnLobbyCreated);
				_cbEntered = Callback<LobbyEnter_t>.Create(OnLobbyEntered);
				_cbSession = Callback<P2PSessionRequest_t>.Create(OnSessionRequest);
				_cbChatUpdate = Callback<LobbyChatUpdate_t>.Create(OnLobbyChatUpdate);
				_crList = CallResult<LobbyMatchList_t>.Create(OnLobbyList);
			}
		}

		public static void HostLobby()
		{
			if (!Available)
			{
				InscryptionMP.Trace.Warn("[steam] not initialised");
				return;
			}
			if (Active && IsHost)
			{
				InscryptionMP.Trace.Info("[steam] already hosting");
				return;
			}
			Net.ShutdownTcp();
			EnsureCallbacks();
			Reset();
			Lobbies.Clear();
			Active = true;
			IsHost = true;
			SetStatus("正在创建大厅…", NoticeKind.Busy);
			InscryptionMP.Trace.Info("[steam] creating lobby");
			SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePublic, 2);
		}

		public static void PublishSelectedAct()
		{
			if (IsHost && _lobby.IsValid() && Available)
			{
				SteamMatchmaking.SetLobbyData(_lobby, "act", ((int)ActInfo.Selected).ToString());
			}
		}

		public static void RefreshLobbies()
		{
			Search(quiet: false);
		}

		public static void AutoRefresh()
		{
			if (Available && !Active && !Searching && Environment.TickCount - _lastSearchAt >= 5000)
			{
				Search(quiet: true);
			}
		}

		private static void Search(bool quiet)
		{
			if (!Available)
			{
				SetStatus("Steam 未初始化", NoticeKind.Bad);
				InscryptionMP.Trace.Warn("[steam] not initialised");
				return;
			}
			EnsureCallbacks();
			if (Searching && Environment.TickCount - _searchStartedAt < 10000)
			{
				InscryptionMP.Trace.Info("[steam] already searching");
				return;
			}
			Searching = true;
			_quietSearch = quiet;
			_searchStartedAt = Environment.TickCount;
			_lastSearchAt = _searchStartedAt;
			if (!quiet)
			{
				SetStatus("正在搜索…", NoticeKind.Busy);
			}
			InscryptionMP.Trace.Info("[steam] requesting lobby list" + (quiet ? " (background)" : ""));
			SteamMatchmaking.AddRequestLobbyListStringFilter("inscryption_mp", "1", ELobbyComparison.k_ELobbyComparisonEqual);
			SteamMatchmaking.AddRequestLobbyListFilterSlotsAvailable(1);
			SteamAPICall_t hAPICall = SteamMatchmaking.RequestLobbyList();
			_crList.Set(hAPICall);
		}

		public static void JoinLobby(CSteamID lobby)
		{
			if (Available)
			{
				Net.ShutdownTcp();
				EnsureCallbacks();
				Reset();
				Lobbies.Clear();
				Active = true;
				IsHost = false;
				if (int.TryParse(SteamMatchmaking.GetLobbyData(lobby, "act"), out var result) && result >= 1 && result <= 3)
				{
					Lobby.ChooseAct((MatchAct)result);
				}
				SetStatus("正在加入…", NoticeKind.Busy);
				CSteamID cSteamID = lobby;
				InscryptionMP.Trace.Info("[steam] joining lobby " + cSteamID.ToString());
				SteamMatchmaking.JoinLobby(lobby);
			}
		}

		private static void OnLobbyCreated(LobbyCreated_t e)
		{
			if (e.m_eResult != EResult.k_EResultOK)
			{
				SetStatus("创建大厅失败（" + e.m_eResult.ToString() + "）", NoticeKind.Bad);
				InscryptionMP.Trace.Error("[steam] lobby creation failed: " + e.m_eResult);
				Active = false;
				return;
			}
			_lobby = new CSteamID(e.m_ulSteamIDLobby);
			SteamMatchmaking.SetLobbyData(_lobby, "inscryption_mp", "1");
			SteamMatchmaking.SetLobbyData(_lobby, "host_name", SteamFriends.GetPersonaName());
			SteamMatchmaking.SetLobbyData(_lobby, "act", ((int)ActInfo.Selected).ToString());
			SetStatus("等待对手加入", NoticeKind.Busy);
			InscryptionMP.Trace.Info("[steam] lobby created - waiting for opponent");
		}

		private static void OnLobbyList(LobbyMatchList_t e, bool failed)
		{
			Searching = false;
			bool quietSearch = _quietSearch;
			_quietSearch = false;
			if (failed)
			{
				if (quietSearch)
				{
					InscryptionMP.Trace.Warn("[steam] background lobby search failed");
					return;
				}
				Lobbies.Clear();
				SetStatus("搜索失败，请重试", NoticeKind.Bad);
				return;
			}
			Lobbies.Clear();
			CSteamID steamID = SteamUser.GetSteamID();
			for (int i = 0; i < e.m_nLobbiesMatching; i++)
			{
				CSteamID lobbyByIndex = SteamMatchmaking.GetLobbyByIndex(i);
				if (!(SteamMatchmaking.GetLobbyOwner(lobbyByIndex) == steamID) && SteamMatchmaking.GetNumLobbyMembers(lobbyByIndex) < 2)
				{
					string text = SteamMatchmaking.GetLobbyData(lobbyByIndex, "host_name");
					if (string.IsNullOrEmpty(text))
					{
						text = lobbyByIndex.ToString();
					}
					if (int.TryParse(SteamMatchmaking.GetLobbyData(lobbyByIndex, "act"), out var result) && result >= 1 && result <= 3)
					{
						text = text + "   -   " + ActInfo.UiName((MatchAct)result);
					}
					Lobbies.Add(new KeyValuePair<CSteamID, string>(lobbyByIndex, text));
				}
			}
			if (Lobbies.Count == 0)
			{
				SetStatus("没有可加入的大厅——需要有人先创建大厅");
			}
			else
			{
				SetStatus(Lobbies.Count + " 个可加入的大厅——点一个加入", NoticeKind.Good);
			}
			InscryptionMP.Trace.Info("[steam] found " + Lobbies.Count + " lobbies");
		}

		private static void OnLobbyEntered(LobbyEnter_t e)
		{
			_lobby = new CSteamID(e.m_ulSteamIDLobby);
			Active = true;
			CSteamID lobbyOwner = SteamMatchmaking.GetLobbyOwner(_lobby);
			CSteamID steamID = SteamUser.GetSteamID();
			IsHost = lobbyOwner == steamID;
			TryFindPeer(steamID);
			if (_peer.IsValid())
			{
				NotePeerArrived(_peer);
				return;
			}
			SetStatus("等待对手加入", NoticeKind.Busy);
			InscryptionMP.Trace.Info("[steam] in lobby, waiting for opponent");
		}

		private static void NotePeerArrived(CSteamID peer)
		{
			_peer = peer;
			Connected = true;
			SetStatus("已连接到 " + SteamFriends.GetFriendPersonaName(peer), NoticeKind.Good);
			InscryptionMP.Trace.Info("[steam] " + Status);
			SetJoinable(joinable: false);
			Net.SendHello();
		}

		private static void NotePeerLost()
		{
			Fix11.Clear();
			if (_peer.IsValid())
			{
				SteamNetworking.CloseP2PSessionWithUser(_peer);
			}
			_peer = CSteamID.Nil;
			Connected = false;
			SetStatus("对手已断开连接", NoticeKind.Bad);
			SetJoinable(joinable: true);
		}

		private static void SetJoinable(bool joinable)
		{
			if (IsHost && _lobby.IsValid() && Available)
			{
				SteamMatchmaking.SetLobbyJoinable(_lobby, joinable);
				InscryptionMP.Trace.Info("[steam] lobby is now " + (joinable ? "open" : "closed") + " to new players");
			}
		}

		private static void TryFindPeer(CSteamID me)
		{
			if (!_lobby.IsValid())
			{
				return;
			}
			int numLobbyMembers = SteamMatchmaking.GetNumLobbyMembers(_lobby);
			for (int i = 0; i < numLobbyMembers; i++)
			{
				CSteamID lobbyMemberByIndex = SteamMatchmaking.GetLobbyMemberByIndex(_lobby, i);
				if (lobbyMemberByIndex != me)
				{
					_peer = lobbyMemberByIndex;
					break;
				}
			}
		}

		private static void OnLobbyChatUpdate(LobbyChatUpdate_t e)
		{
			if (Fix11.Current(e, _lobby))
			{
				CSteamID cSteamID = new CSteamID(e.m_ulSteamIDUserChanged);
				if ((e.m_rgfChatMemberStateChange & 0xE) != 0 && cSteamID == _peer)
				{
					InscryptionMP.Trace.Warn("[steam] opponent left the lobby");
					NotePeerLost();
				}
				else if ((e.m_rgfChatMemberStateChange & 1) != 0 && cSteamID != SteamUser.GetSteamID())
				{
					InscryptionMP.Trace.Info("[steam] opponent (re)joined the lobby");
					NotePeerArrived(cSteamID);
				}
			}
		}

		private static void OnSessionRequest(P2PSessionRequest_t e)
		{
			CSteamID steamIDRemote = e.m_steamIDRemote;
			InscryptionMP.Trace.Info("[steam] accepting P2P session from " + steamIDRemote.ToString());
			SteamNetworking.AcceptP2PSessionWithUser(e.m_steamIDRemote);
			if (!_peer.IsValid())
			{
				NotePeerArrived(e.m_steamIDRemote);
			}
		}

		public static void Send(string msg)
		{
			if (!Connected || !_peer.IsValid())
			{
				InscryptionMP.Trace.Warn("[steam] dropped (no peer): " + msg);
				return;
			}
			byte[] bytes = Encoding.UTF8.GetBytes(msg + "\n");
			if (Fix11.Send(_peer, bytes, (uint)bytes.Length, EP2PSend.k_EP2PSendReliable, 0))
			{
				InscryptionMP.Trace.Info("[steam] -> " + msg);
			}
			else
			{
				InscryptionMP.Trace.Error("[steam] send failed: " + msg);
			}
		}

		public static void Poll()
		{
			if (!Active || !Available)
			{
				return;
			}
			Fix11.Pump(_peer);
			if (!Connected && IsHost && _lobby.IsValid())
			{
				TryFindPeer(SteamUser.GetSteamID());
				if (_peer.IsValid())
				{
					InscryptionMP.Trace.Info("[steam] opponent joined");
					NotePeerArrived(_peer);
				}
			}
			uint pcubMsgSize;
			while (SteamNetworking.IsP2PPacketAvailable(out pcubMsgSize))
			{
				byte[] array = new byte[pcubMsgSize];
				if (!SteamNetworking.ReadP2PPacket(array, pcubMsgSize, out var pcubMsgSize2, out var psteamIDRemote))
				{
					break;
				}
				if (psteamIDRemote == _peer)
				{
					RecvBuffer.Append(Encoding.UTF8.GetString(array, 0, (int)pcubMsgSize2));
				}
			}
			string text = RecvBuffer.ToString();
			int num;
			while ((num = text.IndexOf('\n')) >= 0)
			{
				string text2 = text.Substring(0, num).Trim();
				text = text.Substring(num + 1);
				if (text2.Length != 0)
				{
					InscryptionMP.Trace.Info("[steam] <- " + text2);
					if (!Net.CaptureResult(text2))
					{
						Inbox.Enqueue(text2);
					}
				}
			}
			RecvBuffer.Length = 0;
			RecvBuffer.Append(text);
		}

		public static bool TryDequeue(out string msg)
		{
			return Inbox.TryDequeue(out msg);
		}

		public static int FlushInbox()
		{
			int num = 0;
			string result;
			while (Inbox.TryDequeue(out result))
			{
				num++;
			}
			return num;
		}

		public static void Reset()
		{
			Fix11.Clear();
			Searching = false;
			string result;
			while (Inbox.TryDequeue(out result))
			{
			}
			RecvBuffer.Length = 0;
			Connected = false;
			_peer = CSteamID.Nil;
		}

		public static void Shutdown()
		{
			Fix11.Clear();
			SetJoinable(joinable: true);
			if (_peer.IsValid())
			{
				SteamNetworking.CloseP2PSessionWithUser(_peer);
			}
			if (_lobby.IsValid() && Available)
			{
				SteamMatchmaking.LeaveLobby(_lobby);
			}
			_lobby = CSteamID.Nil;
			Reset();
			Active = false;
			IsHost = false;
			Lobbies.Clear();
			SetStatus("空闲");
			InscryptionMP.Trace.Info("[steam] shut down");
		}
	}
	[HarmonyPatch]
	internal static class Sync
	{
		[HarmonyPatch(typeof(PlayableCard), "Sacrifice")]
		[HarmonyPrefix]
		private static void OnLocalSacrifice(PlayableCard __instance)
		{
			if (!Net.Connected || !VersusMode.InMatch || __instance == null)
			{
				return;
			}
			CardSlot slot = __instance.Slot;
			if (!(slot == null) && slot.IsPlayerSlot)
			{
				TurnManager instance = Singleton<TurnManager>.Instance;
				if (!(instance == null) && instance.IsPlayerTurn)
				{
					Net.Send(Protocol.Sacrifice(slot.Index));
				}
			}
		}

		internal static string[] SnapshotPlayerSlotsPublic()
		{
			return SnapshotPlayerSlots();
		}

		private static string[] SnapshotPlayerSlots()
		{
			BoardManager instance = Singleton<BoardManager>.Instance;
			List<CardSlot> list = ((instance != null) ? instance.PlayerSlotsCopy : null);
			int num = list?.Count ?? 4;
			string[] array = new string[num];
			for (int i = 0; i < num; i++)
			{
				PlayableCard playableCard = ((list[i] != null) ? list[i].Card : null);
				if (playableCard == null || (UnityEngine.Object)(object)playableCard.Info == null)
				{
					array[i] = "-";
				}
				else
				{
					array[i] = (Net.PeerSpeaksV3 ? Protocol.EncodeSlot(((UnityEngine.Object)(object)playableCard.Info).name, Trail.SyncAttack(playableCard), playableCard.Health, GainedSigils(playableCard)) : ((UnityEngine.Object)(object)playableCard.Info).name);
				}
			}
			InscryptionMP.Trace.Info("[sync] board snapshot: " + string.Join("|", array));
			return array;
		}

		private static string[] GainedSigils(PlayableCard card)
		{
			List<Ability> list = new List<Ability>();
			if (card.TemporaryMods != null && card.TemporaryMods.Count > 0)
			{
				List<Ability> abilitiesFromMods = AbilitiesUtil.GetAbilitiesFromMods(card.TemporaryMods);
				if (abilitiesFromMods != null)
				{
					list.AddRange(abilitiesFromMods);
				}
			}
			if (card.Info?.Mods != null && card.Info.Mods.Count > 0)
			{
				List<Ability> abilitiesFromMods2 = AbilitiesUtil.GetAbilitiesFromMods(card.Info.Mods);
				if (abilitiesFromMods2 != null)
				{
					foreach (Ability item in abilitiesFromMods2)
					{
						if (!list.Contains(item))
						{
							list.Add(item);
						}
					}
				}
			}
			if (list.Count == 0)
			{
				return null;
			}
			string[] array = new string[list.Count];
			for (int i = 0; i < list.Count; i++)
			{
				array[i] = list[i].ToString();
			}
			return Trail.TagFan(array, card);
		}

		[HarmonyPatch(typeof(BoardManager), "ResolveCardOnBoard")]
		[HarmonyPrefix]
		private static void OnLocalCardPlayed(PlayableCard card, CardSlot slot)
		{
			if (!Net.Connected || !VersusMode.InMatch || slot == null || card == null || !slot.IsPlayerSlot)
			{
				return;
			}
			TurnManager instance = Singleton<TurnManager>.Instance;
			if (instance == null || !instance.IsPlayerTurn)
			{
				return;
			}
			string text = (((UnityEngine.Object)(object)card.Info != null) ? ((UnityEngine.Object)(object)card.Info).name : null);
			if (!string.IsNullOrEmpty(text))
			{
				if (card.GetComponent<Shapeshifter>() != null)
				{
					text = "Ijiraq";
				}
				InscryptionMP.MatchSummary.NotePlay(mine: true);
				Net.Send(Protocol.Play(text, slot.Index));
			}
		}

		[HarmonyPatch(typeof(TurnManager), "OnCombatBellRang")]
		[HarmonyPostfix]
		private static void OnLocalTurnEnded()
		{
			if (Net.Connected && VersusMode.InMatch && TurnOrder.IsMyTurn)
			{
				Net.Send(PeerState.OurLine());
				Net.Send(Protocol.Board(SnapshotPlayerSlots()));
				LifeManager instance = Singleton<LifeManager>.Instance;
				if (instance != null)
				{
					Net.Send(Protocol.Scale(instance.Balance));
				}
				TurnOrder.PassedToPeer();
				Dual.Ring("END");
			}
		}
	}
	public static class TableProps
	{
		private static bool _markerHidden;

		public static void HidePlayerMarker()
		{
			PlayerMarker instance = PlayerMarker.Instance;
			if (!(instance == null) && !_markerHidden)
			{
				instance.gameObject.SetActive(value: false);
				_markerHidden = true;
				InscryptionMP.Trace.Info("[props] hid the player figurine");
			}
		}

		public static void RestorePlayerMarker()
		{
			if (_markerHidden)
			{
				PlayerMarker instance = PlayerMarker.Instance;
				if (instance != null)
				{
					instance.gameObject.SetActive(value: true);
				}
				_markerHidden = false;
				InscryptionMP.Trace.Info("[props] restored the player figurine");
			}
		}
	}
	internal static class Trace
	{
		private static readonly object Gate = new object();

		private static string _path;

		public static void Init()
		{
			try
			{
				_path = Path.Combine(Path.Combine(Paths.BepInExRootPath ?? ".", ""), "mp-trace.log");
				File.AppendAllText(_path, $"--- InscryptionMP trace pid={Process.GetCurrentProcess().Id} {DateTime.Now:HH:mm:ss} ---{Environment.NewLine}");
			}
			catch
			{
				_path = null;
			}
		}

		public static void OpenFolder()
		{
			string bepInExRootPath = Paths.BepInExRootPath;
			if (string.IsNullOrEmpty(bepInExRootPath))
			{
				return;
			}
			Info("[trace] opening " + bepInExRootPath);
			try
			{
				if (Application.platform == RuntimePlatform.WindowsPlayer)
				{
					Process.Start("explorer.exe", "\"" + bepInExRootPath + "\"");
				}
				else
				{
					Application.OpenURL(new Uri(bepInExRootPath).AbsoluteUri);
				}
			}
			catch (Exception ex)
			{
				Warn("[trace] could not open the log folder: " + ex.Message);
			}
		}

		public static void Info(string msg)
		{
			Plugin.Log.LogInfo(msg);
			Write("INFO ", msg);
		}

		public static void Warn(string msg)
		{
			Plugin.Log.LogWarning(msg);
			Write("WARN ", msg);
		}

		public static void Error(string msg)
		{
			Plugin.Log.LogError(msg);
			Write("ERROR", msg);
		}

		private static void Write(string level, string msg)
		{
			if (_path == null)
			{
				return;
			}
			try
			{
				lock (Gate)
				{
					using StreamWriter streamWriter = new StreamWriter(_path, append: true);
					streamWriter.WriteLine($"{DateTime.Now:HH:mm:ss.fff} [{Process.GetCurrentProcess().Id}] {level} {msg}");
					streamWriter.Flush();
				}
			}
			catch
			{
			}
		}
	}
	[HarmonyPatch]
	public static class TurnOrder
	{
		public static bool IsMyTurn { get; set; }

		public static void BeginMatch(bool goFirst)
		{
			IsMyTurn = goFirst;
			InscryptionMP.Trace.Info("[turn] match begins - " + (goFirst ? "we go first" : "peer goes first"));
		}

		public static void PassedToPeer()
		{
			IsMyTurn = false;
			Net.ClearAims();
			InscryptionMP.Trace.Info("[turn] passed to peer");
		}

		public static void TakenFromPeer()
		{
			IsMyTurn = true;
			InscryptionMP.Trace.Info("[turn] taken from peer");
		}

		[HarmonyPatch(typeof(TurnManager), "PlayerTurn")]
		[HarmonyPrefix]
		private static bool SkipWhenNotOurTurn(ref IEnumerator __result)
		{
			if (!VersusMode.InMatch)
			{
				return true;
			}
			if (IsMyTurn)
			{
				return true;
			}
			InscryptionMP.Trace.Info("[turn] not our turn - skipping player phase");
			__result = NoTurn();
			return false;
		}

		private static IEnumerator NoTurn()
		{
			yield break;
		}
	}
	internal static class VersusCardArt
	{
		private static readonly Color Blood = new Color(0.62f, 0.13f, 0.11f);

		private static readonly Color Chalk = new Color(0.94f, 0.9f, 0.82f);

		private static readonly Color Face = new Color(0.3f, 0.055f, 0.05f);

		private static Sprite _cached;

		private static readonly string[] V = new string[7] { "X...X", "X...X", "X...X", "X...X", ".X.X.", ".X.X.", "..X.." };

		private static readonly string[] S = new string[7] { ".XXX.", "X...X", "X....", ".XXX.", "....X", "X...X", ".XXX." };

		public static Sprite Build(Sprite source)
		{
			if (_cached != null)
			{
				return _cached;
			}
			if (source == null)
			{
				return null;
			}
			try
			{
				Texture2D texture2D = CopyReadable(source);
				if (texture2D == null)
				{
					return null;
				}
				Tint(texture2D, Blood);
				ClearInterior(texture2D);
				NativeInk.Versus(texture2D);
				texture2D.Apply();
				_cached = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
				_cached.name = "menucard_multiplayer";
				InscryptionMP.Trace.Info($"[menucard] built a {texture2D.width}x{texture2D.height} VS card from '{source.name}'");
				return _cached;
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Warn("[menucard] could not build the VS card: " + ex.Message);
				return null;
			}
		}

		private static Texture2D CopyReadable(Sprite source)
		{
			RenderTexture active = RenderTexture.active;
			RenderTexture renderTexture = null;
			try
			{
				Texture2D texture = source.texture;
				renderTexture = RenderTexture.GetTemporary(texture.width, texture.height, 0);
				Graphics.Blit(texture, renderTexture);
				RenderTexture.active = renderTexture;
				Rect rect = source.rect;
				Texture2D texture2D = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGBA32, mipChain: false);
				texture2D.ReadPixels(new Rect(rect.x, (float)texture.height - rect.y - rect.height, rect.width, rect.height), 0, 0);
				texture2D.filterMode = source.texture.filterMode;
				texture2D.wrapMode = TextureWrapMode.Clamp;
				return texture2D;
			}
			finally
			{
				RenderTexture.active = active;
				if (renderTexture != null)
				{
					RenderTexture.ReleaseTemporary(renderTexture);
				}
			}
		}

		private static void Tint(Texture2D tex, Color tint)
		{
			Color[] pixels = tex.GetPixels();
			for (int i = 0; i < pixels.Length; i++)
			{
				pixels[i].r *= tint.r;
				pixels[i].g *= tint.g;
				pixels[i].b *= tint.b;
			}
			tex.SetPixels(pixels);
		}

		private static void ClearInterior(Texture2D tex)
		{
			int num = Mathf.Max(2, tex.width / 12);
			for (int i = num; i < tex.height - num; i++)
			{
				for (int j = num; j < tex.width - num; j++)
				{
					tex.SetPixel(j, i, Face);
				}
			}
		}

		private static void StampVersus(Texture2D tex)
		{
			int num = Mathf.Max(2, tex.width / 22);
			int num2 = 5 * num;
			int num3 = 7 * num;
			int num4 = num * 2;
			int num5 = num3 * 2 + num4;
			int originX = (tex.width - num2) / 2;
			int num6 = (tex.height + num5) / 2 - num3;
			DrawGlyph(tex, V, originX, num6, num);
			DrawGlyph(tex, S, originX, num6 - num3 - num4, num);
		}

		private static void DrawGlyph(Texture2D tex, string[] rows, int originX, int originY, int scale)
		{
			for (int i = 0; i < rows.Length; i++)
			{
				string text = rows[i];
				for (int j = 0; j < text.Length; j++)
				{
					if (text[j] == 'X')
					{
						int x = originX + j * scale;
						int y = originY + (rows.Length - 1 - i) * scale;
						FillBlock(tex, x, y, scale);
					}
				}
			}
		}

		private static void FillBlock(Texture2D tex, int x, int y, int size)
		{
			for (int i = 0; i < size; i++)
			{
				int num = y + i;
				if (num < 0 || num >= tex.height)
				{
					continue;
				}
				for (int j = 0; j < size; j++)
				{
					int num2 = x + j;
					if (num2 >= 0 && num2 < tex.width)
					{
						tex.SetPixel(num2, num, Chalk);
					}
				}
			}
		}
	}
	public static class VersusMode
	{
		private static bool _stashed;

		private static RunState _stashedRun;

		private static string _stashedScene;

		private static SaveData _stashedGbc;

		private static Part3SaveData _stashedPart3;

		public const float ReconnectWindowSeconds = 120f;

		private static float _suspendedAt;

		public static bool InMatch { get; set; }

		public static bool PendingStart { get; set; }

		public static string ActScene => ActInfo.SceneFor(ActInfo.Current);

		public static string DeckTableScene => ActInfo.SceneFor(MatchAct.Act1);

		public static bool LoadedTableForDeck { get; set; }

		public static bool VersusContext
		{
			get
			{
				if (!InMatch && !PendingStart)
				{
					return LoadedTableForDeck;
				}
				return true;
			}
		}

		public static string LastResult { get; set; }

		public static bool Suspended { get; set; }

		public static float SuspendedSecondsLeft => Mathf.Max(0f, 120f - (Time.realtimeSinceStartup - _suspendedAt));

		public static void StartAnywhere(MonoBehaviour host)
		{
			StartAnywhere(host, tellPeer: true);
		}

		public static void StartAnywhere(MonoBehaviour host, bool tellPeer)
		{
			if (!Net.Connected)
			{
				InscryptionMP.Trace.Warn("[versus] no peer connected");
			}
			else
			{
				if (InMatch || PendingStart)
				{
					return;
				}
				if (Net.HandshakeError != null)
				{
					Notice.Bad("无法开始：" + Net.HandshakeError);
					InscryptionMP.Trace.Warn("[versus] refusing to start: " + Net.HandshakeError);
					return;
				}
				bool active = RunSession.Active;
				if (active)
				{
					if (!RunSession.ReadyForBattle)
					{
						InscryptionMP.Trace.Warn("[versus] ignoring a battle start while the Run is not between events");
						return;
					}
					RunSession.NoteBattleStarting();
				}
				if (!active && !DeckStore.IsValid)
				{
					InscryptionMP.Trace.Warn($"[versus] deck has {DeckStore.Deck.Count} cards - needs {6}-{DeckStore.MaxCards}");
					return;
				}
				if (tellPeer)
				{
					ActInfo.Current = ActInfo.Selected;
				}
				InscryptionMP.Trace.Info("[versus] act for this match: " + ActInfo.Name(ActInfo.Current));
				if (!active)
				{
					DeckStore.Save();
				}
				Lobby.NoteMatchStarting();
				if (tellPeer)
				{
					InscryptionMP.Trace.Info("[versus] telling peer to start");
					Net.Send(Protocol.StartMatch(ActInfo.Current));
				}
				if (Singleton<TurnManager>.Instance != null)
				{
					Start(host);
					return;
				}
				Notice.Busy("正在开始" + ActInfo.UiName(ActInfo.Current) + "对战…");
				InscryptionMP.Trace.Info("[versus] not in gameplay scene - loading " + ActScene + " for " + ActInfo.Name(ActInfo.Current));
				SaveManager.savingDisabled = true;
				PrepareIsolatedRun(ActInfo.Current);
				PendingStart = true;
				LoadingScreenManager.LoadScene(ActScene);
			}
		}

		public static void PrepareIsolatedRun(MatchAct act)
		{
			try
			{
				if (SaveManager.SaveFile == null)
				{
					InscryptionMP.Trace.Info("[versus] no save file - creating one");
					SaveManager.CreateNewSaveFile();
				}
				SaveFile saveFile = SaveManager.SaveFile;
				if (!_stashed)
				{
					_stashedRun = saveFile.currentRun;
					_stashedScene = saveFile.currentScene;
					_stashedGbc = saveFile.gbcData;
					_stashedPart3 = saveFile.part3Data;
					_stashed = true;
				}
				else
				{
					InscryptionMP.Trace.Info("[versus] campaign state already stashed - keeping it");
				}
				saveFile.ResetPart1Run();
				saveFile.currentScene = ActInfo.SceneFor(act);
				InscryptionMP.NoItems.StripFrom(saveFile.currentRun);
				switch (act)
				{
				case MatchAct.Act3:
					saveFile.part3Data = new Part3SaveData();
					saveFile.part3Data.Initialize();
					InscryptionMP.Trace.Info("[versus] gave the match its own Part 3 save data");
					break;
				case MatchAct.Act2:
					saveFile.gbcData = new SaveData();
					saveFile.gbcData.Initialize();
					InscryptionMP.Trace.Info("[versus] gave the match its own GBC save data");
					break;
				}
				if (saveFile.currentRun != null)
				{
					saveFile.currentRun.runIntroCompleted = true;
				}
				Opponent.debugSkipIntro = true;
				InscryptionMP.Trace.Info("[versus] synthesised an isolated run for " + ActInfo.Name(act));
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Error("[versus] could not prepare run state: " + ex.Message);
			}
		}

		public static void RestoreCampaignRun()
		{
			try
			{
				if (!_stashed)
				{
					return;
				}
				SaveFile saveFile = SaveManager.SaveFile;
				if (saveFile != null)
				{
					saveFile.currentRun = _stashedRun;
					if (_stashedScene != null)
					{
						saveFile.currentScene = _stashedScene;
					}
					saveFile.gbcData = _stashedGbc;
					saveFile.part3Data = _stashedPart3;
					InscryptionMP.Trace.Info("[versus] restored the campaign run and act save data");
				}
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Error("[versus] could not restore run state: " + ex.Message);
			}
			finally
			{
				_stashedRun = null;
				_stashedScene = null;
				_stashedGbc = null;
				_stashedPart3 = null;
				_stashed = false;
			}
		}

		public static void LoadTableOnly()
		{
			if (Singleton<TurnManager>.Instance != null)
			{
				InscryptionMP.Trace.Info("[versus] already in the gameplay scene");
				return;
			}
			LoadedTableForDeck = true;
			Notice.Busy("正在打开牌桌…");
			InscryptionMP.Trace.Info("[versus] loading " + DeckTableScene + " to edit the " + ActInfo.Name(ActInfo.Selected) + " deck");
			SaveManager.savingDisabled = true;
			PrepareIsolatedRun(MatchAct.Act1);
			LoadingScreenManager.LoadScene(DeckTableScene);
		}

		public static void TickPendingStart(MonoBehaviour host)
		{
			if (!PendingStart || InMatch || Singleton<TurnManager>.Instance == null || Singleton<BoardManager>.Instance == null || Singleton<PlayerHand>.Instance == null)
			{
				return;
			}
			if (ActInfo.HasFlowManager(ActInfo.Current))
			{
				GameFlowManager instance = Singleton<GameFlowManager>.Instance;
				if (instance == null || instance.Transitioning)
				{
					return;
				}
			}
			PendingStart = false;
			Notice.ClearIfBusy();
			InscryptionMP.Trace.Info("[versus] scene ready - starting match");
			Start(host);
			if (!InMatch)
			{
				InscryptionMP.Trace.Warn("[versus] match did not start after loading - returning to the menu");
				Notice.Bad("无法开始对战。");
				RestoreCampaignRun();
				TableProps.RestorePlayerMarker();
				MenuController.ReturnToStartScreen();
			}
		}

		public static bool CanStart()
		{
			if (!Net.Connected)
			{
				Notice.Bad("还没有连接到对手。");
				return false;
			}
			if (InMatch)
			{
				Notice.Say("你已经在一场对战中。");
				return false;
			}
			if (Singleton<TurnManager>.Instance == null)
			{
				InscryptionMP.Trace.Warn("[versus] no TurnManager - must be in the Act 1 scene");
				return false;
			}
			return true;
		}

		public static void Start(MonoBehaviour host)
		{
			if (CanStart())
			{
				host.StartCoroutine(StartSequence());
			}
		}

		public static IEnumerator StartSequence()
		{
			InMatch = true;
			LoadedTableForDeck = false;
			Suspended = false;
			Net.Reconnecting = true;
			MatchRules.Lock();
			SaveManager.savingDisabled = true;
			PeerState.Reset();
			InscryptionMP.ScaleSync.Reset();
			InscryptionMP.MatchSeed.Roll();
			InscryptionMP.MatchSummary.Begin();
			Net.FlushInbox();
			bool guestFirst = MatchRules.Live.GuestFirst;
			TurnOrder.BeginMatch(Net.IsHost ? (!guestFirst) : guestFirst);
			InscryptionMP.Trace.Info("[versus] starting match");
			GameFlowManager flow = Singleton<GameFlowManager>.Instance;
			ViewManager views = Singleton<ViewManager>.Instance;
			if (ActInfo.Current == MatchAct.Act1)
			{
				if (flow != null && flow.CurrentGameState == GameState.FirstPerson3D)
				{
					InscryptionMP.Trace.Info("[versus] sitting down at the table");
					flow.TransitionFromFirstPerson();
					yield return new WaitForSeconds(1f);
				}
				GameMap instance = Singleton<GameMap>.Instance;
				if (instance != null && flow != null && flow.CurrentGameState == GameState.Map)
				{
					InscryptionMP.Trace.Info("[versus] hiding map");
					views.Controller.SwitchToControlMode(ViewController.ControlMode.MapNoDeckReview);
					yield return instance.HideMapSequence();
					yield return new WaitForSeconds(0.25f);
				}
			}
			else
			{
				InscryptionMP.Trace.Info("[versus] " + ActInfo.Name(ActInfo.Current) + ": using the plain battle transition");
				GameMap instance2 = Singleton<GameMap>.Instance;
				if (instance2 != null)
				{
					InscryptionMP.Trace.Info("[versus] hiding the holo map");
					instance2.HideMapImmediate();
				}
				if (views != null)
				{
					views.SwitchToView(View.Default, immediate: true);
				}
				yield return new WaitForSeconds(0.5f);
			}
			if (ActInfo.Current == MatchAct.Act1)
			{
				TableProps.HidePlayerMarker();
			}
			if (views != null)
			{
				views.Controller.SwitchToControlMode(ViewController.ControlMode.CardGameDefault);
			}
			if (flow != null)
			{
				flow.CurrentGameState = GameState.CardBattle;
			}
			if (ActInfo.Current == MatchAct.Act2)
			{
				DressGbcTable();
			}
			if (ActInfo.Current == MatchAct.Act1)
			{
				views.SwitchToView(View.Default);
			}
			yield return new WaitForSeconds(0.35f);
			EncounterData encounterData = new EncounterData
			{
				opponentType = Opponent.Type.Default,
				aiId = "AI",
				opponentTurnPlan = new List<List<CardInfo>>(),
				startConditions = new List<EncounterData.StartCondition>(),
				Difficulty = 0
			};
			InscryptionMP.Trace.Info("[versus] handing encounter to TurnManager");
			TurnManager instance3 = Singleton<TurnManager>.Instance;
			Trail.BringItems();
			instance3.StartGame(encounterData);
		}

		public static void DressGbcTable()
		{
			try
			{
				PixelBoardSpriteSetter instance = Singleton<PixelBoardSpriteSetter>.Instance;
				if (instance != null)
				{
					PixelBoardSpriteSetter.BoardTheme boardTheme = ThemeForDeck();
					instance.SetSpritesForTheme(boardTheme);
					InscryptionMP.Trace.Info($"[versus] dressed the GBC board as {boardTheme}");
				}
				else
				{
					InscryptionMP.Trace.Warn("[versus] no PixelBoardSpriteSetter - board keeps placeholder art");
				}
				PauseMenu.pausingDisabled = false;
				InteractionCursor instance2 = Singleton<InteractionCursor>.Instance;
				if (instance2 != null)
				{
					instance2.SetHidden(hidden: false);
				}
			}
			catch (Exception ex)
			{
				InscryptionMP.Trace.Error("[versus] could not dress the GBC table: " + ex.Message);
			}
		}

		public static PixelBoardSpriteSetter.BoardTheme ThemeForDeck()
		{
			Dictionary<CardTemple, int> dictionary = new Dictionary<CardTemple, int>();
			foreach (string item in DeckStore.Deck)
			{
				CardInfo cardInfo = Cards.ByName(DeckStore.BaseName(item));
				if (!((UnityEngine.Object)(object)cardInfo == null))
				{
					dictionary.TryGetValue(cardInfo.temple, out var value);
					dictionary[cardInfo.temple] = value + 1;
				}
			}
			CardTemple temple = CardTemple.Nature;
			int num = -1;
			foreach (KeyValuePair<CardTemple, int> item2 in dictionary)
			{
				if (item2.Value > num)
				{
					temple = item2.Key;
					num = item2.Value;
				}
			}
			return ActInfo.ThemeForTemple(temple);
		}

		public static void ForgetLastResult()
		{
			LastResult = null;
			InscryptionMP.MatchSummary.Forget();
		}

		public static void NoteDisconnected()
		{
			if (InMatch && !Suspended)
			{
				Suspended = true;
				_suspendedAt = Time.realtimeSinceStartup;
				InscryptionMP.Trace.Warn("[versus] peer lost - match suspended, waiting for them to return");
			}
		}

		public static void NoteReconnected()
		{
			if (Suspended)
			{
				Suspended = false;
				InscryptionMP.Trace.Info("[versus] peer returned - resuming match");
				Net.Send(Protocol.Board(InscryptionMP.Sync.SnapshotPlayerSlotsPublic()));
			}
		}

		public static void TickSuspension(MonoBehaviour host)
		{
			if (Suspended && !(SuspendedSecondsLeft > 0f))
			{
				InscryptionMP.Trace.Warn("[versus] reconnect window expired");
				Suspended = false;
				Finish(host, playerWon: true, "对手未返回");
			}
		}

		public static void Finish(MonoBehaviour host, bool playerWon, string reason)
		{
			if (!InMatch)
			{
				return;
			}
			LastResult = (playerWon ? "你赢了" : "你输了");
			if (playerWon)
			{
				Notice.Good(LastResult);
			}
			else
			{
				Notice.Say(LastResult);
			}
			InscryptionMP.Trace.Info("[versus] match over - " + LastResult + " (" + reason + ")");
			InscryptionMP.MatchSummary.End(playerWon, reason);
			Net.Send(playerWon ? "OVER LOST" : "OVER WON");
			InMatch = false;
			Suspended = false;
			Net.Reconnecting = false;
			PendingStart = false;
			Match.Reset();
			if (RunSession.IsRunBattle)
			{
				RunSession.NoteBattleFinished(playerWon);
				if (Trail.End())
				{
					return;
				}
			}
			RestoreCampaignRun();
			TableProps.RestorePlayerMarker();
			MonoBehaviour runner = Plugin.Runner;
			if (runner != null)
			{
				runner.StartCoroutine(ReturnToMenu());
			}
			else
			{
				MenuController.ReturnToStartScreen();
			}
		}

		public static IEnumerator ReturnToMenu()
		{
			yield return new WaitForSeconds(1.5f);
			InscryptionMP.Trace.Info("[versus] returning to main menu");
			MenuController.ReturnToStartScreen();
		}

		public static void LeaveDeckTable()
		{
			if (LoadedTableForDeck && !InMatch)
			{
				LoadedTableForDeck = false;
				InscryptionMP.Trace.Info("[versus] leaving the deck table - back to the title");
				RestoreCampaignRun();
				TableProps.RestorePlayerMarker();
				MenuController.ReturnToStartScreen();
			}
		}

		public static void NoteLeftByGame(string how)
		{
			if (InMatch || PendingStart)
			{
				InscryptionMP.Trace.Warn("[versus] left the battle without us (" + how + ") - ending the match");
				if (InMatch)
				{
					Net.Send("OVER WON");
				}
				InMatch = false;
				Suspended = false;
				Net.Reconnecting = false;
				PendingStart = false;
				Match.Reset();
				if (RunSession.IsRunBattle)
				{
					RunSession.NoteBattleForfeited();
				}
				RestoreCampaignRun();
				TableProps.RestorePlayerMarker();
				Notice.Say("已离开对战。");
			}
		}

		public static void Abort(MonoBehaviour host)
		{
			if (!InMatch && !PendingStart)
			{
				InscryptionMP.Trace.Info("[versus] abort requested but no match is running");
				return;
			}
			InscryptionMP.Trace.Warn("[versus] match aborted by player");
			if (InMatch)
			{
				Net.Send("OVER WON");
			}
			InMatch = false;
			Suspended = false;
			Net.Reconnecting = false;
			PendingStart = false;
			Match.Reset();
			if (RunSession.IsRunBattle)
			{
				RunSession.NoteBattleForfeited();
			}
			RestoreCampaignRun();
			TableProps.RestorePlayerMarker();
			MenuController.ReturnToStartScreen();
		}
	}
	[HarmonyPatch]
	internal static class WinCondition
	{
		private static int Goal => MatchRules.Live.DamageToWin;

		private static bool Ours => VersusMode.InMatch;

		private static int Balance
		{
			get
			{
				LifeManager instance = Singleton<LifeManager>.Instance;
				if (!(instance == null))
				{
					return instance.Balance;
				}
				return 0;
			}
		}

		[HarmonyPatch(typeof(LifeManager), "DamageUntilPlayerWin", MethodType.Getter)]
		[HarmonyPrefix]
		private static bool HowMuchIsLeft(ref int __result)
		{
			if (!Ours)
			{
				return true;
			}
			__result = Goal - Balance;
			return false;
		}

		[HarmonyPatch(typeof(TurnManager), "ScalesTippedToOpponent")]
		[HarmonyPrefix]
		private static bool TippedTheirWay(ref bool __result)
		{
			if (!Ours)
			{
				return true;
			}
			__result = Balance >= Goal;
			return false;
		}

		[HarmonyPatch(typeof(TurnManager), "LifeLossConditionsMet")]
		[HarmonyPrefix]
		private static bool SomebodyIsOut(TurnManager __instance, ref bool __result)
		{
			if (!Ours)
			{
				return true;
			}
			Opponent opponent = __instance.Opponent;
			bool flag = opponent != null && opponent.Surrendered;
			__result = Mathf.Abs(Balance) >= Goal || flag || __instance.PlayerSurrendered;
			return false;
		}

		[HarmonyPatch(typeof(TurnManager), "GameIsOver")]
		[HarmonyPrefix]
		private static bool ThatIsThat(TurnManager __instance, ref bool __result)
		{
			if (!Ours)
			{
				return true;
			}
			Opponent opponent = __instance.Opponent;
			bool flag = opponent != null && opponent.Surrendered;
			bool flag2 = opponent == null || opponent.NumLives <= 0 || flag;
			__result = flag2 || Balance <= -Goal || flag || __instance.PlayerSurrendered;
			return false;
		}

		public static int CombatPost()
		{
			if (!Ours)
			{
				return 5;
			}
			return Goal;
		}
	}
	[HarmonyPatch]
	internal static class CombatExcessDamage
	{
		private static MethodBase TargetMethod()
		{
			return AccessTools.EnumeratorMoveNext(AccessTools.Method(typeof(CombatPhaseManager), "DoCombatPhase"));
		}

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = new List<CodeInstruction>(instructions);
			MethodInfo operand = AccessTools.Method(typeof(InscryptionMP.WinCondition), "CombatPost");
			List<int> list2 = new List<int>();
			for (int i = 0; i < list.Count - 1; i++)
			{
				if (list[i].opcode == OpCodes.Ldc_I4_5 && list[i + 1].opcode == OpCodes.Sub)
				{
					list2.Add(i);
				}
			}
			if (list2.Count != 1)
			{
				Plugin.Log.LogWarning($"[win] expected one '- 5' in DoCombatPhase, found {list2.Count} - left alone");
				return list;
			}
			list[list2[0]] = new CodeInstruction(OpCodes.Call, operand).MoveLabelsFrom(list[list2[0]]);
			Plugin.Log.LogInfo("[win] combat damage cap now follows the match's post");
			return list;
		}
	}
	[HarmonyPatch(typeof(Localization), "Initialize")]
	internal static class SimplifiedChinese
	{
		public static void Postfix()
		{
			if (Localization.CurrentLanguage != Language.ChineseSimplified)
			{
				Localization.CurrentLanguage = Language.ChineseSimplified;
			}
		}
	}
}
