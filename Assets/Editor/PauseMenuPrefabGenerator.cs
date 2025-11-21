using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class PauseMenuPrefabGenerator
{
	[MenuItem("Tools/Create Pause Menu Prefab", priority = 10)]
	public static void CreatePrefab()
	{
		// Ensure folder
		if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
		{
			AssetDatabase.CreateFolder("Assets", "Prefabs");
		}

		string prefabPath = "Assets/Prefabs/PauseMenu.prefab";
		var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
		if (existing != null)
		{
			if (!EditorUtility.DisplayDialog("Overwrite Prefab?", "已经存在 PauseMenu.prefab，是否覆盖？", "覆盖", "取消"))
			{
				Selection.activeObject = existing;
				EditorGUIUtility.PingObject(existing);
				return;
			}
		}

		// Build hierarchy under a root for easy drag-and-drop
		var root = new GameObject("PauseMenu");

		// Add controller on root
		var controller = root.AddComponent<PauseMenuController>();

		// Canvas
		var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
		canvasGo.transform.SetParent(root.transform, false);
		var canvas = canvasGo.GetComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		var scaler = canvasGo.GetComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920, 1080);
		scaler.matchWidthOrHeight = 0.5f;

		// PauseRoot
		var pauseRoot = new GameObject("PauseRoot", typeof(RectTransform), typeof(CanvasGroup));
		pauseRoot.transform.SetParent(canvasGo.transform, false);
		var rootRt = pauseRoot.GetComponent<RectTransform>();
		rootRt.anchorMin = Vector2.zero;
		rootRt.anchorMax = Vector2.one;
		rootRt.offsetMin = Vector2.zero;
		rootRt.offsetMax = Vector2.zero;
		var cg = pauseRoot.GetComponent<CanvasGroup>();
		cg.alpha = 0f;
		cg.interactable = false;
		cg.blocksRaycasts = false;

		// Overlay
		var overlayGo = new GameObject("Overlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
		overlayGo.transform.SetParent(pauseRoot.transform, false);
		var overlayRt = overlayGo.GetComponent<RectTransform>();
		overlayRt.anchorMin = Vector2.zero;
		overlayRt.anchorMax = Vector2.one;
		overlayRt.offsetMin = Vector2.zero;
		overlayRt.offsetMax = Vector2.zero;
		var overlay = overlayGo.GetComponent<Image>();
		overlay.color = new Color(0f, 0f, 0f, 0.65f);
		overlay.raycastTarget = true;

		// Left & Right Characters (multiple)
		RectTransform MakeChar(Transform parent, string name, float rotationZ, float y)
		{
			var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			go.transform.SetParent(parent, false);
			var rt = go.GetComponent<RectTransform>();
			rt.anchorMin = new Vector2(0.5f, 0.5f);
			rt.anchorMax = new Vector2(0.5f, 0.5f);
			rt.pivot = new Vector2(0.5f, 0.5f);
			rt.sizeDelta = new Vector2(300f, 300f);
			rt.anchoredPosition = new Vector2(0f, y);
			rt.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
			var img = go.GetComponent<Image>();
			img.preserveAspect = true;
			img.color = new Color(0.8f, 0.8f, 0.8f, 1f);
			return rt;
		}

		var leftList = new System.Collections.Generic.List<RectTransform>();
		var rightList = new System.Collections.Generic.List<RectTransform>();
		float[] rows = new float[] { 180f, 0f, -180f };
		for (int i = 0; i < rows.Length; i++)
		{
			leftList.Add(MakeChar(pauseRoot.transform, "LeftCharacter_" + i, -18f, rows[i]));
			rightList.Add(MakeChar(pauseRoot.transform, "RightCharacter_" + i, 18f, rows[i]));
		}

		// Menu Panel
		var panelGo = new GameObject("MenuPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
		panelGo.transform.SetParent(pauseRoot.transform, false);
		var panelRt = panelGo.GetComponent<RectTransform>();
		panelRt.anchorMin = new Vector2(0.5f, 0.5f);
		panelRt.anchorMax = new Vector2(0.5f, 0.5f);
		panelRt.pivot = new Vector2(0.5f, 0.5f);
		panelRt.sizeDelta = new Vector2(420f, 300f);
		var panelImg = panelGo.GetComponent<Image>();
		panelImg.color = new Color(1f, 1f, 1f, 0.9f);

		// Layout container in panel
		var layoutGo = new GameObject("Layout", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
		layoutGo.transform.SetParent(panelGo.transform, false);
		var layoutRt = layoutGo.GetComponent<RectTransform>();
		layoutRt.anchorMin = new Vector2(0.5f, 0.5f);
		layoutRt.anchorMax = new Vector2(0.5f, 0.5f);
		layoutRt.pivot = new Vector2(0.5f, 0.5f);
		layoutRt.sizeDelta = new Vector2(380f, 260f);
		var vlg = layoutGo.GetComponent<VerticalLayoutGroup>();
		vlg.spacing = 16f;
		vlg.childControlWidth = true;
		vlg.childControlHeight = true;
		vlg.childForceExpandWidth = true;
		vlg.childForceExpandHeight = false;
		vlg.padding = new RectOffset(20, 20, 20, 20);
		var fitter = layoutGo.GetComponent<ContentSizeFitter>();
		fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
		fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

		// Button factory
		Button CreateButton(string label)
		{
			var btnGo = new GameObject(label + "_Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
			btnGo.transform.SetParent(layoutGo.transform, false);
			var img = btnGo.GetComponent<Image>();
			img.color = new Color(0.15f, 0.15f, 0.15f, 1f);
			var btn = btnGo.GetComponent<Button>();
			btn.transition = Selectable.Transition.ColorTint;
			var colors = btn.colors;
			colors.highlightedColor = img.color * 1.2f;
			colors.pressedColor = img.color * 0.9f;
			colors.selectedColor = img.color * 1.2f;
			colors.colorMultiplier = 1f;
			btn.colors = colors;

			var textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
			textGo.transform.SetParent(btnGo.transform, false);
			var rt = textGo.GetComponent<RectTransform>();
			rt.anchorMin = Vector2.zero;
			rt.anchorMax = Vector2.one;
			rt.offsetMin = new Vector2(12f, 8f);
			rt.offsetMax = new Vector2(-12f, -8f);
			var labelText = textGo.GetComponent<Text>();
			labelText.text = label;
			labelText.color = Color.white;
			labelText.alignment = TextAnchor.MiddleCenter;
			labelText.fontSize = 26;

			var btnRt = btnGo.GetComponent<RectTransform>();
			btnRt.sizeDelta = new Vector2(0f, 64f);
			btnRt.anchorMin = new Vector2(0f, 1f);
			btnRt.anchorMax = new Vector2(1f, 1f);
			btnRt.pivot = new Vector2(0.5f, 0.5f);

			return btn;
		}

		var resumeBtn = CreateButton("继续");
		var exitBtn = CreateButton("退出");

		// Wire controller refs
		controller.canvas = canvas;
		controller.rootGroup = cg;
		controller.overlay = overlay;
		controller.leftCharacters = leftList.ToArray();
		controller.rightCharacters = rightList.ToArray();
		controller.menuPanel = panelRt;
		controller.resumeButton = resumeBtn;
		controller.exitButton = exitBtn;

		// Save prefab (compatible with multiple Unity versions)
		GameObject prefab;
		#if UNITY_2018_3_OR_NEWER
		prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
		UnityEngine.Object.DestroyImmediate(root);
		#else
		prefab = PrefabUtility.CreatePrefab(prefabPath, root);
		UnityEngine.Object.DestroyImmediate(root);
		#endif
		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Selection.activeObject = prefab;
		EditorGUIUtility.PingObject(prefab);
		EditorUtility.DisplayDialog("Prefab Created", "已生成: " + prefabPath, "确定");
	}
}


