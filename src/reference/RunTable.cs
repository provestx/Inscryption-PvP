using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using DiskCardGame;
using HarmonyLib;
using InscryptionMP;
using Microsoft.CodeAnalysis;
using Steamworks;
using UnityEngine;
using UnityEngine.SceneManagement;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: Debuggable(DebuggableAttribute.DebuggingModes.IgnoreSymbolStoreSequencePoints)]
[assembly: AssemblyInformationalVersion("0.2.0")]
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
[BepInPlugin("local.runpvp.nativemap", "原生地图与事件", "1.1")]
[BepInDependency("dev.sdfgh.inscryptionrunpvp", BepInDependency.DependencyFlags.HardDependency)]
public sealed class RunTable : BaseUnityPlugin
{
	public enum Step
	{
		Off,
		Loading,
		Map,
		Walk,
		WaitPick,
		Playing,
		WaitNext,
		ToBattle,
		Returning,
		Failed
	}

	[Serializable]
	public sealed class Slot
	{
		public string token;

		public bool host;

		public int battle;

		public int mine;

		public int theirs;

		public int layers;

		public int gold;

		public List<string> items;

		public DeckInfo cards;

		public string Key => token + "-" + battle + "-" + (host ? mine : theirs) + "-" + (host ? theirs : mine) + "-" + layers;

		public bool Valid()
		{
			if (Guid.TryParseExact(token, "N", out var _) && battle >= 1 && battle <= 9 && mine >= 1 && mine <= 5 && theirs >= 1 && theirs <= 5 && layers >= 3 && layers <= 8 && items != null && items.Count <= 3 && items.All((string s) => safe.Contains(s)) && cards != null && cards.Cards.Count >= 1)
			{
				return cards.Cards.Count <= 32;
			}
			return false;
		}
	}

	public enum LobbyStage
	{
		Off,
		List,
		Create,
		Room,
		Rules
	}

	private static Step state;

	private static SaveFile original;

	public static SaveFile copy;

