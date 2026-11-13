using Godot;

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

		// Aplicar tipografía redondeada y suave de granja
		ExpressionLabel.AddThemeFontOverride("font", WarmPasturePalette.GetEquationFont());
		if (ExpressionLabel.GetNodeOrNull<Label>("StageBadgeLabel") is Label stageBadge)
		{
			stageBadge.AddThemeFontOverride("font", WarmPasturePalette.GetUiBoldFont());
		}
		InstructionsLabel.AddThemeFontOverride("font", WarmPasturePalette.GetUiBoldFont());
		InstructionsLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;

		CheckButton.Text = "Comprobar Cosecha";
		rotateButton.Text = "Rotar Pieza";
		if (nextLevelButton != null)
			nextLevelButton.Text = "Siguiente Nivel";

		ApplyUnifiedButtonHierarchy();

		if (menuButton != null)
			menuButton.Pressed += OnMenuButtonPressed;
		if (hintButton != null)
			hintButton.Pressed += OnHintButtonPressed;

		ApplyModeAtmosphere();

		Callable.From(() =>
		{
			if (dialogueBox != null &&
				GameManager.TryGetStoryDialogue(GameManager.CurrentLevelNumber, out DialogueLine[] lines))
			{
				dialogueBox.Play(lines, cinematic: true);
			}
		}).CallDeferred();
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
			borderBottom: 6);

		if (nextLevelButton != null)
		{
			StyleButton(
				nextLevelButton,
				WarmPasturePalette.PrimaryBtnBg,
				WarmPasturePalette.PrimaryBtnHover,
				WarmPasturePalette.PrimaryBtnBorder,
				WarmPasturePalette.PrimaryBtnText,
				borderSide: 4,
				borderBottom: 6);
		}

		StyleButton(
			rotateButton,
			WarmPasturePalette.SecondaryBtnBg,
			WarmPasturePalette.SecondaryBtnHover,
			WarmPasturePalette.SecondaryBtnBorder,
			WarmPasturePalette.SecondaryBtnText,
			borderSide: 4,
			borderBottom: 5);

		if (hintButton != null)
		{
			StyleButton(
				hintButton,
				WarmPasturePalette.SecondaryBtnBg,
				WarmPasturePalette.SecondaryBtnHover,
				WarmPasturePalette.SecondaryBtnBorder,
				WarmPasturePalette.SecondaryBtnText,
				borderSide: 4,
				borderBottom: 5);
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
				borderBottom: 5);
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
				borderBottom: 5);
		}

		if (GetNodeOrNull<Button>("LoanDrawerRoot/DrawerPanel/VBoxContainer/LoanNullPairButton") is Button nullPairBtn)
		{
			StyleButton(
				nullPairBtn,
				WarmPasturePalette.PrimaryBtnBg,
				WarmPasturePalette.PrimaryBtnHover,
				WarmPasturePalette.PrimaryBtnBorder,
				WarmPasturePalette.PrimaryBtnText,
				borderSide: 4,
				borderBottom: 5,
				padH: 12f,
				padV: 8f);
		}

		if (GetNodeOrNull<Button>("LoanDrawerRoot/DrawerPanel/VBoxContainer/LoanPositiveXButton") is Button posBtn)
		{
			StyleButton(
				posBtn,
				WarmPasturePalette.SecondaryBtnBg,
				WarmPasturePalette.SecondaryBtnHover,
				WarmPasturePalette.SecondaryBtnBorder,
				WarmPasturePalette.SecondaryBtnText,
				borderSide: 3,
				borderBottom: 4,
				padH: 12f,
				padV: 8f);
		}

		if (GetNodeOrNull<Button>("LoanDrawerRoot/DrawerPanel/VBoxContainer/LoanNegativeXButton") is Button negBtn)
		{
			StyleButton(
				negBtn,
				WarmPasturePalette.SecondaryBtnBg,
				WarmPasturePalette.SecondaryBtnHover,
				WarmPasturePalette.SecondaryBtnBorder,
				WarmPasturePalette.SecondaryBtnText,
				borderSide: 3,
				borderBottom: 4,
				padH: 12f,
				padV: 8f);
		}

		if (GetNodeOrNull<Button>("LoanDrawerRoot/DrawerPanel/VBoxContainer/ReturnLoansButton") is Button returnBtn)
		{
			StyleButton(
				returnBtn,
				WarmPasturePalette.TertiaryBtnBg,
				WarmPasturePalette.TertiaryBtnHover,
				WarmPasturePalette.TertiaryBtnBorder,
				WarmPasturePalette.TertiaryBtnText,
				borderSide: 3,
				borderBottom: 4,
				padH: 12f,
				padV: 8f);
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
		float padV = 7f)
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
		button.AddThemeFontSizeOverride("font_size", 15);

		WarmPasturePalette.AttachButtonJuice(button, 1.03f);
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
				GetNodeOrNull<Control>("VBoxContainer/Board"),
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

	private void OnMenuButtonPressed()
	{
		if (dialogueBox?.IsActive == true)
			return;

		GetTree().ChangeSceneToFile(GameManager.MainMenuScenePath);
	}

	private void OnHintButtonPressed()
	{
		if (dialogueBox == null || dialogueBox.IsActive)
			return;

		GetNodeOrNull<Board>("VBoxContainer/Board")?.ActivateHologramBlueprint();

		AlgebraLevel level = GameManager.CurrentLevel;
		bool isNonMonic = level.ExpectedXSquared > 1;
		bool needsNullPair = level.ExpectedUnits < 0;

		DialogueLine[] hint;
		if (isNonMonic && needsNullPair)
		{
			hint = new DialogueLine[]
			{
				new("kiwi", "thinking", $"He proyectado la [color=#28B835][b]silueta objetivo[/b][/color] en la parcela. Primero une las [color=#5B9E7D][b]{level.ExpectedXSquared} piezas +x²[/b][/color] formando un bloque de [b]{level.Alpha}x por {level.Beta}x[/b] en la esquina."),
				new("zarigueya", "smug", "Como las unidades son [color=#C25953][b]negativas[/b][/color], abre [color=#804670][b]Trueque (>)[/b][/color] y pide un [color=#28B835][b]Par Nulo (+x / -x)[/b][/color] para cubrir ambos lados del bloque.")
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
				new("kiwi", "happy", "¡Observa la [color=#28B835][b]silueta punteada[/b][/color] en la parcela! Abre [color=#804670][b]Trueque (>)[/b][/color] a la izquierda y pide un [color=#28B835][b]Par Nulo (+x / -x)[/b][/color] para rellenar esa silueta.")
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
