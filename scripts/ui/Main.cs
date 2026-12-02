using Godot;
using System;

public partial class Main : Control
{
	private ColorRect PastureBackdrop;
	private Label ExpressionLabel;
	private Label InstructionsLabel;
	private Button CheckButton;
	private Button nextLevelButton;
	private Button rotateButton;
	private Button resetButton;
	private Button menuButton;
	private Button hintButton;
	private DialogueBox dialogueBox;
	private ArcadeProfileModal _arcadeModal;
	private BiomeController biomeController;
	private BiomeLivingChrome _livingChrome;
	private Label _stageBadgeLabel;
	private Board _board;

	// Panel Lateral Derecho ("Puesto de Trueque") y nodos tematizables por bioma/modo
	private PanelContainer _barterStandPanel;
	private VBoxContainer _standVBox;
	private VBoxContainer _loanButtonsVBox;
	private PanelContainer _barterHeaderBanner;
	private Label _barterTitleLabel;
	private Label _barterSubtitleLabel;
	private ColorRect _woodDivider;
	private PanelContainer _signRulePlaque;
	private Label _signRuleTitleLabel;
	private Label _signRulePositiveLabel;
	private Label _signRuleNegativeLabel;
	private Label _rotateShortcutLabel;
	private Button _loanNullPairButton;
	private Button _loanPositiveXButton;
	private Button _loanNegativeXButton;
	private Button _returnLoansButton;
	private Button _arcadeProfileButton;
	private Button _mapQuickButton;
	private Button _muteToggleButton;

	private T FindUiNode<T>(string name) where T : Node =>
		FindChild(name, true, false) as T;