	private static readonly FieldInfo save = typeof(SaveManager).GetField("saveFile", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

	private static bool prior;

	private static bool forward;

	public static bool send;

	public static DeckInfo deck;

	private static IList<RunCard> identity;

	public static NodeData selected;

	private static int layer;

	private static int frames;

	public static string note = "";

	public static string result = "";

	private static float start;

	private static float until;

	private static Font font;

	private static RunTable self;

	private static Harmony harmony;

	private static readonly string[] names = Trail.EventNames(new string[7] { "选牌", "篝火", "骨王", "菌学家", "猎人", "毛皮商", "背包" });

	private static readonly System.Random coin = new System.Random();

	private static volatile bool guest;

	public static int routeSeed;

	public static List<string> bag = new List<string>();

	public static int teeth;

	public static readonly string[] safe = Trail.Items(new string[5] { "SquirrelBottle", "PiggyBank", "GoatBottle", "TerrainBottle", "FrozenOpossumBottle" });

	public static int page = -1;

	private static Vector2 scroll;

	public static MpMenu ui;

	private static string confirm = "";

	public static bool enabledSave = false;

	public static string remote = "";

	private static string sent = "";

	private static string peerSlot = "";

	private static string command = "";

	private static string id = "";

	public static string warning = "";

	private static float refresh;

	public static Slot local;

	private static string loadedPath = "";

	private static int lastReward;

	private static string peerPower = "";

	private static string myPower = "";

	private static float nextPower;

	private static string epoch = "";

	public static string pending = "";

	private static string lastEpoch = "";

	private static string peerBackup = "";

	private static float deadline;

	public static Slot backup;

	private const string HubPrefix = "RunPvPHub_";

	private static readonly string[] HubLabels = new string[4] { "在线联机", "本地联机", "退出模组", "退出游戏" };

	private static readonly MpMenu.Page[] HubPages = new MpMenu.Page[2]
	{
		MpMenu.Page.Online,
		MpMenu.Page.Local
	};

	private static readonly List<MenuCard> hubCards = new List<MenuCard>();

	private static bool hubBuilding;

	private static MenuController hubController;

	private static FieldInfo hubMainCardField;

	private static UnityEngine.Object hubSavedMainCard;

	private static bool hubHeadingErrorLogged;

	public static LobbyStage lobbyStage;

	private static string lobbyDraft = "";

	private static string lobbyRoomName = "";

	private static string lobbyMessage = "";

	private static float lobbyMessageUntil;

	private static Vector2 lobbyScroll;

	private static bool lobbyFocusName;

	private static float lobbyAutoAt;

	private static float lobbyMetaAt;

	private static FieldInfo lobbyIdField;

	private static readonly Color LobbyInk = new Color(0.17f, 0.115f, 0.07f, 1f);

	private static readonly Color LobbyInkDim = new Color(0.31f, 0.23f, 0.14f, 1f);

	private static readonly Color LobbyPaper = new Color(0.83f, 0.755f, 0.6f, 1f);

	private static readonly Color LobbyPaperLight = new Color(0.93f, 0.865f, 0.72f, 1f);

	private static readonly Color LobbyPaperDim = new Color(0.68f, 0.6f, 0.45f, 1f);

	private static readonly Color LobbyLine = new Color(0.17f, 0.115f, 0.07f, 0.42f);

	private static readonly Color LobbyGold = new Color(0.93f, 0.83f, 0.58f, 1f);

	private static readonly Color LobbyDim = new Color(0.31f, 0.23f, 0.14f, 1f);

	private static readonly Color LobbyRed = new Color(0.58f, 0.16f, 0.1f, 1f);

	private static readonly Color LobbyGreen = new Color(0.11f, 0.38f, 0.18f, 1f);

	private static readonly Color LobbyAmber = new Color(0.45f, 0.3f, 0.13f, 1f);

	private static Texture2D lobbyWoodTex;

	private static Texture2D lobbyPaperTex;

	private static Texture2D lobbyBtnNormTex;

	private static Texture2D lobbyBtnHoverTex;

	private static Texture2D lobbyBtnActiveTex;

	private static Texture2D lobbyPrimaryNormTex;

	private static Texture2D lobbyPrimaryHoverTex;

	private static Texture2D lobbyPrimaryActiveTex;

	private static Texture2D lobbyDarkNormTex;

	private static Texture2D lobbyDarkHoverTex;

	private static Texture2D lobbyDarkActiveTex;

	private static Texture2D lobbyWaxNormTex;

	private static Texture2D lobbyWaxHoverTex;

	private static Texture2D lobbyWaxActiveTex;

	private static Font lobbyBodyFont;

	private static Font lobbyDisplayFont;

	private static bool lobbyFontsResolved;

	private static Sprite lobbyCursorSprite;

	private static FieldInfo lobbyCursorTexturesField;

	private static FieldInfo lobbyCursorMainField;

	private static bool lobbyCursorWarned;

	private static bool lobbyCursorLogged;

	private static readonly List<MenuCard> lobbyHiddenTitleCards = new List<MenuCard>();

	private static float lobbyStyleScale = -1f;

	private static GUIStyle lbTitle;

	private static GUIStyle lbHeading;

	private static GUIStyle lbText;

	public static GUIStyle lbTextLeft;

	public static GUIStyle lbSmall;

	private static GUIStyle lbSmallLeft;

	private static GUIStyle lbCenterDim;

	private static GUIStyle lbRed;

	private static GUIStyle lbGreen;

	private static GUIStyle lbRedCenter;

	private static GUIStyle lbGreenCenter;

	private static GUIStyle lbGoldCenter;

	private static GUIStyle lbAmberCenter;

	private static GUIStyle lbField;

	private static GUIStyle lbInvisible;

	private static GUIStyle lbButton;

	private static GUIStyle lbPrimaryButton;

	private static GUIStyle lbDarkButton;

	private static GUIStyle lbWaxButton;

	private static GUIStyle lbSmallGold;

	private static GUIStyle lbPaperPanel;

	public static bool Busy => state != Step.Off;

	private static string FileName => null;

	public static Slot Common => null;

	public static bool LobbyUiActive => lobbyStage != LobbyStage.Off;

	private static bool LobbyConnected => Net.Connected;

	private static int Kind(NodeData n)
	{
		if (Trail.Altar(n))
		{
			return 7;
		}
		if (!(n is CardChoicesNodeData))
		{
			if (!(n is CardStatBoostNodeData))
			{
				if (!(n is CardRemoveNodeData))
				{
					if (!(n is DuplicateMergeNodeData))
					{
						if (!(n is BuyPeltsNodeData))
						{
							if (!(n is TradePeltsNodeData))
							{
								if (!(n is GainConsumablesNodeData))
								{
									return -1;
								}
								return 6;
							}
							return 5;
						}
						return 4;
					}
					return 3;
				}
				return 2;
			}
			return 1;
		}
		return 0;
	}

	public static void Set(Step s)
	{
		state = s;
		start = Time.realtimeSinceStartup;
		frames = 0;
		self.Logger.LogInfo("地图阶段 " + s);
	}

	private void Awake()
	{
		Trail.Install();
		StoatEgg.Install();
		self = this;
		harmony = new Harmony("local.runpvp.nativemap");
		Hook(typeof(Part1GameFlowManager), "Awake", "NoStory");
		Hook(typeof(GameFlowManager), "TransitionToGameState", "Transition");
		Hook(typeof(MapNodeManager), "OnNodeSelected", "Select");
		Hook(typeof(SpecialGameFlowSequencer), "AddSequencerComponentForRun", "NoStory");
		Hook(typeof(GameFlowManager), "TransitionToFirstPerson", "NoWalk");
		Hook(typeof(SaveManager), "SaveToFile", "NoSave");
		Hook(typeof(RunSession), "BuildBattleDeck", "BattleDeck");
		Hook(typeof(MenuController), "ReturnToStartScreen", "Exit");
		harmony.Patch(AccessTools.Method(typeof(VersusMode), "PrepareIsolatedRun"), null, new HarmonyMethod(typeof(RunTable), "ApplyBoons"));
		Hook(typeof(MpMenu), "OnGUI", "Menu");
		Install();
		base.Logger.LogInfo("原生地图与联机界面就绪 1.1 悬浮窗");
	}

	private static void Hook(Type type, string name, string fn)
	{
		MethodInfo methodInfo = AccessTools.Method(type, name) ?? throw new MissingMethodException(type.Name, name);
		harmony.Patch(methodInfo, new HarmonyMethod(typeof(RunTable), fn));
	}

	private static bool NoStory()
	{
		return copy == null;
	}

	private static bool NoWalk()
	{
		return copy == null;
	}

	private static bool NoSave()
	{
		return original == null;
	}

	private static bool Exit()
	{
		if (original != null)
		{
			send = false;
			Restore();
			if (RunSession.Active)
			{
				RunSession.Leave();
			}
			Set(Step.Off);
		}
		return true;
	}

	private static void ApplyBoons()
	{
		if (!RunSession.Active || !RunSession.IsRunBattle || !SaveManager.savingDisabled || deck == null || identity != RunSession.Deck)
		{
			return;
		}
		RunState currentRun = SaveManager.SaveFile.currentRun;
		if (currentRun == null || currentRun.playerDeck == null || currentRun == AccessTools.Field(typeof(VersusMode), "_stashedRun")?.GetValue(null))
		{
			return;
		}
		currentRun.consumables = bag;
		foreach (BoonData boon in deck.Boons)
		{
			if (boon != null)
			{
				currentRun.playerDeck.AddBoon(boon.type);
			}
		}
	}

	private static bool BattleDeck(ref List<CardInfo> __result)
	{
		if (!RunSession.Active || deck == null || identity != RunSession.Deck)
		{
			return true;
		}
		__result = new List<CardInfo>();
		foreach (CardInfo card in deck.Cards)
		{
			CardInfo cardInfo = (CardInfo)card.Clone();
			foreach (CardModificationInfo mod in card.Mods)
			{
				cardInfo.Mods.Add((CardModificationInfo)mod.Clone());
			}
			__result.Add(cardInfo);
		}
		return false;
	}

	public static void Expand()
	{
		RunEventNode[] nodes = RunSession.Nodes;
		if (nodes == null || nodes.Length != 2)
		{
			return;
		}
		RunEventNode[] array = new RunEventNode[8];
		RunEventNode[] array2 = nodes;
		foreach (RunEventNode runEventNode in array2)
		{
			array[(int)runEventNode.Type] = runEventNode;
		}
		for (int j = 0; j < 8; j++)
		{
			if (array[j] == null)
			{
				array[j] = new RunEventNode
				{
					Type = (RunEventType)j
				};
			}
		}
		RunSession._nodes = array;
	}

	public static MapData Routes(int layers, int battle)
	{
		System.Random random = new System.Random(routeSeed + battle * 7919);
		int num = layers + 2;
		MapData mapData = new MapData
		{
			nodeData = new List<NodeData>(),
			gridLength = num,
			mapLength = (float)num * 0.185f,
			sceneryRandomSeed = random.Next(1000000)
		};
		int num2 = 0;
		List<NodeData> list = null;
		for (int i = 0; i < num; i++)
		{
			List<NodeData> list2;
			if (i == 0)
			{
				list2 = new List<NodeData>
				{
					new NodeData()
				};
			}
			else if (i == num - 1)
			{
				list2 = new List<NodeData>
				{
					new CardBattleNodeData()
				};
			}
			else
			{
				int[] array = (new int[8][]
				{
					(battle != 1) ? new int[3] { 4, 1, 6 } : new int[3] { 4, 0, 6 },
					new int[3] { 3, 1, 0 },
					new int[3] { 6, 5, 2 },
					new int[3] { 4, 1, 3 },
					new int[3] { 0, 5, 6 },
					new int[3] { 2, 0, 1 },
					new int[3] { 4, 3, 6 },
					new int[3] { 1, 5, 0 }
				})[i - 1];
				if (i == layers && i != 3 && i != 5 && i != 8)
				{
					array = new int[3] { 1, 5, 0 };
				}
				if (i > 1 && random.Next(2) == 0)
				{
					array = ((array[1] != 5) ? new int[2]
					{
						1,
						(random.Next(2) != 0) ? 3 : 0
					} : new int[2]
					{
						5,
						array[random.Next(2) * 2]
					});
				}
				if (i == 7 && i < layers && array.Length == 3)
				{
					array = new int[3] { 4, 1, 6 };
				}
				NodeData[] pool = new NodeData[7]
				{
					new CardChoicesNodeData(),
					new CardStatBoostNodeData(),
					new CardRemoveNodeData(),
					new DuplicateMergeNodeData(),
					new BuyPeltsNodeData(),
					new TradePeltsNodeData(),
					new GainConsumablesNodeData()
				};
				list2 = array.Select((int num7) => pool[num7]).ToList();
				if (random.Next(2) == 0)
				{
					list2.Reverse();
				}
			}
			float num3 = ((list2.Count == 1) ? 0f : ((float)(random.Next(81) - 40) / 1000f));
			for (int num4 = 0; num4 < list2.Count; num4++)
			{
				NodeData nodeData = list2[num4];
				nodeData.id = num2++;
				nodeData.gridX = num4;
				nodeData.gridY = i;
				nodeData.position = new Vector2(0.5f + ((float)num4 - (float)(list2.Count - 1) * 0.5f) * ((list2.Count == 2) ? 0.37f : 0.29f) + num3, 0.4f + 0.185f * (float)i + ((i == num - 1) ? 0.065f : 0f));
				mapData.nodeData.Add(nodeData);
			}
			if (list != null)
			{
				foreach (NodeData item in list)
				{
					int num5 = ((list.Count == 1) ? 1 : ((item.gridX != 0) ? ((item.gridX != list.Count - 1) ? 1 : 2) : 0));
					for (int num6 = 0; num6 < list2.Count; num6++)
					{
						if (list2.Count < 3 || num5 == 1 || num6 == 1 || num6 == num5)
						{
							item.connectedNodes.Add(list2[num6]);
						}
					}
					if (!item.connectedNodes.Any((NodeData n) => Kind(n) != 1 && Kind(n) != 2))
					{
						NodeData nodeData2 = list2.FirstOrDefault((NodeData n) => Kind(n) != 1 && Kind(n) != 2);
						if (nodeData2 != null)
						{
							item.connectedNodes.Add(nodeData2);
						}
					}
					if (!item.connectedNodes.Any((NodeData n) => Kind(n) == 1 || Kind(n) == 2 || Kind(n) == 5))
					{
						NodeData nodeData3 = list2.FirstOrDefault((NodeData n) => Kind(n) == 1 || Kind(n) == 2 || Kind(n) == 5);
						if (nodeData3 != null)
						{
							item.connectedNodes.Add(nodeData3);
						}
					}
				}
			}
			list = list2;
		}
		return Trail.AddAltar(mapData, layers);
	}

	private static void Begin()
	{
		if (Trail.Map())
		{
			return;
		}
		Expand();
		selected = null;
		result = (note = "");
		send = false;
		if (identity != RunSession.Deck)
		{
			deck = null;
			identity = RunSession.Deck;
		}
		prior = SaveManager.savingDisabled;
		SaveFile saveFile = SaveManager.SaveFile;
		SaveFile saveFile2 = SaveManager.FromJSON<SaveFile>(SaveManager.ToJSON(saveFile));
		if (saveFile2 == null || saveFile == saveFile2 || save == null)
		{
			throw new Exception("无法隔离存档");
		}
		original = saveFile;
		SaveManager.savingDisabled = true;
		save.SetValue(null, saveFile2);
		copy = saveFile2;
		saveFile2.ascensionActive = false;
		saveFile2.currentScene = "Part1_Cabin";
		RunState runState = (saveFile2.currentRun = new RunState());
		runState.Initialize();
		runState.runIntroCompleted = true;
		if (deck == null)
		{
			deck = new DeckInfo();
			foreach (RunCard item in RunSession.Deck)
			{
				CardInfo cardInfo = Cards.ByName(item.Name) ?? throw new Exception("卡牌缺失 " + item.Name);
				if (item.AttackBonus != 0 || item.HealthBonus != 0)
				{
					cardInfo.Mods.Add(new CardModificationInfo
					{
						attackAdjustment = item.AttackBonus,
						healthAdjustment = item.HealthBonus
					});
				}
				deck.AddCard(cardInfo);
			}
		}
		runState.consumables = bag;
		runState.currency = teeth;
		runState.playerDeck = deck;
		runState.map = Routes(RunSession.LayersPerBattle, RunSession.BattleNumber);
		runState.currentNodeId = runState.map.RootNode.id;
		Set(Step.Loading);
		LoadingScreenManager.LoadScene("Part1_Cabin");
	}

	public static void Restore()
	{
		Trail.Reset();
		if (original != null)
		{
			save.SetValue(null, original);
			SaveManager.savingDisabled = prior;
			original = null;
			copy = null;
		}
	}

	public static void Return(bool ready)
	{
		if (!Trail.Enter(ready))
		{
			send = ready;
			Set(Step.Returning);
			Restore();
			MenuController.ReturnToStartScreen();
			SaveManager.savingDisabled = prior;
		}
	}

	private static void Hint(string s)
	{
		note = s;
		until = Time.realtimeSinceStartup + 3f;
	}

	private static bool Select(MapNode __0)
	{
		try
		{
			return SelectNode(__0);
		}
		catch (Exception e)
		{
			Fail(e);
			return false;
		}
	}

	private static bool SelectNode(MapNode __0)
	{
		if (copy == null)
		{
			return true;
		}
		if (__0 == null || __0.Data == null)
		{
			return false;
		}
		NodeData data = __0.Data;
		if (state == Step.ToBattle && data is CardBattleNodeData)
		{
			Set(Step.Walk);
			selected = data;
			return true;
		}
		if (state != Step.Map || RunSession.Phase != RunPhase.EventPick || data.gridY != RunSession.LayerIndex + 1)
		{
			return false;
		}
		Expand();
		int num = Kind(data);
		if (num < 0)
		{
			return false;
		}
		if (!RunSession.CanChooseNode(num))
		{
			Hint((num == 2) ? "至少保留一张牌" : "卡组已满，请选择其他路线");
			return false;
		}
		if (num == 4 && deck.Cards.Count > 15)
		{
			Hint("给毛皮留出至少五个空位");
			return false;
		}
		if (num == 6 && deck.Cards.Count >= 20 && bag.Count >= 3)
		{
			Hint("背包和卡组已满");
			return false;
		}
		if (num == 3 && deck.Cards.Count >= 20 && !(from c in deck.Cards
			group c by ((UnityEngine.Object)(object)c).name).Any((IGrouping<string, CardInfo> g) => g.Count() > 1))
		{
			Hint("卡组已满且没有同名牌");
			return false;
		}
		if (num == 1 && deck.Cards.Count == 1)
		{
			Hint("仅剩一张牌，无法承担篝火风险");
			return false;
		}
		if (num == 0)
		{
			string[] array = Trail.CardOptions(RunSession.Nodes[0].Offers);
			if (array == null || array.Length != 3)
			{
				Hint("未收到选牌数据");
				return false;
			}
			((CardChoicesNodeData)data).overrideChoices = array.Select((string s) => new CardChoice
			{
				CardInfo = Cards.ByName(s)
			}).ToList();
		}
		selected = data;
		layer = RunSession.LayerIndex;
		RunSession.ChooseNode(num);
		if (!RunSession.MyPickMade)
		{
			return false;
		}
		Set(Step.Walk);
		return true;
	}

	private static bool Transition(GameState __0, NodeData __1)
	{
		if (copy == null || forward)
		{
			return true;
		}
		try
		{
			if (__0 == GameState.CardBattle && state == Step.Walk && selected is CardBattleNodeData)
			{
				Set(Step.Returning);
				send = true;
				return false;
			}
			if (__0 == GameState.SpecialCardSequence && state == Step.Walk && Kind(__1) >= 0)
			{
				selected = __1;
				Set(Step.WaitPick);
				return false;
			}
			if (__0 == GameState.Map && state == Step.Playing)
			{
				Commit();
				if (layer + 1 >= RunSession.LayersPerBattle)
				{
					Set(Step.ToBattle);
					return true;
				}
				Set(Step.WaitNext);
				RunSession.CompleteEvent();
				return false;
			}
		}
		catch (Exception e)
		{
			Fail(e);
		}
		return false;
	}

	private static void Commit()
	{
		List<CardInfo> cards = RunState.Run.playerDeck.Cards;
		teeth = RunState.Run.currency;
		bag = RunState.Run.consumables;
		bag.RemoveAll((string x) => !safe.Contains(x));
		if (cards.Count < 1 || cards.Count > 32)
		{
			throw new Exception("事件后的卡组张数无效");
		}
		List<RunCard> list = Summarize(cards);
		List<string> list2 = new List<string>();
		List<string> list3 = RunSession.Deck.Select((RunCard x) => x.Describe()).ToList();
		foreach (RunCard item in list)
		{
			if (!list3.Remove(item.Describe()))
			{
				list2.Add("＋" + item.Describe());
			}
		}
		list2.AddRange(list3.Select((string s) => "－" + s));
		result = names[Kind(selected)] + "完成  ·  " + ((list2.Count == 0) ? "卡组未变化" : string.Join("  ", list2.Take(3)));
		deck = RunState.Run.playerDeck;
		RunSession.Deck.Clear();
		foreach (RunCard item2 in list)
		{
			RunSession.Deck.Add(item2);
		}
	}

	public static void Go(GameState s, NodeData n)
	{
		forward = true;
		try
		{
			Singleton<GameFlowManager>.Instance.TransitionToGameState(s, n);
		}
		finally
		{
			forward = false;
		}
	}

	private static void Fail(Exception e)
	{
		self.Logger.LogError(e);
		Set(Step.Failed);
		note = "原生事件中断，请按 F12 退出本局";
	}

	private void LateUpdate()
	{
		RoomMotion.PositionCursor(this);
		try
		{
			NetworkTick();
			Trail.Tick();
			frames++;
			if (!Busy)
			{
				if (!RunSession.Active)
				{
					deck = null;
					identity = null;
				}
				else if (RunSession.Phase == RunPhase.EventPick && RunSession.ShowUi && Net.Connected && !RunAuto.Active)
				{
					Begin();
				}
			}
			else if (!RunSession.Active || !Net.Connected)
			{
				if (RunSession.Active)
				{
					RunSession.Leave();
				}
				if (original != null)
				{
					Return(ready: false);
				}
				Set(Step.Off);
			}
			else
			{
				if (state == Step.Failed)
				{
					return;
				}
				if (state == Step.Walk && Time.realtimeSinceStartup - start > 35f)
				{
					throw new TimeoutException("棋子移动超时");
				}
				if (state == Step.Loading)
				{
					if (SceneManager.GetActiveScene().name == "Part1_Cabin" && Singleton<GameFlowManager>.Instance != null && Singleton<MapNodeManager>.Instance != null && Singleton<MapNodeManager>.Instance.ActiveNode != null)
					{
						Set(Step.Map);
					}
					else if (Time.realtimeSinceStartup - start > 50f)
					{
						throw new TimeoutException("牌桌加载超时");
					}
				}
				else if (state == Step.WaitPick && RunSession.Phase == RunPhase.EventResolve && frames > 1)
				{
					Set(Step.Playing);
					Go(GameState.SpecialCardSequence, selected);
				}
				else if (state == Step.WaitNext && RunSession.Phase == RunPhase.EventPick && RunSession.LayerIndex > layer)
				{
					Expand();
					Set(Step.Map);
					Go(GameState.Map, null);
				}
				else
				{
					if (state != Step.Returning)
					{
						return;
					}
					if (original != null)
					{
						Return(send);
					}
					else if (frames > 3 && SceneManager.GetActiveScene().name == SceneLoader.StartSceneName)
					{
						Set(Step.Off);
						if (send && RunSession.Phase == RunPhase.EventResolve)
						{
							send = false;
							RunSession.CompleteEvent();
						}
					}
					else if (Time.realtimeSinceStartup - start > 45f)
					{
						throw new TimeoutException("返回大厅超时");
					}
				}
			}
		}
		catch (Exception e)
		{
			Fail(e);
		}
	}

	private void OnGUI()
	{
		if (DrawLobbyUi())
		{
			return;
		}
		if (!Busy)
		{
			Trail.Waiting();
			ResourceBar();
			return;
		}
		string text = null;
		switch (state)
		{
		case Step.Loading:
			text = "正在展开地图…";
			break;
		case Step.Map:
			text = ((Time.realtimeSinceStartup < until) ? note : ("第 " + RunSession.BattleNumber + " 场   ·   路线 " + (RunSession.LayerIndex + 1) + " / " + RunSession.LayersPerBattle + "   ·   牙齿 " + teeth + "   ·   背包 " + bag.Count + "/3"));
			break;
		case Step.WaitPick:
			text = "已抵达" + names[Kind(selected)] + "，等待对手选路…";
			break;
		case Step.WaitNext:
			text = result + "\n等待对手完成事件…";
			break;
		case Step.ToBattle:
			text = result + "\n点击战斗节点";
			break;
		case Step.Returning:
			text = "正在收起地图…";
			break;
		case Step.Failed:
			text = note;
			break;
		}
		if (text != null)
		{
			Trail.MapTip(text);
		}
	}

	private void OnDestroy()
	{
		Restore();
		harmony?.UnpatchSelf();
	}

	private static void Post(Type t, string name, string fn)
	{
		harmony.Patch(AccessTools.Method(t, name), null, new HarmonyMethod(typeof(RunTable), fn));
	}

	private static void Install()
	{
		Fix11.Install();
		Post(typeof(Deck), "GetFairHand", "Opening");
		Hook(typeof(CameraEffects), "SetTiltShiftParams", "FocusTable");
		Post(typeof(MpMenu), "FitScale", "PanelScale");
		Post(typeof(Protocol), "StartMatch", "Roll");
		Hook(typeof(Protocol), "TryParseStart", "ReadStart");
		Post(typeof(MatchRules), "Lock", "LockRules");
		string[] array = new string[5] { "RunStartLine", "RunNodeLine", "RunPickLine", "RunReadyLine", "RunContinueLine" };
		foreach (string text in array)
		{
			Post(typeof(Protocol), text, "Stamp");
		}
		Post(typeof(Protocol), "IsRunMessage", "Recognize");
		Hook(typeof(RunSession), "Handle", "Receive");
		Post(typeof(RunSession), "InitLocal", "Init");
		Post(typeof(RunSession), "NoteBattleFinished", "AfterBattle");
		Hook(typeof(MpMenu), "DrawWindow", "Window");
		Hook(typeof(MpMenu), "DrawChatWindow", "ChatVisible");
		Hook(typeof(MpMenu), "DrawRunLobbyEntry", "HostPanel");
		Hook(typeof(MpMenu), "DrawChip", "Chip");
		Hook(typeof(DeckStore), "StarterFor", "Starter");
		Hook(typeof(GainConsumablesSequencer), "TutorialGainConsumables", "Regular");
		Hook(typeof(GainConsumablesSequencer), "GenerateItemChoices", "Supplies");
		Hook(typeof(RunEventNode), "get_Title", "EventName");
		Hook(typeof(CameraEffects), "SetChromaticAberrationIntensity", "Sharpen");
		AccessTools.Field(typeof(RuleBook), "Dials").SetValue(null, RuleBook.Dials.Where((RuleBook.Dial d) => d.Key != "first").ToArray());
		MatchRules._desired.GuestFirst = false;
		harmony.Patch(AccessTools.Method(typeof(MpMenu), "OpenFromMenuCard"), new HarmonyMethod(typeof(RunTable), "TitleCardPanel"));
		harmony.Patch(AccessTools.Method(typeof(MenuController), "OnCardReachedSlot"), new HarmonyMethod(typeof(RunTable), "HubCardSelected"));
		harmony.Patch(AccessTools.Method(typeof(MenuController), "OnCardCursorExited"), null, new HarmonyMethod(typeof(RunTable), "HubCursorExited"));
	}

	private static void FocusTable(ref float __1)
	{
		if (Busy || VersusMode.InMatch)
		{
			__1 *= 0.35f;
		}
	}

	private static void Opening(Deck __instance, List<CardInfo> __2, List<CardInfo> __result)
	{
		if (!VersusMode.InMatch || ActInfo.Current == MatchAct.Act1 || MatchRules.Live.Draw != CardDraw.Random || __result == null || __result.Count == 0 || __result.Any(Cheap))
		{
			return;
		}
		int num = __result.FindLastIndex((CardInfo c) => __2 == null || !__2.Contains(c));
		if (num >= 0)
		{
			List<CardInfo> list = __instance.Cards.Where((CardInfo c) => Cheap(c) && !__result.Contains(c)).ToList();
			if (list.Count > 0)
			{
				__result[num] = list[coin.Next(list.Count)];
			}
		}
		static bool Cheap(CardInfo c)
		{
			if ((UnityEngine.Object)(object)c != null && c.BloodCost == 0 && c.BonesCost <= MatchRules.Live.StartingBones && c.GemsCost.Count == 0)
			{
				return c.EnergyCost <= 1;
			}
			return false;
		}
	}

	private static void PanelScale(ref float __result)
	{
		__result = Math.Min(__result, Mathf.Clamp((float)Screen.height / 900f, 1f, 1.25f));
	}

	private static bool EventName(RunEventNode __instance, ref string __result)
	{
		int type = (int)__instance.Type;
		if (type < 3 || type >= names.Length)
		{
			return true;
		}
		__result = names[type];
		return false;
	}

	private static void Sharpen(ref float __0)
	{
		if (Busy || VersusMode.InMatch)
		{
			__0 *= 0.12f;
		}
	}

	private static void Roll(ref string __result)
	{
		guest = coin.Next(2) == 1;
		__result += (guest ? " G" : " H");
		StoatEgg.Roll(ref __result);
	}

	private static bool ReadStart(ref string __0, ref bool __result)
	{
		StoatEgg.Read(ref __0);
		if (__0 == null || !__0.StartsWith("START ", StringComparison.Ordinal))
		{
			return true;
		}
		if (__0.Length != 9 || __0[6] < '1' || __0[6] > '3' || __0[7] != ' ' || (__0[8] != 'G' && __0[8] != 'H'))
		{
			__result = false;
			return false;
		}
		guest = __0[8] == 'G';
		__0 = __0.Substring(0, 7);
		return true;
	}

	private static void LockRules()
	{
		StoatEgg.Lock();
		MatchRules._live.GuestFirst = guest;
		self.Logger.LogInfo(guest ? "随机先手 · 客方" : "随机先手 · 房主");
	}

	private static bool Regular(GainConsumablesSequencer __instance, ref IEnumerator __result)
	{
		if (copy == null)
		{
			return true;
		}
		__result = (IEnumerator)AccessTools.Method(typeof(GainConsumablesSequencer), "RegularGainConsumables").Invoke(__instance, new object[1] { selected });
		return false;
	}

	private static bool Supplies(ref List<ConsumableItemData> __result)
	{
		return Trail.Backpack(ref __result);
	}

	private static List<RunCard> Summarize(List<CardInfo> cards)
	{
		return cards.Select((CardInfo c) => new RunCard
		{
			Name = ((UnityEngine.Object)(object)c).name,
			AttackBonus = c.Mods.Sum((CardModificationInfo m) => m.attackAdjustment),
			HealthBonus = c.Mods.Sum((CardModificationInfo m) => m.healthAdjustment)
		}).ToList();
	}

	private static List<string> Build(MatchAct act, bool alt)
	{
		List<CardInfo> list = DeckStore.Pool.Where((CardInfo c) => (UnityEngine.Object)(object)c != null && c.temple != CardTemple.Wizard && !((UnityEngine.Object)(object)c).name.Contains("_Fused") && ((UnityEngine.Object)(object)c).name != "EmptyVessel" && ((UnityEngine.Object)(object)c).name != "SkeletonMage" && c.GemsCost.Count == 0 && !c.Gemified && c.BloodCost <= 2 && c.BonesCost <= 5 && c.EnergyCost <= 6).OrderBy((CardInfo c) => ((UnityEngine.Object)(object)c).name, StringComparer.Ordinal).ToList();
		List<string> answer = new List<string>();
		if (act == MatchAct.Act2)
		{
			string[] array = new string[6] { "Skeleton", "Skeleton", "Squirrel", "Squirrel", "LeapBot", "SentryBot" };
			foreach (string name in array)
			{
				if (list.Any((CardInfo x) => ((UnityEngine.Object)(object)x).name == name))
				{
					answer.Add(name);
				}
			}
		}
		if (act == MatchAct.Act1 || list.Count < 4)
		{
			return answer;
		}
		Func<CardInfo, int> tier = (CardInfo c) => (c.BloodCost <= 0) ? ((c.BonesCost <= 0) ? c.EnergyCost : Math.Min(5, c.BonesCost + 1)) : (c.BloodCost + 1);
		foreach (int target in ((act != MatchAct.Act2) ? ((!alt) ? new int[16]
		{
			1, 1, 2, 2, 3, 1, 3, 2, 4, 4,
			5, 6, 2, 3, 4, 5
		} : new int[16]
		{
			1, 1, 2, 2, 3, 1, 2, 2, 3, 3,
			4, 4, 2, 3, 4, 5
		}) : new int[20]
		{
			0, 0, 1, 0, 2, 0, 1, 2, 3, 0,
			2, 3, 4, 1, 2, 3, 4, 0, 5, 3
		}).Skip(answer.Count).Take(Math.Max(0, DeckStore.MaxCards - answer.Count)))
		{
			CardInfo cardInfo = (from x in list
				where answer.Count((string v) => v == ((UnityEngine.Object)(object)x).name) < 2
				orderby Math.Abs(tier(x) - target) * 20 + ((act == MatchAct.Act2 && target > 1 && x.temple != ((!alt) ? CardTemple.Undead : CardTemple.Nature)) ? 4 : 0) + ((act == MatchAct.Act3 && alt && !new string[7] { "BatteryBot", "GiftBot", "Shieldbot", "SentryBot", "Sniper", "RoboSkeleton", "Automaton" }.Contains(((UnityEngine.Object)(object)x).name)) ? 6 : 0) + (answer.Contains(((UnityEngine.Object)(object)x).name) ? 3 : 0) + ((target > 0 && x.Attack < 1) ? 2 : 0)
				select x).FirstOrDefault();
			if ((UnityEngine.Object)(object)cardInfo == null)
			{
				break;
			}
			answer.Add(((UnityEngine.Object)(object)cardInfo).name);
		}
		return answer;
	}

	private static bool Starter(MatchAct __0, ref List<string> __result)
	{
		if (__0 == MatchAct.Act1)
		{
			return true;
		}
		List<string> list = Build(__0, alt: false);
		if (list.Count < 6)
		{
			return true;
		}
		__result = list;
		return false;
	}

	private static bool Menu(MpMenu __instance)
	{
		if (Trail.Hidden(__instance))
		{
			return false;
		}
		ui = __instance;
		if (!NativeDeckBuilder.IsOpen)
		{
			if (hubBuilding || hubCards.Count != 0 || LobbyUiActive)
			{
				__instance._open = false;
				page = -1;
				__instance._chatOpen = false;
				MpMenu.ChatHasFocus = false;
				return false;
			}
			if (Busy || VersusMode.PendingStart || (RunSession.Active && !VersusMode.InMatch && (!RunSession.ShowUi || RunSession.Phase == RunPhase.EventPick || RunSession.Phase == RunPhase.WaitingForNode)))
			{
				page = -1;
				ui._chatOpen = false;
				MpMenu.ChatHasFocus = false;
				return false;
			}
			ui._measuredH = 560f;
			if (!ui._open || NativeDeckBuilder.IsOpen)
			{
				page = -1;
			}
		}
		return true;
	}

	private static bool Chip()
	{
		if (Net.Connected && !RunSession.Active)
		{
			return !NativeDeckBuilder.IsOpen;
		}
		return false;
	}

	private static bool ChatVisible(MpMenu __instance)
	{
		if (!__instance._open && !NativeDeckBuilder.IsOpen && !Busy)
		{
			return !RunSession.ShowUi;
		}
		return false;
	}

	private static bool Window(MpMenu __instance)
	{
		int num = (int)(VersusMode.InMatch ? ((MpMenu.Page)10) : (RunSession.Active ? ((MpMenu.Page)11) : ((__instance._page == MpMenu.Page.Home && Net.Connected) ? ((MpMenu.Page)9) : __instance._page)));
		if (num != page)
		{
			if (Net.HandshakeError == null && page >= 0 && num != 9)
			{
				Notice.Clear();
			}
			page = num;
			scroll = Vector2.zero;
			__instance._lobbyScroll = Vector2.zero;
			__instance._explaining = null;
			confirm = "";
			__instance._chatOpen = false;
			__instance._refocusChat = false;
			MpMenu.ChatHasFocus = false;
			GUI.FocusControl(null);
		}
		NativeInk.Legacy(new Rect(0f, 0f, 560f, 560f), __instance._panelBg);
		NativeInk.NoPanelFrame(__instance, new Rect(0f, 0f, 560f, 560f), MpMenu.GoldSoft, 1f);
		__instance._said.Clear();
		GUILayout.BeginArea(new Rect(20f, 16f, 520f, 528f));
		__instance.DrawTitle();
		scroll = RoomMotion.PanelScroll(scroll, h: false, v: false, GUIStyle.none, GUIStyle.none, Array.Empty<GUILayoutOption>());
		GUILayout.BeginVertical(GUILayout.Width(500f));
		switch (num)
		{
		case 10:
			__instance.DrawMatchScreen();
			break;
		case 11:
			__instance.DrawRunScreen();
			if (warning != "")
			{
				GUILayout.Label(warning, __instance._warn);
			}
			break;
		case 9:
			__instance.DrawLobbyScreen();
			break;
		case 4:
			__instance.DrawRulesScreen();
			break;
		case 3:
			__instance.DrawDeckScreen();
			Templates(__instance);
			break;
		case 2:
			__instance.DrawLocalScreen();
			break;
		case 1:
			__instance.DrawOnlineScreen();
			break;
		default:
			__instance.DrawHomeScreen();
			break;
		}
		__instance.DrawNotice();
		GUILayout.EndVertical();
		GUILayout.EndScrollView();
		GUILayout.EndArea();
		return false;
	}

	private static void Templates(MpMenu m)
	{
		MatchAct matchAct = ActInfo.Selected;
		if (matchAct == MatchAct.Act1)
		{
			return;
		}
		GUILayout.Space(8f);
		GUILayout.BeginHorizontal();
		for (int i = 0; i < 2; i++)
		{
			string text = ((matchAct != MatchAct.Act2) ? ((i == 0) ? "能量曲线" : "低费速攻") : ((i == 0) ? "亡灵与机械" : "野兽与机械"));
			if (!NativeInk.Option((confirm == text) ? "确认替换当前卡组" : text, m._quiet, Array.Empty<GUILayoutOption>()))
			{
				continue;
			}
			if (confirm != text)
			{
				confirm = text;
				continue;
			}
			List<string> list = Build(matchAct, i == 1);
			confirm = "";
			if (list.Count >= 6)
			{
				DeckStore.ReplaceWith(list);
				Lobby.NoteRulesChanged();
				Notice.Good("已应用 " + text);
			}
			else
			{
				Notice.Bad("卡池未就绪");
			}
		}
		GUILayout.EndHorizontal();
	}

	private static bool HostPanel(MpMenu __instance)
	{
		GUILayout.Label("远征模式 · 第一章 · 地图与事件", __instance._section);
		if (!Net.IsHost)
		{
			GUILayout.Label((remote == "") ? "等待房主设置" : remote, __instance._small);
			if (warning != "")
			{
				GUILayout.Label(warning, __instance._warn);
			}
			return false;
		}
		GUILayout.BeginHorizontal();
		(string, int, int)[] array = new(string, int, int)[3]
		{
			("短途", 1, 3),
			("标准", 3, 5),
			("长途", 3, 8)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, int, int) tuple = array[i];
			if (NativeInk.Option(tuple.Item1, __instance._quiet, Array.Empty<GUILayoutOption>()))
			{
				RunSession.PreferredCandles = tuple.Item2;
				RunSession.PreferredLayers = tuple.Item3;
			}
		}
		GUILayout.EndHorizontal();
		GUILayout.Space(5f);
		GUILayout.BeginHorizontal();
		Dial(__instance, "蜡烛", RunSession.PreferredCandles, RunSession.CycleCandles);
		GUILayout.FlexibleSpace();
		Dial(__instance, "路线", RunSession.PreferredLayers, RunSession.CycleLayers);
		GUILayout.EndHorizontal();
		GUILayout.Space(5f);
		GUILayout.BeginHorizontal();
		if (NativeInk.Option("开始远征", __instance._primary, new GUILayoutOption[1] { GUILayout.Height(35f) }))
		{
			StartRun(__instance, resume: false);
		}
		GUILayout.EndHorizontal();
		if (pending != "")
		{
			GUILayout.Label("等待对方确认…", __instance._small);
		}
		else if (warning != "")
		{
			GUILayout.Label(warning, __instance._warn);
		}
		return false;
	}

