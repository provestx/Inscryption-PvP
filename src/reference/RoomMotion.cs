using System;
using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using DiskCardGame;
using InscryptionMP;
using Microsoft.CodeAnalysis;
using UnityEngine;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: Debuggable(DebuggableAttribute.DebuggingModes.IgnoreSymbolStoreSequencePoints)]
[assembly: AssemblyVersion("0.3.4.0")]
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
public static class RoomMotion
{
	private sealed class Wheel
	{
		private int frame = -100;

		private int page = -1;

		private float pending;

		public Vector2 Advance(Vector2 pos, Rect viewport, int current)
		{
			Event current2 = Event.current;
			if (page != current || Time.frameCount - frame > 2 || current2.type == EventType.MouseDown)
			{
				pending = 0f;
			}
			page = current;
			if (current2.type == EventType.ScrollWheel && viewport.Contains(current2.mousePosition) && current2.delta.y != 0f)
			{
				float num = current2.delta.y * 20f;
				if (num * pending < 0f)
				{
					pending = 0f;
				}
				pending = Mathf.Clamp(pending + num, 0f - viewport.height, viewport.height);
				current2.Use();
			}
			if (frame != Time.frameCount)
			{
				frame = Time.frameCount;
				float num2 = pending * (1f - Mathf.Exp(-26f * Time.unscaledDeltaTime));
				if (Mathf.Abs(pending) < 0.35f)
				{
					num2 = pending;
				}
				pending -= num2;
				pos.y = Mathf.Max(0f, pos.y + num2);
			}
			return pos;
		}

		public Vector2 Applied(Vector2 requested, Vector2 actual)
		{
			if (Event.current.type != EventType.Layout && Mathf.Abs(requested.y - actual.y) > 1f)
			{
				pending = 0f;
			}
			return actual;
		}
	}

	private static float namesAt = -1f;

	private static string localName;

	private static string peerName;

	private static float metadataAt;

	private static float top;

	private static float height;

	private static readonly Wheel panel = new Wheel();

	private static readonly Wheel list = new Wheel();

	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly FieldInfo Main = typeof(InteractionCursor).GetField("mainCursor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

	private static readonly FieldInfo Ray = typeof(InteractionCursor).GetField("rayCamera", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

	private static SpriteRenderer target;

	private static InteractionCursor owner;

	private static Camera source;

	private static Camera front;

	private static bool pending;

	private static readonly WaitForEndOfFrame end = new WaitForEndOfFrame();

	public static string PlayerName(string key)
	{
		if (Time.unscaledTime >= namesAt)
		{
			namesAt = Time.unscaledTime + 0.35f;
			localName = Player.LocalName;
			peerName = Player.PeerName;
		}
		return ((key == "LocalName") ? localName : peerName) ?? "";
	}

	public static bool RefreshMetadata()
	{
		if (Time.unscaledTime < metadataAt)
		{
			return false;
		}
		metadataAt = Time.unscaledTime + 0.2f;
		return true;
	}

	public static bool Visible(int index, float rowHeight, float scale)
	{
		float num = (float)index * rowHeight * scale;
		if (num + rowHeight * scale >= top - 2f)
		{
			return num <= top + height + 2f;
		}
		return false;
	}

	public static Vector2 PanelScroll(Vector2 p, bool h, bool v, GUIStyle hs, GUIStyle vs, GUILayoutOption[] options)
	{
		if (RunTable.page != 9)
		{
			return GUILayout.BeginScrollView(p, h, v, hs, vs, options);
		}
		p = panel.Advance(p, new Rect(0f, 0f, 520f, 528f), 9);
		return panel.Applied(p, GUILayout.BeginScrollView(p, h, v, hs, vs, options));
	}

	public static Vector2 ListScroll(Rect rect, Vector2 p, Rect content)
	{
		p = list.Advance(p, rect, 1);
		p.y = Mathf.Min(p.y, Mathf.Max(0f, content.height - rect.height));
		Vector2 result = list.Applied(p, GUI.BeginScrollView(rect, p, content));
		top = result.y;
		height = rect.height;
		return result;
	}

	public static void PositionCursor(MonoBehaviour host)
	{
		MpMenu ui = RunTable.ui;
		if (RunTable.lobbyStage == RunTable.LobbyStage.Off && (!ui || (!ui._open && !ui._chatOpen)) && !NativeDeckBuilder.IsOpen)
		{
			return;
		}
		InteractionCursor instance = Singleton<InteractionCursor>.Instance;
		if (!instance || !instance.gameObject.activeInHierarchy || Cursor.visible || pending)
		{
			return;
		}
		if (instance != owner || !target || !source)
		{
			owner = instance;
			target = Main?.GetValue(instance) as SpriteRenderer;
			source = Ray?.GetValue(instance) as Camera;
		}
		if ((bool)target && (bool)source && target.enabled && target.gameObject.activeInHierarchy && !target.forceRenderingOff)
		{
			if (!front)
			{
				front = new GameObject("RunPvP native cursor pass")
				{
					hideFlags = HideFlags.HideAndDontSave
				}.AddComponent<Camera>();
				front.enabled = false;
			}
			host.StartCoroutine(Present(target, source));
		}
	}

	private static IEnumerator Present(SpriteRenderer sprite, Camera view)
	{
		pending = true;
		sprite.forceRenderingOff = true;
		try
		{
			yield return end;
		}
		finally
		{
			if ((bool)sprite)
			{
				sprite.forceRenderingOff = false;
			}
			pending = false;
		}
		if (!sprite || !view || !front || !sprite.enabled || !sprite.gameObject.activeInHierarchy)
		{
			yield break;
		}
		int layer = sprite.gameObject.layer;
		try
		{
			front.CopyFrom(view);
			front.enabled = false;
			front.targetTexture = null;
			front.clearFlags = CameraClearFlags.Depth;
			front.useOcclusionCulling = false;
			front.cullingMask = int.MinValue;
			front.worldToCameraMatrix = view.worldToCameraMatrix;
			Rect pixelRect = view.pixelRect;
			front.rect = new Rect(0f, 0f, 1f, 1f);
			Matrix4x4 identity = Matrix4x4.identity;
			identity.m00 = pixelRect.width / (float)Screen.width;
			identity.m11 = pixelRect.height / (float)Screen.height;
			identity.m03 = 2f * pixelRect.center.x / (float)Screen.width - 1f;
			identity.m13 = 2f * pixelRect.center.y / (float)Screen.height - 1f;
			front.projectionMatrix = identity * view.projectionMatrix;
			front.ResetCullingMatrix();
			sprite.gameObject.layer = 31;
			front.Render();
		}
		finally
		{
			if ((bool)sprite)
			{
				sprite.gameObject.layer = layer;
			}
		}
	}
}