	public override void _Ready()
	{
		PastureBackdrop = GetNodeOrNull<ColorRect>("PastureBackdrop");
		ExpressionLabel = FindUiNode<Label>("ExpressionLabel");
		InstructionsLabel = FindUiNode<Label>("InstructionsLabel");
		CheckButton = FindUiNode<Button>("CheckButton");
		nextLevelButton = FindUiNode<Button>("NextLevelButton");
		rotateButton = FindUiNode<Button>("RotateButton");
		resetButton = FindUiNode<Button>("ResetButton");
		menuButton = FindUiNode<Button>("MenuButton");
		hintButton = FindUiNode<Button>("HintButton");
		dialogueBox = GetNodeOrNull<DialogueBox>("DialogueBox");
		_arcadeModal = GetNodeOrNull<ArcadeProfileModal>("ArcadeProfileModal");
		biomeController = GetNodeOrNull<BiomeController>("BiomeController");
		_livingChrome = GetNodeOrNull<BiomeLivingChrome>("BiomeLivingChrome");
		_board = FindUiNode<Board>("Board");

		_barterStandPanel = FindUiNode<PanelContainer>("BarterStandPanel");
		_standVBox = FindUiNode<VBoxContainer>("StandVBox");
		_loanButtonsVBox = FindUiNode<VBoxContainer>("LoanButtonsVBox");
		_barterHeaderBanner = FindUiNode<PanelContainer>("BarterHeaderBanner");
		_barterTitleLabel = FindUiNode<Label>("BarterTitleLabel");
		_barterSubtitleLabel = FindUiNode<Label>("BarterSubtitleLabel");
		_woodDivider = FindUiNode<ColorRect>("WoodDivider");
		_signRulePlaque = FindUiNode<PanelContainer>("SignRulePlaque");
		_signRuleTitleLabel = FindUiNode<Label>("SignRuleTitleLabel");
		_signRulePositiveLabel = FindUiNode<Label>("SignRulePositiveLabel");
		_signRuleNegativeLabel = FindUiNode<Label>("SignRuleNegativeLabel");
		_rotateShortcutLabel = FindUiNode<Label>("RotateShortcutLabel");

		_loanNullPairButton = FindUiNode<Button>("LoanNullPairButton");
		_loanPositiveXButton = FindUiNode<Button>("LoanPositiveXButton");
		_loanNegativeXButton = FindUiNode<Button>("LoanNegativeXButton");
		_returnLoansButton = FindUiNode<Button>("ReturnLoansButton");
		_arcadeProfileButton = FindUiNode<Button>("ArcadeProfileButton");
		_mapQuickButton = FindUiNode<Button>("MapQuickButton");
		_muteToggleButton = FindUiNode<Button>("MuteToggleButton");

		// Aplicar tipografía redondeada y suave de granja
		Font boldUi = WarmPasturePalette.GetUiBoldFont();
		ExpressionLabel.AddThemeFontOverride("font", WarmPasturePalette.GetEquationFont());
		_stageBadgeLabel = ExpressionLabel.GetNodeOrNull<Label>("StageBadgeLabel");
		_stageBadgeLabel?.AddThemeFontOverride("font", boldUi);
		InstructionsLabel.AddThemeFontOverride("font", boldUi);
		InstructionsLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;

		_barterTitleLabel?.AddThemeFontOverride("font", boldUi);
		_signRuleTitleLabel?.AddThemeFontOverride("font", boldUi);
		_signRulePositiveLabel?.AddThemeFontOverride("font", boldUi);
		_signRuleNegativeLabel?.AddThemeFontOverride("font", boldUi);

		CheckButton.Text = "Comprobar";
		rotateButton.Text = "Rotar";
		if (hintButton != null)
			hintButton.Text = "Pista";
		if (nextLevelButton != null)
			nextLevelButton.Text = "Siguiente nivel";

		if (biomeController != null)
			biomeController.BiomeApplied += OnBiomeApplied;

		_livingChrome?.BindTargets(
			ExpressionLabel,
			_stageBadgeLabel,
			InstructionsLabel,
			_board,
			_barterStandPanel,
			_barterHeaderBanner,
			CheckButton,
			nextLevelButton,
			rotateButton,
			hintButton,
			menuButton,
			resetButton);

		ApplyModeAtmosphere();
		ApplyBiomeThemeToHud(BiomeController.ActiveProfile, GameManager.CurrentMode);

		if (menuButton != null)
			menuButton.Pressed += OnMenuButtonPressed;
		if (hintButton != null)
			hintButton.Pressed += OnHintButtonPressed;
		if (_arcadeProfileButton != null)
			_arcadeProfileButton.Pressed += OnArcadeProfileButtonPressed;
		if (_arcadeModal != null)
		{
			_arcadeModal.ProfileChanged += OnArcadeModalProfileChanged;
			_arcadeModal.PlayEndlessRequested += OnArcadeModalPlayEndlessRequested;
		}
		if (_mapQuickButton != null)
			_mapQuickButton.Pressed += OnMapQuickButtonPressed;
		if (_muteToggleButton != null)
			_muteToggleButton.Pressed += OnMuteToggleButtonPressed;

		AudioManager.MuteChanged += OnAudioMuteChanged;
		UpdateMuteButtonText(AudioManager.IsMuted);

		if (_board != null)
		{
			_board.TelemetryChanged += OnBoardTelemetryChanged;
			_board.EmitTelemetry();
		}

		Callable.From(() =>
		{
			if (dialogueBox != null &&
				GameManager.TryGetStoryDialogue(GameManager.CurrentLevelNumber, out DialogueLine[] lines))
			{
				dialogueBox.Play(lines, cinematic: true);
			}
		}).CallDeferred();
	}

	public override void _ExitTree()
	{
		if (_board != null)
			_board.TelemetryChanged -= OnBoardTelemetryChanged;
		if (biomeController != null)
			biomeController.BiomeApplied -= OnBiomeApplied;
		if (_arcadeModal != null)
		{
			_arcadeModal.ProfileChanged -= OnArcadeModalProfileChanged;
			_arcadeModal.PlayEndlessRequested -= OnArcadeModalPlayEndlessRequested;
		}
		AudioManager.MuteChanged -= OnAudioMuteChanged;
	}

	private void OnBiomeApplied(BiomeProfile profile, GameMode mode)
	{
		ApplyBiomeThemeToHud(profile, mode);
	}

