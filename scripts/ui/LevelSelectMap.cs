using Godot;
using System;

/// <summary>
/// Mapa vertical ascendente en curva S (Nivel 1 abajo → Nivel 50 arriba) desplazable por scroll,
/// respaldado por 6 paneles vectoriales ilustrados (arte de background_menu.svg adaptado por bioma),
/// medallones esmaltados estacionales y capas separadas estática/dinámica (1 solo redibujado estático).
/// </summary>
public partial class LevelSelectMap : Control
{
	private const float MapAspectRatio = 6144f / 1440f; // 6 paneles de 1440x1024 = 1440x6144
	private const float TopPaddingFrac = 0.0625f;
	private const float BottomStartFrac = 0.9375f;
	private const float NodeRadius = 22f;
	private const float NodeHitRadius = 30f;

	private static readonly string[] MapPanelPaths =
	{
		"res://assets/map/map_panel_6_celestial.png",
		"res://assets/map/map_panel_5_winter.png",
		"res://assets/map/map_panel_4_burrow.png",
		"res://assets/map/map_panel_3_autumn.png",
		"res://assets/map/map_panel_2_sakura.png",
		"res://assets/map/map_panel_1_spring.png",
	};

	private static readonly Color[] BiomeAccentColors =
	{
		new Color("4D993E"), // 1. Pradera Primaveral
		new Color("D96B8A"), // 2. Jardín de Sakura
		new Color("C96436"), // 3. Cañón del Ámbar
		new Color("1FA39B"), // 4. Gruta Bioluminiscente
		new Color("4A7B96"), // 5. Glaciar Invernal
		new Color("D49B27"), // 6. Santuario Celestial
	};

	private static readonly Color[] BiomeBorderColors =
	{
		new Color("264D21"),
		new Color("782942"),
		new Color("6E2B1E"),
		new Color("0F4F52"),
		new Color("224459"),
		new Color("6E4B0A"),
	};

	private static readonly Color IvoryCard = new("FFFDF9");

	private ScrollContainer _worldScroll;
	private Control _mapCanvas;
	private VBoxContainer _illustratedMapStack;
	private Control _staticNodesCanvas;
	private Control _overlayCanvas;
	private ColorRect _backdrop;
	private TextureRect _biomeTexture;
	private PanelContainer _titlePlaque;
	private PanelContainer _seasonJumpPanel;
	private PanelContainer _bottomInspectorCard;
	private Label _panelTitleLabel;
	private Label _previewTitleLabel;
	private Label _previewEquationLabel;
	private Label _previewConceptLabel;
	private Button _playSelectedButton;
	private Button _backMenuButton;
	private Button _adminSessionBadge;
	private Control _topOverlayBar;
	private AdminAuthModal _adminAuthModal;
	private HBoxContainer _seasonJumpRow;
	private BiomeController _biomeController;

	private readonly Button[] _seasonButtons = new Button[6];
	private readonly Vector2[] _nodePositions = new Vector2[GameManager.TotalStoryLevels];

	private float _canvasHeight = 3680f;
	private float _lastCanvasWidth = 0f;
	private int _hoveredLevel = -1;
	private int _selectedLevel = 1;
	private int _lastScrollBiomeIdx = -1;
	private float _pulsePhase = 0f;
	private bool _isDraggingScroll = false;
	private float _dragStartMouseY = 0f;
	private int _dragStartScrollV = 0;
	private bool _dragMoved = false;
	private Tween _pulseTween;
	private Tween _scrollTween;
	private Tween _lockShakeTween;
	private float _inspectorBaseLeft = 18f;
	private float _inspectorBaseRight = -26f;
	private bool _holdingInspectorForAdmin = false;
	private float _inspectorHoldElapsed = 0f;
	private Vector2 _holdInspectorPointerPos;
	private double _lastAltInspectorClickSec = -99.0;
	private string _secretKeywordBuffer = "";
	private double _lastKeywordKeyTimeSec = -99.0;

	public int StaticDrawCount { get; private set; }

	public override void _Ready()
	{
		_worldScroll = GetNode<ScrollContainer>("WorldScroll");
		_mapCanvas = GetNode<Control>("WorldScroll/MapCanvas");
		_backdrop = GetNode<ColorRect>("Backdrop");
		_biomeTexture = GetNode<TextureRect>("BiomeTexture");
		_topOverlayBar = GetNode<Control>("TopOverlayBar");
		_titlePlaque = GetNode<PanelContainer>("TopOverlayBar/TitlePlaque");
		_seasonJumpPanel = GetNode<PanelContainer>("TopOverlayBar/SeasonJumpPanel");
		_bottomInspectorCard = GetNode<PanelContainer>("BottomInspectorCard");
		_panelTitleLabel = GetNode<Label>("TopOverlayBar/TitlePlaque/MapTitleLabel");
		_previewTitleLabel = GetNode<Label>("BottomInspectorCard/HBox/InfoVBox/PreviewTitleLabel");
		_previewEquationLabel = GetNode<Label>("BottomInspectorCard/HBox/InfoVBox/PreviewEquationLabel");
		_previewConceptLabel = GetNode<Label>("BottomInspectorCard/HBox/InfoVBox/PreviewConceptLabel");
		_playSelectedButton = GetNode<Button>("BottomInspectorCard/HBox/PlaySelectedButton");
		_backMenuButton = GetNode<Button>("TopOverlayBar/BackMenuButton");
		_seasonJumpRow = GetNode<HBoxContainer>("TopOverlayBar/SeasonJumpPanel/SeasonJumpRow");
		_biomeController = GetNode<BiomeController>("BiomeController");

		_titlePlaque.Visible = false;
		_inspectorBaseLeft = _bottomInspectorCard.OffsetLeft;
		_inspectorBaseRight = _bottomInspectorCard.OffsetRight;

		_adminSessionBadge = AdminAuthModal.CreateSessionBadgeButton();
		_adminSessionBadge.SetAnchorsPreset(LayoutPreset.Center);
		_adminSessionBadge.OffsetLeft = -99f;
		_adminSessionBadge.OffsetTop = -16f;
		_adminSessionBadge.OffsetRight = 99f;
		_adminSessionBadge.OffsetBottom = 16f;
		_topOverlayBar.AddChild(_adminSessionBadge);

		_adminAuthModal = new AdminAuthModal();
		AddChild(_adminAuthModal);

		Font boldFont = WarmPasturePalette.GetUiBoldFont();
		_panelTitleLabel.AddThemeFontOverride("font", boldFont);
		_previewTitleLabel.AddThemeFontOverride("font", boldFont);
		_previewEquationLabel.AddThemeFontOverride("font", WarmPasturePalette.GetEquationFont());
		_previewConceptLabel.Visible = false;
		_backMenuButton.Text = "← Menú";

		BuildSeasonJumpButtons();

		SaveManager.EnsureLoaded();
		_selectedLevel = GameManager.PreferredMapSelectedLevel;

		float initW = MathF.Max(1100f, GetViewportRect().Size.X - 12f);
		_canvasHeight = MathF.Round(initW * MapAspectRatio);
		_mapCanvas.CustomMinimumSize = new Vector2(1100f, _canvasHeight);
		ComputeNodePositionsO1(initW);

		BuildMapLayerHierarchy();

		_biomeController.BindNodes(_backdrop, null, null, null, null);
		_biomeController.ApplyForLevel(GameMode.Story, _selectedLevel, immediate: true);
		_biomeTexture.Visible = false;
		_backdrop.Visible = true;
		_lastScrollBiomeIdx = GameManager.GetBiomeIndex(_selectedLevel);
		AudioManager.PlayBiomeBgm(BiomeController.ActiveProfile.Id, _selectedLevel);
		ApplyBiomeChromeStyles(BiomeController.ActiveProfile);
		RefreshSeasonJumpButtons();

		_staticNodesCanvas.Draw += OnMapCanvasDraw;
		_overlayCanvas.Draw += OnOverlayCanvasDraw;
		_mapCanvas.GuiInput += OnMapCanvasGuiInput;
		_mapCanvas.MouseExited += OnMapCanvasMouseExited;
		_mapCanvas.Resized += OnMapCanvasResized;

		_playSelectedButton.Pressed += OnPlaySelectedPressed;
		_backMenuButton.Pressed += OnBackMenuPressed;
		GameManager.AdminModeChanged += RefreshMapAfterStateChange;
		SaveManager.StateChanged += RefreshMapAfterStateChange;

		if (_worldScroll.GetVScrollBar() is VScrollBar vBar)
		{
			vBar.ValueChanged += OnVerticalScrollChanged;
		}

		UpdateInspectorForLevel(_selectedLevel);
		StartPathPulseTween();

		Callable.From(() => ScrollToLevel(_selectedLevel, immediate: true)).CallDeferred();
	}

