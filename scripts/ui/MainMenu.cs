using Godot;
using System;

/// <summary>
/// Menú Principal con botones de tabla de madera clásica sin clavos,
/// todos del mismo color y con adaptación dinámica de tono según la estación del fondo,
/// manteniendo el tamaño compacto (324x40) y texto con solo la inicial en mayúscula.
/// </summary>
public partial class MainMenu : Control
{
	private const float SeasonCycleIntervalSeconds = 7.0f;
	private const float SubtitleHoldTriggerSeconds = 3.0f;
	private const double SecretKeywordTimeoutSeconds = 2.5;
	private const string SecretProfessorKeyword = "prof";
	private static readonly int[] RepresentativeSeasonLevels = { 1, 9, 17, 25, 33 };

	private ColorRect _backdrop;
	private TextureRect _biomeTexture;
	private Control _heroTitleGroup;
	private Label _titleLabel;
	private Label _subtitleLabel;
	private Control _menuButtonsList;
	private Button _storyButton;
	private Button _mapButton;
	private Button _endlessButton;
	private Button _notebookButton;
	private Button _quitButton;
	private Button _profileChipButton;
	private Button _adminSessionBadge;
	private BiomeController _biomeController;
	private DialogueBox _dialogueBox;
	private ArcadeProfileModal _arcadeModal;
	private AdminAuthModal _adminAuthModal;
	private AudioStreamPlayer _bgmPlayer;

	private int _currentSeasonIndex;
	private bool _holdingTitleForAdmin = false;
	private float _titleHoldElapsed = 0f;
	private Vector2 _holdPointerGlobalPos;
	private double _lastAltTitleClickSec = -99.0;
	private string _secretKeywordBuffer = "";
	private double _lastKeywordKeyTimeSec = -99.0;
	private Tween _seasonCycleTween;
	private Tween _heroBreathingTween;

	public override void _Ready()
	{
		_backdrop = GetNode<ColorRect>("Backdrop");
		_biomeTexture = GetNode<TextureRect>("BiomeTexture");
		_heroTitleGroup = GetNode<Control>("HeroTitleGroup");
		_titleLabel = GetNode<Label>("HeroTitleGroup/TitleLabel");
		_subtitleLabel = GetNodeOrNull<Label>("HeroTitleGroup/SubtitleLabel");
		_menuButtonsList = GetNode<Control>("MenuButtonsList");

		_storyButton = GetNode<Button>("MenuButtonsList/StoryButton");
		_mapButton = GetNode<Button>("MenuButtonsList/MapButton");
		_endlessButton = GetNode<Button>("MenuButtonsList/EndlessButton");
		_notebookButton = GetNode<Button>("MenuButtonsList/NotebookButton");
		_quitButton = GetNode<Button>("MenuButtonsList/QuitButton");

		_biomeController = GetNode<BiomeController>("BiomeController");
		_dialogueBox = GetNode<DialogueBox>("DialogueBox");
		_arcadeModal = GetNodeOrNull<ArcadeProfileModal>("ArcadeProfileModal");
		_profileChipButton = GetNodeOrNull<Button>("ProfileChipButton");
		_bgmPlayer = GetNodeOrNull<AudioStreamPlayer>("BgmPlayer");

		_titleLabel.AddThemeFontOverride("font", WarmPasturePalette.GetTitleFont());
		_subtitleLabel?.AddThemeFontOverride("font", WarmPasturePalette.GetSubtitleFont());
		_titleLabel.MouseFilter = MouseFilterEnum.Ignore;
		if (_subtitleLabel != null)
			_subtitleLabel.MouseFilter = MouseFilterEnum.Ignore;

		_storyButton.Pressed += OnStoryPressed;
		_mapButton.Pressed += OnMapPressed;
		_endlessButton.Pressed += OnEndlessPressed;
		_notebookButton.Pressed += OnNotebookPressed;
		_quitButton.Pressed += OnQuitPressed;
		_quitButton.Visible = !OS.HasFeature("web");
		if (_profileChipButton != null)
			_profileChipButton.Pressed += OnProfileChipPressed;

		_adminSessionBadge = AdminAuthModal.CreateSessionBadgeButton();
		_adminSessionBadge.Position = new Vector2(14f, 12f);
		AddChild(_adminSessionBadge);

		_adminAuthModal = new AdminAuthModal();
		AddChild(_adminAuthModal);

		if (_arcadeModal != null)
		{
			_arcadeModal.PlayEndlessRequested += OnArcadeModalPlayEndlessRequested;
			_arcadeModal.ProfileChanged += RefreshProfileDependentUi;
		}
		SaveManager.StateChanged += RefreshProfileDependentUi;
		GameManager.AdminModeChanged += RefreshAdminUiState;

		SaveManager.EnsureLoaded();
		int resumeLevel = ResolveStoryResumeLevel();

		// Vocabulario directo y clásico de videojuegos
		RefreshProfileDependentUi();
		RefreshAdminUiState();
		_mapButton.Text = "Niveles";
		_endlessButton.Text = "Modo infinito";
		_notebookButton.Text = "Cómo jugar";
		_quitButton.Text = "Salir";

		int initialBiomeIdx = GameManager.GetBiomeIndex(resumeLevel);
		_currentSeasonIndex = initialBiomeIdx < RepresentativeSeasonLevels.Length ? initialBiomeIdx : 0;
		_biomeController.BindNodes(_backdrop, _biomeTexture, null, null, null, useMenuCottageBackdrop: true);
		ApplyMenuSeason(_currentSeasonIndex, immediate: true);

		StartHeroAnimations();
		ScheduleNextSeasonCycle();

		_bgmPlayer?.Stop();
		AudioManager.PlayMenuBgm();
	}