	private void ApplyBiomeThemeToHud(BiomeProfile profile, GameMode mode)
	{
		bool isEndless = mode == GameMode.Endless;

		StyleButton(
			CheckButton,
			profile.PrimaryBtnBg,
			profile.PrimaryBtnHover,
			profile.PrimaryBtnBorder,
			profile.PrimaryBtnText,
			profile.DisabledBtnBg,
			profile.DisabledBtnBorder,
			profile.DisabledBtnText,
			borderSide: 4,
			borderBottom: 6,
			playDefaultClick: false);

		if (nextLevelButton != null)
		{
			StyleButton(
				nextLevelButton,
				profile.PrimaryBtnBg,
				profile.PrimaryBtnHover,
				profile.PrimaryBtnBorder,
				profile.PrimaryBtnText,
				profile.DisabledBtnBg,
				profile.DisabledBtnBorder,
				profile.DisabledBtnText,
				borderSide: 4,
				borderBottom: 6,
				playDefaultClick: false);
		}

		bool isCelestial = profile.Id == "celestial";
		Vector2 clusterBtnSize = isCelestial ? new Vector2(136f, 48f) : new Vector2(122f, 42f);
		menuButton.CustomMinimumSize = clusterBtnSize;
		resetButton.CustomMinimumSize = clusterBtnSize;
		rotateButton.CustomMinimumSize = clusterBtnSize;
		hintButton.CustomMinimumSize = clusterBtnSize;

		WarmPasturePalette.ApplyTopHudClusterButtonTheme(menuButton, profile.Id, isToolRow: false, fontSize: 15, playDefaultClick: false);
		WarmPasturePalette.ApplyTopHudClusterButtonTheme(resetButton, profile.Id, isToolRow: false, fontSize: 15, playDefaultClick: false);
		WarmPasturePalette.ApplyTopHudClusterButtonTheme(rotateButton, profile.Id, isToolRow: true, fontSize: 15, playDefaultClick: false);
		WarmPasturePalette.ApplyTopHudClusterButtonTheme(hintButton, profile.Id, isToolRow: true, fontSize: 15, playDefaultClick: false);

		// Tematizar el panel lateral ("Puesto de Trueque") según estación o Modo Infinito Arcade
		if (_barterStandPanel?.GetThemeStylebox("panel") is StyleBoxFlat panelStyle)
		{
			StyleBoxFlat copy = (StyleBoxFlat)panelStyle.Duplicate();
			copy.BgColor = new Color(profile.PanelBgColor.R, profile.PanelBgColor.G, profile.PanelBgColor.B, 0.96f);
			copy.BorderColor = profile.PanelBorderColor;
			_barterStandPanel.AddThemeStyleboxOverride("panel", copy);
		}

		if (_barterHeaderBanner?.GetThemeStylebox("panel") is StyleBoxFlat bannerStyle)
		{
			StyleBoxFlat copy = (StyleBoxFlat)bannerStyle.Duplicate();
			copy.BgColor = profile.BannerHeaderBg;
			copy.BorderColor = profile.BannerHeaderBorder;
			_barterHeaderBanner.AddThemeStyleboxOverride("panel", copy);
		}

		Color celestialBronzeOutline = new("4A2E04");

		if (_barterTitleLabel != null)
		{
			_barterTitleLabel.Text = isEndless ? "Trueque Arcade" : "Puesto de Trueque";
			_barterTitleLabel.AddThemeColorOverride("font_color", profile.BannerHeaderText);
			if (isCelestial)
			{
				_barterTitleLabel.AddThemeColorOverride("font_outline_color", celestialBronzeOutline);
				_barterTitleLabel.AddThemeConstantOverride("outline_size", 3);
			}
			else
			{
				_barterTitleLabel.AddThemeConstantOverride("outline_size", 0);
			}
		}

		if (_barterSubtitleLabel != null)
		{
			_barterSubtitleLabel.Text = isEndless ? "Alianza nocturna con Mr. Puffs" : "Pide piezas extra a Mr. Puffs";
			_barterSubtitleLabel.AddThemeColorOverride("font_color", profile.SubtleTextColor);
		}

		if (_woodDivider != null)
		{
			_woodDivider.Color = new Color(profile.PanelBorderColor.R, profile.PanelBorderColor.G, profile.PanelBorderColor.B, 0.35f);
		}

		if (_signRulePlaque?.GetThemeStylebox("panel") is StyleBoxFlat plaqueStyle)
		{
			StyleBoxFlat copy = (StyleBoxFlat)plaqueStyle.Duplicate();
			copy.BgColor = new Color(profile.SignPlaqueBg.R, profile.SignPlaqueBg.G, profile.SignPlaqueBg.B, 0.96f);
			copy.BorderColor = profile.SignPlaqueBorder;
			_signRulePlaque.AddThemeStyleboxOverride("panel", copy);
		}

		bool isDarkHud = isEndless || profile.Id == "burrow";
		if (_signRuleTitleLabel != null)
		{
			Color ruleTitleColor = profile.Id == "burrow"
				? new Color("82F7EC")
				: isEndless
					? new Color("F7D794")
					: isCelestial
						? new Color("5C3E08")
						: profile.HeaderTextColor;
			_signRuleTitleLabel.AddThemeColorOverride("font_color", ruleTitleColor);
		}
		if (_signRulePositiveLabel != null)
			_signRulePositiveLabel.AddThemeColorOverride("font_color", isDarkHud ? new Color("66E373") : new Color(0.12f, 0.42f, 0.14f, 1f));
		if (_signRuleNegativeLabel != null)
		{
			bool blueNeg = WarmPasturePalette.UsesBlueNegativeEdge(profile.Id);
			_signRuleNegativeLabel.Text = blueNeg
				? "● Azul (-) solo une con azul (-)"
				: "● Rojo (-) solo une con rojo (-)";
			_signRuleNegativeLabel.AddThemeColorOverride("font_color", WarmPasturePalette.GetNegativeEdgeLegendColor(profile.Id, isDarkHud));
		}
		if (_rotateShortcutLabel != null)
			_rotateShortcutLabel.AddThemeColorOverride("font_color", profile.SubtleTextColor);

		if (InstructionsLabel?.GetThemeStylebox("normal") is StyleBoxFlat instrStyle)
		{
			StyleBoxFlat copy = (StyleBoxFlat)instrStyle.Duplicate();
			copy.BgColor = new Color(profile.BannerNeutralBg.R, profile.BannerNeutralBg.G, profile.BannerNeutralBg.B, 0.96f);
			copy.BorderColor = profile.BannerNeutralBorder;
			InstructionsLabel.AddThemeStyleboxOverride("normal", copy);
			InstructionsLabel.AddThemeColorOverride("font_color", profile.BannerNeutralText);
		}

		if (_loanNullPairButton != null)
		{
			WarmPasturePalette.ApplyBarterNullPairTheme(_loanNullPairButton, profile.Id, fontSize: 14, playDefaultClick: false);
			_loanNullPairButton.Icon = WarmPasturePalette.GetNullPairIconTexture(128, profile.Id);
			_loanNullPairButton.AddThemeConstantOverride("icon_max_width", 54);
			_loanNullPairButton.AddThemeConstantOverride("h_separation", 8);
			_loanNullPairButton.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmapsAnisotropic;
		}

		if (_loanPositiveXButton != null)
		{
			WarmPasturePalette.ApplyBarterPositiveXTheme(_loanPositiveXButton, profile.Id, fontSize: 14, playDefaultClick: false);
			_loanPositiveXButton.Icon = WarmPasturePalette.GetCropIconTexture("carrot", 128, profile.Id);
			_loanPositiveXButton.AddThemeConstantOverride("icon_max_width", 25);
			_loanPositiveXButton.AddThemeConstantOverride("h_separation", 8);
			_loanPositiveXButton.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmapsAnisotropic;
		}

		if (_loanNegativeXButton != null)
		{
			WarmPasturePalette.ApplyBarterNegativeXTheme(_loanNegativeXButton, profile.Id, fontSize: 14, playDefaultClick: false);
			_loanNegativeXButton.Icon = WarmPasturePalette.GetCropIconTexture("cassava", 128, profile.Id);
			_loanNegativeXButton.AddThemeConstantOverride("icon_max_width", 25);
			_loanNegativeXButton.AddThemeConstantOverride("h_separation", 8);
			_loanNegativeXButton.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmapsAnisotropic;
		}

		if (_returnLoansButton != null)
		{
			WarmPasturePalette.ApplyBarterReturnTheme(_returnLoansButton, profile.Id, fontSize: 13, playDefaultClick: false);
		}

		// En Modo Infinito integramos Salón dentro de LoanButtonsVBox con alturas simétricas y ajuste exacto en 648px
		_standVBox?.AddThemeConstantOverride("separation", isEndless ? 6 : 10);
		_loanButtonsVBox?.AddThemeConstantOverride("separation", isEndless ? 7 : 10);
		if (_loanNullPairButton != null)
			_loanNullPairButton.CustomMinimumSize = new Vector2(0, isEndless ? 43 : 50);
		if (_loanPositiveXButton != null)
			_loanPositiveXButton.CustomMinimumSize = new Vector2(0, isEndless ? 41 : 46);
		if (_loanNegativeXButton != null)
			_loanNegativeXButton.CustomMinimumSize = new Vector2(0, isEndless ? 41 : 46);
		if (_returnLoansButton != null)
			_returnLoansButton.CustomMinimumSize = new Vector2(0, isEndless ? 41 : 44);
		if (_arcadeProfileButton != null)
			_arcadeProfileButton.CustomMinimumSize = new Vector2(0, 41);
		if (_mapQuickButton != null)
			_mapQuickButton.CustomMinimumSize = new Vector2(0, isEndless ? 35 : 40);
		if (_muteToggleButton != null)
			_muteToggleButton.CustomMinimumSize = new Vector2(0, isEndless ? 35 : 40);

		if (_arcadeProfileButton != null)
		{
			_arcadeProfileButton.Visible = isEndless;
			if (isEndless)
			{
				_arcadeProfileButton.Text = $"👑 Salón: {GameManager.ActivePlayerName}";
				WarmPasturePalette.ApplyBarterArcadeSalonTheme(_arcadeProfileButton, fontSize: 13, playDefaultClick: true);
			}
		}

		if (_mapQuickButton != null)
		{
			StyleButton(
				_mapQuickButton,
				profile.TertiaryBtnBg,
				profile.TertiaryBtnHover,
				profile.TertiaryBtnBorder,
				profile.TertiaryBtnText,
				profile.DisabledBtnBg,
				profile.DisabledBtnBorder,
				profile.DisabledBtnText,
				borderSide: 3,
				borderBottom: 4,
				padH: 8f,
				padV: 5f,
				fontSize: 13,
				playDefaultClick: false);
		}

		if (_muteToggleButton != null)
		{
			StyleButton(
				_muteToggleButton,
				profile.SecondaryBtnBg,
				profile.SecondaryBtnHover,
				profile.SecondaryBtnBorder,
				profile.SecondaryBtnText,
				profile.DisabledBtnBg,
				profile.DisabledBtnBorder,
				profile.DisabledBtnText,
				borderSide: 3,
				borderBottom: 4,
				padH: 8f,
				padV: 5f,
				fontSize: 13,
				playDefaultClick: false);
		}

		ApplyCelestialButtonOutline(CheckButton, isCelestial, celestialBronzeOutline, 3);
		ApplyCelestialButtonOutline(nextLevelButton, isCelestial, celestialBronzeOutline, 3);
		ApplyCelestialButtonOutline(_mapQuickButton, isCelestial, celestialBronzeOutline, 3);
		ApplyCelestialButtonOutline(_muteToggleButton, isCelestial, celestialBronzeOutline, 3);

		_livingChrome?.Configure(profile, mode, GameManager.CurrentLevelNumber);
	}

