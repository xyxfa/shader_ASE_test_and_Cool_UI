using UnityEngine;

/// <summary>
/// 在指定 BoxCollider2D 内移动摄像机，并将位置严格钳制在盒体形状内部（支持旋转/缩放）。
/// - 将此脚本挂到摄像机上；把 Bounds 指向一个 BoxCollider2D。
/// - 仅在 XY 平面移动（2D）。
/// </summary>
public class BoxBoundsCameraMover2D : MonoBehaviour
{
	[Header("移动设置(2D)")]
	[SerializeField] private float moveSpeed = 8f;

	[Header("边界(使用BoxCollider2D)")]
	[SerializeField] private BoxCollider2D bounds;
	[SerializeField] private bool showBoundsGizmos = true;

	private Vector3 targetPosition;

	void Start()
	{
		targetPosition = transform.position;
		ClampImmediate();
	}

	void Update()
	{
		float h = Input.GetAxisRaw("Horizontal");
		float v = Input.GetAxisRaw("Vertical");
		Vector2 input = new Vector2(h, v);
		if (input.sqrMagnitude > 1f) input.Normalize();

		Vector2 delta = input * moveSpeed * Time.deltaTime;
		targetPosition.x += delta.x;
		targetPosition.y += delta.y;

		ClampTargetPositionRotated();
		transform.position = targetPosition;
	}

	// 将 targetPosition 钳制到 BoxCollider2D 内部（考虑旋转/缩放）
	private void ClampTargetPositionRotated()
	{
		if (bounds == null) return;
		Transform bt = bounds.transform;
		Vector3 local = bt.InverseTransformPoint(targetPosition);
		Vector2 half = bounds.size * 0.5f;
		Vector2 minLocal = bounds.offset - half;
		Vector2 maxLocal = bounds.offset + half;

		local.x = Mathf.Clamp(local.x, minLocal.x, maxLocal.x);
		local.y = Mathf.Clamp(local.y, minLocal.y, maxLocal.y);

		Vector3 clampedWorld = bt.TransformPoint(local);
		targetPosition = new Vector3(clampedWorld.x, clampedWorld.y, targetPosition.z);
	}

	private void ClampImmediate()
	{
		if (bounds == null) return;
		Transform bt = bounds.transform;
		Vector3 local = bt.InverseTransformPoint(transform.position);
		Vector2 half = bounds.size * 0.5f;
		Vector2 minLocal = bounds.offset - half;
		Vector2 maxLocal = bounds.offset + half;

		local.x = Mathf.Clamp(local.x, minLocal.x, maxLocal.x);
		local.y = Mathf.Clamp(local.y, minLocal.y, maxLocal.y);

		Vector3 clampedWorld = bt.TransformPoint(local);
		transform.position = new Vector3(clampedWorld.x, clampedWorld.y, transform.position.z);
		targetPosition = transform.position;
	}

	public void SetBounds(BoxCollider2D newBounds)
	{
		bounds = newBounds;
		ClampImmediate();
	}

	void OnDrawGizmos()
	{
		if (!showBoundsGizmos || bounds == null) return;
		Gizmos.color = Color.yellow;

		Transform bt = bounds.transform;
		Vector2 half = bounds.size * 0.5f;
		Vector2 minLocal = bounds.offset - half;
		Vector2 maxLocal = bounds.offset + half;

		Vector3 p0 = bt.TransformPoint(new Vector3(minLocal.x, minLocal.y, 0f));
		Vector3 p1 = bt.TransformPoint(new Vector3(maxLocal.x, minLocal.y, 0f));
		Vector3 p2 = bt.TransformPoint(new Vector3(maxLocal.x, maxLocal.y, 0f));
		Vector3 p3 = bt.TransformPoint(new Vector3(minLocal.x, maxLocal.y, 0f));

		Gizmos.DrawLine(p0, p1);
		Gizmos.DrawLine(p1, p2);
		Gizmos.DrawLine(p2, p3);
		Gizmos.DrawLine(p3, p0);
	}
}