	public override void _ExitTree()
	{
		SaveManager.StateChanged -= RefreshProfileDependentUi;
		GameManager.AdminModeChanged -= RefreshAdminUiState;
		if (_arcadeModal != null)
		{
			_arcadeModal.PlayEndlessRequested -= OnArcadeModalPlayEndlessRequested;
			_arcadeModal.ProfileChanged -= RefreshProfileDependentUi;
		}
	}

	public override void _Notification(int what)
	{
		base._Notification(what);
		if ((long)what == NotificationWMWindowFocusOut ||
			(long)what == NotificationApplicationFocusOut ||
			((long)what == NotificationVisibilityChanged && !IsVisibleInTree()))
		{
			CancelTitleHold();
		}
	}

	public override void _Process(double delta)
	{
		if (!_holdingTitleForAdmin)
			return;

		if (IsMenuBlocked() || !IsPointInHeroTitleZone(_holdPointerGlobalPos))
		{
			CancelTitleHold();
			return;
		}

		_titleHoldElapsed += (float)delta;
		if (_titleHoldElapsed >= SubtitleHoldTriggerSeconds)
		{
			CancelTitleHold();
			ToggleOrOpenAdminAuth();
		}
	}

	public override void _Input(InputEvent @event)
	{
		if (IsMenuBlocked())
		{
			CancelTitleHold();
			return;
		}

		if (@event is InputEventMouseMotion mm)
		{
			if (_holdingTitleForAdmin)
			{
				_holdPointerGlobalPos = mm.GlobalPosition;
				if (!IsPointInHeroTitleZone(_holdPointerGlobalPos))
					CancelTitleHold();
			}
			return;
		}

		if (@event is not InputEventMouseButton mb || mb.ButtonIndex != MouseButton.Left)
			return;

		if (mb.Pressed)
		{
			if (!IsPointInHeroTitleZone(mb.GlobalPosition))
			{
				CancelTitleHold();
				return;
			}

			bool altDown = mb.AltPressed || Input.IsKeyPressed(Key.Alt);
			if (altDown)
			{
				CancelTitleHold();
				double nowSec = Time.GetTicksMsec() / 1000.0;
				if (mb.DoubleClick || (nowSec - _lastAltTitleClickSec <= 0.50))
				{
					_lastAltTitleClickSec = -99.0;
					GetViewport()?.SetInputAsHandled();
					ToggleOrOpenAdminAuth();
				}
				else
				{
					_lastAltTitleClickSec = nowSec;
					GetViewport()?.SetInputAsHandled();
				}
				return;
			}

			_lastAltTitleClickSec = -99.0;
			_holdPointerGlobalPos = mb.GlobalPosition;
			_holdingTitleForAdmin = true;
			_titleHoldElapsed = 0f;
		}
		else
		{
			CancelTitleHold();
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is not InputEventKey keyEvent || !keyEvent.Pressed || keyEvent.Echo)
			return;

		bool adminHotkey =
			keyEvent.ShiftPressed &&
			(keyEvent.CtrlPressed || keyEvent.AltPressed) &&
			keyEvent.Keycode == Key.P;

		if (adminHotkey)
		{
			if (IsMenuBlocked())
				return;

			CancelTitleHold();
			_secretKeywordBuffer = "";
			GetViewport()?.SetInputAsHandled();
			ToggleOrOpenAdminAuth();
			return;
		}

		if (GameManager.IsAdminMode || IsMenuBlocked() || keyEvent.CtrlPressed || keyEvent.AltPressed)
			return;

		if (keyEvent.Keycode >= Key.A && keyEvent.Keycode <= Key.Z)
		{
			double now = Time.GetTicksMsec() / 1000.0;
			if (now - _lastKeywordKeyTimeSec > SecretKeywordTimeoutSeconds)
				_secretKeywordBuffer = "";

			_lastKeywordKeyTimeSec = now;
			char letter = (char)('a' + (keyEvent.Keycode - Key.A));
			_secretKeywordBuffer += letter;
			if (_secretKeywordBuffer.Length > SecretProfessorKeyword.Length)
				_secretKeywordBuffer = _secretKeywordBuffer[^SecretProfessorKeyword.Length..];

			if (_secretKeywordBuffer == SecretProfessorKeyword)
			{
				_secretKeywordBuffer = "";
				CancelTitleHold();
				GetViewport()?.SetInputAsHandled();
				ToggleOrOpenAdminAuth();
			}
		}
		else if (_secretKeywordBuffer.Length > 0 && keyEvent.Keycode != Key.Shift)
		{
			_secretKeywordBuffer = "";
		}
	}

