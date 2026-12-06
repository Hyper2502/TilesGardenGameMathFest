using Godot;
using System;

/// <summary>
/// Modal compacto de autenticación para el Modo Profesor ("Modo Administrador").
/// Verifica la contraseña mediante <c>GameManager.TryAuthenticateAdminWithResult</c> (BCrypt + bloqueo anti fuerza bruta)
/// sin almacenar texto plano ni exponer configuraciones externas.
/// </summary>
public partial class AdminAuthModal : Control
{
	public event Action AdminUnlocked;
	public event Action ModalClosed;

	public bool IsOpen => Visible;

	private PanelContainer _card;
	private LineEdit _passwordInput;
	private Button _toggleSecretButton;
	private Label _feedbackLabel;
	private Button _cancelButton;
	private Button _submitButton;
	private Tween _shakeTween;

	public override void _Ready()
	{
		Name = "AdminAuthModal";
		ZIndex = 40;
		Visible = false;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;

		Font boldFont = WarmPasturePalette.GetUiBoldFont();

		ColorRect dimmer = new()
		{
			Name = "AdminDimmer",
			Color = new Color(0.06f, 0.04f, 0.03f, 0.62f),
			MouseFilter = MouseFilterEnum.Stop
		};
		dimmer.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(dimmer);

		MarginContainer positionMargin = new()
		{
			Name = "AdminPositionMargin",
			MouseFilter = MouseFilterEnum.Ignore
		};
		positionMargin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		positionMargin.AddThemeConstantOverride("margin_left", 24);
		positionMargin.AddThemeConstantOverride("margin_top", 24);
		positionMargin.AddThemeConstantOverride("margin_right", 24);
		positionMargin.AddThemeConstantOverride("margin_bottom", 96);
		AddChild(positionMargin);

		CenterContainer centerBox = new()
		{
			Name = "AdminCenterBox",
			MouseFilter = MouseFilterEnum.Ignore
		};
		centerBox.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		centerBox.SizeFlagsVertical = SizeFlags.ExpandFill;
		positionMargin.AddChild(centerBox);

		StyleBoxFlat cardStyle = new()
		{
			BgColor = new Color("FAF5E8"),
			BorderColor = new Color("7C502D"),
			BorderWidthLeft = 3,
			BorderWidthTop = 3,
			BorderWidthRight = 3,
			BorderWidthBottom = 5,
			CornerRadiusTopLeft = 18,
			CornerRadiusTopRight = 18,
			CornerRadiusBottomLeft = 18,
			CornerRadiusBottomRight = 18,
			ContentMarginLeft = 24,
			ContentMarginTop = 20,
			ContentMarginRight = 24,
			ContentMarginBottom = 20,
			ShadowColor = new Color(0.10f, 0.06f, 0.03f, 0.35f),
			ShadowSize = 14,
			ShadowOffset = new Vector2(0, 6)
		};

		_card = new PanelContainer
		{
			Name = "AdminAuthCard",
			CustomMinimumSize = new Vector2(440f, 236f)
		};
		_card.AddThemeStyleboxOverride("panel", cardStyle);
		centerBox.AddChild(_card);

		VBoxContainer vbox = new()
		{
			Name = "AdminVBox"
		};
		vbox.AddThemeConstantOverride("separation", 11);
		_card.AddChild(vbox);

		Label titleLabel = new()
		{
			Name = "AdminTitleLabel",
			Text = "Modo profesor",
			HorizontalAlignment = HorizontalAlignment.Center
		};
		titleLabel.AddThemeFontOverride("font", boldFont);
		titleLabel.AddThemeFontSizeOverride("font_size", 21);
		titleLabel.AddThemeColorOverride("font_color", new Color("3D2718"));
		vbox.AddChild(titleLabel);

		Label subtitleLabel = new()
		{
			Name = "AdminSubtitleLabel",
			Text = "Ingresa la contraseña docente para desbloquear niveles y gestionar perfiles.",
			HorizontalAlignment = HorizontalAlignment.Center,
			AutowrapMode = TextServer.AutowrapMode.WordSmart
		};
		subtitleLabel.AddThemeFontOverride("font", boldFont);
		subtitleLabel.AddThemeFontSizeOverride("font_size", 13);
		subtitleLabel.AddThemeColorOverride("font_color", new Color("6E523B"));
		vbox.AddChild(subtitleLabel);

		_passwordInput = new LineEdit
		{
			Name = "AdminPasswordInput",
			Secret = true,
			SecretCharacter = "•",
			PlaceholderText = "Contraseña del profesor",
			CustomMinimumSize = new Vector2(0f, 42f),
			ClearButtonEnabled = true,
			Editable = true,
			FocusMode = FocusModeEnum.All,
			CaretBlink = true,
			CaretBlinkInterval = 0.50f
		};
		StyleBoxFlat inputNormal = new()
		{
			BgColor = new Color("FFFDF9"),
			BorderColor = new Color("CCA680"),
			BorderWidthLeft = 2,
			BorderWidthTop = 2,
			BorderWidthRight = 2,
			BorderWidthBottom = 3,
			CornerRadiusTopLeft = 10,
			CornerRadiusTopRight = 10,
			CornerRadiusBottomLeft = 10,
			CornerRadiusBottomRight = 10,
			ContentMarginLeft = 14,
			ContentMarginRight = 14,
			ContentMarginTop = 7,
			ContentMarginBottom = 7
		};
		StyleBoxFlat inputFocus = (StyleBoxFlat)inputNormal.Duplicate();
		inputFocus.BorderColor = new Color("A8774C");
		inputFocus.BgColor = new Color("FFFFFF");
		_passwordInput.AddThemeStyleboxOverride("normal", inputNormal);
		_passwordInput.AddThemeStyleboxOverride("focus", inputFocus);
		_passwordInput.AddThemeFontOverride("font", boldFont);
		_passwordInput.AddThemeFontSizeOverride("font_size", 15);
		_passwordInput.AddThemeColorOverride("font_color", new Color("3D2718"));
		_passwordInput.AddThemeColorOverride("font_placeholder_color", new Color("8C7662"));
		_passwordInput.AddThemeColorOverride("caret_color", new Color("3D2718"));
		_passwordInput.AddThemeColorOverride("selection_color", new Color(0.66f, 0.46f, 0.29f, 0.34f));
		_passwordInput.AddThemeColorOverride("clear_button_color", new Color("8D5B35"));
		_passwordInput.AddThemeColorOverride("clear_button_color_pressed", new Color("3D2718"));
		_passwordInput.AddThemeConstantOverride("caret_width", 2);
		_passwordInput.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		_passwordInput.TextSubmitted += _ => SubmitPassword();
		vbox.AddChild(BuildPasswordInputRow(inputNormal, boldFont));

		_feedbackLabel = new Label
		{
			Name = "AdminFeedbackLabel",
			Text = "",
			CustomMinimumSize = new Vector2(0f, 18f),
			HorizontalAlignment = HorizontalAlignment.Center,
			AutowrapMode = TextServer.AutowrapMode.WordSmart
		};
		_feedbackLabel.AddThemeFontOverride("font", boldFont);
		_feedbackLabel.AddThemeFontSizeOverride("font_size", 12);
		_feedbackLabel.AddThemeColorOverride("font_color", new Color("C93B32"));
		vbox.AddChild(_feedbackLabel);

		HBoxContainer buttonsRow = new()
		{
			Name = "AdminButtonsRow"
		};
		buttonsRow.AddThemeConstantOverride("separation", 12);
		buttonsRow.Alignment = BoxContainer.AlignmentMode.Center;
		vbox.AddChild(buttonsRow);

		_cancelButton = new Button
		{
			Name = "AdminCancelButton",
			Text = "Cancelar",
			CustomMinimumSize = new Vector2(128f, 38f)
		};
		WarmPasturePalette.ApplyWeatheredWoodPlankButtonTheme(_cancelButton, fontSize: 14, playDefaultClick: false);
		_cancelButton.Pressed += CloseModal;
		buttonsRow.AddChild(_cancelButton);

		_submitButton = new Button
		{
			Name = "AdminSubmitButton",
			Text = "Ingresar",
			CustomMinimumSize = new Vector2(128f, 38f)
		};
		WarmPasturePalette.ApplyWeatheredWoodPlankButtonTheme(_submitButton, fontSize: 14, playDefaultClick: false);
		_submitButton.Pressed += SubmitPassword;
		buttonsRow.AddChild(_submitButton);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!Visible)
			return;

