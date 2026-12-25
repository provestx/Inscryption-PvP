using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using DiskCardGame;
using HarmonyLib;
using InscryptionMP;
using Microsoft.CodeAnalysis;
using Steamworks;
using UnityEngine;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: Debuggable(DebuggableAttribute.DebuggingModes.IgnoreSymbolStoreSequencePoints)]
[assembly: AssemblyVersion("0.3.9.0")]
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
public static class Trail
{
	private static bool seated;

	private static bool done;

	private static int pliers;

	private static float deadline;

	private const string Fan = "bird_leg_fan";

	private static bool returnToRoom;

	private static int page;

	private static Texture2D endPaper;

	private static GUIStyle ink;

	private static Font face;

	private static string phase;

	private static int turn;

	private static int stamp = -100;

	private static int fontRetry;

	private static bool first;

	private static readonly Color paper = new Color(0.92f, 0.85f, 0.7f);

	private static readonly Color amber = new Color(1f, 0.76f, 0.39f);

	private static readonly Color accent = new Color(0.77f, 0.87f, 0.59f);

	private const string Required = "我方对手先后第轮按铃等已请择选牌堆布置中同步攻击摸结算聊天0123456789+-/";

	private static readonly FieldInfo speakerField = typeof(StoatEgg).GetField("live", BindingFlags.Static | BindingFlags.NonPublic);

	private const ulong Prefix = 109775240917155840uL;

	private static Callback<LobbyDataUpdate_t> updates;

	private static bool finding;

	private static bool focusCode;

	private static ulong waiting;

	private static ulong found;

	private static float expires;

	private static float copiedUntil;

	private static string typed = "";

	private static string feedback = "";

	private static GUIStyle codeField;

	private static bool Multiplayer
	{
		get
		{
			if (!VersusMode.InMatch && !RunSession.Active && !RunSession.IsRunBattle && RunTable.copy == null)
			{
				return VersusMode.PendingStart;
			}
			return true;
		}
	}

	public static string[] Items(string[] pool)
	{
		return pool.Concat(new string[2] { "Pliers", "BirdLegFan" }).Distinct().ToArray();
	}

	public static List<string> Initial(List<string> bag)
	{
		bag.Add("SquirrelBottle");
		bag.Add("Pliers");
		return bag;
	}

	public static void Reset()
	{
		page = 0;
		seated = (done = false);
		pliers = 0;
		deadline = 0f;
	}

	public static bool Enter(bool ready)
	{
		if (!ready || RunTable.copy == null || !RunSession.Active || RunSession.Phase != RunPhase.EventResolve)
		{
			return false;
		}
		seated = true;
		done = (RunTable.send = false);
		RunTable.Set(RunTable.Step.Off);
		RunSession.CompleteEvent();
		return true;
	}

	public static void BringItems()
	{
		if (seated)
		{
			pliers = RunTable.bag.Count((string x) => x == "Pliers");
			ItemsManager instance = Singleton<ItemsManager>.Instance;
			if (instance != null)
			{
				instance.SetSlotsAtEdge(atEdge: false);
			}
		}
	}

	public static int Adjust(int peer, int before, int after)
	{
		return peer - Math.Max(0, before - after);
	}

	public static int Balance(int peer)
	{
		if (!seated)
		{
			return peer;
		}
		int after = RunTable.bag.Count((string x) => x == "Pliers");
		int result = Adjust(peer, pliers, after);
		pliers = after;
		return result;
	}

	public static string[] TagFan(string[] sigils, PlayableCard card)
	{
		if (!seated || card.TemporaryMods == null || !card.TemporaryMods.Any((CardModificationInfo m) => m.singletonId == "bird_leg_fan"))
		{
			return sigils;
		}
		return sigils.Concat(new string[1] { "bird_leg_fan" }).ToArray();
	}

	public static void ApplyFan(PlayableCard card, string[] sigils)
	{
		if (!seated || sigils == null)
		{
			return;
		}
		int num = Array.IndexOf(sigils, "bird_leg_fan");
		if (num >= 0)
		{
			sigils[num] = Ability.Flying.ToString();
			if (!card.HasAbility(Ability.Flying))
			{
				card.AddTemporaryMod(new CardModificationInfo(Ability.Flying)
				{
					singletonId = "bird_leg_fan",
					RemoveOnUpkeep = true
				});
			}
		}
	}

	public static void Install()
	{
		InstallVoice();
		new Harmony("local.runpvp.trail039").Patch(AccessTools.Method(typeof(Part1GameFlowManager), "PlayerLostBattleSequence"), new HarmonyMethod(typeof(Trail), "Loss"));
	}

	private static IEnumerator Empty()
	{
		yield break;
	}

