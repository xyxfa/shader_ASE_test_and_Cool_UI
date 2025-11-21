using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 将指定的后景矩形放到“按钮整个物体身后”（与按钮同级，排在其前），
/// 并在每帧同步 Anchors/Position/Size/Rotation（可选同步 Scale），
/// 同时让其忽略 Layout 且不阻挡点击。
/// 将该脚本挂在按钮对象上，拖拽 Behind Rect 为你的动画对象（通常是带 Animator 的 Border）。
/// </summary>
public class UIBehindFollower : MonoBehaviour
{
	[SerializeField] private RectTransform behindRect;
	[SerializeField] private bool placeOnAwake = true;
	[SerializeField] private bool syncScale = false;

	private RectTransform buttonRect;

	private void Awake()
	{
		buttonRect = transform as RectTransform;
		if (placeOnAwake)
		{
			PlaceBehind(true);
		}
	}

	private void LateUpdate()
	{
		PlaceBehind(false);
	}

	private void PlaceBehind(bool includeScale)
	{
		if (behindRect == null || buttonRect == null)
		{
			return;
		}

		// 与按钮同级
		if (behindRect.parent != buttonRect.parent)
		{
			behindRect.SetParent(buttonRect.parent, false);
		}

		// 复制锚点和变换，确保完全对齐
		syncToButton(includeScale);

		// 放到按钮之前（更小索引），确保渲染在按钮整个物体身后
		int buttonIndex = buttonRect.GetSiblingIndex();
		behindRect.SetSiblingIndex(buttonIndex);

		// 忽略布局（避免被 Layout 组件排序/挤压）
		var layout = behindRect.GetComponent<LayoutElement>();
		if (layout == null)
		{
			layout = behindRect.gameObject.AddComponent<LayoutElement>();
		}
		layout.ignoreLayout = true;

		// 不阻挡点击
		var graphic = behindRect.GetComponent<Graphic>();
		if (graphic != null)
		{
			graphic.raycastTarget = false;
		}
	}

	private void syncToButton(bool includeScale)
	{
		behindRect.anchorMin = buttonRect.anchorMin;
		behindRect.anchorMax = buttonRect.anchorMax;
		behindRect.pivot = buttonRect.pivot;
		behindRect.anchoredPosition = buttonRect.anchoredPosition;
		behindRect.sizeDelta = buttonRect.sizeDelta;
		behindRect.localRotation = buttonRect.localRotation;
		if (includeScale || syncScale)
		{
			behindRect.localScale = buttonRect.localScale;
		}
	}
}