		if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo && keyEvent.Keycode == Key.Escape)
		{
			GetViewport()?.SetInputAsHandled();
			CloseModal();
		}
	}

	private HBoxContainer BuildPasswordInputRow(StyleBoxFlat inputNormal, Font boldFont)
	{
		HBoxContainer row = new() { Name = "AdminPasswordRow" };
		row.AddThemeConstantOverride("separation", 8);
		row.AddChild(_passwordInput);
		_toggleSecretButton = CreateSecretToggleButton(inputNormal, boldFont);
		row.AddChild(_toggleSecretButton);
		return row;
	}

	private Button CreateSecretToggleButton(StyleBoxFlat inputNormal, Font boldFont)
	{
		Button btn = new() { Name = "AdminToggleSecretButton", Text = "Ver", TooltipText = "Mostrar u ocultar contraseña", CustomMinimumSize = new Vector2(82f, 42f), FocusMode = FocusModeEnum.None };
		StyleBoxFlat normal = (StyleBoxFlat)inputNormal.Duplicate();
		normal.BgColor = new Color("F6EAD8");
		normal.ContentMarginLeft = 10;
		normal.ContentMarginRight = 10;
		StyleBoxFlat hover = (StyleBoxFlat)normal.Duplicate();
		hover.BgColor = new Color("EEDAC0");
		hover.BorderColor = new Color("A8774C");
		btn.AddThemeStyleboxOverride("normal", normal);
		btn.AddThemeStyleboxOverride("hover", hover);
		btn.AddThemeStyleboxOverride("pressed", hover);
		btn.AddThemeFontOverride("font", boldFont);
		btn.AddThemeFontSizeOverride("font_size", 13);
		btn.AddThemeColorOverride("font_color", new Color("3D2718"));
		btn.AddThemeColorOverride("font_hover_color", new Color("3D2718"));
		btn.AddThemeColorOverride("font_pressed_color", new Color("3D2718"));
		btn.Pressed += OnToggleSecretPressed;
		return btn;
	}

	private void OnToggleSecretPressed()
	{
		if (_passwordInput == null || _toggleSecretButton == null)
			return;
		_passwordInput.Secret = !_passwordInput.Secret;
		_toggleSecretButton.Text = _passwordInput.Secret ? "Ver" : "Ocultar";
		AudioManager.PlaySfx("sfx_ui_hover", 0.02f, -4f);
		_passwordInput.GrabFocus();
		_passwordInput.CaretColumn = _passwordInput.Text.Length;
	}

	private void ResetPasswordVisibility()
	{
		if (_passwordInput != null)
			_passwordInput.Secret = true;
		if (_toggleSecretButton != null)
			_toggleSecretButton.Text = "Ver";
	}

	public void OpenModal()
	{
		if (GameManager.IsAdminMode)
			return;

		ResetPasswordVisibility();
		_passwordInput?.Clear();
		if (_feedbackLabel != null)
			_feedbackLabel.Text = "";
		Visible = true;
		Modulate = new Color(1f, 1f, 1f, 0f);
		Tween fade = CreateTween();
		fade.TweenProperty(this, "modulate:a", 1f, 0.16f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		AudioManager.PlaySfx("sfx_ui_hover", 0.02f, 2f);
		Callable.From(() =>
		{
			if (IsInstanceValid(_passwordInput) && Visible)
				_passwordInput.GrabFocus();
		}).CallDeferred();
	}

	public void CloseModal()
	{
		if (!Visible)
			return;

		ResetPasswordVisibility();
		_passwordInput?.Clear();
		Visible = false;
		AudioManager.PlaySfx("sfx_ui_back", 0.02f);
		ModalClosed?.Invoke();
	}

	private void SubmitPassword()
	{
		string candidate = _passwordInput?.Text ?? "";
		var authResult = GameManager.TryAuthenticateAdminWithResult(candidate);
		if (authResult.Succeeded)
		{
			_passwordInput?.Clear();
			Visible = false;
			AudioManager.PlayRandomVariant("sfx_harvest_success", 3, 0.01f);
			AdminUnlocked?.Invoke();
			return;
		}

		_passwordInput?.Clear();
		AudioManager.PlaySfx("sfx_tile_invalid", 0.03f);
		if (_feedbackLabel != null)
		{
			_feedbackLabel.AddThemeColorOverride("font_color", new Color("C93B32"));
			_feedbackLabel.Text = string.IsNullOrWhiteSpace(authResult.Message) ? "Contraseña incorrecta." : authResult.Message;
		}
		ShakeCard();
		Callable.From(() =>
		{
			if (IsInstanceValid(_passwordInput) && Visible)
				_passwordInput.GrabFocus();
		}).CallDeferred();
	}

	private void ShakeCard()
	{
		if (_card == null)
			return;

		_shakeTween?.Kill();
		_card.Position = new Vector2(_card.Position.X, _card.Position.Y);
		Vector2 restPos = _card.Position;
		_shakeTween = CreateTween();
		_shakeTween.TweenProperty(_card, "position:x", restPos.X - 8f, 0.045f);
		_shakeTween.TweenProperty(_card, "position:x", restPos.X + 8f, 0.055f);
		_shakeTween.TweenProperty(_card, "position:x", restPos.X - 5f, 0.045f);
		_shakeTween.TweenProperty(_card, "position:x", restPos.X, 0.045f);
	}

	public static Button CreateSessionBadgeButton()
	{
		Button badge = new()
		{
			Name = "AdminSessionBadgeButton",
			Text = "Modo profesor  •  Salir",
			Alignment = HorizontalAlignment.Center,
			CustomMinimumSize = new Vector2(198f, 32f),
			TooltipText = "Salir del Modo Profesor y volver a la vista de estudiante",
			TextureFilter = TextureFilterEnum.LinearWithMipmapsAnisotropic,
			Visible = GameManager.IsAdminMode
		};

		WarmPasturePalette.ApplyProfessorSessionBadgeTheme(badge, fontSize: 13);
		badge.Pressed += () =>
		{
			AudioManager.PlaySfx("sfx_ui_back", 0.02f);
			GameManager.LogoutAdmin();
		};
		return badge;
	}
}