	private static void ApplyCelestialButtonOutline(Button button, bool enable, Color outlineCol, int outlineSize)
	{
		if (button == null)
			return;

		if (enable)
		{
			button.AddThemeColorOverride("font_outline_color", outlineCol);
			button.AddThemeConstantOverride("outline_size", outlineSize);
		}
		else
		{
			button.AddThemeConstantOverride("outline_size", 0);
		}
	}

	private static void StyleButton(
		Button button,
		Color bg,
		Color hoverBg,
		Color border,
		Color textColor,
		Color disabledBg,
		Color disabledBorder,
		Color disabledText,
		int borderSide = 4,
		int borderBottom = 5,
		float padH = 14f,
		float padV = 7f,
		int fontSize = 15,
		bool playDefaultClick = true)
	{
		if (button == null)
			return;

		StyleBoxFlat normal = CreateButtonBox(bg, border, borderSide, borderBottom, padH, padV);
		StyleBoxFlat hover = CreateButtonBox(hoverBg, border.Lightened(0.10f), borderSide, borderBottom, padH, padV);
		StyleBoxFlat pressed = CreateButtonBox(bg.Darkened(0.08f), border, borderSide, 3, padH, padV);
		StyleBoxFlat disabled = CreateButtonBox(disabledBg, disabledBorder, 3, 3, padH, padV);

		button.AddThemeStyleboxOverride("normal", normal);
		button.AddThemeStyleboxOverride("hover", hover);
		button.AddThemeStyleboxOverride("pressed", pressed);
		button.AddThemeStyleboxOverride("focus", hover);
		button.AddThemeStyleboxOverride("disabled", disabled);

		button.AddThemeColorOverride("font_color", textColor);
		button.AddThemeColorOverride("font_hover_color", textColor);
		button.AddThemeColorOverride("font_pressed_color", textColor);
		button.AddThemeColorOverride("font_focus_color", textColor);
		button.AddThemeColorOverride("font_disabled_color", disabledText);
		button.AddThemeFontSizeOverride("font_size", fontSize);

		WarmPasturePalette.AttachButtonJuice(button, 1.03f, overrideFont: true, playDefaultClick: playDefaultClick);
	}

