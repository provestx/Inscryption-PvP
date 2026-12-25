using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using DiskCardGame;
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
public static class NativeInk
{
	private const string Fonts = "fonts/3d scene fonts/altlanguage/";

	private static Font serif;

	private static Font sans;

	private static Font pixel;

	private static Sprite pen;

	private static Sprite back;

	private static Sprite arrow;

	private static Sprite retry;

	private static Texture2D shade;

	private static GUIStyle text;

	private static GUIStyle input;

	private static float scale;

	private static bool room;

	private static Texture2D roomBackground;

	private static int hoverFrame = -2;

	private static Rect hovered;

	private static readonly Color cream = new Color(0.933f, 0.957f, 0.776f);

	private static readonly Color red = new Color(0.91f, 0.265f, 0.29f);

	private static readonly Color dim = new Color(0.62f, 0.65f, 0.54f);

	private static readonly Color ink = new Color(0.07f, 0.06f, 0.11f);

	private static readonly Dictionary<GUIStyle, GUIStyle> options = new Dictionary<GUIStyle, GUIStyle>();

	private static readonly Sprite[] faces = new Sprite[4];

	private static readonly string[] words = new string[4] { "在线联机", "本地联机", "退出模组", "退出游戏" };

	public static bool DeckEscape()
	{
		Event current = Event.current;
		if (current.type != EventType.KeyDown || current.keyCode != KeyCode.Escape)
		{
			return false;
		}
		current.Use();
		return true;
	}

	private static Font Load(string name)
	{
		Font font = Resources.Load<Font>("fonts/3d scene fonts/altlanguage/" + name);
		if (!font)
		{
			Font[] array = Resources.FindObjectsOfTypeAll<Font>();
			foreach (Font font2 in array)
			{
				if (font2.name.ToLowerInvariant() == name)
				{
					font = font2;
					break;
				}
			}
		}
		if ((bool)font)
		{
			Debug.Log("[NativeInk] " + font.name + " 中文=" + font.HasCharacter('联'));
		}
		else
		{
			Debug.LogWarning("[NativeInk] Missing game font " + name);
		}
		return font;
	}

	public static Font Body()
	{
		if (!sans)
		{
			sans = Load("notosans_sc") ?? Load("notoserif_sc");
		}
		return sans;
	}

	public static Font Heading()
	{
		if (!serif)
		{
			serif = Load("notoserif_sc") ?? Body();
		}
		return serif;
	}

	public static GUIStyle Copy(GUIStyle original)
	{
		return new GUIStyle(original)
		{
			font = Body()
		};
	}

	public static GUIStyle Blank()
	{
		return new GUIStyle
		{
			font = Body()
		};
	}

	public static void Group(Rect region, int stage)
	{
		room = stage == 3;
		if (room)
		{
			region = new Rect(0f, 0f, Screen.width, Screen.height);
		}
		GUI.BeginGroup(region);
	}

	public static Rect RoomRect(float x, float y, float w, float h, float unused)
	{
		float num = (float)Screen.width / 1430f;
		float num2 = (float)Screen.height / 950f;
		return new Rect(Mathf.Round((float)Screen.width * 0.5f + (x - 800f) * num), Mathf.Round((float)Screen.height * 0.5f + (y - 500f) * num2), Mathf.Round(w * num), Mathf.Max(1f, Mathf.Round(h * num2)));
	}

