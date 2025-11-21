using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;

public class PauseMenuController : MonoBehaviour
{
	[Header("Manual References (全部为必填)")]
	public Canvas canvas;
	public CanvasGroup rootGroup; // 挂在整个暂停UI根节点上（用于整体显隐、拦截点击）
	public Image overlay;         // 全屏半透明黑色
	public RectTransform[] leftCharacters;  // 左侧可配置多张
	public RectTransform[] rightCharacters; // 右侧可配置多张
	public RectTransform menuPanel;
	public Button resumeButton;
	public Button exitButton;

	[Header("Side Characters Layout")]
	[Range(0f, 45f)] public float sideCharacterAngle = 18f;
	[Min(0f)] public float sideCharacterHorizontalInset = 160f; // 角色最终离左右边的内收
	[Min(0f)] public float sideCharacterSlideDistance = 320f;   // 角色从屏外滑入的距离
	public bool overrideRotationAngles = false; // 若为true，脚本会用统一角度覆盖；false则尊重场景设置

	[Header("Overlay & Transition")]
	public Color overlayTargetColor = new Color(0f, 0f, 0f, 0.65f);
	[Min(0.05f)] public float transitionDuration = 0.35f;
	public AnimationCurve moveEase = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
	public AnimationCurve scaleEase = new AnimationCurve(
		new Keyframe(0f, 0f, 0f, 2.5f),
		new Keyframe(0.6f, 1.1f, 0f, 0f),
		new Keyframe(1f, 1f, 0f, 0f)
	);

	[Header("Menu Panel Diagonal Enter (右下角斜向进入)")]
	public bool diagonalEnterEnabled = true;
	public Vector2 diagonalEnterOffset = new Vector2(420f, -260f);
	public float diagonalRotateStartDeg = -90f;
	public Ease diagonalPosEase = Ease.OutCubic;
	public Ease diagonalRotEase = Ease.OutCubic;
	public bool diagonalAutoOffset = true; // 自动计算确保完全在屏外
	[Min(0f)] public float diagonalEdgePadding = 80f; // 离屏外的安全边距

	[Header("Sync Timing (统一速度与时序)")]
	public bool syncEnterTiming = true; // 菜单与两侧角色同时出现
	[Min(0.05f)] public float enterDuration = 0.6f; // 统一入场时长
	[Min(0f)] public float syncedStagger = 0f; // 同步时的错峰（通常为0）

	[Header("DOTween Settings")]
	public bool useDOTween = true;
	[Min(0f)] public float perItemStagger = 0.06f;

	[Header("Button Hover Animation (指针悬停放大按钮，文字不变)")]
	public bool enableButtonHover = true;
	public Vector3 hoverScale = new Vector3(1.12f, 1.06f, 1f); // X 更大 => 变长
	[Min(0.01f)] public float hoverDuration = 0.15f;
	public Ease hoverEase = Ease.OutQuad;
	public Ease hoverOutEase = Ease.InQuad;
	
	[Header("Button Hover Color (悬停时按钮和文字变色)")]
	public bool enableColorChange = true;
	public Color hoverTextColor = Color.white; // 悬停时的文字颜色
	public Color hoverBackgroundColor = new Color(1f, 0.8f, 0.2f, 1f); // 悬停时的背景颜色
	[Min(0.01f)] public float colorChangeDuration = 0.3f; // 颜色变化时长
	public Ease colorChangeEase = Ease.OutCubic; // 颜色变化缓动

	[Header("Button Border Pulse (按钮背后律动边框)")]
	public bool enableBorderPulse = true;
	public Sprite borderSprite; // 边框图片（留空则使用纯色）
	public Color borderColor = new Color(1f, 1f, 1f, 1f); // 边框颜色
	public Image.Type borderImageType = Image.Type.Sliced; // 图片类型：Simple/Sliced/Tiled/Filled
	public Vector2 borderSizeOffset = new Vector2(20f, 20f); // 边框比按钮大多少
	[Min(0.1f)] public float pulseSpeedX = 0.6f; // X轴律动速度（左右）
	[Min(0.1f)] public float pulseSpeedY = 0.25f; // Y轴律动速度（上下）- 非常快
	[Range(0.7f, 1.3f)] public float pulseScaleXMin = 0.93f; // X轴最小缩放
	[Range(0.7f, 1.3f)] public float pulseScaleXMax = 1.07f; // X轴最大缩放
	[Range(0.7f, 1.3f)] public float pulseScaleYMin = 0.80f; // Y轴最小缩放 - 非常明显
	[Range(0.7f, 1.3f)] public float pulseScaleYMax = 1.20f; // Y轴最大缩放 - 非常明显

	[Header("Button Hover Character (悬停时面板右下角出现人物)")]
	public bool enableHoverCharacter = true;
	public Vector2 characterSize = new Vector2(150f, 150f); // 人物大小
	public Vector2 characterOffset = new Vector2(-80f, 20f); // 人物相对于面板右下角的偏移（负X=向左，正Y=向上）
	[Min(0.01f)] public float characterAppearDuration = 0.6f; // 人物出现时长
	public AnimationCurve characterScaleCurve = new AnimationCurve(
		new Keyframe(0f, 0f, 2.5f, 2.5f),   // 起始：快速开始（高切线值）
		new Keyframe(0.7f, 0.9f, 0.5f, 0.5f), // 中段：速度减缓
		new Keyframe(1f, 1f, 0f, 0f)        // 结束：缓慢到达（低切线值）
	); // 人物缩放曲线（控制速度变化：先快后慢的拉伸效果）
	[Range(-45f, 45f)] public float characterRotationAngle = -5f; // 人物旋转角度（负值=逆时针，正值=顺时针）
	public Ease characterRotationEase = Ease.OutBack; // 旋转缓动曲线
	
	[System.Serializable]
	public class ButtonCharacterConfig
	{
		public Button button;
		public Sprite characterSprite; // 该按钮对应的人物图片
	}
	
	[Header("Button Character Mapping (按钮与人物图片的映射)")]
	public List<ButtonCharacterConfig> buttonCharacters = new List<ButtonCharacterConfig>();