	private static StyleBoxFlat CreateButtonBox(Color bg, Color border, int borderSide, int borderBottom, float padH, float padV)
	{
		return new StyleBoxFlat
		{
			BgColor = bg,
			BorderColor = border,
			BorderWidthLeft = borderSide,
			BorderWidthTop = 3,
			BorderWidthRight = borderSide,
			BorderWidthBottom = borderBottom,
			CornerRadiusTopLeft = 14,
			CornerRadiusTopRight = 14,
			CornerRadiusBottomLeft = 14,
			CornerRadiusBottomRight = 14,
			ContentMarginLeft = padH,
			ContentMarginRight = padH,
			ContentMarginTop = padV,
			ContentMarginBottom = padV,
			ShadowColor = new Color(0.16f, 0.10f, 0.06f, 0.18f),
			ShadowSize = 5,
			ShadowOffset = new Vector2(0, 2)
		};
	}

	private void ApplyModeAtmosphere()
	{
		if (biomeController != null)
		{
			biomeController.BindNodes(
				PastureBackdrop,
				GetNodeOrNull<TextureRect>("BiomeTexture"),
				ExpressionLabel,
				FindUiNode<Control>("Board"),
				GetNodeOrNull<AudioStreamPlayer>("BgmPlayer"));
			biomeController.ApplyForLevel(GameManager.CurrentMode, GameManager.CurrentLevelNumber, immediate: true);
			return;
		}

		if (PastureBackdrop == null)
			return;

		bool isEndless = GameManager.CurrentMode == GameMode.Endless;
		PastureBackdrop.Color = isEndless
			? WarmPasturePalette.TwilightPlum
			: WarmPasturePalette.SageMeadow;
	}