	public static bool Loss(ref IEnumerator __result)
	{
		if (!seated)
		{
			return true;
		}
		__result = Empty();
		return false;
	}

	public static bool? WaitForCleanup(bool? peer)
	{
		if (!peer.HasValue || !seated || RunSession.Phase != RunPhase.InBattle)
		{
			return peer;
		}
		if (deadline == 0f)
		{
			deadline = Time.realtimeSinceStartup + 10f;
		}
		if (Time.realtimeSinceStartup < deadline)
		{
			return null;
		}
		return peer;
	}

	private static bool Cleaning()
	{
		if (!seated)
		{
			return false;
		}
		TurnManager instance = Singleton<TurnManager>.Instance;
		if (instance != null)
		{
			return instance.GameEnding;
		}
		return false;
	}

	public static bool End()
	{
		if (!seated)
		{
			return false;
		}
		TableProps.RestorePlayerMarker();
		if (!Cleaning() && RunSession.Phase != RunPhase.Finished)
		{
			RunTable.Restore();
			return false;
		}
		done = true;
		return true;
	}

	private static void Cover()
	{
		if (Event.current.type == EventType.Repaint)
		{
			Color color = GUI.color;
			GUI.color = Color.white;
			GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Backdrop());
			GUI.color = color;
		}
	}

	public static bool Hidden(MpMenu menu)
	{
		bool flag = VersusMode.InMatch || VersusMode.PendingStart;
		if (flag || RunSession.Active)
		{
			returnToRoom = true;
		}
		if (Results())
		{
			return true;
		}
		if (NativeDeckBuilder.IsOpen || NativeDeckBuilder.PendingOpen)
		{
			return false;
		}
		if (flag)
		{
			if (menu._open)
			{
				Cover();
			}
			return false;
		}
		if (RunSession.Active)
		{
			if (seated || RunTable.Busy || RunSession.Phase == RunPhase.WaitingForNode || RunSession.Phase == RunPhase.EventPick)
			{
				return true;
			}
			if (menu._open)
			{
				Cover();
			}
			return false;
		}
		if (RunTable.LobbyUiActive)
		{
			returnToRoom = false;
			return false;
		}
		bool flag2 = menu._open && (menu._page == MpMenu.Page.Home || menu._page == MpMenu.Page.Online || menu._page == MpMenu.Page.Run || (menu._page == MpMenu.Page.Local && Net.Connected));
		if (returnToRoom || flag2)
		{
			menu._open = false;
			menu._page = MpMenu.Page.Home;
			returnToRoom = true;
			Cover();
			if (!RunTable.Busy && UnityEngine.Object.FindObjectOfType<MenuController>() != null)
			{
				RunTable.OpenOnlineLobby();
				returnToRoom = false;
			}
			return true;
		}
		if (menu._open)
		{
			Cover();
		}
		return false;
	}

	public static void Tick()
	{
		if (!seated)
		{
			return;
		}
		if (!RunSession.Active)
		{
			RunTable.Return(ready: false);
		}
		else if (done && RunSession.Phase == RunPhase.PostBattle && RunSession.ShowUi && Net.Connected)
		{
			TurnManager instance = Singleton<TurnManager>.Instance;
			if (instance != null && instance.GameEnded)
			{
				RunSession.RequestContinue();
			}
		}
	}

	public static bool Map()
	{
		if (!seated || !done || RunTable.copy == null)
		{
			return false;
		}
		RunTable.Expand();
		RunTable.selected = null;
		RunTable.result = (RunTable.note = "");
		RunTable.send = false;
		RunState run = RunState.Run;
		run.currency = RunTable.teeth;
		run.consumables = RunTable.bag;
		run.playerDeck = RunTable.deck;
		run.map = RunTable.Routes(RunSession.LayersPerBattle, RunSession.BattleNumber);
		run.currentNodeId = run.map.RootNode.id;
		Reset();
		RunTable.Set(RunTable.Step.Loading);
		RunTable.Go(GameState.Map, null);
		return true;
	}

	public static string[] DrawThree(string[] source, int seed, bool host)
	{
		string[] array = source.Where((string n) => !string.IsNullOrEmpty(n)).Distinct().OrderBy((string n) => n, StringComparer.Ordinal)
			.ToArray();
		if (array.Length < 3)
		{
			throw new InvalidOperationException("候选不足三种");
		}
		System.Random random = new System.Random(seed);
		for (int num = array.Length - 1; num > 0; num--)
		{
			int num2 = random.Next(num + 1);
			string text = array[num];
			array[num] = array[num2];
			array[num2] = text;
		}
		return array.Skip((!host) ? Math.Min(3, array.Length - 3) : 0).Take(3).ToArray();
	}

	private static int OfferSeed(int kind)
	{
		return (((((RunTable.routeSeed * 397) ^ RunSession.BattleNumber) * 397) ^ RunSession.LayerIndex) * 397) ^ kind;
	}

	public static string[] CardOptions(string[] original)
	{
		return DrawThree(RunSession.RandomOffers(new System.Random(0), int.MaxValue), OfferSeed(0), RunSession.IsHost);
	}

	public static bool Backpack(ref List<ConsumableItemData> result)
	{
		if (RunTable.copy == null)
		{
			return true;
		}
		string[] array = RunTable.safe.Where((string n) => ItemsUtil.GetConsumableByName(n) != null).ToArray();
		if (array.Length < 3)
		{
			return true;
		}
		result = DrawThree(array, OfferSeed(6), RunSession.IsHost).Select(ItemsUtil.GetConsumableByName).ToList();
		return false;
	}

	public static string[] EventNames(string[] names)
	{
		return names.Concat(new string[1] { "印记转移" }).ToArray();
	}

	public static bool Altar(NodeData node)
	{
		return node is CardMergeNodeData;
	}

	public static MapData AddAltar(MapData map, int layers)
	{
		if (layers < 2)
		{
			return map;
		}
		List<NodeData> nodeData = map.nodeData;
		List<NodeData> list = nodeData.Where((NodeData n) => n.gridY == 2).ToList();
		int index = list.Count / 2;
		CardMergeNodeData cardMergeNodeData = new CardMergeNodeData
		{
			gridY = 2
		};
		nodeData.Insert(nodeData.IndexOf(list[index]), cardMergeNodeData);
		list.Insert(index, cardMergeNodeData);
		for (int num = 0; num < list.Count; num++)
		{
			list[num].gridX = num;
			list[num].position = new Vector2(0.5f + ((float)num - (float)(list.Count - 1) * 0.5f) * 0.72f / (float)(list.Count - 1), list[0].position.y);
		}
		foreach (NodeData item in nodeData)
		{
			if (item.gridY == 1)
			{
				item.connectedNodes.Add(cardMergeNodeData);
			}
			if (item.gridY == 3)
			{
				cardMergeNodeData.connectedNodes.Add(item);
			}
		}
		for (int num2 = 0; num2 < nodeData.Count; num2++)
		{
			nodeData[num2].id = num2;
		}
		return map;
	}

	public static int SyncAttack(PlayableCard card)
	{
		int num = card.Info.Attack;
		if (card.TemporaryMods != null)
		{
			foreach (CardModificationInfo temporaryMod in card.TemporaryMods)
			{
				num += temporaryMod.attackAdjustment;
			}
		}
		return Math.Max(0, num);
	}

	private static Texture2D Backdrop()
	{
		if (endPaper != null)
		{
			return endPaper;
		}
		endPaper = new Texture2D(128, 96, TextureFormat.RGB24, mipChain: false);
		System.Random random = new System.Random(715);
		for (int i = 0; i < 96; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				float num = (float)(j - 64) / 64f;
				float num2 = (float)(i - 56) / 60f;
				float num3 = Mathf.Max(0f, 1f - num * num - num2 * num2);
				float num4 = 0.25f + 0.75f * num3 * num3 + 0.035f * (float)random.NextDouble();
				endPaper.SetPixel(j, i, new Color(0.155f * num4, 0.104f * num4, 0.074f * num4));
			}
		}
		endPaper.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return endPaper;
	}

	private static bool Results()
	{
		if (!RunSession.Active || RunSession.Phase != RunPhase.Finished)
		{
			return false;
		}
		int depth = GUI.depth;
		Matrix4x4 matrix = GUI.matrix;
		Color color = GUI.color;
		Color contentColor = GUI.contentColor;
		bool flag = false;
		float s;
		float cx;
		float top;
		try
		{
			GUI.depth = -1000;
			GUI.color = (GUI.contentColor = Color.white);
			GUI.matrix = Matrix4x4.identity;
			float num = Screen.width;
			float num2 = Screen.height;
			s = Mathf.Min(num / 760f, num2 / 500f);
			GUI.DrawTexture(new Rect(0f, 0f, num, num2), Backdrop());
			cx = num / 2f;
			top = (num2 - 460f * s) / 2f;
			Label(0f, 13f, 360f, 14, "第 一 章    ·    远 征 结 束", paper);
			Label(0f, 52f, 360f, 28, (RunSession.MyCandles > 0) ? "胜 利" : "落 败", amber);
			Label(0f, 105f, 420f, 15, "剩余蜡烛      你  " + RunSession.MyCandles + "     /     对手  " + RunSession.OpponentCandles, paper);
			Line(150f);
			int count = RunSession.Deck.Count;
			int num3 = Math.Max(1, (count + 7) / 8);
			page = Math.Min(page, num3 - 1);
			Label(0f, 169f, 360f, 15, "最终牌组   ·   " + count + " 张", amber);
			for (int i = 0; i < 8 && page * 8 + i < count; i++)
			{
				Label((i % 2 != 0 || page * 8 + i + 1 != count) ? ((i % 2 == 0) ? (-102) : 102) : 0, 211 + 32 * (i / 2), 194f, 15, RunSession.Deck[page * 8 + i].Describe(), paper);
			}
			if (num3 > 1)
			{
				if (Button(-103f, 340f, 92f, "上一页"))
				{
					page = (page + num3 - 1) % num3;
				}
				if (Button(103f, 340f, 92f, "下一页"))
				{
					page = (page + 1) % num3;
				}
				Label(0f, 345f, 80f, 13, page + 1 + " / " + num3, paper);
			}
			Line(388f);
			flag = Button(0f, 405f, 160f, "返回大厅");
			bool Button(float x, float y, float width, string label)
			{
				Rect position = Box(x, y, width, 36f);
				bool flag2 = position.Contains(Event.current.mousePosition);
				Label(x, y + 3f, width, 16, label, flag2 ? Color.white : amber);
				return GUI.Button(position, GUIContent.none, GUIStyle.none);
			}
			void Label(float x, float y, float width, int size, string text, Color c)
			{
				if (Prepare(Mathf.Max(10, Mathf.RoundToInt((float)size * s))))
				{
					Rect rect = Box(x, y, width, size + 13);
					while (ink.fontSize > 10 && ink.CalcSize(new GUIContent(text)).x > rect.width)
					{
						ink.fontSize--;
					}
					Write(rect.x, rect.y, rect.width, rect.height, text, c);
				}
			}
			void Line(float y)
			{
				GUI.color = new Color(0.55f, 0.39f, 0.21f);
				GUI.DrawTexture(Box(0f, y, 412f, 1f), Texture2D.whiteTexture);
				GUI.color = Color.white;
			}
		}
		finally
		{
			GUI.matrix = matrix;
			GUI.color = color;
			GUI.contentColor = contentColor;
			GUI.depth = depth;
		}
		if (flag)
		{
			RunSession.Leave();
		}
		return true;
		Rect Box(float x, float y, float width, float height)
		{
			return new Rect(cx + (x - width / 2f) * s, top + y * s, width * s, height * s);
		}
	}

	public static void Status(string state, bool lead, int round)
	{
		stamp = Time.frameCount;
		phase = state;
		first = lead;
		turn = round;
	}

	public static string Brief(string text)
	{
		return text switch
		{
			"同时布置 · 按铃锁定" => "布置中",
			"对方已按铃 · 请完成布置" => "对手已按铃",
			"已锁定 · 等待对方按铃" => "等对手按铃",
			"双方已按铃 · 翻开对方布置" => "双方亮牌",
			"结算完成 · 等待双方摸牌" => "等待摸牌",
			"伤害结算 · 对方攻击" => "对手攻击",
			"伤害结算 · 我方攻击" => "我方攻击",
			"等待双方进入战斗" => "准备中",
			_ => text ?? "",
		};
	}

	private static bool Covers(Font candidate)
	{
		if (candidate == null || !candidate.dynamic)
		{
			return false;
		}
		candidate.RequestCharactersInTexture("我方对手先后第轮按铃等已请择选牌堆布置中同步攻击摸结算聊天0123456789+-/", 16, FontStyle.Normal);
		string text = "我方对手先后第轮按铃等已请择选牌堆布置中同步攻击摸结算聊天0123456789+-/";
		foreach (char c in text)
		{
			if (!candidate.HasCharacter(c))
			{
				return false;
			}
		}
		return true;
	}

	private static Font SelectFace()
	{
		string[] array = new string[2] { "notoserif_sc", "notosans_sc" };
		foreach (string text in array)
		{
			Font font = Resources.Load<Font>("fonts/3d scene fonts/altlanguage/" + text);
			if (Covers(font))
			{
				return font;
			}
		}
		Font[] array2 = Resources.FindObjectsOfTypeAll<Font>();
		foreach (Font font2 in array2)
		{
			if (font2 != null && font2.name.IndexOf("Noto", StringComparison.OrdinalIgnoreCase) >= 0 && Covers(font2))
			{
				return font2;
			}
		}
		if (Covers(GUI.skin.font))
		{
			return GUI.skin.font;
		}
		string[] obj = new string[3] { "PingFang SC", "Hiragino Sans GB", "Noto Sans CJK SC" };
		string[] oSInstalledFontNames = Font.GetOSInstalledFontNames();
		array = obj;
		foreach (string text2 in array)
		{
			if (Array.IndexOf(oSInstalledFontNames, text2) >= 0)
			{
				Font font3 = Font.CreateDynamicFontFromOSFont(text2, 16);
				if (Covers(font3))
				{
					return font3;
				}
				if (font3 != null)
				{
					UnityEngine.Object.Destroy(font3);
				}
			}
		}
		return null;
	}

	private static bool Prepare(int size)
	{
		if (face == null && Time.frameCount >= fontRetry)
		{
			fontRetry = Time.frameCount + 600;
			face = SelectFace();
		}
		if (face == null)
		{
			return false;
		}
		if (ink == null)
		{
			ink = new GUIStyle
			{
				alignment = TextAnchor.MiddleCenter,
				clipping = TextClipping.Clip,
				wordWrap = false,
				richText = false
			};
		}
		ink.font = face;
		ink.fontSize = size;
		return true;
	}

	public static GUIStyle ChatStyle(GUIStyle original)
	{
		if (Prepare(12))
		{
			original.font = face;
			original.fontSize = 12;
			original.fontStyle = FontStyle.Normal;
			original.wordWrap = false;
		}
		return original;
	}

	private static void Write(float x, float y, float w, float h, string text, Color c)
	{
		ink.normal.textColor = c;
		GUI.Label(new Rect(x, y, w, h), text, ink);
	}

	private static string Name(string name, string fallback, float max)
	{
		if (string.IsNullOrEmpty(name) || name.Length > 20 || name.IndexOf('\n') >= 0 || name.IndexOf('\r') >= 0)
		{
			return fallback;
		}
		if (!(ink.CalcSize(new GUIContent(name)).x <= max))
		{
			return fallback;
		}
		return name;
	}

	private static string Score(int n, int goal)
	{
		return ((n > 0) ? "+" : "") + n + "/" + goal;
	}

	public static void Waiting()
	{
		if (seated && RunSession.Phase == RunPhase.AwaitingBattleStart)
		{
			MapTip("等待对手抵达牌桌");
		}
	}

	public static void MapTip(string text)
	{
		if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text))
		{
			return;
		}
		int num = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min((float)Screen.height / 58f, (float)Screen.width / 60f)), 13, 32);
		if (!Prepare(num))
		{
			return;
		}
		Matrix4x4 matrix = GUI.matrix;
		Color color = GUI.color;
		try
		{
			GUI.matrix = Matrix4x4.identity;
			float num2 = Screen.width;
			GUIContent content = new GUIContent(text);
			float num3 = Mathf.Min(Mathf.Min(num2 - 8f, num * 32), Mathf.Ceil(ink.CalcSize(content).x) + (float)num * 1.6f);
			ink.wordWrap = true;
			float height = Mathf.Min(num * 4, Mathf.Ceil(ink.CalcHeight(content, num3)) + (float)num * 0.6f);
			Rect position = new Rect(Mathf.Round((num2 - num3) / 2f), Mathf.Round((float)num * 0.45f), num3, height);
			GUI.color = new Color(0.046f, 0.031f, 0.022f, 0.72f);
			GUI.DrawTexture(position, Texture2D.whiteTexture);
			GUI.color = Color.white;
			ink.normal.textColor = paper;
			GUI.Label(position, content, ink);
		}
		finally
		{
			ink.wordWrap = false;
			GUI.matrix = matrix;
			GUI.color = color;
		}
	}

	public static bool Bar(string me, string peer, int goal, bool can, bool left)
	{
		Event current = Event.current;
		if (current == null || Screen.width < 1 || Screen.height < 1)
		{
			return false;
		}
		Matrix4x4 matrix = GUI.matrix;
		Color color = GUI.color;
		try
		{
			int num = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min((float)Screen.height / 58f, (float)Screen.width / 60f)), 13, 32);
			if (!Prepare(num))
			{
				return false;
			}
			GUI.matrix = Matrix4x4.identity;
			float num2 = Screen.width;
			float num3 = Mathf.Ceil((float)num * 1.72f);
			float y = Mathf.Round((float)num * 0.45f);
			float num4 = Mathf.Min(num2 - 8f, Mathf.Min((float)num * 31f, Mathf.Max((float)num * 23f, num2 * 0.45f)));
			float num5 = Mathf.Round((num2 - num4) / 2f);
			float num6 = Mathf.Min((float)num * 9.6f, num4 * 0.4f);
			float num7 = (num4 - num6) * 0.5f;
			float num8 = Mathf.Min((float)num * 2.45f, num7 * 0.32f);
			float num9 = Mathf.Min((float)num * 3f, num7 * 0.38f);
			float num10 = num7 - num8 - num9;
			Rect position = new Rect(num5 + num7, y, num6, num3);
			bool flag = Time.frameCount - stamp <= 2;
			bool flag2 = flag && !left && can;
			if (current.type == EventType.Repaint)
			{
				GUI.color = new Color(0.046f, 0.031f, 0.022f, 0.75f);
				GUI.DrawTexture(new Rect(num5, y, num4, num3), Texture2D.whiteTexture);
				if (flag2)
				{
					GUI.color = new Color(0.75f, 0.49f, 0.19f, position.Contains(current.mousePosition) ? 0.38f : 0.16f);
					GUI.DrawTexture(position, Texture2D.whiteTexture);
				}
				GUI.color = Color.white;
				LifeManager instance = Singleton<LifeManager>.Instance;
				int num11 = ((!(instance == null)) ? instance.Balance : 0);
				string text = (left ? "对手离开" : (flag ? Brief(phase) : "准备中"));
				TurnManager instance2 = Singleton<TurnManager>.Instance;
				if (!left && instance2 != null && instance2.IsPlayerDrawPhase)
				{
					text = "请选择牌堆";
				}
				else if (flag2)
				{
					text = ((text == "对手已按铃") ? "请按铃" : "按铃");
				}
				if (string.Equals(me, peer, StringComparison.OrdinalIgnoreCase))
				{
					me = "我方";
					peer = "对手";
				}
				string text2 = ((flag && turn > 0) ? ("第" + turn + "轮 " + text) : text);
				Write(num5, y, num10, num3, Name(me, "我", num10 - 3f), paper);
				Write(num5 + num10, y, num8, num3, (!flag) ? "" : (first ? "先手" : "后手"), first ? amber : paper);
				Write(num5 + num10 + num8, y, num9, num3, Score(num11, goal), (num11 > 0) ? accent : paper);
				Write(position.x, y, num6, num3, text2, flag2 ? amber : paper);
				Write(position.xMax, y, num9, num3, Score(-num11, goal), (num11 < 0) ? accent : paper);
				Write(position.xMax + num9, y, num8, num3, (!flag) ? "" : (first ? "后手" : "先手"), first ? paper : amber);
				Write(position.xMax + num9 + num8, y, num10, num3, Name(peer, "对手", num10 - 3f), paper);
			}
			Rect position2 = new Rect(position.x, 0f, position.width, Mathf.Max(34f, position.yMax + 3f));
			return flag2 && GUI.Button(position2, GUIContent.none, GUIStyle.none);
		}
		finally
		{
			GUI.matrix = matrix;
			GUI.color = color;
		}
	}

	public static bool CanSpeak(int actor, int speaker, bool multiplayer, bool inBattle)
	{
		if (!multiplayer || (actor != 2 && actor != 3))
		{
			return true;
		}
		if (inBattle)
		{
			return actor == speaker;
		}
		return false;
	}

	private static bool SilentEvent(ref IEnumerator __result)
	{
		if (!Multiplayer)
		{
			return true;
		}
		__result = Empty();
		return false;
	}

	private static bool SacrificeResponse(ref bool __result)
	{
		if (!Multiplayer)
		{
			return true;
		}
		__result = false;
		return false;
	}

	private static bool Voice(TalkingCard card)
	{
		if (!Multiplayer)
		{
			return true;
		}
		if (!VersusMode.InMatch && (RunTable.selected is CardMergeNodeData || RunTable.selected is CardRemoveNodeData))
		{
			return false;
		}
		if (VersusMode.InMatch)
		{
			BoardManager instance = Singleton<BoardManager>.Instance;
			if (instance != null && instance.ChoosingSacrifices)
			{
				return false;
			}
		}
		int num = ((card is StinkbugTalkingCard) ? 2 : ((card is WolfTalkingCard) ? 3 : 0));
		if (num == 0)
		{
			return true;
		}
		bool inMatch = VersusMode.InMatch;
		int speaker = ((inMatch && speakerField != null) ? ((int)speakerField.GetValue(null)) : 0);
		return CanSpeak(num, speaker, multiplayer: true, inMatch);
	}

	private static bool VoiceSequence(TalkingCard __instance, ref IEnumerator __result)
	{
		if (Voice(__instance))
		{
			return true;
		}
		__result = Empty();
		return false;
	}

	private static bool VoiceAction(TalkingCard __instance)
	{
		return Voice(__instance);
	}

	private static void InstallVoice()
	{
		Harmony harmony = new Harmony("local.runpvp.dialogue039");
		harmony.Patch(AccessTools.DeclaredMethod(typeof(TalkingCard), "RespondsToSacrifice"), new HarmonyMethod(typeof(Trail), "SacrificeResponse"));
		string[] array = new string[14]
		{
			"TriggerSoloDialogue", "OnPokedCard", "PlayLine", "PlaySoloDialogueEvent", "TryPlayMultiDialogueEvent", "OnSelectedForCardMergeHost", "OnSelectedForCardRemoval", "OnShownForCardSelect", "OnSelectedForDeckTrial", "OnDiscoverInExploration",
			"OnDrawn", "OnPlayFromHand", "OnCardGettingAttacked", "OnSacrifice"
		};
		foreach (string text in array)
		{
			MethodInfo methodInfo = AccessTools.DeclaredMethod(typeof(TalkingCard), text);
			if (methodInfo == null || (methodInfo.ReturnType != typeof(void) && methodInfo.ReturnType != typeof(IEnumerator)))
			{
				throw new MissingMethodException(text);
			}
			bool flag = text == "OnSacrifice" || text == "OnSelectedForCardMergeHost" || text == "OnSelectedForCardRemoval";
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(Trail), flag ? "SilentEvent" : ((methodInfo.ReturnType == typeof(void)) ? "VoiceAction" : "VoiceSequence")));
		}
		Debug.Log("[Trail] dialogue guards installed");
	}

	public static string EncodeRoom(ulong id)
	{
		if (id >> 32 != 25559040)
		{
			return id.ToString("X16");
		}
		return ((uint)id).ToString("X8");
	}

	public static ulong DecodeRoom(string input)
	{
		string text = (input ?? "").Trim().Replace("-", "").Replace(" ", "");
		if (text.Length != 8 && text.Length != 16)
		{
			return 0uL;
		}
		if (!ulong.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var result) || result == 0L)
		{
			return 0uL;
		}
		if (text.Length != 8)
		{
			return result;
		}
		return 0x186000000000000L | result;
	}

	public static string WaitingForRun()
	{
		if (!Net.IsHost)
		{
			return "等待房主开始远征";
		}
		return "等待对手加入";
	}

	private static KeyValuePair<CSteamID, string> EntryFor(ulong id)
	{
		return new KeyValuePair<CSteamID, string>(new CSteamID(id), "");
	}

	private static bool ValidRoom(ulong raw)
	{
		CSteamID cSteamID = new CSteamID(raw);
		if (raw != 0L && cSteamID.IsLobby() && cSteamID.IsValid())
		{
			return raw != RunTable.LobbyId().m_SteamID;
		}
		return false;
	}

	private static bool AvailableRoom(ulong raw)
	{
		if (!SteamTransport.Available || !ValidRoom(raw))
		{
			return false;
		}
		if (SteamMatchmaking.GetLobbyData(new CSteamID(raw), "inscryption_mp") == "1")
		{
			return RunTable.LobbyJoinable(EntryFor(raw));
		}
		return false;
	}

	public static void CancelCode()
	{
		waiting = (found = 0uL);
		finding = (focusCode = false);
		typed = (feedback = "");
		copiedUntil = 0f;
	}

	public static void ShowCode()
	{
		CancelCode();
		finding = (focusCode = true);
	}

	private static void LookupCode()
	{
		waiting = (found = 0uL);
		if (!SteamTransport.Available)
		{
			feedback = "请先登录 Steam";
			return;
		}
		ulong num = DecodeRoom(typed);
		if (!ValidRoom(num))
		{
			feedback = "房间码无效，请核对后重试";
			return;
		}
		if (updates == null)
		{
			updates = Callback<LobbyDataUpdate_t>.Create(RoomUpdate);
		}
		waiting = num;
		expires = Time.realtimeSinceStartup + 8f;
		feedback = "正在查找房间…";
		if (!SteamMatchmaking.RequestLobbyData(new CSteamID(num)))
		{
			waiting = 0uL;
			feedback = "无法查找，请稍后重试";
		}
	}

	private static void RoomUpdate(LobbyDataUpdate_t e)
	{
		if (finding && waiting != 0L && e.m_ulSteamIDLobby == waiting && e.m_ulSteamIDMember == waiting)
		{
			ulong num = waiting;
			waiting = 0uL;
			if (e.m_bSuccess == 0 || !SteamTransport.Available || SteamMatchmaking.GetLobbyData(new CSteamID(num), "inscryption_mp") != "1")
			{
				feedback = "房间不存在或已关闭";
				return;
			}
			if (!AvailableRoom(num))
			{
				feedback = "房间已满或正在对战";
				return;
			}
			found = num;
			feedback = RunTable.LobbyNameOf(EntryFor(num)) + "   ·   可加入";
		}
	}

	private static bool RoomButton(Rect r, string label, int size)
	{
		if (!Prepare(size))
		{
			return false;
		}
		bool flag = r.Contains(Event.current.mousePosition);
		Write(r.x, r.y, r.width, r.height, label, flag ? Color.white : amber);
		return GUI.Button(r, GUIContent.none, GUIStyle.none);
	}

	public static bool BackFromCode()
	{
		Event current = Event.current;
		if (!finding || !RunTable.LobbyUiActive || current.type != EventType.KeyDown || current.keyCode != KeyCode.Escape)
		{
			return false;
		}
		CancelCode();
		GUI.FocusControl(null);
		current.Use();
		return true;
	}

	public static void RoomTag(Rect original, string name, GUIStyle unused)
	{
		ulong num = (SteamTransport.Available ? RunTable.LobbyId().m_SteamID : 0);
		float num2 = Screen.width;
		float num3 = Screen.height;
		float num4 = Mathf.Min(num2 / 1430f, num3 / 950f);
		float num5 = num2 * 0.18f;
		float num6 = num2 * ((num == 0L) ? 0.82f : 0.7f);
		if (Prepare(Mathf.Max(14, Mathf.RoundToInt(48f * num4))))
		{
			while (ink.fontSize > 11 && ink.CalcSize(new GUIContent(name)).x > num6 - num5)
			{
				ink.fontSize--;
			}
			Write(num5, original.y, num6 - num5, original.height, name, paper);
		}
		if (num != 0L)
		{
			string text = EncodeRoom(num);
			Rect position = new Rect(num2 * 0.71f, num3 * 0.042f, num2 * 0.27f, num3 * 0.097f);
			bool flag = Time.realtimeSinceStartup < copiedUntil;
			if (Prepare(Mathf.Max(10, Mathf.RoundToInt(num4 * (float)((text.Length == 8) ? 27 : 21)))))
			{
				Write(position.x, position.y, position.width, position.height * 0.56f, "房间码  " + text, amber);
			}
			if (Prepare(Mathf.Max(11, Mathf.RoundToInt(20f * num4))))
			{
				Write(position.x, position.y + position.height * 0.52f, position.width, position.height * 0.45f, flag ? "已复制" : "点击复制", position.Contains(Event.current.mousePosition) ? Color.white : paper);
			}
			if (GUI.Button(position, GUIContent.none, GUIStyle.none))
			{
				GUIUtility.systemCopyBuffer = text;
				copiedUntil = Time.realtimeSinceStartup + 1.5f;
			}
		}
	}

	public static bool CodePage(float scale)
	{
		if (!finding)
		{
			return false;
		}
		if (waiting != 0L && Time.realtimeSinceStartup >= expires)
		{
			waiting = 0uL;
			feedback = "查找超时，请重试";
		}
		int num = Mathf.Max(13, Mathf.RoundToInt(38f * scale));
		if (!Prepare(num))
		{
			return true;
		}
		Write(300f * scale, 202f * scale, 1000f * scale, 95f * scale, "按房间码查找", amber);
		if (codeField == null)
		{
			codeField = new GUIStyle(GUI.skin.textField)
			{
				alignment = TextAnchor.MiddleCenter,
				richText = false
			};
		}
		codeField.font = ink.font;
		codeField.fontSize = num;
		GUI.SetNextControlName("pvpRoomCode");
		string text = GUI.TextField(Box(430f, 357f, 740f, 112f), typed, 32, codeField);
		if (focusCode)
		{
			GUI.FocusControl("pvpRoomCode");
			focusCode = false;
		}
		if (RoomButton(Box(1180f, 357f, 185f, 112f), "粘贴", num))
		{
			text = (GUIUtility.systemCopyBuffer ?? "").Trim();
		}
		if (text != typed)
		{
			typed = ((text.Length > 32) ? text.Substring(0, 32) : text);
			waiting = (found = 0uL);
			feedback = "";
		}
		Prepare(Mathf.Max(12, num - 3));
		Write(140f * scale, 510f * scale, 1320f * scale, 92f * scale, (feedback == "") ? "输入房主分享的房间码" : feedback, paper);
		if (RoomButton(Box(400f, 645f, 315f, 120f), "返回", num))
		{
			CancelCode();
			return true;
		}
		bool flag = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
		if (flag)
		{
			Event.current.Use();
		}
		if (RoomButton(Box(840f, 645f, 380f, 120f), (found != 0L) ? "加入房间" : ((waiting != 0L) ? "查找中…" : "查找"), num) || flag)
		{
			if (found != 0L)
			{
				ulong num2 = found;
				if (!AvailableRoom(num2))
				{
					found = 0uL;
					feedback = "房间已满或已关闭";
				}
				else
				{
					CancelCode();
					RunTable.LobbyJoin(EntryFor(num2));
				}
			}
			else if (waiting == 0L)
			{
				LookupCode();
			}
		}
		return true;
		Rect Box(float x, float y, float w, float h)
		{
			return new Rect(x * scale, y * scale, w * scale, h * scale);
		}
	}
}