	[Header("Left Character Scale Enter (先统一缩放，再Y轴拉伸)")]
	[Range(0.01f, 1f)] public float leftUniformScaleFrom = 0.2f;
	[Range(0.01f, 1f)] public float leftYStretchFrom = 0.6f;
	[Min(0.01f)] public float leftUniformDuration = 0.25f;
	[Min(0.01f)] public float leftYStretchDuration = 0.35f;
	public Ease leftUniformEase = Ease.OutCubic;
	public Ease leftYStretchEase = Ease.OutQuad;
	public bool forceFromScaleOnShow = true; // true 时会在播放前强制置入起始缩放

	[Header("Side Backdrop (左侧人物下的斜黑背景)")]
	public Transform sideBackdropParent; // 建议拖入 PauseMenu/Canvas/PauseRoot/Canvas/SideCharacters
	public RectTransform sideBackdrop;   // 可留空，运行时自动创建
	public Color sideBackdropColor = new Color(0f, 0f, 0f, 0.5f);
	public Vector2 sideBackdropSize = new Vector2(700f, 350f);
	public Vector2 sideBackdropOffset = new Vector2(0f, 40f);
	public float sideBackdropRotation = -20f;
	public Vector2 sideBackdropSlideOffset = new Vector2(-60f, -40f); // 出入场位移量

	public bool IsShowing => _isShowing; // 公开属性供其他脚本访问暂停状态
	bool _isShowing;
	float _savedTimeScale = 1f;
	Coroutine _animRoutine;
	bool _cachedFinal;
	Vector2[] _leftFinalPos;
	Vector2[] _rightFinalPos;
	Vector3[] _leftTargetScales;
	Vector2 _menuFinalPos;
	Vector3 _menuFinalEuler;
	Vector3 _menuFinalScale;
	Vector2 _backdropFinalPos;

	class HoverAnimState
	{
		public Transform buttonTransform;
		public Transform labelTransform; // TMP_Text 或 Text 的 RectTransform
		public Vector3 buttonInitialScale;
		public Vector3 labelInitialScale;
		public RectTransform borderTransform; // 边框
		public RectTransform buttonRect; // 按钮的RectTransform（用于位置同步）
		public Tween pulseTween; // 律动动画的引用
		public bool isHovering; // 是否正在悬停
		
		// 颜色变化相关
		public TMP_Text tmpText; // TextMeshPro文字组件
		public Text legacyText; // 传统Text组件
		public Image buttonBackground; // 按钮背景图片
		public Color initialTextColor; // 初始文字颜色
		public Color initialBackgroundColor; // 初始背景颜色
		
		// 按钮对应的人物图片
		public Sprite characterSprite; // 该按钮对应的人物图片
	}

	readonly Dictionary<Button, HoverAnimState> _hoverStates = new Dictionary<Button, HoverAnimState>();
	Transform _borderContainer; // 边框容器，放在MenuPanel层级
	RectTransform _sharedCharacter; // 共享的人物显示对象，固定在面板右下角
	Image _sharedCharacterImage; // 共享人物的Image组件
	Tween _currentCharacterTween; // 当前人物的动画引用，用于避免动画冲突

	void Awake()
	{
		CreateBorderContainer();
		CreateSharedCharacter();
		BindButtons();
		SetupAllButtonHovers();
		ApplyCharacterAngles();
		CacheFinalTransforms();
		EnsureSideBackdrop();
		HideImmediate();
	}

	void LateUpdate()
	{
		// 实时同步所有边框的位置到按钮位置
		if (enableBorderPulse)
		{
			foreach (var kvp in _hoverStates)
			{
				var state = kvp.Value;
				if (state.isHovering && state.borderTransform != null && state.buttonRect != null)
				{
					SyncBorderPosition(state);
				}
			}
		}
	}

	void CreateBorderContainer()
	{
		// 在MenuPanel下创建一个专门的边框容器
		if (menuPanel != null)
		{
			var containerGO = new GameObject("ButtonBorders", typeof(RectTransform));
			containerGO.transform.SetParent(menuPanel, false);
			containerGO.transform.SetAsFirstSibling(); // 放在最底层，确保在所有按钮背后
			
			var containerRT = containerGO.GetComponent<RectTransform>();
			containerRT.anchorMin = Vector2.zero;
			containerRT.anchorMax = Vector2.one;
			containerRT.offsetMin = Vector2.zero;
			containerRT.offsetMax = Vector2.zero;
			
			_borderContainer = containerGO.transform;
		}
	}

	void CreateSharedCharacter()
	{
		// 在MenuPanel下创建一个共享的人物显示对象，固定在面板右下角
		if (enableHoverCharacter && menuPanel != null)
		{
			var characterGO = new GameObject("SharedCharacter", typeof(RectTransform), typeof(Image));
			characterGO.transform.SetParent(menuPanel, false);
			characterGO.transform.SetAsLastSibling(); // 放在最顶层，确保在所有内容之上
			
			_sharedCharacter = characterGO.GetComponent<RectTransform>();
			
			// 锚点设置在右下角
			_sharedCharacter.anchorMin = new Vector2(1f, 0f);
			_sharedCharacter.anchorMax = new Vector2(1f, 0f);
			_sharedCharacter.pivot = new Vector2(0.5f, 0.5f); // pivot在中心，这样缩放时从中间缩放
			
			// 设置尺寸和偏移
			_sharedCharacter.sizeDelta = characterSize;
			_sharedCharacter.anchoredPosition = characterOffset;
			
			_sharedCharacterImage = characterGO.GetComponent<Image>();
			_sharedCharacterImage.raycastTarget = false;
			
			// 初始时隐藏（通过缩放为0和旋转）
			_sharedCharacter.localScale = Vector3.zero;
			_sharedCharacter.localEulerAngles = Vector3.zero;
		}
	}

	void OnEnable()
	{
		if (!_cachedFinal) CacheFinalTransforms();
	}

	void Update()
	{
		if (Input.GetKeyDown(KeyCode.Escape))
		{
			Toggle();
		}
	}

	public void Toggle()
	{
		if (!IsReady())
		{
			Debug.LogWarning("[PauseMenuController] 手动引用未完整绑定。");
			return;
		}
		if (_isShowing) Hide(); else Show();
	}

	public void Show()
	{
		if (!IsReady()) return;
		if (_animRoutine != null) StopCoroutine(_animRoutine);
		_isShowing = true;
		_savedTimeScale = Time.timeScale;
		Time.timeScale = 0f;
		if (useDOTween)
		{
			PlayShowTweens();
		}
		else
		{
			_animRoutine = StartCoroutine(AnimateShow());
		}
	}