	private static void Dial(MpMenu m, string label, int v, Action<int> move)
	{
		GUILayout.Label(label, m._small, GUILayout.Width(52f));
		if (NativeInk.Option("−", m._quiet, new GUILayoutOption[1] { GUILayout.Width(40f) }))
		{
			move(-1);
		}
		GUILayout.Label("  " + v, m._label, GUILayout.Width(42f));
		if (NativeInk.Option("+", m._quiet, new GUILayoutOption[1] { GUILayout.Width(40f) }))
		{
			move(1);
		}
	}

	private static void Load()
	{
	}

	private static void Checkpoint()
	{
	}

	private static void AfterBattle()
	{
		if (RunSession.Active && deck != null && identity == RunSession.Deck && RunSession.Phase == RunPhase.PostBattle && lastReward != RunSession.BattleNumber)
		{
			lastReward = RunSession.BattleNumber;
			teeth = Math.Min(24, teeth + 6);
		}
	}

	public static void StartRun(MpMenu m, bool resume)
	{
		if (Net.IsHost && Net.PeerVerified && Net.HandshakeError == null && !RunSession.Active && !(pending != "") && !VersusMode.InMatch && !VersusMode.PendingStart)
		{
			command = Fix11.Encode("T" + Guid.NewGuid().ToString("N"));
			pending = (epoch = Guid.NewGuid().ToString("N"));
			deadline = Time.realtimeSinceStartup + 15f;
			Net.Send("P4 INIT " + epoch + " " + command);
		}
	}