	public override void _ExitTree()
	{
		GameManager.AdminModeChanged -= RefreshMapAfterStateChange;
		SaveManager.StateChanged -= RefreshMapAfterStateChange;
	}

	public override void _Notification(int what)
	{
		base._Notification(what);
		if ((long)what == NotificationWMWindowFocusOut ||
			(long)what == NotificationApplicationFocusOut ||
			((long)what == NotificationVisibilityChanged && !IsVisibleInTree()))
		{
			CancelInspectorHold();
		}
	}

	public override void _Process(double delta)
	{
		if (!_holdingInspectorForAdmin)
			return;

		if (_adminAuthModal?.IsOpen == true || !IsPointInInspectorTriggerZone(_holdInspectorPointerPos))
		{
			CancelInspectorHold();
			return;
		}

		_inspectorHoldElapsed += (float)delta;
		if (_inspectorHoldElapsed >= 3.0f)
		{
			CancelInspectorHold();
			ToggleOrOpenAdminAuth();
		}
	}

	public override void _Input(InputEvent @event)
	{
		if (_adminAuthModal?.IsOpen == true)
		{
			CancelInspectorHold();
			return;
		}

		if (@event is InputEventMouseMotion mm)
		{
			if (_holdingInspectorForAdmin)
			{
				_holdInspectorPointerPos = mm.GlobalPosition;
				if (!IsPointInInspectorTriggerZone(_holdInspectorPointerPos))
					CancelInspectorHold();
			}
			return;
		}

		if (@event is not InputEventMouseButton mb || mb.ButtonIndex != MouseButton.Left)
			return;

		if (mb.Pressed)
		{
			if (!IsPointInInspectorTriggerZone(mb.GlobalPosition))
			{
				CancelInspectorHold();
				return;
			}

			bool altDown = mb.AltPressed || Input.IsKeyPressed(Key.Alt);
			if (altDown)
			{
				CancelInspectorHold();
				double nowSec = Time.GetTicksMsec() / 1000.0;
				if (mb.DoubleClick || (nowSec - _lastAltInspectorClickSec <= 0.50))
				{
					_lastAltInspectorClickSec = -99.0;
					GetViewport()?.SetInputAsHandled();
					ToggleOrOpenAdminAuth();
				}
				else
				{
					_lastAltInspectorClickSec = nowSec;
					GetViewport()?.SetInputAsHandled();
				}
				return;
			}

			_lastAltInspectorClickSec = -99.0;
			_holdInspectorPointerPos = mb.GlobalPosition;
			_holdingInspectorForAdmin = true;
			_inspectorHoldElapsed = 0f;
		}
		else
		{
			CancelInspectorHold();
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is not InputEventKey keyEvent || !keyEvent.Pressed || keyEvent.Echo || _adminAuthModal?.IsOpen == true)
			return;

		if (keyEvent.ShiftPressed &&
			(keyEvent.CtrlPressed || keyEvent.AltPressed) &&
			keyEvent.Keycode == Key.P)
		{
			CancelInspectorHold();
			_secretKeywordBuffer = "";
			GetViewport()?.SetInputAsHandled();
			ToggleOrOpenAdminAuth();
			return;
		}

		if (GameManager.IsAdminMode || keyEvent.CtrlPressed || keyEvent.AltPressed)
			return;

		if (keyEvent.Keycode >= Key.A && keyEvent.Keycode <= Key.Z)
		{
			double now = Time.GetTicksMsec() / 1000.0;
			if (now - _lastKeywordKeyTimeSec > 2.5)
				_secretKeywordBuffer = "";

			_lastKeywordKeyTimeSec = now;
			char letter = (char)('a' + (keyEvent.Keycode - Key.A));
			_secretKeywordBuffer += letter;
			if (_secretKeywordBuffer.Length > 4)
				_secretKeywordBuffer = _secretKeywordBuffer[^4..];

			if (_secretKeywordBuffer == "prof")
			{
				_secretKeywordBuffer = "";
				CancelInspectorHold();
				GetViewport()?.SetInputAsHandled();
				ToggleOrOpenAdminAuth();
			}
		}
		else if (_secretKeywordBuffer.Length > 0 && keyEvent.Keycode != Key.Shift)
		{
			_secretKeywordBuffer = "";
		}
	}

	private bool IsPointInInspectorTriggerZone(Vector2 globalPos)
	{
		if (_bottomInspectorCard == null || !IsInstanceValid(_bottomInspectorCard) || !_bottomInspectorCard.Visible)
			return false;
		if (!_bottomInspectorCard.GetGlobalRect().HasPoint(globalPos))
			return false;
		if (_playSelectedButton != null && IsInstanceValid(_playSelectedButton) && _playSelectedButton.GetGlobalRect().Grow(4f).HasPoint(globalPos))
			return false;
		return true;
	}

	private void CancelInspectorHold()
	{
		_holdingInspectorForAdmin = false;
		_inspectorHoldElapsed = 0f;
	}

	private void ToggleOrOpenAdminAuth()
	{
		if (GameManager.IsAdminMode)
		{
			AudioManager.PlaySfx("sfx_ui_back", 0.02f);
			GameManager.LogoutAdmin();
		}
		else
		{
			_adminAuthModal?.OpenModal();
		}
	}

	private void RefreshMapAfterStateChange()
	{
		if (!IsInstanceValid(this))
			return;

		if (_adminSessionBadge != null)
			_adminSessionBadge.Visible = GameManager.IsAdminMode;

		if (!GameManager.IsAdminMode && !GameManager.IsLevelUnlocked(_selectedLevel))
			_selectedLevel = GameManager.PreferredMapSelectedLevel;

		RefreshSeasonJumpButtons();
		UpdateInspectorForLevel(_hoveredLevel > 0 ? _hoveredLevel : _selectedLevel);
		_staticNodesCanvas?.QueueRedraw();
		_overlayCanvas?.QueueRedraw();
	}

	private void BuildMapLayerHierarchy()
	{
		// Orden estricto de pintado (todos ZIndex = 0 para no quedar detrás de Backdrop):
		// 1) Pila de 6 paneles PNG ilustrados -> 2) Medallones estáticos -> 3) Medallón activo + Pin
		_illustratedMapStack = new VBoxContainer
		{
			Name = "IllustratedMapStack",
			MouseFilter = MouseFilterEnum.Ignore
		};
		_illustratedMapStack.AddThemeConstantOverride("separation", 0);
		_illustratedMapStack.SetAnchorsPreset(LayoutPreset.FullRect);

		foreach (string path in MapPanelPaths)
		{
			Texture2D panelTex = BiomeController.LoadTextureResilient(path);
			TextureRect panelRect = new TextureRect
			{
				Texture = panelTex,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.Scale,
				TextureFilter = TextureFilterEnum.LinearWithMipmapsAnisotropic,
				SizeFlagsHorizontal = SizeFlags.ExpandFill,
				SizeFlagsVertical = SizeFlags.ExpandFill,
				MouseFilter = MouseFilterEnum.Ignore
			};
			_illustratedMapStack.AddChild(panelRect);
		}
		_mapCanvas.AddChild(_illustratedMapStack);

		_staticNodesCanvas = new Control
		{
			Name = "StaticNodesCanvas",
			MouseFilter = MouseFilterEnum.Ignore,
			TextureFilter = TextureFilterEnum.LinearWithMipmapsAnisotropic
		};
		_staticNodesCanvas.SetAnchorsPreset(LayoutPreset.FullRect);
		_mapCanvas.AddChild(_staticNodesCanvas);

		_overlayCanvas = new Control
		{
			Name = "DynamicOverlayCanvas",
			MouseFilter = MouseFilterEnum.Ignore,
			TextureFilter = TextureFilterEnum.LinearWithMipmapsAnisotropic
		};
		_overlayCanvas.SetAnchorsPreset(LayoutPreset.FullRect);
		_mapCanvas.AddChild(_overlayCanvas);
	}