	private bool IsPointInHeroTitleZone(Vector2 globalPos)
	{
		if (_heroTitleGroup != null && IsInstanceValid(_heroTitleGroup))
			return _heroTitleGroup.GetGlobalRect().Grow(18f).HasPoint(globalPos);

		return _titleLabel != null && IsInstanceValid(_titleLabel) && _titleLabel.GetGlobalRect().Grow(18f).HasPoint(globalPos);
	}

	private void CancelTitleHold()
	{
		_holdingTitleForAdmin = false;
		_titleHoldElapsed = 0f;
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

	private void RefreshAdminUiState()
	{
		if (!IsInstanceValid(this))
			return;

		if (_adminSessionBadge != null)
			_adminSessionBadge.Visible = GameManager.IsAdminMode;
	}

	private static int ResolveStoryResumeLevel()
	{
		SaveManager.EnsureLoaded();
		return Mathf.Clamp(GameManager.LastPlayedStoryLevel, 1, GameManager.HighestStoryLevelUnlocked);
	}

	private void RefreshProfileDependentUi()
	{
		if (!IsInstanceValid(this))
			return;

		int resumeLevel = ResolveStoryResumeLevel();
		if (_storyButton != null)
		{
			_storyButton.Text = resumeLevel <= 1
				? "Empezar partida"
				: $"Continuar partida (nivel {resumeLevel})";
		}

		if (_profileChipButton != null)
		{
			_profileChipButton.Text = GameManager.ActivePlayerName;
			_profileChipButton.Icon = WarmPasturePalette.GetUserAvatarIconTexture(48);
			_profileChipButton.AddThemeConstantOverride("icon_max_width", 16);
			_profileChipButton.AddThemeConstantOverride("h_separation", 7);
			_profileChipButton.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmapsAnisotropic;
		}
	}

	private void ApplySeasonalPlanksToAllButtons(string biomeId)
	{
		WarmPasturePalette.ApplyMainMenuSubtleWoodPlankTheme(_storyButton, biomeId, fontSize: 16, playDefaultClick: true, animateScale: true);
		WarmPasturePalette.ApplyMainMenuSubtleWoodPlankTheme(_mapButton, biomeId, fontSize: 16, playDefaultClick: true, animateScale: true);
		WarmPasturePalette.ApplyMainMenuSubtleWoodPlankTheme(_endlessButton, biomeId, fontSize: 16, playDefaultClick: true, animateScale: true);
		WarmPasturePalette.ApplyMainMenuSubtleWoodPlankTheme(_notebookButton, biomeId, fontSize: 16, playDefaultClick: true, animateScale: true);
		WarmPasturePalette.ApplyMainMenuSubtleWoodPlankTheme(_quitButton, biomeId, fontSize: 16, playDefaultClick: true, animateScale: true);
		if (_profileChipButton != null)
			ApplySubtleProfileChipTheme(biomeId);
	}

	private void ApplySubtleProfileChipTheme(string biomeId)
	{
		if (_profileChipButton == null)
			return;

		WarmPasturePalette.ApplyMainMenuProfilePlaqueTheme(_profileChipButton, biomeId, fontSize: 12);
		_profileChipButton.CustomMinimumSize = new Vector2(112f, 30f);
	}

	private void ApplyMenuSeason(int seasonIndex, bool immediate)
	{
		int clampedIndex = Mathf.PosMod(seasonIndex, RepresentativeSeasonLevels.Length);
		int representativeLevel = RepresentativeSeasonLevels[clampedIndex];
		_biomeController.ApplyForLevel(GameMode.Story, representativeLevel, immediate);

		string activeBiomeId = BiomeController.ActiveProfile.Id;
		ApplySeasonalPlanksToAllButtons(activeBiomeId);
	}

	private void ScheduleNextSeasonCycle()
	{
		_seasonCycleTween?.Kill();
		_seasonCycleTween = CreateTween().SetLoops();
		_seasonCycleTween.TweenInterval(SeasonCycleIntervalSeconds);
		_seasonCycleTween.TweenCallback(Callable.From(AdvanceMenuSeason));
	}

	private void AdvanceMenuSeason()
	{
		_currentSeasonIndex = (_currentSeasonIndex + 1) % RepresentativeSeasonLevels.Length;

		if (_biomeTexture != null)
		{
			Tween fadeTween = CreateTween();
			fadeTween.TweenProperty(_biomeTexture, "modulate:a", 0.35f, 0.28f)
				.SetTrans(Tween.TransitionType.Sine)
				.SetEase(Tween.EaseType.InOut);
			if (_menuButtonsList != null)
			{
				fadeTween.Parallel().TweenProperty(_menuButtonsList, "modulate", new Color(0.92f, 0.90f, 0.88f, 0.94f), 0.28f)
					.SetTrans(Tween.TransitionType.Sine)
					.SetEase(Tween.EaseType.InOut);
			}
			if (_profileChipButton != null)
			{
				fadeTween.Parallel().TweenProperty(_profileChipButton, "modulate", new Color(0.92f, 0.90f, 0.88f, 0.94f), 0.28f)
					.SetTrans(Tween.TransitionType.Sine)
					.SetEase(Tween.EaseType.InOut);
			}

			fadeTween.TweenCallback(Callable.From(() => ApplyMenuSeason(_currentSeasonIndex, immediate: false)));

			fadeTween.TweenProperty(_biomeTexture, "modulate:a", 0.92f, 0.42f)
				.SetTrans(Tween.TransitionType.Sine)
				.SetEase(Tween.EaseType.Out);
			if (_menuButtonsList != null)
			{
				fadeTween.Parallel().TweenProperty(_menuButtonsList, "modulate", Colors.White, 0.42f)
					.SetTrans(Tween.TransitionType.Sine)
					.SetEase(Tween.EaseType.Out);
			}
			if (_profileChipButton != null)
			{
				fadeTween.Parallel().TweenProperty(_profileChipButton, "modulate", Colors.White, 0.42f)
					.SetTrans(Tween.TransitionType.Sine)
					.SetEase(Tween.EaseType.Out);
			}
		}
		else
		{
			ApplyMenuSeason(_currentSeasonIndex, immediate: false);
		}
	}

	private void StartHeroAnimations()
	{
		if (_heroTitleGroup == null)
			return;

		float baseTop = _heroTitleGroup.OffsetTop;
		float baseBottom = _heroTitleGroup.OffsetBottom;

		_heroBreathingTween?.Kill();
		_heroBreathingTween = CreateTween().SetLoops();
		_heroBreathingTween.TweenMethod(
			Callable.From<float>(offsetY =>
			{
				if (IsInstanceValid(_heroTitleGroup))
				{
					_heroTitleGroup.OffsetTop = baseTop + offsetY;
					_heroTitleGroup.OffsetBottom = baseBottom + offsetY;
				}
			}),
			0.0f,
			-5.0f,
			2.2f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
		_heroBreathingTween.TweenMethod(
			Callable.From<float>(offsetY =>
			{
				if (IsInstanceValid(_heroTitleGroup))
				{
					_heroTitleGroup.OffsetTop = baseTop + offsetY;
					_heroTitleGroup.OffsetBottom = baseBottom + offsetY;
				}
			}),
			-5.0f,
			0.0f,
			2.2f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
	}

	private bool IsMenuBlocked() =>
		_dialogueBox?.IsActive == true || _arcadeModal?.IsOpen == true || _adminAuthModal?.IsOpen == true;

	private void OnStoryPressed()
	{
		if (IsMenuBlocked())
			return;

		int resumeLevel = ResolveStoryResumeLevel();
		GameManager.StartStoryMode(resumeLevel);
		GetTree().ChangeSceneToFile(GameManager.MainGameScenePath);
	}

	private void OnMapPressed()
	{
		if (IsMenuBlocked())
			return;

		if (ResourceLoader.Exists(GameManager.LevelSelectScenePath) ||
			FileAccess.FileExists(GameManager.LevelSelectScenePath))
		{
			GetTree().ChangeSceneToFile(GameManager.LevelSelectScenePath);
			return;
		}

		GameManager.StartStoryMode(1);
		GetTree().ChangeSceneToFile(GameManager.MainGameScenePath);
	}

	private void OnEndlessPressed()
	{
		if (IsMenuBlocked())
			return;

		if (_arcadeModal != null)
		{
			_arcadeModal.OpenModal(showPlayButton: true, playButtonText: "¡Jugar Modo Infinito!");
			return;
		}

		GameManager.StartEndlessMode();
		GetTree().ChangeSceneToFile(GameManager.MainGameScenePath);
	}

	private void OnProfileChipPressed()
	{
		if (IsMenuBlocked())
			return;

		_arcadeModal?.OpenModal(showPlayButton: true, playButtonText: "¡Jugar Modo Infinito!");
	}

	private void OnArcadeModalPlayEndlessRequested()
	{
		GameManager.StartEndlessMode();
		GetTree().ChangeSceneToFile(GameManager.MainGameScenePath);
	}

	private void OnNotebookPressed()
	{
		if (IsMenuBlocked())
			return;

		_dialogueBox.Play(GameManager.NotebookTutorialLines, cinematic: true);
	}

	private void OnQuitPressed()
	{
		if (IsMenuBlocked())
			return;

		GetTree().Quit();
	}
}