	private static void Init()
	{
		lastReward = 0;
		deck = null;
		identity = RunSession.Deck;
		bag = Trail.Initial(new List<string>());
		teeth = 8;
		id = "";
		string text = command;
		Fix11.Begin(text);
		string text2 = text;
		lastEpoch = epoch;
		pending = (command = (sent = ""));
		routeSeed = ((text2.Length == 33 && Guid.TryParseExact(text2.Substring(1), "N", out var guid)) ? BitConverter.ToInt32(guid.ToByteArray(), 0) : 0);
	}

	private static void Recognize(string __0, ref bool __result)
	{
		if (__0 != null && __0.Length < 160 && __0.StartsWith("P4 ", StringComparison.Ordinal))
		{
			__result = true;
		}
	}

	private static bool Receive(ref string __0)
	{
		if (__0 == null)
		{
			return false;
		}
		if (!__0.StartsWith("P4 ", StringComparison.Ordinal))
		{
			try
			{
				return Accept(ref __0);
			}
			catch (Exception data)
			{
				self.Logger.LogWarning(data);
				return false;
			}
		}
		string[] array = __0.Split(new char[1] { ' ' });
		if (array.Length < 2)
		{
			return false;
		}
		if (array[1] == "INIT" || array[1] == "OK" || array[1] == "NO")
		{
			return ProcessControl(array);
		}
		if (array.Length == 5 && array[1] == "SET" && !Net.IsHost && int.TryParse(array[2], out var num) && int.TryParse(array[3], out var num2))
		{
			remote = num + " 根蜡烛   ·   " + num2 + " 层   ·   " + "新远征";
		}
		if (array.Length == 5 && array[1] == "ENERGY" && VersusMode.InMatch && int.TryParse(array[2], out var num3) && int.TryParse(array[3], out var num4) && int.TryParse(array[4], out var num5) && num3 >= 0 && num3 <= num4 && num4 <= 12 && num5 >= 0 && num5 <= 7)
		{
			peerPower = "对手能量 " + num3 + "/" + num4 + ((ActInfo.Current == MatchAct.Act2) ? ("   宝石 " + ((num5 == 0) ? "无" : ((((num5 & 1) > 0) ? "绿" : "") + (((num5 & 2) > 0) ? "橙" : "") + (((num5 & 4) > 0) ? "蓝" : "")))) : "");
		}
		return false;
	}

	private static void NetworkTick()
	{
		if (!Net.Connected || !Net.PeerVerified)
		{
			remote = (peerSlot = (peerBackup = (sent = (command = (pending = (peerPower = ""))))));
			loadedPath = "";
			local = (backup = null);
			return;
		}
		if (command != "" && Time.realtimeSinceStartup > deadline)
		{
			CancelStart("对方未确认，请重试");
		}
		if (!VersusMode.InMatch)
		{
			peerPower = (myPower = "");
			if (!RunSession.Active && !VersusMode.PendingStart && Net.IsHost)
			{
				string text = "P4 SET " + RunSession.PreferredCandles + " " + RunSession.PreferredLayers + " " + (enabledSave ? 1 : 0);
				if (text != sent || Time.unscaledTime >= refresh)
				{
					Net.Send(text);
					sent = text;
					refresh = Time.unscaledTime + 5f;
				}
			}
		}
		else
		{
			if (ActInfo.Current == MatchAct.Act1 || Time.unscaledTime < nextPower)
			{
				return;
			}
			nextPower = Time.unscaledTime + 0.25f;
			ResourcesManager instance = Singleton<ResourcesManager>.Instance;
			if (instance == null)
			{
				return;
			}
			int num = 0;
			if (ActInfo.Current == MatchAct.Act2)
			{
				for (int i = 0; i < 3; i++)
				{
					if (instance.HasGem((GemType)i))
					{
						num |= 1 << i;
					}
				}
			}
			string text2 = "P4 ENERGY " + instance.PlayerEnergy + " " + instance.PlayerMaxEnergy + " " + num;
			if (text2 != myPower || Time.unscaledTime >= refresh)
			{
				Net.Send(text2);
				myPower = text2;
				refresh = Time.unscaledTime + 3f;
			}
		}
	}

	private static void ResourceBar()
	{
		if (VersusMode.InMatch && !VersusMode.PendingStart && Net.Connected && !(ui == null) && !ui._open && !NativeDeckBuilder.IsOpen && !(peerPower == "") && ActInfo.Current != MatchAct.Act1)
		{
			GUIStyle gUIStyle = NativeInk.Copy(ui._small);
			gUIStyle.alignment = TextAnchor.MiddleCenter;
			gUIStyle.fontSize = Mathf.Clamp(Screen.height / 72, 12, 18);
			GUIStyle gUIStyle2 = gUIStyle;
			float num = gUIStyle2.CalcSize(new GUIContent(peerPower)).x + 22f;
			Rect position = new Rect(((float)Screen.width - num) / 2f, Math.Min(76f, (float)Screen.width * 0.1f), num, gUIStyle2.fontSize + 10);
			GUI.DrawTexture(position, ui._panelBg);
			GUI.Label(position, peerPower, gUIStyle2);
		}
	}

	private static bool PeerHas(Slot a)
	{
		return false;
	}

	private static Slot Lookup(string key)
	{
		return null;
	}

	private static void Stamp(ref string __result)
	{
		if (epoch != "")
		{
			__result = __result + "|" + epoch;
		}
	}

	private static bool ProcessControl(string[] p)
	{
		if (p.Length != 4 || !Guid.TryParseExact(p[2], "N", out var guid) || !Net.PeerVerified || RunSession.Active || VersusMode.InMatch || VersusMode.PendingStart)
		{
			return false;
		}
		string text = p[2];
		string text2 = p[3];
		if (p[1] == "INIT" && !Net.IsHost && text != lastEpoch)
		{
			if (text2.Length != 33 || (text2[0] != 'T' && text2[0] != 'T') || !Guid.TryParseExact(text2.Substring(1), "N", out guid))
			{
				Net.Send("P4 NO " + text + " -");
				warning = "远征开局信息无效";
				return false;
			}
			epoch = text;
			command = text2;
			deadline = Time.realtimeSinceStartup + 20f;
			Net.Send("P4 OK " + epoch + " " + command);
		}
		else if (Net.IsHost && pending != "" && text == pending)
		{
			if (p[1] == "NO")
			{
				CancelStart("对方未确认新远征");
				return false;
			}
			if (p[1] == "OK" && text2 == command)
			{
				pending = "";
				if (RunSession.HostStart(ui))
				{
					if (ui != null)
					{
						ui._page = MpMenu.Page.Run;
					}
				}
				else
				{
					CancelStart("开局失败，请重试");
				}
			}
		}
		return false;
	}

	private static void CancelStart(string msg)
	{
		pending = (command = (epoch = ""));
		warning = msg;
	}

	private static bool Accept(ref string line)
	{
		if (line == "RUNRESET")
		{
			CancelStart("");
			peerSlot = (peerBackup = (sent = (remote = (loadedPath = ""))));
			local = (backup = null);
			return true;
		}
		if (line == "RUNQUIT")
		{
			if (!RunSession.Active)
			{
				CancelStart("");
			}
			return true;
		}
		int num = line.LastIndexOf('|');
		if (num < 0 || epoch == "" || line.Substring(num + 1) != epoch)
		{
			return false;
		}
		line = line.Substring(0, num);
		if (Protocol.TryParseRunStart(line, out var candles, out var layers))
		{
			if (Net.IsHost || RunSession.Active || command == "" || candles < 1 || candles > 5 || layers < 3 || layers > 8)
			{
				return false;
			}
			return true;
		}
		if (!RunSession.Active)
		{
			return false;
		}
		if (Protocol.TryParseRunNode(line, out var battle, out var y, out var nodeA, out var nodeB))
		{
			if (Net.IsHost || battle != RunSession.BattleNumber || y < 0 || y >= RunSession.LayersPerBattle)
			{
				return false;
			}
			bool num2 = y == 0 && (RunSession.Phase == RunPhase.WaitingForNode || (RunSession.Phase == RunPhase.PostBattle && RunSession.MyContinueMade));
			bool flag = RunSession.Phase == RunPhase.WaitingNext && RunSession.MyEventDone && y == RunSession.LayerIndex + 1;
			if (!num2 && !flag)
			{
				return false;
			}
			RunEventNode runEventNode = RunEventNode.Decode(nodeA);
			RunEventNode runEventNode2 = RunEventNode.Decode(nodeB);
			if (runEventNode != null && runEventNode2 != null && ((runEventNode.Type == RunEventType.Scavenge) ^ (runEventNode2.Type == RunEventType.Scavenge)))
			{
				string[] obj = ((runEventNode.Type == RunEventType.Scavenge) ? runEventNode.Offers : runEventNode2.Offers);
				if (obj == null)
				{
					return false;
				}
				return obj.Length == 3;
			}
			return false;
		}
		if (Protocol.TryParseRunPick(line, out battle, out y, out var k))
		{
			if (battle != RunSession.BattleNumber || y != RunSession.LayerIndex || RunSession.Phase != RunPhase.EventPick || RunSession.OpponentPickMade || k < 0 || k >= names.Length)
			{
				return false;
			}
			if (!Routes(RunSession.LayersPerBattle, battle).nodeData.Any((NodeData n) => n.gridY == y + 1 && Kind(n) == k))
			{
				return false;
			}
			Expand();
			return true;
		}
		if (Protocol.TryParseRunReady(line, out battle, out y))
		{
			if (battle == RunSession.BattleNumber && y == RunSession.LayerIndex && RunSession.MyPickMade && RunSession.OpponentPickMade && !RunSession.OpponentEventDone)
			{
				if (RunSession.Phase != RunPhase.EventResolve && RunSession.Phase != RunPhase.WaitingNext)
				{
					return RunSession.Phase == RunPhase.AwaitingBattleStart;
				}
				return true;
			}
			return false;
		}
		if (Protocol.TryParseRunContinue(line, out battle))
		{
			if (Net.IsHost && !RunSession.OpponentContinueMade)
			{
				if (RunSession.Phase != RunPhase.PostBattle || battle != RunSession.BattleNumber - 1)
				{
					if (RunSession.Phase == RunPhase.InBattle)
					{
						return battle == RunSession.BattleNumber;
					}
					return false;
				}
				return true;
			}
			return false;
		}
		return false;
	}