	private static void FullRoom()
	{
		if (!roomBackground)
		{
			roomBackground = new Texture2D(256, 360, TextureFormat.RGBA32, mipChain: false);
			roomBackground.wrapMode = TextureWrapMode.Clamp;
			roomBackground.filterMode = FilterMode.Point;
			for (int i = 0; i < 360; i++)
			{
				for (int j = 0; j < 256; j++)
				{
					float num = (float)(j - 128) / 128f;
					float num2 = (float)(i - 180) / 180f;
					float t = Mathf.Clamp01(1f - 0.57f * num * num - 0.83f * num2 * num2);
					Color color = Color.Lerp(new Color(0.018f, 0.032f, 0.055f), new Color(0.1f, 0.155f, 0.18f), t);
					if (i % 2 == 0)
					{
						color *= 0.86f;
					}
					color.a = 1f;
					roomBackground.SetPixel(j, i, color);
				}
			}
			roomBackground.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		}
		GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), roomBackground);
	}

	private static Sprite Icon(string name)
	{
		return Resources.Load<Sprite>("art/ui/ascension/ascensionmenu_" + name);
	}

	private static void Init()
	{
		if ((bool)shade && (bool)pixel)
		{
			return;
		}
		pixel = Resources.Load<Font>("fonts/pixel art fonts/zpix crisp/zpix (crisp)");
		if (!pixel || !pixel.HasCharacter('联'))
		{
			pixel = Body();
		}
		Debug.Log("[NativeInk] Menu " + pixel.name);
		GameObject gameObject = Resources.Load<GameObject>("prefabs/ui/ascension/ascensionstartscreen");
		if ((bool)gameObject)
		{
			SpriteRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
			foreach (SpriteRenderer spriteRenderer in componentsInChildren)
			{
				if (spriteRenderer.name == "Pen_Left")
				{
					pen = spriteRenderer.sprite;
				}
			}
		}
		back = Icon("back");
		arrow = Icon("arrow");
		retry = Icon("retry");
		text = new GUIStyle
		{
			font = Body(),
			fontSize = 12,
			clipping = TextClipping.Clip,
			wordWrap = false
		};
		input = new GUIStyle
		{
			font = Body(),
			alignment = TextAnchor.MiddleLeft,
			clipping = TextClipping.Clip
		};
		GUIStyleState normal = input.normal;
		Color textColor = (input.focused.textColor = cream);
		normal.textColor = textColor;
		if ((bool)shade)
		{
			return;
		}
		shade = new Texture2D(96, 64, TextureFormat.RGBA32, mipChain: false);
		shade.wrapMode = TextureWrapMode.Clamp;
		for (int j = 0; j < 64; j++)
		{
			for (int k = 0; k < 96; k++)
			{
				float num = ((float)k - 47.5f) / 48f;
				float num2 = ((float)j - 31.5f) / 32f;
				float num3 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 1.08f, Mathf.Sqrt(num * num + num2 * num2)));
				shade.SetPixel(k, j, new Color(0.035f, 0.028f, 0.07f, 1f + 0f * num3));
			}
		}
		shade.Apply(updateMipmaps: false, makeNoLongerReadable: true);
	}

	public static void Backdrop()
	{
		Init();
		if (Event.current.type == EventType.Repaint)
		{
			GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), shade);
		}
	}

	private static void Fill(Rect r, Color c)
	{
		if (Event.current.type == EventType.Repaint)
		{
			Color color = GUI.color;
			GUI.color = c;
			GUI.DrawTexture(r, Texture2D.whiteTexture);
			GUI.color = color;
		}
	}

	private static void SpriteAt(Sprite sp, Vector2 center, float height, Color c, bool flip = false)
	{
		if ((bool)sp && Event.current.type == EventType.Repaint)
		{
			Texture2D texture = sp.texture;
			Rect textureRect = sp.textureRect;
			float num = height * textureRect.width / textureRect.height;
			Color color = GUI.color;
			GUI.color = c;
			GUI.DrawTextureWithTexCoords(new Rect(Mathf.Round(center.x - num / 2f), Mathf.Round(center.y - height / 2f), Mathf.Round(num), Mathf.Round(height)), texture, new Rect((flip ? textureRect.xMax : textureRect.x) / (float)texture.width, textureRect.y / (float)texture.height, (float)((!flip) ? 1 : (-1)) * textureRect.width / (float)texture.width, textureRect.height / (float)texture.height), alphaBlend: true);
			GUI.color = color;
		}
	}

	private static void Write(Rect r, string value, float size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool snap = false)
	{
		if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(value))
		{
			return;
		}
		Matrix4x4 matrix = GUI.matrix;
		text.alignment = align;
		text.normal.textColor = color;
		GUIContent content = new GUIContent(value);
		float num = Mathf.Max(1f, size / 12f);
		if (false && matrix.m00 > 0f)
		{
			num = Mathf.Max(1f, Mathf.Round(num * matrix.m00)) / matrix.m00;
		}
		float num2 = num * 12f;
		if (num2 > r.height)
		{
			r.y -= (num2 - r.height) / 2f;
			r.height = num2;
		}
		float x = text.CalcSize(content).x;
		if (x * num > r.width)
		{
			num = Mathf.Max(0.75f, r.width / Mathf.Max(1f, x));
		}
		try
		{
			Vector2 pivotPoint = new Vector2(Mathf.Round(r.x), Mathf.Round(r.y));
			GUIUtility.ScaleAroundPivot(new Vector2(num, num), pivotPoint);
			text.Draw(new Rect(pivotPoint.x, pivotPoint.y, r.width / num + 1f, r.height / num), content, isHover: false, isActive: false, on: false, hasKeyboardFocus: false);
		}
		finally
		{
			GUI.matrix = matrix;
		}
	}

	public static void Begin(Rect r, float s)
	{
		scale = (room ? Mathf.Min((float)Screen.width / 1430f, (float)Screen.height / 950f) : s);
		if (room && Event.current.type == EventType.Repaint)
		{
			FullRoom();
		}
	}

	public static void Skip(Rect r, float s)
	{
	}

	public static void Line(Rect r, Color c)
	{
		if (room && r.height <= 4f * scale)
		{
			Fill(new Rect(0f, r.y, Screen.width, Mathf.Max(1f, Mathf.Round(scale * 2f))), new Color(0.66f, 0.8f, 0.7f, 0.47f));
		}
		else if (r.height > 5f * scale && r.Contains(Event.current.mousePosition))
		{
			Fill(r, new Color(0.62f, 0.149f, 0.188f, 0.62f));
		}
	}

	public static void NoFill(Rect r, Color c)
	{
	}

	public static void NoFrame(Rect r, Color c, float w)
	{
	}

	public static void Legacy(Rect r, Texture original)
	{
	}

	public static void NoPanelFrame(object owner, Rect r, Color c, float width)
	{
	}

	public static void DeckLabel(string label, GUIStyle source, GUILayoutOption[] layout)
	{
		Init();
		Rect rect = GUILayoutUtility.GetRect(new GUIContent(label), source, layout);
		bool flag = rect.width > 245f || label.Contains("自动保存") || label.Contains("已选中");
		if (flag)
		{
			rect.width = 540f;
		}
		if (!flag && rect.width < 100f)
		{
			rect.y += 3f;
		}
		Write(rect, label, 24f, flag ? new Color(1f, 0.74f, 0.34f) : cream, flag ? TextAnchor.MiddleLeft : source.alignment, snap: true);
	}

	public static bool DeckExit(string label, GUIStyle source, GUILayoutOption[] layout)
	{
		Init();
		Rect rect = GUILayoutUtility.GetRect(new GUIContent(label), source, layout);
		bool flag = Hover(rect);
		bool result = GUI.Button(rect, GUIContent.none, GUIStyle.none);
		if (label != "退出")
		{
			Write(rect, label, 24f, flag ? red : cream, TextAnchor.MiddleCenter, snap: true);
			return result;
		}
		SpriteAt(arrow, new Vector2(rect.x + (float)(flag ? 17 : 21), rect.center.y), 18f, flag ? cream : red);
		Write(new Rect(rect.x + 27f, rect.y, rect.width - 29f, rect.height), label, 24f, flag ? red : cream, TextAnchor.MiddleCenter, snap: true);
		return result;
	}

	public static bool Option(string label, GUIStyle source, GUILayoutOption[] layout)
	{
		if (!options.TryGetValue(source, out var value))
		{
			value = Copy(source);
			value.normal.background = null;
			value.normal.textColor = cream;
			GUIStyleState hover = value.hover;
			Texture2D background = (value.active.background = Texture2D.whiteTexture);
			hover.background = background;
			GUIStyleState hover2 = value.hover;
			Color textColor = (value.active.textColor = ink);
			hover2.textColor = textColor;
			options[source] = value;
		}
		return GUILayout.Button(label, value, layout);
	}

	public static void Title(Rect r, string label, GUIStyle style)
	{
		float num = scale;
		float num2 = (room ? (54f * num) : (60f * num));
		float num3 = Mathf.Min(r.width * 0.41f, (float)(label.Length * 6) * Mathf.Max(1f, Mathf.Round(num2 / 12f)) + 102f * num);
		float num4 = 2f * num3 - 150f * num;
		Write(new Rect(r.center.x - num4 / 2f, r.y, num4, r.height), label, num2, cream);
		SpriteAt(pen, r.center + Vector2.left * num3, 13f * num, red);
		SpriteAt(pen, r.center + Vector2.right * num3, 13f * num, red, flip: true);
	}

	public static void Label(Rect r, string label, GUIStyle style)
	{
		switch (label)
		{
		case "房间名称":
		case "成员":
		case "状态":
		case "人数":
			Write(r, label, 36f * scale, cream, style.alignment);
			break;
		default:
			Write(r, label, room ? (29f * scale) : Mathf.Max(35f * scale, (float)style.fontSize * 1.3f), (label == "准备中") ? red : ((label == "已准备") ? new Color(0.52f, 0.9f, 0.43f) : cream), style.alignment);
			break;
		}
	}

	public static void Empty(Rect r, string label, GUIStyle style)
	{
		if (label != null && label.StartsWith("暂无"))
		{
			label = "暂无可加入的房间";
		}
		r.y = 218f * scale;
		r.x -= 28f * scale;
		Write(r, label, 38f * scale, dim);
	}

	public static void Status(Rect r, string label, GUIStyle style)
	{
		if (label == null || (!label.StartsWith("没有可加入的大厅") && !label.StartsWith("正在查找")))
		{
			Write(r, label, 24f * scale, dim);
		}
	}

	public static string Field(Rect r, string value, int max, GUIStyle unused)
	{
		input.fontSize = Mathf.Max(14, Mathf.RoundToInt(29f * scale));
		Fill(new Rect(r.x, r.yMax, r.width, Mathf.Max(1f, 2f * scale)), red);
		return GUI.TextField(r, value, max, input);
	}

	private static bool Hover(Rect r)
	{
		if (!GUI.enabled || !r.Contains(Event.current.mousePosition))
		{
			return false;
		}
		if (Event.current.type == EventType.Repaint)
		{
			if (hovered != r || Time.frameCount - hoverFrame > 1)
			{
				CommandLineTextDisplayer.PlayCommandLineClickSound();
			}
			hovered = r;
			hoverFrame = Time.frameCount;
		}
		return true;
	}

	public static bool Act(Rect r, string label, bool selected, bool enabled)
	{
		bool enabled2 = GUI.enabled;
		try
		{
			GUI.enabled = enabled;
			if (selected)
			{
				Fill(new Rect(r.x + 9f * scale, r.yMax - 2f * scale, r.width - 18f * scale, 3f * scale), red);
			}
			return Action(r, label, null);
		}
		finally
		{
			GUI.enabled = enabled2;
		}
	}

	public static bool Action(Rect r, string label, GUIStyle unused)
	{
		float num = scale;
		bool flag = label == "← 返回";
		bool flag2 = label == "<" || label == ">";
		int num2 = label switch
		{
			"刷新" => 3,
			"随机加入" => 2,
			"房间码" => 1,
			"创建房间" => 0,
			_ => -1,
		};
		if (num2 == 3)
		{
			r.width = 58f * num;
		}
		if (num2 == 2)
		{
			r.x -= 52f * num;
		}
		if (num2 >= 0)
		{
			r.y -= 16f * num;
		}
		bool flag3 = Hover(r);
		bool result = GUI.Button(r, GUIContent.none, GUIStyle.none);
		Color color = ((!GUI.enabled) ? dim : (flag3 ? ink : cream));
		if (flag3)
		{
			Fill(r, (Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.63f) ? cream : red);
		}
		if (num2 == 3)
		{
			SpriteAt(retry, r.center, 40f * num, flag3 ? ink : cream);
		}
		else if (flag || flag2)
		{
			SpriteAt(flag ? back : arrow, r.center, (float)(flag ? 50 : 30) * num, flag3 ? ink : (GUI.enabled ? red : dim), label == ">");
		}
		else
		{
			float size = (room ? (31f * num) : (34f * num));
			Write(r, label, size, color);
		}
		return result;
	}

	public static void Card(Component card, int n)
	{
		Init();
		SpriteRenderer component = card.GetComponent<SpriteRenderer>();
		if (!component || !component.sprite)
		{
			return;
		}
		if (!faces[n])
		{
			Sprite sprite = component.sprite;
			Texture2D texture2D = UnityEngine.Object.Instantiate(sprite.texture);
			if (!texture2D.isReadable)
			{
				Debug.LogWarning("[NativeInk] unreadable face");
				return;
			}
			for (int i = 3; i < texture2D.height - 3; i++)
			{
				for (int j = 3; j < texture2D.width - 3; j++)
				{
					texture2D.SetPixel(j, i, new Color(0.18f, 0.035f, 0.06f));
				}
			}
			Stamp(texture2D, pixel, words[n]);
			texture2D.Apply();
			texture2D.filterMode = FilterMode.Point;
			faces[n] = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), Vector2.one * 0.5f, sprite.pixelsPerUnit);
		}
		component.sprite = faces[n];
		component.color = Color.white;
	}

	public static void Versus(Texture2D face)
	{
		Font font = Resources.Load<Font>("fonts/pixel art fonts/marksman crisp/marksman (crisp)");
		Stamp(face, font, "VS");
	}

	private static void Stamp(Texture2D face, Font font, string word)
	{
		Texture mainTexture = font.material.mainTexture;
		RenderTexture active = RenderTexture.active;
		RenderTexture temporary = RenderTexture.GetTemporary(mainTexture.width, mainTexture.height, 0);
		Texture2D texture2D = new Texture2D(16, 16, TextureFormat.RGBA32, mipChain: false);
		try
		{
			Graphics.Blit(mainTexture, temporary);
			RenderTexture.active = temporary;
			for (int i = 0; i < word.Length; i++)
			{
				if (!font.GetCharacterInfo(word[i], out var info))
				{
					continue;
				}
				Vector2 uvBottomLeft = info.uvBottomLeft;
				Vector2 uvBottomRight = info.uvBottomRight;
				Vector2 uvTopLeft = info.uvTopLeft;
				Vector2 uvTopRight = info.uvTopRight;
				float num = Mathf.Min(uvBottomLeft.x, uvTopRight.x);
				float num2 = Mathf.Min(uvBottomLeft.y, uvTopRight.y);
				int num3 = Mathf.RoundToInt(Mathf.Abs(uvTopRight.x - uvBottomLeft.x) * (float)temporary.width);
				int num4 = Mathf.RoundToInt(Mathf.Abs(uvTopRight.y - uvBottomLeft.y) * (float)temporary.height);
				if (num3 < 1 || num4 < 1 || num3 > 16 || num4 > 16)
				{
					continue;
				}
				texture2D.ReadPixels(new Rect(Mathf.Round(num * (float)temporary.width), Mathf.Round(num2 * (float)temporary.height), num3, num4), 0, 0, recalculateMipMaps: false);
				int glyphWidth = info.glyphWidth;
				int glyphHeight = info.glyphHeight;
				for (int j = 0; j < glyphWidth; j++)
				{
					for (int k = 0; k < glyphHeight; k++)
					{
						Vector2 vector = uvBottomLeft + (uvBottomRight - uvBottomLeft) * (((float)j + 0.5f) / (float)glyphWidth) + (uvTopLeft - uvBottomLeft) * (((float)k + 0.5f) / (float)glyphHeight);
						if (texture2D.GetPixel((int)((vector.x - num) * (float)temporary.width), (int)((vector.y - num2) * (float)temporary.height)).a <= 0.4f)
						{
							continue;
						}
						if (word.Length == 4)
						{
							face.SetPixel(face.width / 2 + ((i % 2 == 0) ? (-7) : 7) - glyphWidth / 2 + j, face.height / 2 + ((i < 2) ? 8 : (-8)) - glyphHeight / 2 + k, cream);
							continue;
						}
						for (int l = 0; l < 2; l++)
						{
							for (int m = 0; m < 2; m++)
							{
								face.SetPixel(face.width / 2 - glyphWidth + 2 * j + l, face.height / 2 + ((i == 0) ? 11 : (-11)) - glyphHeight + 2 * k + m, cream);
							}
						}
					}
				}
			}
		}
		finally
		{
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
			UnityEngine.Object.Destroy(texture2D);
		}
	}
}