	private void BuildSeasonJumpButtons()
	{
		for (int i = 0; i < 6; i++)
		{
			int seasonIdx = i;
			int firstLevel = GameManager.GetBiomeStartLevel(seasonIdx);
			Button btn = new Button
			{
				Text = $"{seasonIdx + 1}",
				CustomMinimumSize = new Vector2(30, 28)
			};

			WarmPasturePalette.AttachButtonJuice(btn, 1.07f, overrideFont: true, playDefaultClick: true);
			btn.Pressed += () => SelectLevel(firstLevel, immediateScroll: false);

			_seasonJumpRow.AddChild(btn);
			_seasonButtons[seasonIdx] = btn;
		}
		RefreshSeasonJumpButtons();
	}

	private void RefreshSeasonJumpButtons()
	{
		for (int i = 0; i < 6; i++)
		{
			Button btn = _seasonButtons[i];
			if (btn == null)
				continue;

			var (startLv, endLv) = GameManager.GetBiomeLevelRange(i);
			string biomeName = GameManager.GetStoryBiomeName(startLv);
			bool chapterUnlocked = GameManager.IsLevelUnlocked(startLv);

			btn.Text = $"{i + 1}";
			btn.CustomMinimumSize = new Vector2(30, 28);
			btn.TooltipText = chapterUnlocked
				? $"{biomeName} (Niveles {startLv}-{endLv})"
				: $"{biomeName} (Niveles {startLv} a {endLv}): Bloqueado (completa el Nivel {Math.Max(1, startLv - 1)})";

			Color bg = chapterUnlocked ? BiomeAccentColors[i] : new Color("555D66");
			Color border = chapterUnlocked ? BiomeBorderColors[i] : new Color("2E333B");
			Color fontCol = chapterUnlocked ? IvoryCard : new Color("DCE1E8");

			StyleBoxFlat normal = new StyleBoxFlat
			{
				BgColor = bg,
				BorderColor = border,
				BorderWidthLeft = 2,
				BorderWidthTop = 2,
				BorderWidthRight = 2,
				BorderWidthBottom = 3,
				CornerRadiusTopLeft = 9,
				CornerRadiusTopRight = 9,
				CornerRadiusBottomLeft = 9,
				CornerRadiusBottomRight = 9
			};
			StyleBoxFlat hover = (StyleBoxFlat)normal.Duplicate();
			hover.BgColor = bg.Lightened(chapterUnlocked ? 0.14f : 0.08f);

			btn.AddThemeStyleboxOverride("normal", normal);
			btn.AddThemeStyleboxOverride("hover", hover);
			btn.AddThemeStyleboxOverride("pressed", normal);
			btn.AddThemeStyleboxOverride("focus", hover);
			btn.AddThemeColorOverride("font_color", fontCol);
			btn.AddThemeColorOverride("font_hover_color", Colors.White);
			btn.AddThemeFontSizeOverride("font_size", chapterUnlocked ? 13 : 12);
		}
	}

	public void SelectLevel(int levelNumber, bool immediateScroll = false)
	{
		_selectedLevel = Mathf.Clamp(levelNumber, 1, GameManager.TotalStoryLevels);
		UpdateInspectorForLevel(_selectedLevel);
		ApplyBiomeAudioAndChrome(_selectedLevel);
		ScrollToLevel(_selectedLevel, immediateScroll);
		_overlayCanvas?.QueueRedraw();
	}

	private void OnMapCanvasResized()
	{
		float w = MathF.Max(1100f, _mapCanvas.Size.X);
		if (MathF.Abs(w - _lastCanvasWidth) >= 2f)
		{
			_canvasHeight = MathF.Round(w * MapAspectRatio);
			_mapCanvas.CustomMinimumSize = new Vector2(1100f, _canvasHeight);
			ComputeNodePositionsO1(w);
			_staticNodesCanvas?.QueueRedraw();
			_overlayCanvas?.QueueRedraw();
		}
	}

	private void ComputeNodePositionsO1(float explicitWidth = -1f)
	{
		float w = explicitWidth > 100f
			? explicitWidth
			: MathF.Max(1100f, _mapCanvas.Size.X > 100f ? _mapCanvas.Size.X : GetViewportRect().Size.X - 12f);
		_lastCanvasWidth = w;

		float bottomStartY = _canvasHeight * BottomStartFrac;
		float topEndY = _canvasHeight * TopPaddingFrac;
		float stepY = (bottomStartY - topEndY) / (GameManager.TotalStoryLevels - 1);

		for (int i = 0; i < GameManager.TotalStoryLevels; i++)
		{
			// Fórmula exacta compartida con assets/map/map_world.svg: Nivel 1 abajo → Nivel 50 arriba
			float y = bottomStartY - i * stepY;
			float x = w * (0.50f + 0.21f * MathF.Sin(i * 0.64f - 0.55f));
			_nodePositions[i] = new Vector2(x, y);
		}
	}