	private static Slot ReadSlot(string path)
	{
		return null;
	}

	private static string Snapshot(DeckInfo d)
	{
		return null;
	}

	private static object HubField(object target, string name)
	{
		FieldInfo fieldInfo = AccessTools.Field(target.GetType(), name);
		if (!(fieldInfo == null))
		{
			return fieldInfo.GetValue(target);
		}
		return null;
	}

	private static void SetHubField(object target, string name, object value)
	{
		FieldInfo fieldInfo = AccessTools.Field(target.GetType(), name);
		if (fieldInfo != null)
		{
			fieldInfo.SetValue(target, value);
		}
	}

	private static bool TitleCardPanel()
	{
		if (self == null)
		{
			return false;
		}
		if (hubBuilding || hubCards.Count > 0)
		{
			return false;
		}
		hubBuilding = true;
		self.StartCoroutine(EnterHubSoon());
		return false;
	}

	private static void DetachMainCard()
	{
		Type type = typeof(MpMenu).Assembly.GetType("InscryptionMP.MenuCardEntry");
		hubMainCardField = ((type == null) ? null : AccessTools.Field(type, "_card"));
		if (!(hubMainCardField == null))
		{
			hubSavedMainCard = hubMainCardField.GetValue(null) as UnityEngine.Object;
			hubMainCardField.SetValue(null, null);
		}
	}

	private static void ReattachMainCard()
	{
		if (hubMainCardField != null && hubSavedMainCard != null)
		{
			hubMainCardField.SetValue(null, hubSavedMainCard);
		}
		hubSavedMainCard = null;
		hubMainCardField = null;
	}

	private static void SetHubHeading(MenuController controller)
	{
		if (controller == null || hubCards.Count == 0)
		{
			return;
		}
		try
		{
			object pixelText = HubField(controller, "titleText");
			object pixelText2 = HubField(controller, "titleTextShadow");
			SetPixelText(pixelText, "- 联机 MOD -");
			SetPixelText(pixelText2, "- 联机 MOD -");
		}
		catch (Exception ex)
		{
			if (!hubHeadingErrorLogged && self != null)
			{
				hubHeadingErrorLogged = true;
				self.Logger.LogWarning("[hub] could not set heading: " + ex.Message);
			}
		}
	}

	private static void SetPixelText(object pixelText, string text)
	{
		if (pixelText != null)
		{
			MethodInfo methodInfo = AccessTools.Method(pixelText.GetType(), "SetText", new Type[2]
			{
				typeof(string),
				typeof(bool)
			});
			if (methodInfo != null)
			{
				methodInfo.Invoke(pixelText, new object[2] { text, false });
			}
		}
	}

	private static void HubCursorExited(MenuController __instance)
	{
		if (hubCards.Count > 0)
		{
			SetHubHeading(__instance);
		}
	}

	private static IEnumerator EnterHubSoon()
	{
		yield return null;
		hubBuilding = false;
		try
		{
			BuildHub();
		}
		catch (Exception ex)
		{
			if (self != null)
			{
				self.Logger.LogError("[hub] native hub failed: " + ex);
			}
			ExitHub(null);
			MpMenu mpMenu = UnityEngine.Object.FindObjectOfType<MpMenu>();
			if (mpMenu != null)
			{
				mpMenu._open = false;
			}
		}
	}

	private static void BuildHub()
	{
		hubController = UnityEngine.Object.FindObjectOfType<MenuController>();
		if (hubController == null)
		{
			throw new MissingReferenceException("MenuController");
		}
		if (!(AccessTools.Field(typeof(MenuController), "cards").GetValue(hubController) is List<MenuCard> { Count: >=2 } list))
		{
			throw new MissingMemberException("MenuController.cards");
		}
		MenuCard menuCard = list.FirstOrDefault((MenuCard c) => c != null && c.name != null && c.name.Contains("Multiplayer")) ?? list.FirstOrDefault((MenuCard c) => c != null);
		if (menuCard == null)
		{
			throw new MissingReferenceException("MenuCard template");
		}
		List<float> list2 = new List<float>();
		foreach (MenuCard item in list)
		{
			if (item != null)
			{
				list2.Add(item.transform.localPosition.x);
			}
		}
		list2.Sort();
		float num = float.MaxValue;
		float num2 = 0f;
		if (list2.Count > 0)
		{
			for (int num3 = 1; num3 < list2.Count; num3++)
			{
				float num4 = list2[num3] - list2[num3 - 1];
				if (num4 > 0.05f && num4 < num)
				{
					num = num4;
				}
			}
			num2 = list2.Average();
		}
		if (num == float.MaxValue)
		{
			num = 1.2f;
		}
		Vector3 localPosition = menuCard.transform.localPosition;
		float num5 = num;
		hubCards.Clear();
		for (int num6 = 0; num6 < HubLabels.Length; num6++)
		{
			MenuCard menuCard2 = UnityEngine.Object.Instantiate(menuCard, menuCard.transform.parent);
			if (!(menuCard2 == null))
			{
				menuCard2.name = "RunPvPHub_" + num6;
				SetHubField(menuCard2, "titleSprite", null);
				SetHubField(menuCard2, "lockedTitleSprite", null);
				SetHubField(menuCard2, "titleText", HubLabels[num6]);
				SetHubField(menuCard2, "titleLocId", "");
				SetHubField(menuCard2, "permanentlyLocked", false);
				SetHubField(menuCard2, "lockBeforeStoryEvent", false);
				SetHubField(menuCard2, "lockAfterStoryEvent", false);
				SetHubField(menuCard2, "isAscensionCard", false);
				SetHubField(menuCard2, "menuAction", MenuAction.Options);
				Vector3 vector = new Vector3(num2 + ((float)num6 - (float)(HubLabels.Length - 1) * 0.5f) * num5, localPosition.y, localPosition.z);
				menuCard2.transform.localPosition = vector;
				menuCard2.ReInitPosition(vector);
				menuCard2.gameObject.SetActive(value: true);
				NativeInk.Card(menuCard2, num6);
				try
				{
					menuCard2.SetBorderColor(new Color(0.89f, 0.65f, 0.28f));
				}
				catch
				{
				}
				list.Add(menuCard2);
				hubCards.Add(menuCard2);
			}
		}
		if (hubCards.Count == 0)
		{
			throw new InvalidOperationException("no hub cards were created");
		}
		foreach (MenuCard item2 in list)
		{
			if (item2 != null && !hubCards.Contains(item2))
			{
				item2.gameObject.SetActive(value: false);
			}
		}
		DetachMainCard();
		SetHubHeading(hubController);
		self.Logger.LogInfo("[hub] native 联机 MOD hub open (4 cards)");
	}

	private static bool HubCardSelected(MenuController __instance, MenuCard card)
	{
		if (LobbyUiActive)
		{
			return false;
		}
		if (card == null || !hubCards.Contains(card))
		{
			return true;
		}
		int num = hubCards.IndexOf(card);
		string text = HubLabels[num];
		MpMenu mpMenu = UnityEngine.Object.FindObjectOfType<MpMenu>();
		if (num != 0)
		{
			ExitHub(__instance);
		}
		self.Logger.LogInfo("[hub] native card chosen: " + text);
		if (num <= 1)
		{
			if (num == 0)
			{
				self.Logger.LogInfo("[hub] entering 在线联机 lobby screens");
				SetHubField(__instance, "<DoingCardTransition>k__BackingField", false);
				__instance.ResetToDefaultState();
				OpenOnlineLobby();
				return false;
			}
			if (mpMenu != null)
			{
				mpMenu._page = HubPages[num];
				mpMenu._open = true;
			}
		}
		else if (num == 3)
		{
			self.Logger.LogInfo("[hub] quitting game from native menu");
			Application.Quit();
		}
		return false;
	}

	private static void ExitHub(MenuController controller)
	{
		if (controller == null)
		{
			controller = hubController;
		}
		if (controller != null)
		{
			if (AccessTools.Field(typeof(MenuController), "cards").GetValue(controller) is List<MenuCard> list)
			{
				foreach (MenuCard hubCard in hubCards)
				{
					list.Remove(hubCard);
					if (hubCard != null)
					{
						UnityEngine.Object.Destroy(hubCard.gameObject);
					}
				}
				foreach (MenuCard item in list)
				{
					if (item != null)
					{
						item.gameObject.SetActive(value: true);
					}
				}
			}
			try
			{
				controller.ResetToDefaultState();
			}
			catch
			{
			}
		}
		ReattachMainCard();
		hubCards.Clear();
		hubController = null;
	}

	private static string LobbyPlayerName(string member)
	{
		return RoomMotion.PlayerName(member);
	}

	public static void LobbySay(string text)
	{
		lobbyMessage = text ?? "";
		lobbyMessageUntil = Time.realtimeSinceStartup + 4f;
	}

	private static string LobbyDefaultRoomName()
	{
		string text = LobbyPlayerName("LocalName");
		if (string.IsNullOrEmpty(text) || text.Trim().Length == 0)
		{
			text = "玩家";
		}
		return text + " 的房间";
	}

	private static string LobbyCleanRoomName(string text)
	{
		if (text == null)
		{
			return "";
		}
		text = text.Replace("\r", "").Replace("\n", "").Trim();
		if (text.Length > 28)
		{
			text = text.Substring(0, 28);
		}
		return text;
	}

	public static CSteamID LobbyId()
	{
		try
		{
			if (lobbyIdField == null)
			{
				lobbyIdField = AccessTools.Field(typeof(SteamTransport), "_lobby");
			}
			object obj = ((lobbyIdField == null) ? null : lobbyIdField.GetValue(null));
			if (obj is CSteamID)
			{
				return (CSteamID)obj;
			}
		}
		catch
		{
		}
		return default(CSteamID);
	}

	public static void OpenOnlineLobby()
	{
		Trail.CancelCode();
		MpMenu mpMenu = UnityEngine.Object.FindObjectOfType<MpMenu>();
		if (mpMenu != null)
		{
			mpMenu._open = false;
		}
		lobbyMessage = "";
		lobbyMessageUntil = 0f;
		lobbyScroll = Vector2.zero;
		if (Net.Connected || Net.Running || SteamTransport.Active)
		{
			lobbyStage = LobbyStage.Room;
			if (string.IsNullOrEmpty(lobbyRoomName))
			{
				lobbyRoomName = LobbyDefaultRoomName();
			}
		}
		else
		{
			lobbyStage = LobbyStage.List;
			if (SteamTransport.Available && !SteamTransport.BusySearching)
			{
				SteamTransport.RefreshLobbies();
			}
		}
		LobbyHideTitleCards();
	}

	private static void CloseOnlineLobby(bool refreshList = false)
	{
		Trail.CancelCode();
		try
		{
			if (Net.Running || Net.Connected || SteamTransport.Active)
			{
				Net.Shutdown();
			}
		}
		catch (Exception ex)
		{
			if (self != null)
			{
				self.Logger.LogWarning("[lobby] shutdown: " + ex.Message);
			}
		}
		lobbyRoomName = "";
		lobbyStage = (refreshList ? LobbyStage.List : LobbyStage.Off);
		lobbyMessage = "";
		lobbyFocusName = false;
		if (!refreshList)
		{
			LobbyRestoreTitleCards();
			GUI.FocusControl(null);
		}
		else if (SteamTransport.Available && !SteamTransport.BusySearching)
		{
			SteamTransport.RefreshLobbies();
		}
	}

