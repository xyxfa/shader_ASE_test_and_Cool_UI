using UnityEngine;

/// <summary>
/// Assigns a texture to a specific material property on a SpriteRenderer or Renderer
/// using MaterialPropertyBlock (per-renderer), avoiding Shader.SetGlobal* usage.
/// </summary>
public class SetBackgroundTexture : MonoBehaviour
{
	[Tooltip("Texture assigned to the shader property (per renderer)")]
	public Texture backgroundTexture;

	[Tooltip("Shader texture property name on the material/shader")] 
	public string texturePropertyName = "_BackgroundTex";

	[Tooltip("Apply every frame (useful if the texture is a RenderTexture that updates)")]
	public bool setEveryFrame = true;

	private SpriteRenderer spriteRenderer;
	private Renderer meshRenderer;
	private MaterialPropertyBlock materialPropertyBlock;
	private int texturePropertyId;

	private void Awake()
	{
		spriteRenderer = GetComponent<SpriteRenderer>();
		meshRenderer = GetComponent<Renderer>();
		materialPropertyBlock = new MaterialPropertyBlock();
		texturePropertyId = Shader.PropertyToID(texturePropertyName);
		Apply();
	}

	private void LateUpdate()
	{
		if (setEveryFrame)
		{
			Apply();
		}
	}

	private void OnValidate()
	{
		// Keep the cached property id in sync when edited in inspector
		texturePropertyId = Shader.PropertyToID(texturePropertyName);
		if (!Application.isPlaying)
		{
			// In editor, try to apply immediately for quicker feedback
			if (materialPropertyBlock == null)
			{
				materialPropertyBlock = new MaterialPropertyBlock();
			}
			Apply();
		}
	}

	/// <summary>
/// Apply the texture to the renderer via MaterialPropertyBlock.
/// </summary>
	public void Apply()
	{
		if (spriteRenderer != null)
		{
			spriteRenderer.GetPropertyBlock(materialPropertyBlock);
			materialPropertyBlock.SetTexture(texturePropertyId, backgroundTexture);
			spriteRenderer.SetPropertyBlock(materialPropertyBlock);
			return;
		}

		if (meshRenderer != null)
		{
			meshRenderer.GetPropertyBlock(materialPropertyBlock);
			materialPropertyBlock.SetTexture(texturePropertyId, backgroundTexture);
			meshRenderer.SetPropertyBlock(materialPropertyBlock);
		}
	}

	/// <summary>
/// Convenience method to set the texture at runtime and apply immediately.
/// </summary>
	public void SetTexture(Texture texture)
	{
		backgroundTexture = texture;
		Apply();
	}
}


