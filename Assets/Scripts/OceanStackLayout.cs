using UnityEngine;

/// <summary>
/// 将一组“近到远”的海洋切片沿 Z 轴均匀排布，并可按距离做纵向缩放。
/// - 推荐配合透视相机与 Transparent Sort = Perspective 使用；
/// - 若不改全局透明排序，可启用 forceSortingOrder 以保证近处覆盖远处。
///
/// 用法：
/// 1) 将脚本挂在一个父物体；
/// 2) 按“近到远”的顺序把切片 Transform 拖入 slicesNearToFar；
/// 3) 在编辑器中调整 nearZ/farZ/nearScaleY/farScaleY/deltaY；
/// 4) 如需强制排序，勾选 forceSortingOrder。
/// </summary>
[ExecuteAlways]
public class OceanStackLayout : MonoBehaviour
{
	[SerializeField] private Transform[] slicesNearToFar;
	[SerializeField] private float nearZ = 3f;
	[SerializeField] private float farZ = 30f;
	[SerializeField] private float deltaY = 0.3f; // 每片上移量，可为 0
	[SerializeField] private float nearScaleY = 1.8f;
	[SerializeField] private float farScaleY = 0.6f;
	[SerializeField] private bool forceSortingOrder = false;
	[SerializeField] private int baseOrder = 0;

	private void OnValidate()
	{
		Apply();
	}

	private void Update()
	{
		#if UNITY_EDITOR
		// 在编辑器中，非运行态也持续应用，便于所见即所得
		if (!Application.isPlaying)
		{
			Apply();
		}
		#endif
	}

	/// <summary>
	/// 按参数布置切片的位置、缩放与可选的排序。
	/// </summary>
	public void Apply()
	{
		if (slicesNearToFar == null || slicesNearToFar.Length == 0)
		{
			return;
		}

		int count = slicesNearToFar.Length;
		Transform firstValid = null;
		for (int i = 0; i < count; i++)
		{
			if (slicesNearToFar[i] != null)
			{
				firstValid = slicesNearToFar[i];
				break;
			}
		}

		if (firstValid == null)
		{
			return;
		}

		for (int i = 0; i < count; i++)
		{
			Transform t = slicesNearToFar[i];
			if (t == null) continue;

			float u = count == 1 ? 0f : (float)i / (count - 1); // 0 = 近, 1 = 远

			// 1) Z 等距分布
			float z = Mathf.Lerp(nearZ, farZ, u);
			Vector3 pos = t.position;
			pos.z = z;
			pos.y = firstValid.position.y + i * deltaY; // 轻微上坡，避免缝
			t.position = pos;

			// 2) Y 方向透视压缩（近高远扁）
			Vector3 scale = t.localScale;
			scale.y = Mathf.Lerp(nearScaleY, farScaleY, u);
			t.localScale = scale;

			// 3) 可选：强制排序。远的先画，近的后画。
			if (forceSortingOrder)
			{
				SpriteRenderer renderer = t.GetComponent<SpriteRenderer>();
				if (renderer != null)
				{
					renderer.sortingOrder = baseOrder + i;
				}
			}
		}
	}
}