	public void Hide()
	{
		if (!IsReady()) return;
		if (_animRoutine != null) StopCoroutine(_animRoutine);
		_isShowing = false;
		if (useDOTween)
		{
			PlayHideTweens(() => { Time.timeScale = _savedTimeScale; });
		}
		else
		{
			_animRoutine = StartCoroutine(AnimateHide(() =>
			{
				Time.timeScale = _savedTimeScale;
			}));
		}
	}

	bool IsReady()
	{
		if (canvas == null || rootGroup == null || overlay == null || menuPanel == null || resumeButton == null || exitButton == null) return false;
		if (leftCharacters == null || leftCharacters.Length == 0) return false;
		if (rightCharacters == null || rightCharacters.Length == 0) return false;
		for (int i = 0; i < leftCharacters.Length; i++) if (leftCharacters[i] == null) return false;
		for (int i = 0; i < rightCharacters.Length; i++) if (rightCharacters[i] == null) return false;
		return true;
	}

	void CacheFinalTransforms()
	{
		if (leftCharacters != null)
		{
			_leftFinalPos = new Vector2[leftCharacters.Length];
			_leftTargetScales = new Vector3[leftCharacters.Length];
			for (int i = 0; i < leftCharacters.Length; i++)
			{
				var rt = leftCharacters[i];
				if (rt == null) continue;
				_leftFinalPos[i] = rt.anchoredPosition;
				_leftTargetScales[i] = rt.localScale;
			}
		}
		if (rightCharacters != null)
		{
			_rightFinalPos = new Vector2[rightCharacters.Length];
			for (int i = 0; i < rightCharacters.Length; i++)
			{
				var rt = rightCharacters[i];
				if (rt == null) continue;
				_rightFinalPos[i] = rt.anchoredPosition;
			}
		}
		if (menuPanel != null)
		{
			_menuFinalPos = menuPanel.anchoredPosition;
			_menuFinalEuler = menuPanel.localEulerAngles;
			_menuFinalScale = menuPanel.localScale;
		}
		if (sideBackdrop != null)
		{
			_backdropFinalPos = sideBackdropOffset;
		}
		_cachedFinal = true;
	}

	void EnsureSideBackdrop()
	{
		if (sideBackdrop == null && sideBackdropParent != null)
		{
			var go = new GameObject("BG_Diagonal", typeof(RectTransform), typeof(Image));
			go.transform.SetParent(sideBackdropParent, false);
			sideBackdrop = go.GetComponent<RectTransform>();
			var img = go.GetComponent<Image>();
			img.color = sideBackdropColor;
			img.raycastTarget = false;
			// 放到底层，确保在人物后面
			sideBackdrop.SetAsFirstSibling();
		}
		UpdateSideBackdropLayout();
	}

	void UpdateSideBackdropLayout()
	{
		if (sideBackdrop == null) return;
		// 左下角对齐
		sideBackdrop.anchorMin = new Vector2(0f, 0f);
		sideBackdrop.anchorMax = new Vector2(0f, 0f);
		sideBackdrop.pivot = new Vector2(0f, 0f);
		// 尺寸与偏移
		sideBackdrop.sizeDelta = sideBackdropSize;
		sideBackdrop.anchoredPosition = sideBackdropOffset;
		sideBackdrop.localEulerAngles = new Vector3(0f, 0f, sideBackdropRotation);
		var img2 = sideBackdrop.GetComponent<Image>();
		if (img2 != null) img2.color = sideBackdropColor;
		_backdropFinalPos = sideBackdropOffset;
	}

	void BindButtons()
	{
		if (resumeButton != null)
		{
			resumeButton.onClick.RemoveAllListeners();
			resumeButton.onClick.AddListener(() => Hide());
		}
		if (exitButton != null)
		{
			exitButton.onClick.RemoveAllListeners();
			exitButton.onClick.AddListener(() =>
			{
				#if UNITY_EDITOR
				UnityEditor.EditorApplication.isPlaying = false;
				#else
				Application.Quit();
				#endif
			});
		}
	}

	void SetupAllButtonHovers()
	{
		if (!enableButtonHover) return;
		if (resumeButton != null) SetupButtonHover(resumeButton);
		if (exitButton != null) SetupButtonHover(exitButton);
		
		// 也为 buttonCharacters 列表中的按钮设置悬停效果
		foreach (var config in buttonCharacters)
		{
			if (config.button != null && !_hoverStates.ContainsKey(config.button))
			{
				SetupButtonHover(config.button);
			}
		}
	}