	private static void LobbyHideTitleCards()
	{
		try
		{
			if (lobbyHiddenTitleCards.Count > 0)
			{
				return;
			}
			MenuController menuController = UnityEngine.Object.FindObjectOfType<MenuController>();
			if (menuController == null || !(AccessTools.Field(typeof(MenuController), "cards").GetValue(menuController) is List<MenuCard> list))
			{
				return;
			}
			foreach (MenuCard item in list)
			{
				if (item != null && item.Enabled)
				{
					item.SetEnabled(enabled: false);
					lobbyHiddenTitleCards.Add(item);
				}
			}
			LobbyShowNativeTitle(menuController, show: false);
		}
		catch
		{
		}
	}

	private static void LobbyShowNativeTitle(MenuController c, bool show)
	{
		if (c == null)
		{
			return;
		}
		try
		{
			string[] array = new string[2] { "titleText", "titleTextShadow" };
			foreach (string text in array)
			{
				object obj = AccessTools.Field(typeof(MenuController), text)?.GetValue(c);
				if (obj != null)
				{
					MethodInfo methodInfo = AccessTools.Method(obj.GetType(), "SetShown", new Type[1] { typeof(bool) });
					if (methodInfo != null)
					{
						methodInfo.Invoke(obj, new object[1] { show });
					}
				}
			}
		}
		catch
		{
		}
	}

	private static void LobbyRestoreTitleCards()
	{
		if (lobbyHiddenTitleCards.Count == 0)
		{
			return;
		}
		MenuController menuController = UnityEngine.Object.FindObjectOfType<MenuController>();
		foreach (MenuCard lobbyHiddenTitleCard in lobbyHiddenTitleCards)
		{
			if (lobbyHiddenTitleCard != null)
			{
				lobbyHiddenTitleCard.SetEnabled(enabled: true);
			}
		}
		lobbyHiddenTitleCards.Clear();
		if (menuController != null)
		{
			try
			{
			}
			catch
			{
			}
		}
		LobbyShowNativeTitle(menuController, show: true);
		SetHubHeading(menuController);
	}

	private static void BeginCreateRoom()
	{
		string value = LobbyCleanRoomName(lobbyDraft);
		if (string.IsNullOrEmpty(value))
		{
			value = LobbyDefaultRoomName();
		}
		lobbyRoomName = value;
		lobbyDraft = value;
		if (!SteamTransport.Available)
		{
			LobbySay("Steam 未初始化，无法创建房间。");
			return;
		}
		lobbyStage = LobbyStage.Room;
		lobbyMessage = "正在创建房间…";
		lobbyMessageUntil = Time.realtimeSinceStartup + 4f;
		SteamTransport.HostLobby();
	}

	public static void LobbyJoin(KeyValuePair<CSteamID, string> entry)
	{
		lobbyRoomName = LobbyNameOf(entry);
		lobbyMessage = "正在加入房间…";
		lobbyMessageUntil = Time.realtimeSinceStartup + 4f;
		lobbyStage = LobbyStage.Room;
		SteamTransport.JoinLobby(entry.Key);
	}

	public static string LobbyNameOf(KeyValuePair<CSteamID, string> entry)
	{
		try
		{
			string lobbyData = SteamMatchmaking.GetLobbyData(entry.Key, "room_name");
			if (!string.IsNullOrEmpty(lobbyData))
			{
				return lobbyData;
			}
			lobbyData = SteamMatchmaking.GetLobbyData(entry.Key, "host_name");
			if (!string.IsNullOrEmpty(lobbyData))
			{
				return lobbyData + " 的房间";
			}
			return entry.Value;
		}
		catch
		{
			return entry.Value;
		}
	}

	private static int LobbyCountOf(CSteamID id)
	{
		try
		{
			return SteamMatchmaking.GetNumLobbyMembers(id);
		}
		catch
		{
			return 0;
		}
	}

	private static string LobbyStateOf(CSteamID id)
	{
		try
		{
			if (SteamMatchmaking.GetLobbyData(id, "state") == "对局中")
			{
				return "对局中";
			}
			return "准备中";
		}
		catch
		{
			return "准备中";
		}
	}

	public static bool LobbyJoinable(KeyValuePair<CSteamID, string> entry)
	{
		if (LobbyCountOf(entry.Key) >= 2)
		{
			return false;
		}
		if (LobbyStateOf(entry.Key) == "对局中")
		{
			return false;
		}
		return true;
	}

	private static void LobbyRandomJoin()
	{
		List<KeyValuePair<CSteamID, string>> list = new List<KeyValuePair<CSteamID, string>>(SteamTransport.Lobbies);
		List<KeyValuePair<CSteamID, string>> list2 = list.FindAll(LobbyJoinable);
		if (list2.Count == 0)
		{
			LobbySay((list.Count == 0) ? "暂无可加入的房间。" : "房间都在对局中或已满。");
			return;
		}
		int index = UnityEngine.Random.Range(0, list2.Count);
		LobbyJoin(list2[index]);
	}

	private static string LobbyHostName(bool connected, bool localHost)
	{
		if (connected && !localHost)
		{
			string value = LobbyPlayerName("PeerName");
			if (!string.IsNullOrEmpty(value))
			{
				return value;
			}
		}
		string value2 = LobbyPlayerName("LocalName");
		if (localHost)
		{
			if (!string.IsNullOrEmpty(value2))
			{
				return value2;
			}
			return "你";
		}
		if (!connected)
		{
			return "房主";
		}
		return "房主";
	}

	private static string LobbyGuestName(bool connected, bool localHost)
	{
		if (connected && localHost)
		{
			string value = LobbyPlayerName("PeerName");
			if (!string.IsNullOrEmpty(value))
			{
				return value;
			}
		}
		if (!localHost)
		{
			string value2 = LobbyPlayerName("LocalName");
			if (!string.IsNullOrEmpty(value2))
			{
				return value2;
			}
			return "你";
		}
		if (!connected)
		{
			return "等待对手加入…";
		}
		return "对手";
	}

	private void LobbyMetadataTick()
	{
		try
		{
			if (!SteamTransport.Available)
			{
				return;
			}
			CSteamID steamIDLobby = LobbyId();
			if (steamIDLobby.m_SteamID == 0L)
			{
				return;
			}
			if (SteamTransport.Active && SteamTransport.IsHost)
			{
				if (!(Time.unscaledTime < lobbyMetaAt))
				{
					lobbyMetaAt = Time.unscaledTime + 0.7f;
					if (string.IsNullOrEmpty(lobbyRoomName))
					{
						lobbyRoomName = LobbyDefaultRoomName();
					}
					SteamMatchmaking.SetLobbyData(steamIDLobby, "room_name", lobbyRoomName);
					string pchValue = ((VersusMode.InMatch || VersusMode.PendingStart || RunSession.Active) ? "对局中" : "准备中");
					SteamMatchmaking.SetLobbyData(steamIDLobby, "state", pchValue);
				}
			}
			else if (SteamTransport.Active)
			{
				string lobbyData = SteamMatchmaking.GetLobbyData(steamIDLobby, "room_name");
				if (!string.IsNullOrEmpty(lobbyData))
				{
					lobbyRoomName = lobbyData;
				}
			}
		}
		catch
		{
		}
	}

	private void Update()
	{
		if (RoomMotion.RefreshMetadata())
		{
			LobbyMetadataTick();
		}
		if (lobbyStage == LobbyStage.Off)
		{
			return;
		}
		if (Busy || VersusMode.InMatch || VersusMode.PendingStart || RunSession.Active)
		{
			lobbyStage = LobbyStage.Off;
			lobbyFocusName = false;
			LobbyRestoreTitleCards();
			ExitHub(null);
		}
		else if (lobbyStage == LobbyStage.List && SteamTransport.Available && Time.unscaledTime >= lobbyAutoAt)
		{
			lobbyAutoAt = Time.unscaledTime + 1.5f;
			if (!SteamTransport.BusySearching)
			{
				SteamTransport.AutoRefresh();
			}
		}
	}

	private static void LobbyFill(Rect r, Color c)
	{
		Color color = GUI.color;
		GUI.color = c;
		GUI.DrawTexture(r, Texture2D.whiteTexture);
		GUI.color = color;
	}

	private static void LobbyFrame(Rect r, Color c, float t)
	{
		LobbyFill(new Rect(r.x, r.y, r.width, t), c);
		LobbyFill(new Rect(r.x, r.yMax - t, r.width, t), c);
		LobbyFill(new Rect(r.x, r.y, t, r.height), c);
		LobbyFill(new Rect(r.xMax - t, r.y, t, r.height), c);
	}