	public void ScrollToLevel(int levelNumber, bool immediate = false)
	{
		int idx = Mathf.Clamp(levelNumber - 1, 0, GameManager.TotalStoryLevels - 1);
		float viewH = MathF.Max(300f, _worldScroll.Size.Y > 100f ? _worldScroll.Size.Y : 648f);
		float maxScroll = MathF.Max(0f, _canvasHeight - viewH);
		float targetY = Mathf.Clamp(_nodePositions[idx].Y - viewH * 0.48f, 0f, maxScroll);

		_scrollTween?.Kill();
		if (immediate)
		{
			_worldScroll.ScrollVertical = (int)MathF.Round(targetY);
			return;
		}

		int startScroll = _worldScroll.ScrollVertical;
		_scrollTween = CreateTween();
		_scrollTween.TweenMethod(
			Callable.From<float>(v =>
			{
				if (IsInstanceValid(_worldScroll))
				{
					_worldScroll.ScrollVertical = (int)MathF.Round(v);
				}
			}),
			(float)startScroll,
			targetY,
			0.45f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
	}

	private void OnVerticalScrollChanged(double value)
	{
		float viewH = MathF.Max(300f, _worldScroll.Size.Y);
		float centerY = (float)value + viewH * 0.48f;
		float bottomStartY = _canvasHeight * BottomStartFrac;
		float topEndY = _canvasHeight * TopPaddingFrac;
		float stepY = (bottomStartY - topEndY) / (GameManager.TotalStoryLevels - 1);
		int closestLevel = Mathf.Clamp((int)MathF.Round((bottomStartY - centerY) / stepY) + 1, 1, GameManager.TotalStoryLevels);

		int biomeIdx = GameManager.GetBiomeIndex(closestLevel);
		if (biomeIdx != _lastScrollBiomeIdx)
		{
			_lastScrollBiomeIdx = biomeIdx;
			ApplyBiomeAudioAndChrome(closestLevel);
		}
	}

	private static (Color HeaderColor, Color SubtleColor, Color EquationColor) GetReadableMapInkColors(BiomeProfile profile)
	{
		if (profile.Id == "celestial")
		{
			// Alto contraste sobre tarjeta crema/mármol claro (#FBF5E4) en Santuario Celestial
			return (
				new Color("6B4708"),
				new Color("5C3E0A"),
				new Color("4A2E04"));
		}
		return (profile.HeaderTextColor, profile.SubtleTextColor, profile.EquationInkColor);
	}

	private void ApplyBiomeAudioAndChrome(int levelNumber)
	{
		string prevBiome = BiomeController.ActiveProfile.Id;
		_biomeController.ApplyForLevel(GameMode.Story, levelNumber, immediate: false);
		_biomeTexture.Visible = false;

		BiomeProfile profile = BiomeController.ActiveProfile;
		if (profile.Id != prevBiome)
		{
			AudioManager.PlayBiomeBgm(profile.Id, levelNumber);
			ApplyBiomeChromeStyles(profile);
			UpdateInspectorForLevel(_hoveredLevel > 0 ? _hoveredLevel : _selectedLevel);
		}
	}

	private void ApplyBiomeChromeStyles(BiomeProfile profile)
	{
		Color cardBg = new(profile.CardBgColor.R, profile.CardBgColor.G, profile.CardBgColor.B, 0.95f);

		_seasonJumpPanel.AddThemeStyleboxOverride("panel", BuildChromeCardStyle(
			cardBg, profile.CardBorderColor, 8, 5, 8, 5, 2, 4, 14, 0.16f, 6, 2f));

		_bottomInspectorCard.AddThemeStyleboxOverride("panel", BuildChromeCardStyle(
			cardBg, profile.CardBorderColor, 22, 8, 22, 8, 4, 6, 18, 0.24f, 10, 4f));

		WarmPasturePalette.ApplySeasonalWoodPlankButtonTheme(
			_backMenuButton, profile.Id, fontSize: 15, playDefaultClick: false);

		WarmPasturePalette.ApplyCustomWoodPlankButtonTheme(
			_playSelectedButton,
			$"map_play_{profile.Id}",
			profile.PrimaryBtnBg,
			profile.PrimaryBtnBg.Darkened(0.14f),
			profile.PrimaryBtnBg.Lightened(0.08f),
			profile.PrimaryBtnBg.Lightened(0.18f),
			profile.PrimaryBtnBg.Darkened(0.24f),
			profile.PrimaryBtnBorder,
			fontSize: 17,
			playDefaultClick: false);
	}

	private static StyleBoxFlat BuildChromeCardStyle(
		Color bg,
		Color border,
		int ml,
		int mt,
		int mr,
		int mb,
		int bwSide,
		int bwBottom,
		int radius,
		float shadowAlpha,
		int shadowSize,
		float shadowY)
	{
		return new StyleBoxFlat
		{
			ContentMarginLeft = ml,
			ContentMarginTop = mt,
			ContentMarginRight = mr,
			ContentMarginBottom = mb,
			BgColor = bg,
			BorderColor = border,
			BorderWidthLeft = bwSide,
			BorderWidthTop = bwSide,
			BorderWidthRight = bwSide,
			BorderWidthBottom = bwBottom,
			CornerRadiusTopLeft = radius,
			CornerRadiusTopRight = radius,
			CornerRadiusBottomRight = radius,
			CornerRadiusBottomLeft = radius,
			ShadowColor = new Color(0.10f, 0.08f, 0.06f, shadowAlpha),
			ShadowSize = shadowSize,
			ShadowOffset = new Vector2(0, shadowY)
		};
	}

	private void StartPathPulseTween()
	{
		_pulseTween?.Kill();
		_pulseTween = CreateTween().SetLoops();
		_pulseTween.TweenMethod(
			Callable.From<float>(phase =>
			{
				_pulsePhase = phase;
				if (IsInstanceValid(_overlayCanvas))
					_overlayCanvas?.QueueRedraw();
			}),
			0f,
			Mathf.Tau,
			2.4f);
	}

	private void OnMapCanvasMouseExited()
	{
		if (_hoveredLevel != -1)
		{
			_hoveredLevel = -1;
			UpdateInspectorForLevel(_selectedLevel);
			_overlayCanvas?.QueueRedraw();
		}
	}

	private void OnMapCanvasGuiInput(InputEvent @event)
	{
		if (_adminAuthModal?.IsOpen == true)
			return;

		if (@event is InputEventMouseMotion motion)
		{
			if (_isDraggingScroll)
			{
				float deltaY = motion.GlobalPosition.Y - _dragStartMouseY;
				if (MathF.Abs(deltaY) > 6f)
					_dragMoved = true;
				_worldScroll.ScrollVertical = Mathf.Clamp(_dragStartScrollV - (int)MathF.Round(deltaY), 0, (int)_canvasHeight);
				return;
			}

			int hit = FindLevelNodeAtPoint(motion.Position, motion.GlobalPosition);
			if (hit != _hoveredLevel)
			{
				_hoveredLevel = hit;
				if (_hoveredLevel > 0)
					AudioManager.PlaySfx("sfx_ui_hover", 0.04f, -3f);

				UpdateInspectorForLevel(_hoveredLevel > 0 ? _hoveredLevel : _selectedLevel);
				_overlayCanvas?.QueueRedraw();
			}
			return;
		}

		if (@event is InputEventMouseButton btn && btn.ButtonIndex == MouseButton.Left)
		{
			if (btn.Pressed)
			{
				_isDraggingScroll = true;
				_dragStartMouseY = btn.GlobalPosition.Y;
				_dragStartScrollV = _worldScroll.ScrollVertical;
				_dragMoved = false;

				int clickedLevel = FindLevelNodeAtPoint(btn.Position, btn.GlobalPosition);
				if (clickedLevel > 0 && btn.DoubleClick)
				{
					_isDraggingScroll = false;
					SelectLevel(clickedLevel, immediateScroll: false);
					LaunchLevel(_selectedLevel);
				}
			}
			else
			{
				bool wasDragged = _dragMoved;
				_isDraggingScroll = false;
				_dragMoved = false;
				if (!wasDragged)
				{
					int clickedLevel = FindLevelNodeAtPoint(btn.Position, btn.GlobalPosition);
					if (clickedLevel > 0)
					{
						if (clickedLevel == _selectedLevel)
						{
							LaunchLevel(_selectedLevel);
						}
						else
						{
							AudioManager.PlayRandomVariant("sfx_ui_click", 4, 0.008f);
							SelectLevel(clickedLevel, immediateScroll: false);
						}
					}
				}
			}
		}
	}

	private int FindLevelNodeAtPoint(Vector2 localPoint, Vector2 globalPoint)
	{
		float bottomStartY = _canvasHeight * BottomStartFrac;
		float topEndY = _canvasHeight * TopPaddingFrac;
		float stepY = (bottomStartY - topEndY) / (GameManager.TotalStoryLevels - 1);
		int estIdx = (int)MathF.Round((bottomStartY - localPoint.Y) / stepY);
		int minIdx = Math.Max(0, estIdx - 1);
		int maxIdx = Math.Min(GameManager.TotalStoryLevels - 1, estIdx + 1);
		float hitSq = NodeHitRadius * NodeHitRadius;

		for (int i = minIdx; i <= maxIdx; i++)
		{
			if (localPoint.DistanceSquaredTo(_nodePositions[i]) <= hitSq)
				return i + 1;
		}
		return -1;
	}

	private void UpdateInspectorForLevel(int levelNumber)
	{
		int clamped = Mathf.Clamp(levelNumber, 1, GameManager.TotalStoryLevels);
		string biomeName = GameManager.GetStoryBiomeName(clamped);
		bool isAdmin = GameManager.IsAdminMode;
		bool isUnlocked = GameManager.IsLevelUnlocked(clamped);
		var (headerColor, subtleColor, equationColor) = GetReadableMapInkColors(BiomeController.ActiveProfile);

		_titlePlaque.Visible = false;
		_previewConceptLabel.Visible = false;

		if (isAdmin)
		{
			AlgebraLevel levelDef = GameManager.GetStoryLevelDefinition(clamped);
			string poly = GameManager.FormatPolynomialExpression(levelDef);
			string factored = GameManager.FormatFactoredExpression(levelDef);

			_bottomInspectorCard.OffsetTop = -84f;
			_previewTitleLabel.AddThemeFontSizeOverride("font_size", 14);
			_previewTitleLabel.AddThemeColorOverride("font_color", subtleColor);
			_previewTitleLabel.Text = $"Nivel {clamped} de {GameManager.TotalStoryLevels}  •  {biomeName}";
			_previewEquationLabel.Visible = true;
			_previewEquationLabel.AddThemeColorOverride("font_color", equationColor);
			_previewEquationLabel.Text = $"{poly}  =  {factored}";
			_playSelectedButton.Disabled = false;
			_playSelectedButton.Text = "Jugar";
			return;
		}

		// Modo Estudiante: 100% libre de spoilers de ecuación/respuesta y con bloqueo progresivo
		_previewEquationLabel.Visible = false;
		_previewEquationLabel.Text = "";
		_bottomInspectorCard.OffsetTop = -74f;
		_previewTitleLabel.AddThemeFontSizeOverride("font_size", 19);
		_previewTitleLabel.AddThemeColorOverride("font_color", isUnlocked ? headerColor : subtleColor);

		if (isUnlocked)
		{
			_previewTitleLabel.Text = $"Nivel {clamped} de {GameManager.TotalStoryLevels}  •  {biomeName}";
			_playSelectedButton.Disabled = false;
			_playSelectedButton.Text = "Jugar";
		}
		else
		{
			_previewTitleLabel.Text = $"Nivel {clamped} de {GameManager.TotalStoryLevels}  •  {biomeName}  •  Completa el nivel {GameManager.HighestStoryLevelUnlocked}";
			_playSelectedButton.Disabled = true;
			_playSelectedButton.Text = "Bloqueado";
		}
	}

	private void OnMapCanvasDraw()
	{
		StaticDrawCount++;
		Font boldFont = WarmPasturePalette.GetUiBoldFont() ?? ThemeDB.FallbackFont;

		// Capa estática única (dibujada 1 sola vez sobre _illustratedMapStack):
		// 1) Camino empedrado HD SSAA adaptativo por bioma -> 2) Los 50 medallones base
		DrawStylizedStoneRoad(_staticNodesCanvas);

		for (int i = 0; i < GameManager.TotalStoryLevels; i++)
		{
			int levelNum = i + 1;
			int biomeIdx = GameManager.GetBiomeIndex(levelNum);
			DrawLevelMedallionNode(
				_staticNodesCanvas,
				boldFont,
				_nodePositions[i],
				levelNum,
				biomeIdx,
				isHovered: false,
				isSelected: false,
				isFocused: false);
		}
	}

	private readonly struct RoadSample
	{
		public readonly Vector2 Pos;
		public readonly Vector2 Tangent;
		public readonly Vector2 Normal;
		public readonly float ArcLen;
		public readonly float ContinuousLevel;
		public readonly float Curvature;
		public readonly WarmPasturePalette.MapRoadBiomePalette Palette;

		public RoadSample(
			Vector2 pos,
			Vector2 tangent,
			Vector2 normal,
			float arcLen,
			float continuousLevel,
			float curvature,
			WarmPasturePalette.MapRoadBiomePalette palette)
		{
			Pos = pos;
			Tangent = tangent;
			Normal = normal;
			ArcLen = arcLen;
			ContinuousLevel = continuousLevel;
			Curvature = curvature;
			Palette = palette;
		}
	}

	private static float RoadCourseHash01(int seed)
	{
		unchecked
		{
			uint h = (uint)seed * 747796405u + 2891336453u;
			uint word = ((h >> ((int)((h >> 28) + 4u))) ^ h) * 277803737u;
			word = (word >> 22) ^ word;
			return (word & 0xFFFFu) / 65535f;
		}
	}

	private static void DrawRoadRibbonMesh(
		Control canvas,
		RoadSample[] spine,
		float halfWidth,
		Vector2 offset,
		bool threeBandMortar,
		float alphaOverride)
	{
		int n = spine.Length;
		if (n < 2)
			return;

		int colsPerRow = threeBandMortar ? 3 : 2;
		int vertCount = n * colsPerRow;
		Vector2[] verts = new Vector2[vertCount];
		Color[] cols = new Color[vertCount];

		for (int i = 0; i < n; i++)
		{
			Vector2 c = spine[i].Pos + offset;
			Vector2 norm = spine[i].Normal;
			var pal = spine[i].Palette;

			if (threeBandMortar)
			{
				Color edge = pal.MortarEdge with { A = pal.MortarEdge.A * alphaOverride };
				Color mid = pal.MortarCenter with { A = pal.MortarCenter.A * alphaOverride };
				int baseIdx = i * 3;
				verts[baseIdx] = c - norm * halfWidth;
				verts[baseIdx + 1] = c;
				verts[baseIdx + 2] = c + norm * halfWidth;
				cols[baseIdx] = edge;
				cols[baseIdx + 1] = mid;
				cols[baseIdx + 2] = edge;
			}
			else
			{
				Color col = pal.CurbOuter with { A = pal.CurbOuter.A * alphaOverride };
				int baseIdx = i * 2;
				verts[baseIdx] = c - norm * halfWidth;
				verts[baseIdx + 1] = c + norm * halfWidth;
				cols[baseIdx] = col;
				cols[baseIdx + 1] = col;
			}
		}

		// Índices continuos por triángulos sin costuras ni solapamiento alfa entre segmentos
		int bands = threeBandMortar ? 2 : 1;
		int[] indices = new int[(n - 1) * bands * 6];
		int w = 0;
		for (int i = 0; i < n - 1; i++)
		{
			int row0 = i * colsPerRow;
			int row1 = (i + 1) * colsPerRow;
			for (int b = 0; b < bands; b++)
			{
				int a0 = row0 + b;
				int a1 = row0 + b + 1;
				int b0 = row1 + b;
				int b1 = row1 + b + 1;
				indices[w++] = a0;
				indices[w++] = a1;
				indices[w++] = b0;
				indices[w++] = a1;
				indices[w++] = b1;
				indices[w++] = b0;
			}
		}

		Godot.Collections.Array arrays = new();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = verts;
		arrays[(int)Mesh.ArrayType.Color] = cols;
		arrays[(int)Mesh.ArrayType.Index] = indices;

		ArrayMesh mesh = new();
		mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
		canvas.DrawMesh(mesh, null);
	}

	private static void DrawSmoothRibbonEdges(Control canvas, RoadSample[] spine, float halfWidth, float lineWidth, float alpha)
	{
		int n = spine.Length;
		if (n < 2)
			return;

		Vector2[] leftPts = new Vector2[n];
		Vector2[] rightPts = new Vector2[n];
		Color[] leftCols = new Color[n];
		Color[] rightCols = new Color[n];

		for (int i = 0; i < n; i++)
		{
			leftPts[i] = spine[i].Pos - spine[i].Normal * halfWidth;
			rightPts[i] = spine[i].Pos + spine[i].Normal * halfWidth;
			Color c = spine[i].Palette.CurbOuter with { A = alpha };
			leftCols[i] = c;
			rightCols[i] = c;
		}

		canvas.DrawPolylineColors(leftPts, leftCols, lineWidth, antialiased: true);
		canvas.DrawPolylineColors(rightPts, rightCols, lineWidth, antialiased: true);
	}

	private void DrawStylizedStoneRoad(Control canvas)
	{
		float w = MathF.Max(1100f, _lastCanvasWidth > 100f ? _lastCanvasWidth : _mapCanvas.Size.X);
		float scale = w / 1152f;
		float bottomStartY = _canvasHeight * BottomStartFrac;
		float topEndY = _canvasHeight * TopPaddingFrac;
		float stepY = (bottomStartY - topEndY) / (GameManager.TotalStoryLevels - 1);

		const int stepsPerLevel = 8;
		int totalSteps = (GameManager.TotalStoryLevels - 1) * stepsPerLevel;
		RoadSample[] spine = new RoadSample[totalSteps + 1];

		float ampX = w * 0.21f * 0.64f;
		float ampXX = -ampX * 0.64f;
		float arc = 0f;
		Vector2 prevPos = Vector2.Zero;

		for (int k = 0; k <= totalSteps; k++)
		{
			float t = (float)k / stepsPerLevel;
			float angleArg = t * 0.64f - 0.55f;
			Vector2 pos = new(
				w * (0.50f + 0.21f * MathF.Sin(angleArg)),
				bottomStartY - t * stepY);

			float dx = ampX * MathF.Cos(angleArg);
			float dy = -stepY;
			float ddx = ampXX * MathF.Sin(angleArg);
			float speedSq = dx * dx + dy * dy;
			float speed = MathF.Sqrt(MathF.Max(0.0001f, speedSq));
			Vector2 tangent = new(dx / speed, dy / speed);
			Vector2 normal = new(-tangent.Y, tangent.X);
			// Curvatura firmada k = (x'*y'' - y'*x'') / |v|^3 con y'' == 0
			float curv = (-dy * ddx) / (speedSq * speed);

			if (k > 0)
				arc += pos.DistanceTo(prevPos);
			prevPos = pos;

			float continuousLv = 1f + t;
			spine[k] = new RoadSample(
				pos,
				tangent,
				normal,
				arc,
				continuousLv,
				curv,
				WarmPasturePalette.GetInterpolatedRoadPalette(continuousLv));
		}

		float totalArcLen = arc;
		float roadHalfW = 27.5f * scale;
		float mortarHalfW = roadHalfW - 2.6f * scale;
		float plazaOuterR = roadHalfW * 1.14f;
		float plazaInnerR = mortarHalfW * 1.12f;

		Vector2 startCenter = spine[0].Pos;
		Vector2 endCenter = spine[spine.Length - 1].Pos;
		var startPal = spine[0].Palette;
		var endPal = spine[spine.Length - 1].Palette;

		// 1. Sombra suave proyectada bajo todo el sendero y sus plazas terminales
		Vector2 shadowOffset = new(0f, 3.6f * scale);
		canvas.DrawCircle(startCenter + shadowOffset, plazaOuterR + 3.0f * scale, new Color(0.04f, 0.03f, 0.02f, 0.18f));
		canvas.DrawCircle(endCenter + shadowOffset, plazaOuterR + 3.0f * scale, new Color(0.04f, 0.03f, 0.02f, 0.18f));
		DrawRoadRibbonMesh(canvas, spine, roadHalfW + 2.8f * scale, shadowOffset, threeBandMortar: false, alphaOverride: 0.19f);

		// 2. Borde exterior entintado + rotondas de inicio (Nivel 1) y cumbre (Nivel 50)
		canvas.DrawCircle(startCenter, plazaOuterR, startPal.CurbOuter);
		canvas.DrawCircle(endCenter, plazaOuterR, endPal.CurbOuter);
		DrawRoadRibbonMesh(canvas, spine, roadHalfW, Vector2.Zero, threeBandMortar: false, alphaOverride: 1f);
		DrawSmoothRibbonEdges(canvas, spine, roadHalfW - 0.5f * scale, 1.9f * scale, 0.92f);

		// 3. Lecho de mortero en 3 bandas con relieve cóncavo + círculos interiores en extremos
		canvas.DrawCircle(startCenter, plazaInnerR, startPal.MortarCenter);
		canvas.DrawArc(startCenter, plazaInnerR - 1.5f * scale, 0f, Mathf.Tau, 40, startPal.MortarEdge, 3.0f * scale, antialiased: true);
		canvas.DrawCircle(endCenter, plazaInnerR, endPal.MortarCenter);
		canvas.DrawArc(endCenter, plazaInnerR - 1.5f * scale, 0f, Mathf.Tau, 40, endPal.MortarEdge, 3.0f * scale, antialiased: true);
		DrawRoadRibbonMesh(canvas, spine, mortarHalfW, Vector2.Zero, threeBandMortar: true, alphaOverride: 1f);

		// 4. Brillo direccional suave en el bordillo superior izquierdo
		Vector2[] rimHiPts = new Vector2[spine.Length];
		Color[] rimHiCols = new Color[spine.Length];
		float rimInset = mortarHalfW - 0.9f * scale;
		for (int i = 0; i < spine.Length; i++)
		{
			rimHiPts[i] = spine[i].Pos - spine[i].Normal * rimInset;
			rimHiCols[i] = spine[i].Palette.CurbHighlight with { A = 0.42f };
		}
		canvas.DrawPolylineColors(rimHiPts, rimHiCols, 1.6f * scale, antialiased: true);

		// 5. Mosaico de losas y cantos rodados HD SSAA 2x2 encajados a lo largo de la curva
		RoadSample SampleAtArc(float sTarget, ref int cursor)
		{
			sTarget = Mathf.Clamp(sTarget, 0f, totalArcLen);
			while (cursor > 0 && spine[cursor].ArcLen > sTarget)
				cursor--;
			while (cursor < spine.Length - 2 && spine[cursor + 1].ArcLen < sTarget)
				cursor++;

			RoadSample a = spine[cursor];
			RoadSample b = spine[cursor + 1];
			float segLen = MathF.Max(0.0001f, b.ArcLen - a.ArcLen);
			float u = Mathf.Clamp((sTarget - a.ArcLen) / segLen, 0f, 1f);
			Vector2 tan = a.Tangent.Lerp(b.Tangent, u).Normalized();
			Vector2 norm = new(-tan.Y, tan.X);
			return new RoadSample(
				a.Pos.Lerp(b.Pos, u),
				tan,
				norm,
				sTarget,
				Mathf.Lerp(a.ContinuousLevel, b.ContinuousLevel, u),
				Mathf.Lerp(a.Curvature, b.Curvature, u),
				WarmPasturePalette.MapRoadBiomePalette.Lerp(a.Palette, b.Palette, u));
		}

		int PickStoneBiome(float continuousLevel, int seed)
		{
			ReadOnlySpan<float> boundaries = stackalloc float[] { 8.5f, 16.5f, 24.5f, 32.5f, 40.5f };
			const float mixHalf = 0.90f;
			int baseBiome = GameManager.GetBiomeIndex(Mathf.Clamp((int)MathF.Round(continuousLevel), 1, GameManager.TotalStoryLevels));
			for (int i = 0; i < boundaries.Length; i++)
			{
				float d = continuousLevel - boundaries[i];
				if (MathF.Abs(d) < mixHalf)
				{
					float pNext = (d + mixHalf) / (mixHalf * 2f);
					return RoadCourseHash01(seed) < pNext ? i + 1 : i;
				}
			}
			return baseBiome;
		}

		void StampStone(Vector2 center, float angleRad, float visLen, float visThick, int biomeIdx, int variant, int hashSeed, float continuousLv)
		{
			Texture2D tex = WarmPasturePalette.GetMapRoadStoneTexture(biomeIdx, variant);
			float sw = (visLen / 0.74f) * scale;
			float sh = (visThick / 0.65f) * scale;

			float tintRoll = RoadCourseHash01(hashSeed * 19 + 7);
			float shade = 0.94f + 0.11f * tintRoll;
			Color mod = new(shade, shade * (0.985f + 0.03f * tintRoll), shade * (0.97f + 0.04f * (1f - tintRoll)), 1f);

			if (!GameManager.IsAdminMode && continuousLv > GameManager.HighestStoryLevelUnlocked + 0.35f)
				mod = mod.Lerp(new Color(0.86f, 0.89f, 0.94f, 1f), 0.08f);

			canvas.DrawSetTransform(center, angleRad, Vector2.One);
			canvas.DrawTextureRect(tex, new Rect2(-sw * 0.5f, -sh * 0.5f, sw, sh), false, mod);
		}

		int arcCursor = 0;
		int courseIdx = 0;
		float sCur = 14.5f * scale;
		float sEnd = totalArcLen - 14.5f * scale;

		while (sCur <= sEnd)
		{
			RoadSample cSample = SampleAtArc(sCur, ref arcCursor);
			int layout = courseIdx % 3;
			float h0 = RoadCourseHash01(courseIdx * 13 + 3);
			float h1 = RoadCourseHash01(courseIdx * 29 + 11);
			float h2 = RoadCourseHash01(courseIdx * 43 + 5);
			float curveShrink = Mathf.Clamp(1f - MathF.Abs(cSample.Curvature) * 14.5f, 0.80f, 1.0f);
			float baseAngle = MathF.Atan2(cSample.Tangent.Y, cSample.Tangent.X);

			if (layout == 0)
			{
				// Par equilibrado escalonado (izq / der) con veta central de mortero
				float jitter = (h0 - 0.5f) * 2.2f * scale;
				int varL = h1 < 0.45f ? 0 : (h1 < 0.78f ? 1 : 2);
				int varR = h2 < 0.45f ? 2 : (h2 < 0.78f ? 3 : 1);

				RoadSample sL = SampleAtArc(sCur + 1.8f * scale + jitter, ref arcCursor);
				float angL = MathF.Atan2(sL.Tangent.Y, sL.Tangent.X) + (h1 - 0.5f) * 0.10f;
				StampStone(
					sL.Pos - sL.Normal * (10.3f * scale),
					angL,
					19.2f * curveShrink,
					15.2f,
					PickStoneBiome(sL.ContinuousLevel, courseIdx * 2 + 1),
					varL,
					courseIdx * 2 + 1,
					sL.ContinuousLevel);

				RoadSample sR = SampleAtArc(sCur - 1.8f * scale - jitter * 0.5f, ref arcCursor);
				float angR = MathF.Atan2(sR.Tangent.Y, sR.Tangent.X) + (h2 - 0.5f) * 0.10f;
				StampStone(
					sR.Pos + sR.Normal * (10.3f * scale),
					angR,
					18.4f * curveShrink,
					14.8f,
					PickStoneBiome(sR.ContinuousLevel, courseIdx * 2 + 2),
					varR,
					courseIdx * 2 + 2,
					sR.ContinuousLevel);

				sCur += (22.8f + h0 * 2.6f) * scale;
			}
			else if (layout == 1)
			{
				// Laja protagonista + canto compañero alternando lados
				float flip = (courseIdx & 1) == 0 ? 1f : -1f;
				int heroVar = (courseIdx % 4 == 1) ? 5 : (h0 < 0.6f ? 0 : 2);
				int compVar = h1 < 0.55f ? 1 : 3;

				StampStone(
					cSample.Pos - cSample.Normal * (flip * 6.6f * scale),
					baseAngle + (h0 - 0.5f) * 0.08f,
					21.2f * curveShrink,
					19.2f,
					PickStoneBiome(cSample.ContinuousLevel, courseIdx * 3 + 1),
					heroVar,
					courseIdx * 3 + 1,
					cSample.ContinuousLevel);

				RoadSample sComp = SampleAtArc(sCur + (h2 - 0.5f) * 3.0f * scale, ref arcCursor);
				StampStone(
					sComp.Pos + sComp.Normal * (flip * 12.8f * scale),
					MathF.Atan2(sComp.Tangent.Y, sComp.Tangent.X) + (h1 - 0.5f) * 0.14f,
					15.2f * curveShrink,
					12.4f,
					PickStoneBiome(sComp.ContinuousLevel, courseIdx * 3 + 2),
					compVar,
					courseIdx * 3 + 2,
					sComp.ContinuousLevel);

				sCur += (24.6f + h1 * 2.4f) * scale;
			}
			else
			{
				// Losa ancha ligeramente descentrada + guijarro lateral de remate
				float flip = h0 < 0.5f ? 1f : -1f;
				int slabVar = (courseIdx % 5 == 2) ? 5 : (h1 < 0.5f ? 2 : 0);

				StampStone(
					cSample.Pos - cSample.Normal * (flip * 3.2f * scale),
					baseAngle + (h2 - 0.5f) * 0.07f,
					21.8f * curveShrink,
					17.4f,
					PickStoneBiome(cSample.ContinuousLevel, courseIdx * 3 + 5),
					slabVar,
					courseIdx * 3 + 5,
					cSample.ContinuousLevel);

				RoadSample sPeb = SampleAtArc(sCur + (h1 - 0.5f) * 5.0f * scale, ref arcCursor);
				StampStone(
					sPeb.Pos + sPeb.Normal * (flip * 14.4f * scale),
					MathF.Atan2(sPeb.Tangent.Y, sPeb.Tangent.X) + (h0 - 0.5f) * 0.22f,
					11.4f * curveShrink,
					8.8f,
					PickStoneBiome(sPeb.ContinuousLevel, courseIdx * 3 + 6),
					4,
					courseIdx * 3 + 6,
					sPeb.ContinuousLevel);

				sCur += (24.8f + h2 * 2.2f) * scale;
			}

			courseIdx++;
		}

		// Plazas terminales en Lv 1 (abanico inferior) y Lv 50 (abanico superior)
		for (int capSide = 0; capSide < 2; capSide++)
		{
			bool isStart = capSide == 0;
			RoadSample capSample = isStart ? spine[0] : spine[spine.Length - 1];
			float dirSign = isStart ? -1f : 1f;
			float baseA = MathF.Atan2(dirSign * capSample.Tangent.Y, dirSign * capSample.Tangent.X);
			int bIdx = isStart ? 0 : 5;
			float lv = isStart ? 1f : 50f;
			for (int pIdx = -1; pIdx <= 1; pIdx++)
			{
				float fanAngle = baseA + pIdx * 0.62f;
				Vector2 offsetPos = capSample.Pos + new Vector2(MathF.Cos(fanAngle), MathF.Sin(fanAngle)) * (20.5f * scale);
				StampStone(
					offsetPos,
					fanAngle + MathF.PI * 0.5f,
					13.0f,
					9.5f,
					bIdx,
					pIdx == 0 ? 5 : 4,
					900 + capSide * 10 + pIdx,
					lv);
			}
		}

		// 6. Micro-detalles orgánicos y de bioma en los hombros del sendero (respetando nodos)
		int accentCursor = 0;
		int accentIdx = 0;
		float sAccent = 44f * scale;
		float nodeSafeSq = (NodeRadius + 16f) * (NodeRadius + 16f) * scale * scale;
		while (sAccent < totalArcLen - 44f * scale)
		{
			RoadSample aSample = SampleAtArc(sAccent, ref accentCursor);
			float side = (accentIdx & 1) == 0 ? -1f : 1f;
			float hA = RoadCourseHash01(accentIdx * 37 + 19);
			Vector2 accPos = aSample.Pos + aSample.Normal * (side * (roadHalfW + 8.5f * scale + hA * 4.5f * scale));

			bool tooCloseToNode = false;
			int estNode = Mathf.Clamp((int)MathF.Round(aSample.ContinuousLevel) - 1, 0, GameManager.TotalStoryLevels - 1);
			for (int ni = Math.Max(0, estNode - 1); ni <= Math.Min(GameManager.TotalStoryLevels - 1, estNode + 1); ni++)
			{
				if (accPos.DistanceSquaredTo(_nodePositions[ni]) < nodeSafeSq)
				{
					tooCloseToNode = true;
					break;
				}
			}

			if (!tooCloseToNode)
			{
				int bIdx = GameManager.GetBiomeIndex(Mathf.Clamp((int)MathF.Round(aSample.ContinuousLevel), 1, GameManager.TotalStoryLevels));
				Texture2D accTex = WarmPasturePalette.GetMapRoadAccentTexture(bIdx, accentIdx & 1);
				float aSize = (14.5f + hA * 4.5f) * scale;
				float aRot = (hA - 0.5f) * 0.7f;
				canvas.DrawSetTransform(accPos, aRot, Vector2.One);
				canvas.DrawTextureRect(accTex, new Rect2(-aSize * 0.5f, -aSize * 0.5f, aSize, aSize), false);
			}

			accentIdx++;
			sAccent += (58f + hA * 24f) * scale;
		}

		canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
	}

	private void OnOverlayCanvasDraw()
	{
		Font boldFont = WarmPasturePalette.GetUiBoldFont() ?? ThemeDB.FallbackFont;
		int activeHighlight = _hoveredLevel > 0 ? _hoveredLevel : _selectedLevel;

		if (_hoveredLevel > 0 && _hoveredLevel != _selectedLevel)
		{
			int hIdx = _hoveredLevel - 1;
			DrawLevelMedallionNode(
				_overlayCanvas,
				boldFont,
				_nodePositions[hIdx],
				_hoveredLevel,
				GameManager.GetBiomeIndex(_hoveredLevel),
				isHovered: true,
				isSelected: false,
				isFocused: _hoveredLevel == activeHighlight);
		}

		if (_selectedLevel >= 1 && _selectedLevel <= GameManager.TotalStoryLevels)
		{
			int sIdx = _selectedLevel - 1;
			DrawLevelMedallionNode(
				_overlayCanvas,
				boldFont,
				_nodePositions[sIdx],
				_selectedLevel,
				GameManager.GetBiomeIndex(_selectedLevel),
				isHovered: _selectedLevel == _hoveredLevel,
				isSelected: true,
				isFocused: _selectedLevel == activeHighlight);

			DrawMapPinMarker(_overlayCanvas, _nodePositions[sIdx], GameManager.IsLevelUnlocked(_selectedLevel));
		}
	}

	private void DrawLevelMedallionNode(
		Control canvas,
		Font boldFont,
		Vector2 center,
		int levelNum,
		int biomeIdx,
		bool isHovered,
		bool isSelected,
		bool isFocused)
	{
		bool isMilestone = levelNum is 1 or 9 or 17 or 25 or 33 or 41 or 50;
		bool isUnlocked = GameManager.IsLevelUnlocked(levelNum);
		bool isCompleted = (levelNum < GameManager.HighestStoryLevelUnlocked) ||
						   (levelNum == GameManager.TotalStoryLevels && GameManager.IsStoryCompleted);

		float pulse = isFocused ? 1.0f + 0.045f * MathF.Sin(_pulsePhase * 2.0f) : 1.0f;
		float r = NodeRadius * (isHovered ? 1.10f : (isSelected ? 1.07f : 1.0f)) * pulse;
		Color borderCol = isUnlocked ? BiomeBorderColors[biomeIdx] : new Color("454B54");

		// 1. Halo luminoso de selección / hover o anillo dorado sutil de hito (antialiased)
		if (isSelected || isHovered)
		{
			float ringAlpha = isSelected ? (0.76f + 0.22f * MathF.Sin(_pulsePhase * 2.2f)) : 0.65f;
			Color haloTint = isUnlocked
				? new Color(1.0f, 0.96f, 0.76f, ringAlpha * 0.34f)
				: new Color(0.76f, 0.80f, 0.86f, ringAlpha * 0.26f);
			Color arcTint = isUnlocked
				? new Color(1.0f, 0.98f, 0.88f, ringAlpha)
				: new Color(0.82f, 0.85f, 0.90f, ringAlpha * 0.82f);
			canvas.DrawCircle(center, r + 12.5f, haloTint);
			canvas.DrawArc(center, r + 8.5f, 0f, Mathf.Tau, 48, arcTint, 3.2f, antialiased: true);
		}
		else if (isMilestone && isUnlocked)
		{
			canvas.DrawArc(center, r + 5.5f, 0f, Mathf.Tau, 40, new Color(0.98f, 0.84f, 0.38f, 0.62f), 2.4f, antialiased: true);
		}

		// 2. Medallón HD SSAA 2x2 cacheado (cero diente de sierra, piedra artesanal si está bloqueado)
		Texture2D medTex = WarmPasturePalette.GetMapMedallionTexture(
			biomeIdx,
			isUnlocked,
			isHovered,
			BiomeAccentColors[biomeIdx],
			BiomeBorderColors[biomeIdx]);
		float texScale = r / 46f;
		Rect2 medRect = new(center - new Vector2(64f * texScale, 60f * texScale), new Vector2(128f * texScale, 128f * texScale));
		canvas.DrawTextureRect(medTex, medRect, false);

		// 3. Número de nivel limpio y centrado
		string numText = levelNum.ToString();
		const int numFont = 17;
		Vector2 tSize = boldFont.GetStringSize(numText, fontSize: numFont);
		float baselineY = center.Y + (boldFont.GetAscent(numFont) - boldFont.GetDescent(numFont)) * 0.5f;
		Vector2 tPos = new(center.X - tSize.X * 0.5f, baselineY);

		Color textCol = isUnlocked ? new Color("FFFDF9") : new Color(0.95f, 0.96f, 0.98f, 0.72f);
		canvas.DrawString(boldFont, tPos + new Vector2(0f, 1.5f), numText, fontSize: numFont, modulate: new Color(0.08f, 0.05f, 0.03f, isUnlocked ? 0.55f : 0.45f));
		canvas.DrawString(boldFont, tPos, numText, fontSize: numFont, modulate: textCol);

		// 4. Insignia HD SSAA 2x2 superior derecha: candado botánico, ✓ o ★
		Vector2 badgeCenter = center + new Vector2(r * 0.72f, -r * 0.72f);
		if (!isUnlocked)
		{
			Texture2D lockTex = WarmPasturePalette.GetMapBotanicalLockBadgeTexture();
			const float lockSize = 24f;
			canvas.DrawTextureRect(lockTex, new Rect2(badgeCenter - new Vector2(lockSize * 0.5f, lockSize * 0.5f), new Vector2(lockSize, lockSize)), false);
		}
		else if (isCompleted)
		{
			Color ringCol = isMilestone ? new Color("D49B27") : borderCol;
			Texture2D chkTex = WarmPasturePalette.GetMapCheckBadgeTexture(isMilestone ? biomeIdx + 100 : biomeIdx, ringCol);
			const float chkSize = 22f;
			canvas.DrawTextureRect(chkTex, new Rect2(badgeCenter - new Vector2(chkSize * 0.5f, chkSize * 0.5f), new Vector2(chkSize, chkSize)), false);
		}
		else if (isMilestone)
		{
			Texture2D starTex = WarmPasturePalette.GetMapStarBadgeTexture(biomeIdx, borderCol);
			const float starSize = 22f;
			canvas.DrawTextureRect(starTex, new Rect2(badgeCenter - new Vector2(starSize * 0.5f, starSize * 0.5f), new Vector2(starSize, starSize)), false);
		}
	}

	private void DrawMapPinMarker(Control canvas, Vector2 nodeCenter, bool isUnlocked)
	{
		// Pin clásico HD SSAA flotando suavemente sobre el nivel seleccionado
		float bob = MathF.Sin(_pulsePhase * 2.2f) * 3.8f;
		Vector2 tip = nodeCenter + new Vector2(0f, -NodeRadius - 10f + bob);

		// Sombra elíptica sobre la parte superior del medallón
		canvas.DrawSetTransform(nodeCenter + new Vector2(0f, -NodeRadius - 4f), 0f, new Vector2(1.4f, 0.45f));
		canvas.DrawCircle(Vector2.Zero, 7.5f, new Color(0.10f, 0.06f, 0.03f, 0.30f));
		canvas.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

		Texture2D pinTex = WarmPasturePalette.GetMapPinTexture(isUnlocked);
		Rect2 pinRect = new(tip - new Vector2(16f, 36f), new Vector2(32f, 40f));
		canvas.DrawTextureRect(pinTex, pinRect, false);
	}

	private void ShakeBottomInspectorCard()
	{
		if (_bottomInspectorCard == null)
			return;

		_lockShakeTween?.Kill();
		_lockShakeTween = CreateTween();
		void SetOffsetX(float dx)
		{
			if (!IsInstanceValid(_bottomInspectorCard))
				return;
			_bottomInspectorCard.OffsetLeft = _inspectorBaseLeft + dx;
			_bottomInspectorCard.OffsetRight = _inspectorBaseRight + dx;
		}
		_lockShakeTween.TweenMethod(Callable.From<float>(SetOffsetX), 0f, -8f, 0.045f);
		_lockShakeTween.TweenMethod(Callable.From<float>(SetOffsetX), -8f, 8f, 0.055f);
		_lockShakeTween.TweenMethod(Callable.From<float>(SetOffsetX), 8f, -5f, 0.045f);
		_lockShakeTween.TweenMethod(Callable.From<float>(SetOffsetX), -5f, 0f, 0.045f);
	}

	private void OnPlaySelectedPressed()
	{
		LaunchLevel(_selectedLevel);
	}

	private void LaunchLevel(int levelNumber)
	{
		if (!GameManager.IsLevelUnlocked(levelNumber))
		{
			AudioManager.PlaySfx("sfx_tile_invalid", 0.03f);
			ShakeBottomInspectorCard();
			return;
		}

		AudioManager.PlaySfx("sfx_map_launch", 0.02f);
		GameManager.StartStoryMode(levelNumber);
		GetTree().ChangeSceneToFile(GameManager.MainGameScenePath);
	}

	private void OnBackMenuPressed()
	{
		AudioManager.PlaySfx("sfx_ui_back", 0.03f);
		GetTree().ChangeSceneToFile(GameManager.MainMenuScenePath);
	}
}
