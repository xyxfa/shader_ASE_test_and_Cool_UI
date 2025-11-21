using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 将指定的边框/后景设为按钮的子物体并置于最底层，仅在启用/验证时执行一次。
/// 无 LateUpdate/无跟随开销，适合使用 Animator 自己做动画的场景。
/// 用法：挂在按钮上，拖拽 Border Rect（你的动画对象）。
/// </summary>
public class UIBorderChildSetup : MonoBehaviour
{
	[SerializeField] private RectTransform borderRect;
	[SerializeField] private bool stretchToButton = true; // 拉伸贴合按钮尺寸
	[SerializeField] private bool setAsFirstSibling = true; // 排到最底层
	[SerializeField] private bool ensureNoRaycast = true; // 不阻挡点击
	[SerializeField] private bool stripNestedCanvas = true; // 移除/禁用边框上的 Canvas，避免覆盖在上层

	private RectTransform buttonRect;

	private void Awake()
	{
		buttonRect = transform as RectTransform;
		Apply();
	}

	private void OnEnable()
	{
		Apply();
	}

	private void OnValidate()
	{
		if (!Application.isPlaying)
		{
			buttonRect = transform as RectTransform;
			Apply();
		}
	}

	private void Apply()
	{
		if (borderRect == null || buttonRect == null) return;

		// 设为按钮子物体（避免父级 Layout 影响）
		if (borderRect.parent != buttonRect)
		{
			borderRect.SetParent(buttonRect, false);
		}

		if (stretchToButton)
		{
			borderRect.anchorMin = Vector2.zero;
			borderRect.anchorMax = Vector2.one;
			borderRect.pivot = buttonRect.pivot;
			borderRect.anchoredPosition = Vector2.zero;
			borderRect.sizeDelta = Vector2.zero;
		}

		if (setAsFirstSibling)
		{
			borderRect.SetAsFirstSibling();
		}

		// 忽略布局（防止 ContentSizeFitter/布局影响按钮尺寸计算）
		var layoutElement = borderRect.GetComponent<LayoutElement>();
		if (layoutElement == null)
		{
			layoutElement = borderRect.gameObject.AddComponent<LayoutElement>();
		}
		layoutElement.ignoreLayout = true;

		if (ensureNoRaycast)
		{
			var graphic = borderRect.GetComponent<Graphic>();
			if (graphic != null) graphic.raycastTarget = false;
		}

		if (stripNestedCanvas)
		{
			StripCanvasComponents();
		}
	}

	private void StripCanvasComponents()
	{
		var canvases = borderRect.GetComponentsInChildren<Canvas>(true);
		for (int i = 0; i < canvases.Length; i++)
		{
			var c = canvases[i];
			// 仅处理在边框节点及其子层级上的 Canvas
			#if UNITY_EDITOR
			if (!Application.isPlaying)
			{
				UnityEditor.Undo.RegisterCompleteObjectUndo(c, "Strip Canvas");
				UnityEngine.Object.DestroyImmediate(c, true);
			}
			else
			{
				UnityEngine.Object.Destroy(c);
			}
			#else
			UnityEngine.Object.Destroy(c);
			#endif
		}

		// 同时处理其子节点的 Graphic 的 raycastTarget
		var graphics = borderRect.GetComponentsInChildren<Graphic>(true);
		for (int i = 0; i < graphics.Length; i++)
		{
			graphics[i].raycastTarget = false;
		}
	}
}