	private void OnBoardTelemetryChanged(BoardTelemetry t)
	{
		if (_returnLoansButton != null)
			_returnLoansButton.Disabled = !t.HasLoanedTiles;
	}

	private bool IsOverlayBlockingHud() =>
		dialogueBox?.IsActive == true || _arcadeModal?.IsOpen == true;

	private void OnArcadeProfileButtonPressed()
	{
		if (IsOverlayBlockingHud())
			return;

		_arcadeModal?.OpenModal(showPlayButton: true, playButtonText: "Reiniciar / Jugar Infinito");
	}

	private void OnArcadeModalProfileChanged()
	{
		if (GameManager.CurrentMode == GameMode.Endless && _arcadeProfileButton != null)
			_arcadeProfileButton.Text = $"👑 Salón: {GameManager.ActivePlayerName}";
		_board?.RefreshHeaderFromProfile();
	}

	private void OnArcadeModalPlayEndlessRequested()
	{
		_arcadeModal?.CloseModal();
		GameManager.StartEndlessMode();
		if (_arcadeProfileButton != null)
			_arcadeProfileButton.Text = $"👑 Salón: {GameManager.ActivePlayerName}";
		_board?.RestartEndlessSessionForActiveProfile();
	}

	private void OnMenuButtonPressed()
	{
		if (IsOverlayBlockingHud())
			return;

		AudioManager.PlaySfx("sfx_ui_back", 0.03f);
		AudioManager.StopBgm(0.25f);
		GetTree().ChangeSceneToFile(GameManager.MainMenuScenePath);
	}

	private void OnMapQuickButtonPressed()
	{
		if (IsOverlayBlockingHud())
			return;

		AudioManager.PlaySfx("sfx_ui_back", 0.03f);
		AudioManager.StopBgm(0.25f);
		GetTree().ChangeSceneToFile(GameManager.LevelSelectScenePath);
	}