	void SetupButtonHover(Button button)
	{
		if (button == null) return;
		var btnTransform = button.transform;
		Transform labelTransform = null;
		TMP_Text tmp = button.GetComponentInChildren<TMP_Text>(true);
		Text legacyText = null;
		
		if (tmp != null) 
		{
			labelTransform = tmp.transform;
		}
		else
		{
			legacyText = button.GetComponentInChildren<Text>(true);
			if (legacyText != null) labelTransform = legacyText.transform;
		}
		
		// 获取按钮背景Image
		Image btnBackground = button.GetComponent<Image>();
		
		// 保存初始颜色
		Color initialTextColor = Color.white;
		if (tmp != null) initialTextColor = tmp.color;
		else if (legacyText != null) initialTextColor = legacyText.color;
		
		Color initialBgColor = Color.white;
		if (btnBackground != null) initialBgColor = btnBackground.color;

		// 创建边框（放在独立的边框容器中，完全不受Layout影响）
		RectTransform borderRT = null;
		RectTransform btnRect = button.GetComponent<RectTransform>();
		
		if (enableBorderPulse && _borderContainer != null)
		{
			var borderGO = new GameObject("Border_" + button.name, typeof(RectTransform), typeof(Image));
			
			// 设置为边框容器的子节点，完全独立于按钮的层级
			borderGO.transform.SetParent(_borderContainer, false);
			
			borderRT = borderGO.GetComponent<RectTransform>();
			
			// 设置中心锚点，方便后续通过世界坐标定位
			borderRT.anchorMin = new Vector2(0.5f, 0.5f);
			borderRT.anchorMax = new Vector2(0.5f, 0.5f);
			borderRT.pivot = new Vector2(0.5f, 0.5f);
			
			// 设置尺寸
			if (btnRect != null)
			{
				borderRT.sizeDelta = btnRect.sizeDelta + borderSizeOffset;
			}
			else
			{
				borderRT.sizeDelta = new Vector2(200f, 80f) + borderSizeOffset;
			}
			
			var borderImg = borderGO.GetComponent<Image>();
			
			// 设置边框图片和属性
			if (borderSprite != null)
			{
				borderImg.sprite = borderSprite;
				borderImg.type = borderImageType;
			}
			
			borderImg.color = borderColor;
			borderImg.raycastTarget = false;
			
			// 初始时隐藏边框（通过缩放为0）
			borderRT.localScale = Vector3.zero;
		}

		// 从配置中获取该按钮对应的人物图片
		Sprite characterSprite = null;
		if (enableHoverCharacter)
		{
			foreach (var config in buttonCharacters)
			{
				if (config.button == button)
				{
					characterSprite = config.characterSprite;
					break;
				}
			}
		}

		var state = new HoverAnimState
		{
			buttonTransform = btnTransform,
			labelTransform = labelTransform,
			buttonInitialScale = btnTransform.localScale,
			labelInitialScale = labelTransform != null ? labelTransform.localScale : Vector3.one,
			borderTransform = borderRT,
			buttonRect = btnRect,
			isHovering = false,
			tmpText = tmp,
			legacyText = legacyText,
			buttonBackground = btnBackground,
			initialTextColor = initialTextColor,
			initialBackgroundColor = initialBgColor,
			characterSprite = characterSprite
		};
		_hoverStates[button] = state;

		var trigger = button.gameObject.GetComponent<EventTrigger>();
		if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();

		EventTrigger.Entry entryEnter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
		entryEnter.callback.AddListener(_ => OnButtonHoverEnter(button));
		trigger.triggers.Add(entryEnter);

		EventTrigger.Entry entryExit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
		entryExit.callback.AddListener(_ => OnButtonHoverExit(button));
		trigger.triggers.Add(entryExit);
	}

	void OnButtonHoverEnter(Button button)
	{
		if (!enableButtonHover || !_hoverStates.TryGetValue(button, out var state)) return;
		if (state.buttonTransform == null) return;
		DOTween.Kill(state.buttonTransform);
		if (state.labelTransform != null) DOTween.Kill(state.labelTransform);
		state.buttonTransform.DOScale(hoverScale, hoverDuration).SetEase(hoverEase).SetUpdate(true);
		if (state.labelTransform != null)
		{
			Vector3 inv = new Vector3(
				hoverScale.x != 0f ? 1f / hoverScale.x : 1f,
				hoverScale.y != 0f ? 1f / hoverScale.y : 1f,
				hoverScale.z != 0f ? 1f / hoverScale.z : 1f
			);
			Vector3 target = Vector3.Scale(state.labelInitialScale, inv);
			state.labelTransform.DOScale(target, hoverDuration).SetEase(hoverEase).SetUpdate(true);
		}
		
		// 颜色变化（使用更长的时间和平滑的缓动）
		if (enableColorChange)
		{
			// 文字变色
			if (state.tmpText != null)
			{
				DOTween.Kill(state.tmpText);
				state.tmpText.DOColor(hoverTextColor, colorChangeDuration).SetEase(colorChangeEase).SetUpdate(true);
			}
			else if (state.legacyText != null)
			{
				DOTween.Kill(state.legacyText);
				state.legacyText.DOColor(hoverTextColor, colorChangeDuration).SetEase(colorChangeEase).SetUpdate(true);
			}
			
			// 背景变色
			if (state.buttonBackground != null)
			{
				DOTween.Kill(state.buttonBackground);
				state.buttonBackground.DOColor(hoverBackgroundColor, colorChangeDuration).SetEase(colorChangeEase).SetUpdate(true);
			}
		}

		// 标记为悬停状态
		state.isHovering = true;

		// 启动边框律动动画
		if (enableBorderPulse && state.borderTransform != null)
		{
			// 立即同步一次位置
			SyncBorderPosition(state);
			
			// 停止之前的动画
			if (state.pulseTween != null && state.pulseTween.IsActive())
			{
				state.pulseTween.Kill();
			}
			DOTween.Kill(state.borderTransform);
			
			// 计算平均缩放值
			float avgScaleX = (pulseScaleXMin + pulseScaleXMax) / 2f;
			float avgScaleY = (pulseScaleYMin + pulseScaleYMax) / 2f;
			
			// 立即设置边框为平均缩放值（不用动画过渡，避免拉伸）
			state.borderTransform.localScale = new Vector3(avgScaleX, avgScaleY, 1f);
			
			// 然后开始不规则律动：X轴和Y轴分别控制
			if (state.borderTransform != null && state.isHovering)
			{
				// X轴律动（左右）- 平滑往返
				var seqX = DOTween.Sequence().SetUpdate(true);
				seqX.Append(state.borderTransform.DOScaleX(pulseScaleXMax, pulseSpeedX / 2f).SetEase(Ease.InOutSine));
				seqX.Append(state.borderTransform.DOScaleX(pulseScaleXMin, pulseSpeedX / 2f).SetEase(Ease.InOutSine));
				seqX.Append(state.borderTransform.DOScaleX(avgScaleX, pulseSpeedX / 2f).SetEase(Ease.InOutSine)); // 回到中间
				seqX.SetLoops(-1, LoopType.Restart);
				
				// Y轴律动（上下）- 平滑往返，延迟启动形成错开效果
				var seqY = DOTween.Sequence().SetUpdate(true);
				seqY.AppendInterval(pulseSpeedX / 4f); // 延迟四分之一周期
				seqY.Append(state.borderTransform.DOScaleY(pulseScaleYMax, pulseSpeedY / 2f).SetEase(Ease.InOutSine));
				seqY.Append(state.borderTransform.DOScaleY(pulseScaleYMin, pulseSpeedY / 2f).SetEase(Ease.InOutSine));
				seqY.Append(state.borderTransform.DOScaleY(avgScaleY, pulseSpeedY / 2f).SetEase(Ease.InOutSine)); // 回到中间
				seqY.SetLoops(-1, LoopType.Restart);
				
				// 保存序列的引用用于后续停止
				state.pulseTween = seqY;
			}
		}

		// 显示悬停人物（从中间缩放放大+旋转效果，固定在面板右下角）
		if (enableHoverCharacter && _sharedCharacter != null && _sharedCharacterImage != null && state.characterSprite != null)
		{
			// 停止之前的所有动画
			if (_currentCharacterTween != null && _currentCharacterTween.IsActive())
			{
				_currentCharacterTween.Kill();
				_currentCharacterTween = null;
			}
			DOTween.Kill(_sharedCharacter);
			
			// 检查是否需要先缩小当前图片（如果当前有图片在显示）
			bool needShrinkFirst = _sharedCharacter.localScale.x > 0.1f; // 如果当前缩放大于0.1，说明有图片在显示
			
			if (needShrinkFirst)
			{
				// 先快速缩小当前图片，然后再放大新图片
				var shrinkSeq = DOTween.Sequence().SetUpdate(true);
				shrinkSeq.Join(_sharedCharacter.DOScale(Vector3.zero, 0.15f).SetEase(Ease.InQuad));
				shrinkSeq.Join(_sharedCharacter.DOLocalRotate(Vector3.zero, 0.15f).SetEase(Ease.InQuad));
				_currentCharacterTween = shrinkSeq;
				
				// 缩小完成后，切换图片并放大（检查是否仍在悬停状态）
				shrinkSeq.OnComplete(() =>
				{
					_currentCharacterTween = null;
					if (_sharedCharacterImage != null && state.characterSprite != null && state.isHovering)
					{
						_sharedCharacterImage.sprite = state.characterSprite;
						_sharedCharacter.localScale = Vector3.zero;
						_sharedCharacter.localEulerAngles = Vector3.zero;
						
						var growSeq = DOTween.Sequence().SetUpdate(true);
						growSeq.Join(_sharedCharacter.DOScale(Vector3.one, characterAppearDuration).SetEase(characterScaleCurve));
						growSeq.Join(_sharedCharacter.DOLocalRotate(new Vector3(0f, 0f, characterRotationAngle), characterAppearDuration).SetEase(characterRotationEase));
						_currentCharacterTween = growSeq;
						
						growSeq.OnComplete(() => { _currentCharacterTween = null; });
					}
				});
			}
			else
			{
				// 当前没有图片显示，直接切换并放大
				_sharedCharacterImage.sprite = state.characterSprite;
				_sharedCharacter.localScale = Vector3.zero;
				_sharedCharacter.localEulerAngles = Vector3.zero;
				
				var seq = DOTween.Sequence().SetUpdate(true);
				seq.Join(_sharedCharacter.DOScale(Vector3.one, characterAppearDuration).SetEase(characterScaleCurve));
				seq.Join(_sharedCharacter.DOLocalRotate(new Vector3(0f, 0f, characterRotationAngle), characterAppearDuration).SetEase(characterRotationEase));
				_currentCharacterTween = seq;
				
				seq.OnComplete(() => { _currentCharacterTween = null; });
			}
		}
	}

