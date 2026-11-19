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
	private BiomeController biomeController;
	private Board _board;

	// Panel Lateral Derecho ("Puesto de Trueque")
	private Button _loanNullPairButton;
	private Button _loanPositiveXButton;
	private Button _loanNegativeXButton;
	private Button _returnLoansButton;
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
		biomeController = GetNodeOrNull<BiomeController>("BiomeController");
		_board = FindUiNode<Board>("Board");

		_loanNullPairButton = FindUiNode<Button>("LoanNullPairButton");
		_loanPositiveXButton = FindUiNode<Button>("LoanPositiveXButton");
		_loanNegativeXButton = FindUiNode<Button>("LoanNegativeXButton");
		_returnLoansButton = FindUiNode<Button>("ReturnLoansButton");
		_mapQuickButton = FindUiNode<Button>("MapQuickButton");
		_muteToggleButton = FindUiNode<Button>("MuteToggleButton");

		// Aplicar tipografía redondeada y suave de granja
		Font boldUi = WarmPasturePalette.GetUiBoldFont();
		ExpressionLabel.AddThemeFontOverride("font", WarmPasturePalette.GetEquationFont());
		if (ExpressionLabel.GetNodeOrNull<Label>("StageBadgeLabel") is Label stageBadge)
		{
			stageBadge.AddThemeFontOverride("font", boldUi);
		}
		InstructionsLabel.AddThemeFontOverride("font", boldUi);
		InstructionsLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;

		FindUiNode<Label>("BarterTitleLabel")?.AddThemeFontOverride("font", boldUi);
		FindUiNode<Label>("SignRuleTitleLabel")?.AddThemeFontOverride("font", boldUi);
		FindUiNode<Label>("SignRulePositiveLabel")?.AddThemeFontOverride("font", boldUi);
		FindUiNode<Label>("SignRuleNegativeLabel")?.AddThemeFontOverride("font", boldUi);

		CheckButton.Text = "Comprobar Cosecha";
		rotateButton.Text = "Rotar Pieza";
		if (nextLevelButton != null)
			nextLevelButton.Text = "Siguiente Nivel";

		ApplyModeAtmosphere();
		ApplyUnifiedButtonHierarchy();

		if (menuButton != null)
			menuButton.Pressed += OnMenuButtonPressed;
		if (hintButton != null)
			hintButton.Pressed += OnHintButtonPressed;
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
		AudioManager.MuteChanged -= OnAudioMuteChanged;
	}

	private void ApplyUnifiedButtonHierarchy()
	{
		StyleButton(
			CheckButton,
			WarmPasturePalette.PrimaryBtnBg,
			WarmPasturePalette.PrimaryBtnHover,
			WarmPasturePalette.PrimaryBtnBorder,
			WarmPasturePalette.PrimaryBtnText,
			borderSide: 4,
			borderBottom: 6,
			playDefaultClick: false);

		if (nextLevelButton != null)
		{
			StyleButton(
				nextLevelButton,
				WarmPasturePalette.PrimaryBtnBg,
				WarmPasturePalette.PrimaryBtnHover,
				WarmPasturePalette.PrimaryBtnBorder,
				WarmPasturePalette.PrimaryBtnText,
				borderSide: 4,
				borderBottom: 6,
				playDefaultClick: false);
		}

		StyleButton(
			rotateButton,
			WarmPasturePalette.SecondaryBtnBg,
			WarmPasturePalette.SecondaryBtnHover,
			WarmPasturePalette.SecondaryBtnBorder,
			WarmPasturePalette.SecondaryBtnText,
			borderSide: 4,
			borderBottom: 5,
			playDefaultClick: false);

		if (hintButton != null)
		{
			StyleButton(
				hintButton,
				WarmPasturePalette.SecondaryBtnBg,
				WarmPasturePalette.SecondaryBtnHover,
				WarmPasturePalette.SecondaryBtnBorder,
				WarmPasturePalette.SecondaryBtnText,
				borderSide: 4,
				borderBottom: 5,
				playDefaultClick: false);
		}

		if (menuButton != null)
		{
			StyleButton(
				menuButton,
				WarmPasturePalette.TertiaryBtnBg,
				WarmPasturePalette.TertiaryBtnHover,
				WarmPasturePalette.TertiaryBtnBorder,
				WarmPasturePalette.TertiaryBtnText,
				borderSide: 4,
				borderBottom: 5,
				playDefaultClick: false);
		}

		if (resetButton != null)
		{
			StyleButton(
				resetButton,
				WarmPasturePalette.TertiaryBtnBg,
				WarmPasturePalette.TertiaryBtnHover,
				WarmPasturePalette.TertiaryBtnBorder,
				WarmPasturePalette.TertiaryBtnText,
				borderSide: 4,
				borderBottom: 5,
				playDefaultClick: false);
		}

		if (_loanNullPairButton != null)
		{
			WarmPasturePalette.ApplyHarvestGreenWoodPlankButtonTheme(_loanNullPairButton, fontSize: 14, playDefaultClick: false);
			_loanNullPairButton.Icon = WarmPasturePalette.GetNullPairIconTexture(20);
			_loanNullPairButton.AddThemeConstantOverride("h_separation", 8);
		}

		if (_loanPositiveXButton != null)
		{
			WarmPasturePalette.ApplySeasonalWoodPlankButtonTheme(_loanPositiveXButton, BiomeController.ActiveProfile.Id, fontSize: 14, playDefaultClick: false);
			_loanPositiveXButton.Icon = WarmPasturePalette.GetCropIconTexture("carrot", 20);
			_loanPositiveXButton.AddThemeConstantOverride("h_separation", 8);
		}

		if (_loanNegativeXButton != null)
		{
			WarmPasturePalette.ApplyBarnabyWoodPlankButtonTheme(_loanNegativeXButton, fontSize: 14, playDefaultClick: false);
			_loanNegativeXButton.Icon = WarmPasturePalette.GetCropIconTexture("cassava", 20);
			_loanNegativeXButton.AddThemeConstantOverride("h_separation", 8);
		}

		if (_returnLoansButton != null)
		{
			WarmPasturePalette.ApplyWeatheredWoodPlankButtonTheme(_returnLoansButton, fontSize: 13, playDefaultClick: false);
		}

		if (_mapQuickButton != null)
		{
			StyleButton(
				_mapQuickButton,
				WarmPasturePalette.TertiaryBtnBg,
				WarmPasturePalette.TertiaryBtnHover,
				WarmPasturePalette.TertiaryBtnBorder,
				WarmPasturePalette.TertiaryBtnText,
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
				WarmPasturePalette.SecondaryBtnBg,
				WarmPasturePalette.SecondaryBtnHover,
				WarmPasturePalette.SecondaryBtnBorder,
				WarmPasturePalette.SecondaryBtnText,
				borderSide: 3,
				borderBottom: 4,
				padH: 8f,
				padV: 5f,
				fontSize: 13,
				playDefaultClick: false);
		}
	}

	private static void StyleButton(
		Button button,
		Color bg,
		Color hoverBg,
		Color border,
		Color textColor,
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
		StyleBoxFlat disabled = CreateButtonBox(
			WarmPasturePalette.DisabledBtnBg,
			WarmPasturePalette.DisabledBtnBorder,
			3,
			3,
			padH,
			padV);

		button.AddThemeStyleboxOverride("normal", normal);
		button.AddThemeStyleboxOverride("hover", hover);
		button.AddThemeStyleboxOverride("pressed", pressed);
		button.AddThemeStyleboxOverride("focus", hover);
		button.AddThemeStyleboxOverride("disabled", disabled);

		button.AddThemeColorOverride("font_color", textColor);
		button.AddThemeColorOverride("font_hover_color", textColor);
		button.AddThemeColorOverride("font_pressed_color", textColor);
		button.AddThemeColorOverride("font_focus_color", textColor);
		button.AddThemeColorOverride("font_disabled_color", WarmPasturePalette.DisabledBtnText);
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

	private void OnMenuButtonPressed()
	{
		if (dialogueBox?.IsActive == true)
			return;

		AudioManager.PlaySfx("sfx_ui_back", 0.03f);
		AudioManager.StopBgm(0.25f);
		GetTree().ChangeSceneToFile(GameManager.MainMenuScenePath);
	}

	private void OnMapQuickButtonPressed()
	{
		if (dialogueBox?.IsActive == true)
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
		if (dialogueBox == null || dialogueBox.IsActive)
			return;

		FindUiNode<Board>("Board")?.ActivateHologramBlueprint();

		AlgebraLevel level = GameManager.CurrentLevel;
		bool isNonMonic = level.ExpectedXSquared > 1;
		bool needsNullPair = level.ExpectedUnits < 0;

		DialogueLine[] hint;
		if (isNonMonic && needsNullPair)
		{
			hint = new DialogueLine[]
			{
				new("kiwi", "thinking", $"He proyectado la [color=#28B835][b]silueta objetivo[/b][/color] en la parcela. Primero une las [color=#5B9E7D][b]{level.ExpectedXSquared} piezas +x²[/b][/color] formando un bloque de [b]{level.Alpha}x por {level.Beta}x[/b] en la esquina."),
				new("zarigueya", "smug", "Como las unidades son [color=#C25953][b]negativas[/b][/color], usa [color=#804670][b]el Puesto de Trueque[/b][/color] a la derecha y pide un [color=#28B835][b]Par Nulo (+x / -x)[/b][/color] para cubrir ambos lados.")
			};
		}
		else if (isNonMonic)
		{
			hint = new DialogueLine[]
			{
				new("kiwi", "thinking", $"He marcado en el suelo la [color=#28B835][b]silueta punteada[/b][/color] del rectángulo. Agrupa las [color=#5B9E7D][b]{level.ExpectedXSquared} piezas +x²[/b][/color] en la esquina formando un bloque de [b]{level.Alpha}x por {level.Beta}x[/b]."),
				new("kiwi", "happy", "Después alinea las barras [color=#D99B26][b]x[/b][/color] cubriendo el ancho y el alto del bloque [b]+x²[/b], y cierra la esquina con las unidades.")
			};
		}
		else if (needsNullPair)
		{
			hint = new DialogueLine[]
			{
				new("zarigueya", "smug", "Como el término independiente es [color=#C25953][b]negativo[/b][/color], los factores tienen signos opuestos."),
				new("kiwi", "happy", "¡Observa la [color=#28B835][b]silueta punteada[/b][/color] en la parcela! Pide un [color=#28B835][b]Par Nulo (+x / -x)[/b][/color] en [color=#804670][b]el Puesto de Trueque[/b][/color] a la derecha para rellenar esa silueta.")
			};
		}
		else
		{
			hint = new DialogueLine[]
			{
				new("kiwi", "thinking", "He dibujado la [color=#28B835][b]silueta punteada verde[/b][/color] del rectángulo objetivo. Coloca [color=#5B9E7D][b]+x²[/b][/color] en la esquina, las barras [color=#D99B26][b]+x[/b][/color] a sus lados y las unidades en la esquina opuesta."),
				new("kiwi", "happy", "Recuerda que los bordes que se tocan deben tener el [b]mismo color[/b] ([color=#28B835][b]verde +[/b][/color] con [color=#28B835][b]verde +[/b][/color], [color=#D6453D][b]rojo -[/b][/color] con [color=#D6453D][b]rojo -[/b][/color]).")
			};
		}

		dialogueBox.Play(hint, cinematic: false);
	}
}