	private void OnMuteToggleButtonPressed()
	{
		AudioManager.ToggleMute();
	}

	private void OnAudioMuteChanged(bool isMuted)
	{
		UpdateMuteButtonText(isMuted);
	}

	private void UpdateMuteButtonText(bool isMuted)
	{
		if (_muteToggleButton != null)
			_muteToggleButton.Text = isMuted ? "Sonido: OFF" : "Sonido: ON";
	}

	private void OnHintButtonPressed()
	{
		if (dialogueBox == null || IsOverlayBlockingHud())
			return;

		FindUiNode<Board>("Board")?.ActivateHologramBlueprint();

		AlgebraLevel level = GameManager.CurrentLevel;
		bool isNonMonic = level.ExpectedXSquared > 1;
		bool needsNullPair = level.ExpectedUnits < 0;
		bool hasNegativeX = level.ExpectedX < 0;
		string activeBiomeId = BiomeController.ActiveProfile.Id;
		bool usesBlueNeg = WarmPasturePalette.UsesBlueNegativeEdge(activeBiomeId);
		string negColorHex = usesBlueNeg ? "#2B6EA3" : "#B02420";
		string negEdgeWord = WarmPasturePalette.GetNegativeEdgeDisplayName(activeBiomeId);
		string barDesc = hasNegativeX
			? "las barras [color=#804670][b]-x[/b][/color]"
			: "las barras [color=#D99B26][b]+x[/b][/color]";

		DialogueLine[] hint;
		if (isNonMonic && needsNullPair)
		{
			hint = new DialogueLine[]
			{
				new("kiwi", "thinking", $"He proyectado la [color=#28B835][b]silueta objetivo[/b][/color]. Junta las [color=#5B9E7D][b]{level.ExpectedXSquared} piezas +x²[/b][/color] en un bloque de [b]{level.Alpha}x por {level.Beta}x[/b] en la esquina."),
				new("zarigueya", "smug", $"Con cuadritos [color=#C25953][b]-1[/b][/color], pide un [color=#28B835][b]Par Nulo (+x / -x)[/b][/color] a la derecha y alinea su borde [color=#28B835][b]+ verde[/b][/color] o [color={negColorHex}][b]- {negEdgeWord}[/b][/color] con cada barra.")
			};
		}
		else if (isNonMonic)
		{
			hint = new DialogueLine[]
			{
				new("kiwi", "thinking", $"Marqué en el suelo la [color=#28B835][b]silueta punteada[/b][/color]. Junta las [color=#5B9E7D][b]{level.ExpectedXSquared} piezas +x²[/b][/color] en la esquina en un bloque de [b]{level.Alpha}x por {level.Beta}x[/b]."),
				new("kiwi", "happy", $"Alinea {barDesc} junto a [b]+x²[/b] y gira los cuadritos para que el signo ([color=#28B835][b]+ verde[/b][/color] / [color={negColorHex}][b]- {negEdgeWord}[/b][/color]) coincida con cada barra.")
			};
		}
		else if (needsNullPair)
		{
			hint = new DialogueLine[]
			{
				new("zarigueya", "smug", "Como el término independiente es [color=#C25953][b]negativo[/b][/color], los factores tienen signos opuestos."),
				new("kiwi", "happy", $"Sigue la [color=#28B835][b]silueta punteada[/b][/color], pide un [color=#28B835][b]Par Nulo (+x / -x)[/b][/color] y alinea [color=#28B835][b]+ verde[/b][/color] o [color={negColorHex}][b]- {negEdgeWord}[/b][/color] de cada [b]-1[/b] con su barra.")
			};
		}
		else
		{
			hint = new DialogueLine[]
			{
				new("kiwi", "thinking", $"Dibujé la [color=#28B835][b]silueta verde[/b][/color]. Coloca [color=#5B9E7D][b]+x²[/b][/color] en la esquina, {barDesc} a sus lados y los cuadritos en la esquina opuesta."),
				new("kiwi", "happy", $"Gira barras y cuadritos con [b][R][/b] o doble clic para alinear [color=#28B835][b]+ verde[/b][/color] o [color={negColorHex}][b]- {negEdgeWord}[/b][/color] con cada barra. Entre iguales la unión es neutra.")
			};
		}

		dialogueBox.Play(hint, cinematic: false);
	}
}