	void SyncBorderPosition(HoverAnimState state)
	{
		if (state.borderTransform == null || state.buttonRect == null) return;
		
		// 使用世界坐标同步位置，确保精确对齐
		state.borderTransform.position = state.buttonRect.position;
	}

	void OnButtonHoverExit(Button button)
	{
		if (!_hoverStates.TryGetValue(button, out var state)) return;
		if (state.buttonTransform == null) return;
		
		state.isHovering = false; // 取消悬停状态
		
		DOTween.Kill(state.buttonTransform);
		if (state.labelTransform != null) DOTween.Kill(state.labelTransform);
		state.buttonTransform.DOScale(state.buttonInitialScale, hoverDuration).SetEase(hoverOutEase).SetUpdate(true);
		if (state.labelTransform != null)
		{
			state.labelTransform.DOScale(state.labelInitialScale, hoverDuration).SetEase(hoverOutEase).SetUpdate(true);
		}
		
		// 恢复初始颜色（使用平滑的缓动）
		if (enableColorChange)
		{
			// 恢复文字颜色
			if (state.tmpText != null)
			{
				DOTween.Kill(state.tmpText);
				state.tmpText.DOColor(state.initialTextColor, colorChangeDuration).SetEase(Ease.InCubic).SetUpdate(true);
			}
			else if (state.legacyText != null)
			{
				DOTween.Kill(state.legacyText);
				state.legacyText.DOColor(state.initialTextColor, colorChangeDuration).SetEase(Ease.InCubic).SetUpdate(true);
			}
			
			// 恢复背景颜色
			if (state.buttonBackground != null)
			{
				DOTween.Kill(state.buttonBackground);
				state.buttonBackground.DOColor(state.initialBackgroundColor, colorChangeDuration).SetEase(Ease.InCubic).SetUpdate(true);
			}
		}

		// 停止边框律动并隐藏
		if (enableBorderPulse && state.borderTransform != null)
		{
			// 停止律动动画
			if (state.pulseTween != null && state.pulseTween.IsActive())
			{
				state.pulseTween.Kill();
				state.pulseTween = null;
			}
			DOTween.Kill(state.borderTransform);
			
			// 快速缩小隐藏边框
			state.borderTransform.DOScale(Vector3.zero, 0.15f).SetEase(Ease.InQuad).SetUpdate(true);
		}

		// 隐藏悬停人物（检查是否没有其他按钮在悬停）
		if (enableHoverCharacter && _sharedCharacter != null)
		{
			// 检查是否还有其他按钮在悬停状态
			bool anyOtherHovering = false;
			foreach (var kvp in _hoverStates)
			{
				if (kvp.Value.isHovering && kvp.Value.characterSprite != null)
				{
					anyOtherHovering = true;
					break;
				}
			}
			
			// 只有在没有其他按钮悬停时才隐藏人物
			if (!anyOtherHovering)
			{
				// 停止之前的动画
				if (_currentCharacterTween != null && _currentCharacterTween.IsActive())
				{
					_currentCharacterTween.Kill();
					_currentCharacterTween = null;
				}
				DOTween.Kill(_sharedCharacter);
				
				// 创建退出动画序列：同时缩小和旋转回0
				var exitSeq = DOTween.Sequence().SetUpdate(true);
				exitSeq.Join(_sharedCharacter.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InQuad));
				exitSeq.Join(_sharedCharacter.DOLocalRotate(Vector3.zero, 0.2f).SetEase(Ease.InQuad));
				_currentCharacterTween = exitSeq;
				
				exitSeq.OnComplete(() => { _currentCharacterTween = null; });
			}
		}
	}

	void ApplyCharacterAngles()
	{
		if (!overrideRotationAngles) return;
		if (leftCharacters != null)
		{
			for (int i = 0; i < leftCharacters.Length; i++)
			{
				if (leftCharacters[i] != null)
					leftCharacters[i].localRotation = Quaternion.Euler(0f, 0f, -sideCharacterAngle);
			}
		}
		if (rightCharacters != null)
		{
			for (int i = 0; i < rightCharacters.Length; i++)
			{
				if (rightCharacters[i] != null)
					rightCharacters[i].localRotation = Quaternion.Euler(0f, 0f, sideCharacterAngle);
			}
		}
	}

	void KillAllTweens()
	{
		DOTween.Kill(overlay);
		DOTween.Kill(menuPanel);
		if (leftCharacters != null)
		{
			for (int i = 0; i < leftCharacters.Length; i++) DOTween.Kill(leftCharacters[i]);
		}
		if (rightCharacters != null)
		{
			for (int i = 0; i < rightCharacters.Length; i++) DOTween.Kill(rightCharacters[i]);
		}
	}

	void PlayShowTweens()
	{
		KillAllTweens();
		rootGroup.alpha = 1f;
		rootGroup.interactable = true;
		rootGroup.blocksRaycasts = true;

		var canvasRect = canvas.GetComponent<RectTransform>().rect;
		float halfWidth = canvasRect.width * 0.5f; // 保留但不直接用作最终位置

		// overlay fade
		var startCol = overlay.color; startCol.a = 0f; overlay.color = startCol;
		float showDur = syncEnterTiming ? enterDuration : transitionDuration;
		float stagger = syncEnterTiming ? syncedStagger : perItemStagger;
		overlay.DOFade(overlayTargetColor.a, showDur).SetEase(moveEase).SetUpdate(true);

		// menu enter: 右下角斜向进入
		if (diagonalEnterEnabled && menuPanel != null)
		{
			Vector2 offset = diagonalEnterOffset;
			if (diagonalAutoOffset)
			{
				var canvasRectNow = canvas.GetComponent<RectTransform>().rect;
				// 以面板尺寸估算从右下完全出屏所需偏移
				var panelSize = menuPanel.rect.size * menuPanel.lossyScale;
				float outX = canvasRectNow.width * 0.5f + panelSize.x * 0.5f + diagonalEdgePadding;
				float outY = -(canvasRectNow.height * 0.5f + panelSize.y * 0.5f + diagonalEdgePadding);
				offset = new Vector2(outX, outY);
			}
			var fromPos = _menuFinalPos + offset;
			var fromRot = _menuFinalEuler + new Vector3(0f, 0f, diagonalRotateStartDeg);
			menuPanel.anchoredPosition = fromPos;
			menuPanel.localEulerAngles = fromRot;
			menuPanel.localScale = _menuFinalScale * 0.95f;
			var seqMenu = DOTween.Sequence().SetUpdate(true);
			seqMenu.Join(menuPanel.DOAnchorPos(_menuFinalPos, showDur).SetEase(diagonalPosEase));
			seqMenu.Join(menuPanel.DOLocalRotate(_menuFinalEuler, showDur).SetEase(diagonalRotEase));
			seqMenu.Join(menuPanel.DOScale(_menuFinalScale, showDur).SetEase(scaleEase));
		}
		else
		{
			menuPanel.anchoredPosition = _menuFinalPos;
			menuPanel.localEulerAngles = _menuFinalEuler;
			menuPanel.localScale = _menuFinalScale;
		}

		// backrop: 与左侧人物一起出现（淡入+位移），以固定终点为基准避免累计
		if (sideBackdrop != null)
		{
			DOTween.Kill(sideBackdrop);
			var img = sideBackdrop.GetComponent<Image>();
			if (img != null)
			{
				var c = img.color; c.a = 0f; img.color = c;
				img.DOFade(sideBackdropColor.a, showDur).SetEase(moveEase).SetUpdate(true);
			}
			// 从 固定(最终位+偏移) -> 最终位
			sideBackdrop.anchoredPosition = _backdropFinalPos + sideBackdropSlideOffset;
			sideBackdrop.DOAnchorPos(_backdropFinalPos, showDur).SetEase(moveEase).SetUpdate(true);
		}

		// left: slide in + scale enter（X轴和Y轴同时拉伸，保持斜角效果）
		for (int i = 0; i < leftCharacters.Length; i++)
		{
			var rt = leftCharacters[i];
			var finalPos = (_leftFinalPos != null && i < _leftFinalPos.Length) ? _leftFinalPos[i] : rt.anchoredPosition;
			var pos = finalPos; pos.x = finalPos.x - sideCharacterSlideDistance; rt.anchoredPosition = pos;
			float delay = stagger * i;
			var targetScale = (_leftTargetScales != null && i < _leftTargetScales.Length) ? _leftTargetScales[i] : rt.localScale;

			// 起始缩放：X和Y都按比例压缩
			Vector3 startScale = Vector3.Scale(targetScale, new Vector3(leftUniformScaleFrom, leftUniformScaleFrom * leftYStretchFrom, 1f));
			// 最终缩放：恢复到目标比例
			Vector3 endScale = targetScale;

			if (forceFromScaleOnShow)
			{
				rt.localScale = startScale;
			}

			// 位移动画
			rt.DOAnchorPosX(finalPos.x, showDur).SetEase(moveEase).SetUpdate(true).SetDelay(delay);

			// 缩放动画：X和Y同时从压缩状态拉伸到正常状态
			Sequence scaleSeq = DOTween.Sequence().SetUpdate(true).SetDelay(delay);
			Tween scaleTween;
			if (forceFromScaleOnShow)
			{
				float dur = syncEnterTiming ? showDur : (leftUniformDuration + leftYStretchDuration);
				scaleTween = rt.DOScale(endScale, dur).SetEase(leftUniformEase);
			}
			else
			{
				float dur = syncEnterTiming ? showDur : (leftUniformDuration + leftYStretchDuration);
				scaleTween = rt.DOScale(endScale, dur).From(startScale, false).SetEase(leftUniformEase);
			}
			scaleSeq.Append(scaleTween);
		}

		// right: slide in + same scale enter as left
		for (int i = 0; i < rightCharacters.Length; i++)
		{
			var rt = rightCharacters[i];
			var finalPos = (_rightFinalPos != null && i < _rightFinalPos.Length) ? _rightFinalPos[i] : rt.anchoredPosition;
			var pos = finalPos; pos.x = finalPos.x + sideCharacterSlideDistance; rt.anchoredPosition = pos;
			float delay = stagger * i;
			rt.DOAnchorPosX(finalPos.x, showDur).SetEase(moveEase).SetUpdate(true).SetDelay(delay);

			// scale enter (reuse left-side params for symmetry)
			var targetScale = rt.localScale;
			Vector3 startScale = Vector3.Scale(targetScale, new Vector3(leftUniformScaleFrom, leftUniformScaleFrom * leftYStretchFrom, 1f));
			Vector3 endScale = targetScale;
			if (forceFromScaleOnShow)
			{
				rt.localScale = startScale;
			}
			Sequence rScaleSeq = DOTween.Sequence().SetUpdate(true).SetDelay(delay);
			float rDur = syncEnterTiming ? showDur : (leftUniformDuration + leftYStretchDuration);
			Tween rScaleTween = forceFromScaleOnShow
				? rt.DOScale(endScale, rDur).SetEase(leftUniformEase)
				: rt.DOScale(endScale, rDur).From(startScale, false).SetEase(leftUniformEase);
			rScaleSeq.Append(rScaleTween);
		}
	}

	void PlayHideTweens(Action onComplete)
	{
		KillAllTweens();
		var canvasRect = canvas.GetComponent<RectTransform>().rect;
		float halfWidth = canvasRect.width * 0.5f;

		float hideDur = syncEnterTiming ? enterDuration : transitionDuration;
		float hideStagger = syncEnterTiming ? syncedStagger : perItemStagger;
		int menuTweenCount = diagonalEnterEnabled && menuPanel != null ? 3 : 1;
		int backdropTweenCount = sideBackdrop != null ? 2 : 0; // 位置+淡出
		int totalTweens = (leftCharacters?.Length ?? 0) + (rightCharacters?.Length ?? 0) + menuTweenCount + 1 + backdropTweenCount; // +1 overlay
		int completed = 0;
		TweenCallback check = () => {
			completed++;
			if (completed >= totalTweens)
			{
				rootGroup.alpha = 0f;
				rootGroup.interactable = false;
				rootGroup.blocksRaycasts = false;
				onComplete?.Invoke();
			}
		};

		// overlay fade out + menu exit
		overlay.DOFade(0f, hideDur).SetEase(moveEase).SetUpdate(true).OnComplete(check);
		// 背景淡出与位移
		if (sideBackdrop != null)
		{
			var img = sideBackdrop.GetComponent<Image>();
			if (img != null) img.DOFade(0f, hideDur).SetEase(moveEase).SetUpdate(true).OnComplete(check);
			Vector2 bp = sideBackdrop.anchoredPosition;
			sideBackdrop.DOAnchorPos(bp + new Vector2(-60f, -40f), hideDur).SetEase(moveEase).SetUpdate(true).OnComplete(check);
		}
		// 菜单退出：回到右下角并旋转回起点（若启用）
		if (diagonalEnterEnabled && menuPanel != null)
		{
			Vector2 offset = diagonalEnterOffset;
			if (diagonalAutoOffset)
			{
				var canvasRectNow = canvas.GetComponent<RectTransform>().rect;
				var panelSize = menuPanel.rect.size * menuPanel.lossyScale;
				float outX = canvasRectNow.width * 0.5f + panelSize.x * 0.5f + diagonalEdgePadding;
				float outY = -(canvasRectNow.height * 0.5f + panelSize.y * 0.5f + diagonalEdgePadding);
				offset = new Vector2(outX, outY);
			}
			var toPos = _menuFinalPos + offset;
			var toRot = _menuFinalEuler + new Vector3(0f, 0f, diagonalRotateStartDeg);
			menuPanel.DOAnchorPos(toPos, hideDur).SetEase(diagonalPosEase).SetUpdate(true).OnComplete(check);
			menuPanel.DOLocalRotate(toRot, hideDur).SetEase(diagonalRotEase).SetUpdate(true).OnComplete(check);
			menuPanel.DOScale(_menuFinalScale * 0.95f, hideDur).SetEase(scaleEase).SetUpdate(true).OnComplete(check);
		}

		for (int i = 0; i < leftCharacters.Length; i++)
		{
			var rt = leftCharacters[i];
			var finalPos = (_leftFinalPos != null && i < _leftFinalPos.Length) ? _leftFinalPos[i] : rt.anchoredPosition;
			float delay = hideStagger * i;
			rt.DOAnchorPosX(finalPos.x - sideCharacterSlideDistance, hideDur).SetEase(moveEase).SetUpdate(true).SetDelay(delay).OnComplete(check);
		}
		for (int i = 0; i < rightCharacters.Length; i++)
		{
			var rt = rightCharacters[i];
			var finalPos = (_rightFinalPos != null && i < _rightFinalPos.Length) ? _rightFinalPos[i] : rt.anchoredPosition;
			float delay = hideStagger * i;
			rt.DOAnchorPosX(finalPos.x + sideCharacterSlideDistance, hideDur).SetEase(moveEase).SetUpdate(true).SetDelay(delay).OnComplete(check);
		}
	}

	IEnumerator AnimateShow()
	{
		rootGroup.alpha = 1f;
		rootGroup.interactable = true;
		rootGroup.blocksRaycasts = true;

		var canvasRect = canvas.GetComponent<RectTransform>().rect;
		float halfWidth = canvasRect.width * 0.5f;
		float finalLeftX = -halfWidth + sideCharacterHorizontalInset;
		float finalRightX = halfWidth - sideCharacterHorizontalInset;
		Vector2 leftStart = new Vector2(finalLeftX - sideCharacterSlideDistance, 0f);
		Vector2 rightStart = new Vector2(finalRightX + sideCharacterSlideDistance, 0f);
		Vector2 leftEnd = new Vector2(finalLeftX, 0f);
		Vector2 rightEnd = new Vector2(finalRightX, 0f);

		// 初始化所有元素的起始位置（仅影响X，Y保持各自当前值）
		for (int i = 0; i < leftCharacters.Length; i++)
		{
			var rt = leftCharacters[i];
			var pos = rt.anchoredPosition;
			pos.x = leftStart.x;
			rt.anchoredPosition = pos;
		}
		for (int i = 0; i < rightCharacters.Length; i++)
		{
			var rt = rightCharacters[i];
			var pos = rt.anchoredPosition;
			pos.x = rightStart.x;
			rt.anchoredPosition = pos;
		}
		menuPanel.localScale = Vector3.one * 0.9f;
		// 背景初始：透明并放在固定起点（最终位+偏移）
		Color backStartColor = sideBackdropColor; backStartColor.a = 0f;
		Image backImg = sideBackdrop != null ? sideBackdrop.GetComponent<Image>() : null;
		if (sideBackdrop != null)
		{
			if (backImg != null) backImg.color = backStartColor;
			sideBackdrop.anchoredPosition = _backdropFinalPos + sideBackdropSlideOffset;
		}
		overlay.color = new Color(0f, 0f, 0f, 0f);

		float t = 0f;
		while (t < transitionDuration)
		{
			t += Time.unscaledDeltaTime;
			float p = Mathf.Clamp01(t / transitionDuration);
			float m = moveEase.Evaluate(p);
			float s = scaleEase.Evaluate(p);
			for (int i = 0; i < leftCharacters.Length; i++)
			{
				var rt = leftCharacters[i];
				var y = rt.anchoredPosition.y; // 取当前Y，保持不变
				var x = Mathf.LerpUnclamped(leftStart.x, leftEnd.x, m);
				rt.anchoredPosition = new Vector2(x, y);
			}
			for (int i = 0; i < rightCharacters.Length; i++)
			{
				var rt = rightCharacters[i];
				var y = rt.anchoredPosition.y;
				var x = Mathf.LerpUnclamped(rightStart.x, rightEnd.x, m);
				rt.anchoredPosition = new Vector2(x, y);
			}
			menuPanel.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, s);
			if (sideBackdrop != null)
			{
				// 伴随左侧滑入的同节奏插值
				Vector2 bpEnd = _backdropFinalPos;
				// 这里用 m 作为位移与淡入的统一驱动
				var pos = Vector2.Lerp(bpEnd + sideBackdropSlideOffset, bpEnd, m);
				sideBackdrop.anchoredPosition = pos;
				if (backImg != null)
				{
					var c = Color.Lerp(backStartColor, sideBackdropColor, m);
					backImg.color = c;
				}
			}
			overlay.color = Color.Lerp(new Color(0f, 0f, 0f, 0f), overlayTargetColor, m);
			yield return null;
		}

		for (int i = 0; i < leftCharacters.Length; i++)
		{
			var rt = leftCharacters[i];
			var y = rt.anchoredPosition.y;
			rt.anchoredPosition = new Vector2(leftEnd.x, y);
		}
		for (int i = 0; i < rightCharacters.Length; i++)
		{
			var rt = rightCharacters[i];
			var y = rt.anchoredPosition.y;
			rt.anchoredPosition = new Vector2(rightEnd.x, y);
		}
		menuPanel.localScale = Vector3.one;
		overlay.color = overlayTargetColor;
		_animRoutine = null;
	}

	IEnumerator AnimateHide(Action onComplete)
	{
		rootGroup.interactable = false;
		rootGroup.blocksRaycasts = false;

		var canvasRect = canvas.GetComponent<RectTransform>().rect;
		float halfWidth = canvasRect.width * 0.5f;
		float finalLeftX = -halfWidth + sideCharacterHorizontalInset;
		float finalRightX = halfWidth - sideCharacterHorizontalInset;
		Vector2 leftStart = new Vector2(finalLeftX, 0f);
		Vector2 rightStart = new Vector2(finalRightX, 0f);
		Vector2 leftEnd = new Vector2(finalLeftX - sideCharacterSlideDistance, 0f);
		Vector2 rightEnd = new Vector2(finalRightX + sideCharacterSlideDistance, 0f);

		float t = 0f;
		while (t < transitionDuration)
		{
			t += Time.unscaledDeltaTime;
			float p = Mathf.Clamp01(t / transitionDuration);
			float m = moveEase.Evaluate(1f - p);
			float s = scaleEase.Evaluate(1f - p);
			for (int i = 0; i < leftCharacters.Length; i++)
			{
				var rt = leftCharacters[i];
				var y = rt.anchoredPosition.y;
				var x = Mathf.LerpUnclamped(leftEnd.x, leftStart.x, m);
				rt.anchoredPosition = new Vector2(x, y);
			}
			for (int i = 0; i < rightCharacters.Length; i++)
			{
				var rt = rightCharacters[i];
				var y = rt.anchoredPosition.y;
				var x = Mathf.LerpUnclamped(rightEnd.x, rightStart.x, m);
				rt.anchoredPosition = new Vector2(x, y);
			}
			menuPanel.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, s);
		// 背景反向移动与淡出（以固定终点为基准）
		if (sideBackdrop != null)
		{
			Vector2 bpEnd = _backdropFinalPos;
			var pos = Vector2.Lerp(bpEnd + sideBackdropSlideOffset, bpEnd, m);
			sideBackdrop.anchoredPosition = pos;
			var img = sideBackdrop.GetComponent<Image>();
			if (img != null)
			{
				var c = Color.Lerp(new Color(sideBackdropColor.r, sideBackdropColor.g, sideBackdropColor.b, 0f), sideBackdropColor, m);
				img.color = c;
			}
		}
			overlay.color = Color.Lerp(new Color(0f, 0f, 0f, 0f), overlayTargetColor, 1f - m);
			yield return null;
		}

		rootGroup.alpha = 0f;
		overlay.color = new Color(0f, 0f, 0f, 0f);
		_animRoutine = null;
		onComplete?.Invoke();
	}

	void HideImmediate()
	{
		if (rootGroup == null) return;
		rootGroup.alpha = 0f;
		rootGroup.interactable = false;
		rootGroup.blocksRaycasts = false;
		if (overlay != null) overlay.color = new Color(0f, 0f, 0f, 0f);
		if (sideBackdrop != null)
		{
			var img = sideBackdrop.GetComponent<Image>();
			if (img != null)
			{
				var c = img.color; c.a = 0f; img.color = c;
			}
		}
	}
}


