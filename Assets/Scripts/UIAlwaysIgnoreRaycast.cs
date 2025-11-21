using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// 将该物体永远视为“不可阻挡点击”的 UI：
/// - ICanvasRaycastFilter 始终返回 true 表示通过（不拦截）
/// - 自动将本节点及其所有 Graphic 的 raycastTarget 关闭
/// - 若存在 CanvasGroup，设置 blocksRaycasts=false
/// 将此脚本挂在你的律动边框对象上即可。
/// </summary>
public class UIAlwaysIgnoreRaycast : MonoBehaviour, ICanvasRaycastFilter
{
	public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
	{
		return false; // 永远不拦截
	}

	private void Awake()
	{
		var graphics = GetComponentsInChildren<Graphic>(true);
		for (int i = 0; i < graphics.Length; i++)
		{
			graphics[i].raycastTarget = false;
		}

		var cg = GetComponent<CanvasGroup>();
		if (cg == null)
		{
			cg = gameObject.AddComponent<CanvasGroup>();
		}
		cg.blocksRaycasts = false;
		cg.interactable = false;
	}
}