	private static void LobbyDrawBackdrop()
	{
		LobbyFill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.018f, 0.035f, 0.045f, 0.32f));
	}

	private static void LobbyPaperPanel(Rect r, float s)
	{
		GUI.Box(r, GUIContent.none, lbPaperPanel);
	}

	private static void LobbyKayceePanel(Rect r, float s)
	{
		GUI.DrawTexture(r, lobbyWoodTex, ScaleMode.StretchToFill, alphaBlend: true);
		LobbyFrame(r, new Color(0.63f, 0.47f, 0.24f, 0.95f), Mathf.Max(2f, 1.5f * s));
		LobbyFrame(new Rect(r.x + 4f * s, r.y + 4f * s, r.width - 8f * s, r.height - 8f * s), new Color(0.88f, 0.72f, 0.42f, 0.22f), Mathf.Max(1f, s));
		float num = 5f * s;
		Color color = GUI.color;
		GUI.color = new Color(0.93f, 0.82f, 0.58f, 0.95f);
		GUI.DrawTexture(new Rect(r.x, r.y, num, num), Texture2D.whiteTexture);
		GUI.DrawTexture(new Rect(r.xMax - num, r.y, num, num), Texture2D.whiteTexture);
		GUI.DrawTexture(new Rect(r.x, r.yMax - num, num, num), Texture2D.whiteTexture);
		GUI.DrawTexture(new Rect(r.xMax - num, r.yMax - num, num, num), Texture2D.whiteTexture);
		GUI.color = color;
	}

	private static float LobbyHash01(int x, int y, int seed)
	{
		int num = x * 374761393 + y * 668265263 + seed * 1274126177;
		int num2 = (num ^ (num >>> 13)) * 1274126177;
		return (float)(uint)((num2 ^ (num2 >>> 16)) & 0xFFFF) / 65535f;
	}

	private static Texture2D LobbyMakeSurface(int w, int h, Func<int, int, Color> pixel)
	{
		Texture2D texture2D = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false);
		Color[] array = new Color[w * h];
		for (int i = 0; i < h; i++)
		{
			for (int j = 0; j < w; j++)
			{
				array[i * w + j] = pixel(j, i);
			}
		}
		texture2D.SetPixels(array);
		texture2D.Apply();
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.filterMode = FilterMode.Bilinear;
		texture2D.hideFlags = HideFlags.HideAndDontSave;
		return texture2D;
	}

	private static Texture2D LobbyMakeWood()
	{
		return LobbyMakeSurface(128, 192, delegate(int x, int y)
		{
			float num = Mathf.Sin((float)x * 0.31f + Mathf.Sin((float)y * 0.043f) * 2.2f + Mathf.Sin((float)y * 0.011f) * 1.8f);
			float num2 = LobbyHash01(x, y, 31) - 0.5f;
			float num3 = 0.93f + num * 0.045f + num2 * 0.035f;
			int num4 = Mathf.Min(Mathf.Min(x, 127 - x), Mathf.Min(y, 191 - y));
			num3 *= Mathf.Lerp(0.68f, 1f, Mathf.Clamp01((float)num4 / 5f));
			return new Color(0.098f * num3, 0.073f * num3, 0.052f * num3, 1f);
		});
	}

	private static Texture2D LobbyMakeParchment(Color baseColor, int seed)
	{
		return LobbyMakeSurface(128, 128, delegate(int x, int y)
		{
			float num = LobbyHash01(x, y, seed) - 0.5f;
			float num2 = 0.955f + num * 0.045f + Mathf.Sin((float)x * 0.12f + (float)y * 0.045f) * 0.015f;
			Color color = baseColor * num2;
			int num3 = Mathf.Min(Mathf.Min(x, 127 - x), Mathf.Min(y, 127 - y));
			if (num3 <= 1)
			{
				color = Color.Lerp(baseColor, LobbyInk, 0.72f);
			}
			else
			{
				switch (num3)
				{
				case 2:
					color = Color.Lerp(baseColor, LobbyInk, 0.42f);
					break;
				case 3:
					color = Color.Lerp(baseColor, LobbyPaperLight, 0.2f);
					break;
				}
			}
			color.a = 1f;
			return color;
		});
	}

	private static Texture2D LobbyMakeBevel(Color top, Color bottom, Color edge, int seed)
	{
		return LobbyMakeSurface(64, 64, delegate(int x, int y)
		{
			float t = (float)y / 63f;
			Color a = Color.Lerp(bottom, top, t);
			a *= 0.965f + (LobbyHash01(x, y, seed) - 0.5f) * 0.075f;
			int num = Mathf.Min(Mathf.Min(x, 63 - x), Mathf.Min(y, 63 - y));
			if (num < 1)
			{
				a = edge;
			}
			else
			{
				switch (num)
				{
				case 1:
					a = Color.Lerp(a, edge, 0.55f);
					break;
				case 2:
					if (y >= 61)
					{
						a = Color.Lerp(a, Color.white, 0.22f);
					}
					break;
				}
			}
			a.a = 1f;
			return a;
		});
	}

	private static void LobbySkinButton(GUIStyle style, Texture2D normal, Texture2D hover, Texture2D active, int border)
	{
		if (style != null)
		{
			style.border = new RectOffset(border, border, border, border);
			style.normal.background = normal;
			style.hover.background = hover;
			style.active.background = active;
			style.focused.background = hover;
		}
	}

	private static Font LobbyPickDisplayFont(Font fallback)
	{
		return NativeInk.Heading();
	}

	private static void LobbyEnsureFonts()
	{
		if (!lobbyFontsResolved)
		{
			lobbyFontsResolved = true;
			if (font == null)
			{
				font = NativeInk.Body();
			}
			lobbyBodyFont = font;
			lobbyDisplayFont = LobbyPickDisplayFont(font);
		}
	}

	private static void EnsureLobbyStyles(float s)
	{
		if (lbTitle == null || !(Math.Abs(lobbyStyleScale - s) < 0.001f))
		{
			LobbyEnsureFonts();
			if (lobbyWoodTex == null)
			{
				lobbyWoodTex = LobbyMakeWood();
				lobbyPaperTex = LobbyMakeParchment(LobbyPaper, 201);
				lobbyBtnNormTex = LobbyMakeBevel(new Color(0.83f, 0.755f, 0.6f), new Color(0.67f, 0.585f, 0.435f), new Color(0.27f, 0.19f, 0.115f), 151);
				lobbyBtnHoverTex = LobbyMakeBevel(new Color(0.93f, 0.865f, 0.72f), new Color(0.765f, 0.68f, 0.52f), new Color(0.3f, 0.215f, 0.125f), 152);
				lobbyBtnActiveTex = LobbyMakeBevel(new Color(0.75f, 0.67f, 0.51f), new Color(0.58f, 0.49f, 0.35f), new Color(0.24f, 0.16f, 0.09f), 153);
				lobbyPrimaryNormTex = LobbyMakeBevel(new Color(0.95f, 0.79f, 0.44f), new Color(0.7f, 0.51f, 0.24f), new Color(0.25f, 0.16f, 0.07f), 101);
				lobbyPrimaryHoverTex = LobbyMakeBevel(new Color(1f, 0.88f, 0.58f), new Color(0.82f, 0.65f, 0.35f), new Color(0.27f, 0.18f, 0.08f), 102);
				lobbyPrimaryActiveTex = LobbyMakeBevel(new Color(0.82f, 0.64f, 0.34f), new Color(0.58f, 0.41f, 0.2f), new Color(0.22f, 0.14f, 0.06f), 103);
				lobbyDarkNormTex = LobbyMakeBevel(new Color(0.3f, 0.23f, 0.16f), new Color(0.145f, 0.105f, 0.075f), new Color(0.04f, 0.03f, 0.02f), 111);
				lobbyDarkHoverTex = LobbyMakeBevel(new Color(0.38f, 0.3f, 0.22f), new Color(0.2f, 0.15f, 0.11f), new Color(0.05f, 0.035f, 0.025f), 112);
				lobbyDarkActiveTex = LobbyMakeBevel(new Color(0.23f, 0.18f, 0.13f), new Color(0.11f, 0.085f, 0.06f), new Color(0.03f, 0.025f, 0.018f), 113);
				lobbyWaxNormTex = LobbyMakeBevel(new Color(0.67f, 0.26f, 0.18f), new Color(0.36f, 0.105f, 0.075f), new Color(0.17f, 0.045f, 0.028f), 141);
				lobbyWaxHoverTex = LobbyMakeBevel(new Color(0.77f, 0.33f, 0.23f), new Color(0.45f, 0.15f, 0.1f), new Color(0.19f, 0.055f, 0.035f), 142);
				lobbyWaxActiveTex = LobbyMakeBevel(new Color(0.52f, 0.2f, 0.14f), new Color(0.28f, 0.085f, 0.06f), new Color(0.14f, 0.035f, 0.022f), 143);
			}
			lobbyStyleScale = s;
			lbTitle = mk(42, TextAnchor.MiddleCenter, LobbyGold);
			lbTitle.font = lobbyDisplayFont;
			lbTitle.fontStyle = FontStyle.Bold;
			lbHeading = mk(28, TextAnchor.MiddleLeft, LobbyGold);
			lbHeading.font = lobbyDisplayFont;
			lbText = mk(23, TextAnchor.MiddleCenter, LobbyInk);
			lbTextLeft = mk(23, TextAnchor.MiddleLeft, LobbyInk);
			lbSmall = mk(18, TextAnchor.MiddleCenter, LobbyInkDim);
			lbSmallLeft = mk(19, TextAnchor.MiddleLeft, LobbyInkDim);
			lbCenterDim = mk(22, TextAnchor.MiddleCenter, LobbyInkDim);
			lbRed = mk(22, TextAnchor.MiddleCenter, LobbyRed);
			lbGreen = mk(22, TextAnchor.MiddleCenter, LobbyGreen);
			GUIStyle gUIStyle = lbRed;
			FontStyle fontStyle = (lbGreen.fontStyle = FontStyle.Bold);
			gUIStyle.fontStyle = fontStyle;
			lbRedCenter = lbRed;
			lbGreenCenter = lbGreen;
			lbGoldCenter = mk(23, TextAnchor.MiddleCenter, LobbyInk);
			lbGoldCenter.fontStyle = FontStyle.Bold;
			lbAmberCenter = mk(21, TextAnchor.MiddleCenter, LobbyAmber);
			lbSmallGold = mk(18, TextAnchor.MiddleCenter, new Color(0.78f, 0.72f, 0.57f, 1f));
			lbInvisible = NativeInk.Blank();
			GUIStyle gUIStyle2 = NativeInk.Blank();
			gUIStyle2.border = new RectOffset(Mathf.RoundToInt(18f * s), Mathf.RoundToInt(18f * s), Mathf.RoundToInt(18f * s), Mathf.RoundToInt(18f * s));
			lbPaperPanel = gUIStyle2;
			lbPaperPanel.normal.background = lobbyPaperTex;
			GUIStyle gUIStyle3 = NativeInk.Copy(GUI.skin.button);
			gUIStyle3.font = lobbyDisplayFont;
			gUIStyle3.fontSize = Mathf.Max(12, Mathf.RoundToInt(23f * s));
			gUIStyle3.fontStyle = FontStyle.Bold;
			gUIStyle3.alignment = TextAnchor.MiddleCenter;
			gUIStyle3.wordWrap = false;
			gUIStyle3.padding = new RectOffset((int)(10f * s), (int)(10f * s), (int)(4f * s), (int)(6f * s));
			gUIStyle3.margin = new RectOffset(0, 0, 0, 0);
			lbButton = gUIStyle3;
			LobbySkinButton(lbButton, lobbyBtnNormTex, lobbyBtnHoverTex, lobbyBtnActiveTex, Mathf.RoundToInt(17f * s));
			lbButton.normal.textColor = LobbyInk;
			lbButton.hover.textColor = LobbyInk;
			lbButton.active.textColor = LobbyInk;
			lbButton.focused.textColor = LobbyInk;
			lbPrimaryButton = NativeInk.Copy(lbButton);
			LobbySkinButton(lbPrimaryButton, lobbyPrimaryNormTex, lobbyPrimaryHoverTex, lobbyPrimaryActiveTex, Mathf.RoundToInt(17f * s));
			lbPrimaryButton.normal.textColor = new Color(0.1f, 0.07f, 0.035f);
			lbPrimaryButton.hover.textColor = new Color(0.07f, 0.05f, 0.025f);
			lbPrimaryButton.active.textColor = new Color(0.07f, 0.05f, 0.025f);
			lbPrimaryButton.focused.textColor = new Color(0.07f, 0.05f, 0.025f);
			lbDarkButton = NativeInk.Copy(lbButton);
			LobbySkinButton(lbDarkButton, lobbyDarkNormTex, lobbyDarkHoverTex, lobbyDarkActiveTex, Mathf.RoundToInt(17f * s));
			lbDarkButton.normal.textColor = new Color(0.956f, 0.9f, 0.77f, 1f);
			lbDarkButton.hover.textColor = Color.white;
			lbDarkButton.active.textColor = new Color(1f, 0.86f, 0.55f, 1f);
			lbDarkButton.focused.textColor = Color.white;
			lbWaxButton = NativeInk.Copy(lbButton);
			LobbySkinButton(lbWaxButton, lobbyWaxNormTex, lobbyWaxHoverTex, lobbyWaxActiveTex, Mathf.RoundToInt(17f * s));
			lbWaxButton.normal.textColor = new Color(0.956f, 0.9f, 0.77f, 1f);
			lbWaxButton.hover.textColor = Color.white;
			lbWaxButton.active.textColor = new Color(1f, 0.92f, 0.72f, 1f);
			lbWaxButton.focused.textColor = Color.white;
			GUIStyle gUIStyle4 = NativeInk.Copy(GUI.skin.textField);
			gUIStyle4.alignment = TextAnchor.MiddleLeft;
			gUIStyle4.font = lobbyDisplayFont;
			gUIStyle4.fontSize = Mathf.Max(12, Mathf.RoundToInt(24f * s));
			gUIStyle4.border = new RectOffset(Mathf.RoundToInt(16f * s), Mathf.RoundToInt(16f * s), Mathf.RoundToInt(16f * s), Mathf.RoundToInt(16f * s));
			gUIStyle4.padding = new RectOffset((int)(20f * s), (int)(16f * s), (int)(10f * s), (int)(12f * s));
			lbField = gUIStyle4;
			lbField.normal.background = lobbyPaperTex;
			lbField.focused.background = lobbyPaperTex;
			lbField.hover.background = lobbyPaperTex;
			lbField.active.background = lobbyPaperTex;
			lbField.normal.textColor = LobbyInk;
			lbField.focused.textColor = LobbyInk;
			lbField.hover.textColor = LobbyInk;
		}
		GUIStyle mk(int size, TextAnchor align, Color color)
		{
			GUIStyle gUIStyle5 = NativeInk.Copy(GUI.skin.label);
			gUIStyle5.alignment = align;
			gUIStyle5.font = lobbyBodyFont;
			gUIStyle5.fontSize = Mathf.Max(10, Mathf.RoundToInt((float)size * s));
			gUIStyle5.wordWrap = false;
			gUIStyle5.richText = false;
			gUIStyle5.normal.textColor = color;
			return gUIStyle5;
		}
	}

	public static bool LobbyButton(Rect r, string text, bool primary, bool enabled = true)
	{
		bool flag = GUI.enabled;
		GUI.enabled = enabled;
		bool num = NativeInk.Action(r, text, primary ? lbPrimaryButton : lbButton);
		GUI.enabled = flag;
		return num && enabled;
	}

	private static bool LobbyDarkButton(Rect r, string text, bool enabled = true)
	{
		bool flag = GUI.enabled;
		GUI.enabled = enabled;
		bool num = NativeInk.Action(r, text, lbDarkButton);
		GUI.enabled = flag;
		return num && enabled;
	}

	public static bool LobbyWaxButton(Rect r, string text, bool enabled = true)
	{
		bool flag = GUI.enabled;
		GUI.enabled = enabled;
		bool num = NativeInk.Action(r, text, lbWaxButton);
		GUI.enabled = flag;
		return num && enabled;
	}

	private static bool LobbyStatusCell(Rect r, string text, bool ready, bool clickable)
	{
		NativeInk.NoFill(r, ready ? new Color(0.72f, 0.78f, 0.58f, 0.92f) : new Color(0.83f, 0.63f, 0.5f, 0.92f));
		NativeInk.NoFrame(r, ready ? new Color(0.11f, 0.32f, 0.13f, 0.9f) : new Color(0.5f, 0.13f, 0.09f, 0.9f), 1.3f);
		bool flag = GUI.enabled;
		GUI.enabled = clickable;
		bool num = clickable && GUI.Button(r, GUIContent.none, lbInvisible);
		GUI.enabled = flag;
		NativeInk.Label(r, text, ready ? lbGreen : lbRed);
		return num;
	}

	private static bool DrawLobbyUi()
	{
		if (Trail.BackFromCode())
		{
			return true;
		}
		if (lobbyStage == LobbyStage.Off)
		{
			return false;
		}
		if (NativeDeckBuilder.IsOpen || NativeDeckBuilder.PendingOpen)
		{
			return true;
		}
		float num = Mathf.Min((float)Screen.height / 1050f, (float)Screen.width / 1680f);
		float vw = (float)Screen.width / num;
		EnsureLobbyStyles(num);
		if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
		{
			Event.current.Use();
			if (lobbyStage == LobbyStage.List)
			{
				CloseOnlineLobby();
			}
			else if (lobbyStage == LobbyStage.Create)
			{
				lobbyStage = LobbyStage.List;
				lobbyFocusName = false;
			}
			else if (lobbyStage == LobbyStage.Rules)
			{
				lobbyStage = LobbyStage.Room;
			}
			else
			{
				CloseOnlineLobby();
			}
			return true;
		}
		NativeInk.Backdrop();
		NativeInk.Group(new Rect(((float)Screen.width - num * 1600f) * 0.5f, ((float)Screen.height - num * 1000f) * 0.5f, num * 1600f, num * 1000f), (int)lobbyStage);
		if (lobbyStage == LobbyStage.List)
		{
			DrawLobbyList(num, vw);
		}
		else if (lobbyStage == LobbyStage.Create)
		{
			DrawLobbyCreate(num, vw);
		}
		else if (lobbyStage == LobbyStage.Room)
		{
			DrawLobbyRoom(num, vw);
		}
		else if (lobbyStage == LobbyStage.Rules)
		{
			DrawLobbyRules(num, vw);
		}
		GUI.EndGroup();
		if (Event.current.type == EventType.Repaint)
		{
		}
		return true;
	}

	private static Rect LSR(float x, float y, float w, float h, float s)
	{
		return new Rect(x * s, y * s, w * s, h * s);
	}

	private static void DrawLobbyList(float s, float vw)
	{
		if (Trail.CodePage(s))
		{
			return;
		}
		float num = 120f;
		float num2 = 70f;
		float num3 = 1360f;
		float num4 = 860f;
		NativeInk.Begin(LSR(num, num2, num3, num4, s), s);
		NativeInk.Skip(LSR(num + 20f, num2 + 108f, num3 - 40f, num4 - 114f, s), s);
		if (LobbyDarkButton(LSR(num + 24f, num2 + 20f, 156f, 52f, s), "← 返回"))
		{
			CloseOnlineLobby();
			return;
		}
		NativeInk.Title(LSR(num, num2 + 22f, num3, 64f, s), "在线联机", lbTitle);
		NativeInk.Line(LSR(num + 34f, num2 + 102f, num3 - 68f, 1.5f, s), new Color(0.72f, 0.58f, 0.32f, 0.75f));
		float x = num + 52f;
		float w = 740f;
		float x2 = num + 840f;
		float w2 = 150f;
		float x3 = num + 1010f;
		float w3 = 250f;
		NativeInk.Label(LSR(x, num2 + 118f, w, 34f, s), "房间名称", lbSmallLeft);
		NativeInk.Label(LSR(x2, num2 + 118f, w2, 34f, s), "人数", lbSmall);
		NativeInk.Label(LSR(x3, num2 + 118f, w3, 34f, s), "状态", lbSmall);
		NativeInk.Line(LSR(num + 34f, num2 + 154f, num3 - 68f, 1f, s), LobbyLine);
		bool available = SteamTransport.Available;
		List<KeyValuePair<CSteamID, string>> list = (available ? new List<KeyValuePair<CSteamID, string>>(SteamTransport.Lobbies) : new List<KeyValuePair<CSteamID, string>>());
		Rect rect = LSR(num + 28f, num2 + 166f, num3 - 56f, 560f, s);
		float num5 = 58f;
		lobbyScroll = RoomMotion.ListScroll(content: LSR(0f, 0f, num3 - 72f, Math.Max(560f, (float)list.Count * num5 + 6f), s), rect: rect, p: lobbyScroll);
		for (int i = 0; i < list.Count; i++)
		{
			if (RoomMotion.Visible(i, num5, s))
			{
				KeyValuePair<CSteamID, string> entry = list[i];
				string label = LobbyNameOf(entry);
				int value = LobbyCountOf(entry.Key);
				string text = LobbyStateOf(entry.Key);
				bool flag = LobbyJoinable(entry);
				Rect rect2 = LSR(0f, (float)i * num5, num3 - 76f, num5 - 7f, s);
				if ((i & 1) == 0)
				{
					NativeInk.Line(rect2, new Color(0.17f, 0.115f, 0.07f, 0.055f));
				}
				bool num6 = GUI.enabled;
				GUI.enabled = flag;
				bool flag2 = GUI.Button(rect2, GUIContent.none, lbInvisible);
				GUI.enabled = num6;
				NativeInk.Label(LSR(16f, (float)i * num5 + 8f, 700f, num5 - 18f, s), label, lbTextLeft);
				NativeInk.Label(LSR(812f, (float)i * num5 + 8f, 150f, num5 - 18f, s), Mathf.Clamp(value, 0, 2) + "/2", lbText);
				NativeInk.Label(LSR(982f, (float)i * num5 + 8f, 250f, num5 - 18f, s), text, (text == "对局中") ? lbAmberCenter : lbGreen);
				if (flag2)
				{
					lobbyScroll = Vector2.zero;
					LobbyJoin(entry);
					GUI.EndScrollView();
					return;
				}
			}
		}
		if (list.Count == 0)
		{
			NativeInk.Empty(LSR(80f, 140f, num3 - 160f, 60f, s), (!available) ? "Steam 未初始化，无法查找房间。" : (SteamTransport.BusySearching ? "正在查找房间…" : "暂无可加入的房间，点下方“创建房间”开一桌。"), lbCenterDim);
		}
		GUI.EndScrollView();
		string text2 = ((Time.realtimeSinceStartup < lobbyMessageUntil && lobbyMessage.Length > 0) ? lobbyMessage : (available ? SteamTransport.Status : ""));
		NativeInk.Status(LSR(num + 46f, num2 + 748f, num3 - 92f, 32f, s), text2 ?? "", lbSmallLeft);
		float num7 = num2 + 786f;
		if (LobbyButton(LSR(num + 46f, num7, 230f, 54f, s), "创建房间", primary: true, available))
		{
			OpenCreateStage();
			return;
		}
		if (LobbyButton(LSR(num + 294f, num7 + 5f, 118f, 44f, s), "刷新", primary: false, available) && SteamTransport.Available)
		{
			SteamTransport.RefreshLobbies();
		}
		if (LobbyButton(LSR(num + 950f, num7, 190f, 54f, s), "随机加入", primary: false, available && list.Exists(LobbyJoinable)))
		{
			LobbyRandomJoin();
		}
		if (LobbyButton(LSR(num + 1152f, num7, 180f, 54f, s), "房间码", primary: true, available))
		{
			Trail.ShowCode();
		}
	}

	private static void OpenCreateStage()
	{
		lobbyDraft = LobbyDefaultRoomName();
		lobbyStage = LobbyStage.Create;
		lobbyFocusName = true;
	}

	private static void DrawLobbyCreate(float s, float vw)
	{
		float num = 320f;
		float num2 = 300f;
		float num3 = 960f;
		float num4 = 400f;
		NativeInk.Begin(LSR(num, num2, num3, num4, s), s);
		NativeInk.Skip(LSR(num + 20f, num2 + 106f, num3 - 40f, num4 - 122f, s), s);
		if (LobbyDarkButton(LSR(num + 24f, num2 + 20f, 156f, 52f, s), "← 返回"))
		{
			lobbyStage = LobbyStage.List;
			lobbyFocusName = false;
			GUI.FocusControl(null);
			return;
		}
		NativeInk.Title(LSR(num, num2 + 24f, num3, 66f, s), "创建房间", lbTitle);
		NativeInk.Line(LSR(num + 30f, num2 + 102f, num3 - 60f, 1.5f, s), new Color(0.72f, 0.58f, 0.32f, 0.75f));
		NativeInk.Label(LSR(num + 60f, num2 + 150f, 160f, 50f, s), "房间名称：", lbTextLeft);
		GUI.SetNextControlName("RunPvPRoomName");
		lobbyDraft = NativeInk.Field(LSR(num + 230f, num2 + 146f, num3 - 290f, 56f, s), lobbyDraft, 28, lbField);
		if (lobbyFocusName)
		{
			GUI.FocusControl("RunPvPRoomName");
			lobbyFocusName = false;
		}
		if (Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter) && GUI.GetNameOfFocusedControl() == "RunPvPRoomName" && SteamTransport.Available)
		{
			BeginCreateRoom();
			return;
		}
		bool available = SteamTransport.Available;
		if (!available)
		{
			NativeInk.Label(LSR(num + 60f, num2 + 224f, num3 - 120f, 36f, s), "Steam 未初始化，无法创建房间。", lbRed);
		}
		if (LobbyButton(LSR(num + num3 - 280f, num2 + num4 - 86f, 200f, 56f, s), "创建", primary: true, available))
		{
			BeginCreateRoom();
		}
		else
		{
			NativeInk.Label(LSR(num + 60f, num2 + num4 - 76f, 500f, 40f, s), "创建后，点房间码即可复制", lbSmallLeft);
		}
	}

	private static void DrawLobbyRoom(float s, float vw)
	{
		float num = 150f;
		float num2 = 69f;
		float num3 = 1300f;
		float num4 = 862f;
		NativeInk.Begin(NativeInk.RoomRect(num, num2, num3, num4, s), s);
		NativeInk.Skip(NativeInk.RoomRect(num + 20f, num2 + 102f, num3 - 40f, num4 - 126f, s), s);
		if (LobbyDarkButton(NativeInk.RoomRect(num + 24f, num2 + 20f, 156f, 52f, s), "← 返回"))
		{
			CloseOnlineLobby(refreshList: true);
			return;
		}
		string text = (string.IsNullOrEmpty(lobbyRoomName) ? "房间" : lobbyRoomName);
		if (text.Length > 11)
		{
			text = text.Substring(0, 11) + "…";
		}
		Trail.RoomTag(NativeInk.RoomRect(num + 190f, num2 + 12f, num3 - 380f, 64f, s), text, lbTitle);
		NativeInk.Line(NativeInk.RoomRect(num + 34f, num2 + 92f, num3 - 68f, 1.5f, s), new Color(0.72f, 0.58f, 0.32f, 0.75f));
		bool isHost = Net.IsHost;
		bool lobbyConnected = LobbyConnected;
		bool flag = lobbyConnected && (isHost ? Lobby.MyReady : Lobby.PeerReady);
		bool flag2 = lobbyConnected && (isHost ? Lobby.PeerReady : Lobby.MyReady);
		string label = LobbyHostName(lobbyConnected, isHost);
		string label2 = LobbyGuestName(lobbyConnected, isHost);
		float x = num + 150f;
		float x2 = num + 880f;
		float w = 650f;
		float w2 = 250f;
		NativeInk.Label(NativeInk.RoomRect(x, num2 + 112f, w, 34f, s), "成员", lbSmallLeft);
		NativeInk.Label(NativeInk.RoomRect(x2, num2 + 112f, w2, 34f, s), "状态", lbSmall);
		NativeInk.Line(NativeInk.RoomRect(num + 34f, num2 + 150f, num3 - 68f, 1f, s), LobbyLine);
		float num5 = num2 + 168f;
		float num6 = num2 + 232f;
		NativeInk.Label(NativeInk.RoomRect(x, num5, w, 44f, s), label, lbTextLeft);
		NativeInk.Label(NativeInk.RoomRect(x, num6, w, 44f, s), label2, lbTextLeft);
		bool flag3 = isHost;
		bool flag4 = !isHost;
		bool flag5 = lobbyConnected && (Lobby.MyReady || Lobby.CanReady);
		if (Dual.Seat(NativeInk.RoomRect(x2, num5 + 2f, w2, 44f, s), flag ? "已准备" : "准备中", flag, flag3 && flag5))
		{
			Lobby.ToggleReady();
		}
		if (Dual.GuestSeat(NativeInk.RoomRect(x2, num6 + 2f, w2, 44f, s), flag2 ? "已准备" : "准备中", flag2, flag4 && flag5))
		{
			Lobby.ToggleReady();
		}
		Dual.Room(s);
	}

	private static void DrawLobbyRules(float s, float vw)
	{
		float num = 270f;
		float num2 = 95f;
		float num3 = 1060f;
		float num4 = 810f;
		NativeInk.Begin(LSR(num, num2, num3, num4, s), s);
		NativeInk.Skip(LSR(num + 20f, num2 + 140f, num3 - 40f, num4 - 164f, s), s);
		if (LobbyDarkButton(LSR(num + 24f, num2 + 20f, 156f, 52f, s), "← 返回"))
		{
			lobbyStage = LobbyStage.Room;
			return;
		}
		NativeInk.Title(LSR(num, num2 + 24f, num3, 64f, s), "房间规则", lbTitle);
		NativeInk.Label(LSR(num + 60f, num2 + 92f, num3 - 120f, 36f, s), MatchRules.WeDecide ? "房主可修改，成员可浏览" : "只有房主可以修改；你可以浏览", lbSmallGold);
		NativeInk.Line(LSR(num + 34f, num2 + 136f, num3 - 68f, 1f, s), new Color(0.72f, 0.58f, 0.32f, 0.75f));
		RuleBook.Dial[] dials = RuleBook.Dials;
		float num5 = num2 + 154f;
		for (int i = 0; i < dials.Length; i++)
		{
			RuleBook.Dial dial = dials[i];
			float num6 = num5 + (float)i * 49f;
			NativeInk.Label(LSR(num + 66f, num6, 340f, 44f, s), dial.Label, lbTextLeft);
			int num7 = dial.IndexOf(MatchRules.Effective);
			string label = ((num7 >= 0 && num7 < dial.Choices.Length) ? dial.Choices[num7] : "?");
			if (LobbyButton(LSR(num + 406f, num6 + 0f, 76f, 47f, s), "<", primary: false, MatchRules.WeDecide))
			{
				MatchRules.Cycle(dial.Key, -1);
			}
			NativeInk.Label(LSR(num + 486f, num6, 330f, 44f, s), label, lbGoldCenter);
			if (LobbyButton(LSR(num + 826f, num6 + 0f, 76f, 47f, s), ">", primary: false, MatchRules.WeDecide))
			{
				MatchRules.Cycle(dial.Key, 1);
			}
		}
		NativeInk.Line(LSR(num + 34f, num2 + num4 - 112f, num3 - 68f, 1f, s), LobbyLine);
		if (LobbyButton(LSR(num + 60f, num2 + num4 - 86f, 220f, 52f, s), "恢复默认", primary: false, MatchRules.WeDecide))
		{
			MatchRules.ResetToDefaults();
		}
	}
}
