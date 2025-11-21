using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 让 BoxCollider2D 之外的物体不可见（禁用其 Renderer），仅显示盒体内。
/// - 将此脚本挂到含有 BoxCollider2D 的物体上（bounds 可不填，默认取本物体上的）。
/// - 使用 Physics2D.OverlapBoxAll 在 2D 中获取盒体内的碰撞体。
/// - 设置 affectedLayers 为需要被控制的层（不要包含 UI 层）。
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class BoxVisibilityCuller2D : MonoBehaviour
{
	[Header("范围(使用BoxCollider2D)")]
	[SerializeField] private BoxCollider2D bounds;
	[SerializeField] private bool showBoundsGizmos = true;

	[Header("可见性设置")]
	[SerializeField] private LayerMask affectedLayers = ~0;
	[SerializeField] private bool includeChildRenderers = true;
	[SerializeField] private float updateInterval = 0.25f;

	private readonly HashSet<Renderer> insideRenderers = new HashSet<Renderer>();

	void Start()
	{
		if (bounds == null) bounds = GetComponent<BoxCollider2D>();
		StartCoroutine(CullLoop());
	}

	private IEnumerator CullLoop()
	{
		var wait = new WaitForSeconds(updateInterval);
		while (true)
		{
			UpdateVisibility();
			yield return wait;
		}
	}

	private void UpdateVisibility()
	{
		if (bounds == null) return;

		Transform bt = bounds.transform;
		Vector2 size = bounds.size;
		Vector2 center = (Vector2)bt.TransformPoint(bounds.offset);
		float angle = bt.eulerAngles.z;

		Collider2D[] cols = Physics2D.OverlapBoxAll(center, size, angle, affectedLayers);

		insideRenderers.Clear();
		for (int i = 0; i < cols.Length; i++)
		{
			var col = cols[i];
			if (col == null) continue;
			CollectRenderers(col.gameObject, insideRenderers);
		}

		Renderer[] allRenderers = Object.FindObjectsOfType<Renderer>();
		for (int i = 0; i < allRenderers.Length; i++)
		{
			Renderer r = allRenderers[i];
			if (r == null) continue;
			if (((1 << r.gameObject.layer) & affectedLayers.value) == 0) continue;
			bool shouldBeVisible = insideRenderers.Contains(r);
			r.enabled = shouldBeVisible;
		}
	}

	private void CollectRenderers(GameObject root, HashSet<Renderer> set)
	{
		if (includeChildRenderers)
		{
			root.GetComponentsInChildren(true, s_tmpRenderers);
			for (int i = 0; i < s_tmpRenderers.Count; i++)
			{
				if (s_tmpRenderers[i] != null) set.Add(s_tmpRenderers[i]);
			}
			s_tmpRenderers.Clear();
		}
		else
		{
			Renderer r = root.GetComponent<Renderer>();
			if (r != null) set.Add(r);
		}
	}

	private static readonly List<Renderer> s_tmpRenderers = new List<Renderer>(64);

	void OnDrawGizmos()
	{
		if (!showBoundsGizmos)
			return;
		BoxCollider2D b = bounds != null ? bounds : GetComponent<BoxCollider2D>();
		if (b == null) return;

		Transform bt = b.transform;
		Vector2 half = b.size * 0.5f;
		Vector2 minLocal = b.offset - half;
		Vector2 maxLocal = b.offset + half;

		Vector3 p0 = bt.TransformPoint(new Vector3(minLocal.x, minLocal.y, 0f));
		Vector3 p1 = bt.TransformPoint(new Vector3(maxLocal.x, minLocal.y, 0f));
		Vector3 p2 = bt.TransformPoint(new Vector3(maxLocal.x, maxLocal.y, 0f));
		Vector3 p3 = bt.TransformPoint(new Vector3(minLocal.x, maxLocal.y, 0f));

		Gizmos.color = Color.cyan;
		Gizmos.DrawLine(p0, p1);
		Gizmos.DrawLine(p1, p2);
		Gizmos.DrawLine(p2, p3);
		Gizmos.DrawLine(p3, p0);
	}
}


