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
	private static readonly int[] RepresentativeSeasonLevels = { 1, 6, 11, 16, 21, 26 };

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
	private BiomeController _biomeController;
	private DialogueBox _dialogueBox;
	private AudioStreamPlayer _bgmPlayer;

	private int _currentSeasonIndex;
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
		_bgmPlayer = GetNodeOrNull<AudioStreamPlayer>("BgmPlayer");

		_titleLabel.AddThemeFontOverride("font", WarmPasturePalette.GetTitleFont());
		_subtitleLabel?.AddThemeFontOverride("font", WarmPasturePalette.GetSubtitleFont());

		_storyButton.Pressed += OnStoryPressed;
		_mapButton.Pressed += OnMapPressed;
		_endlessButton.Pressed += OnEndlessPressed;
		_notebookButton.Pressed += OnNotebookPressed;
		_quitButton.Pressed += OnQuitPressed;

		int resumeLevel = Mathf.Clamp(
			Math.Max(GameManager.CurrentLevelNumber, GameManager.HighestStoryLevelUnlocked),
			1,
			GameManager.TotalStoryLevels);

		// Solo la primera letra en mayúscula y el resto en minúscula
		_storyButton.Text = $"Continuar cosecha (nivel {resumeLevel}/{GameManager.TotalStoryLevels})";
		_mapButton.Text = "Mapa de las 6 estaciones";
		_endlessButton.Text = "Modo infinito (noche de cosecha)";
		_notebookButton.Text = "Cuaderno de kiwi (reglas)";
		_quitButton.Text = "Salir del huerto";

		_currentSeasonIndex = GameManager.GetBiomeIndex(resumeLevel);
		_biomeController.BindNodes(_backdrop, _biomeTexture, null, null, null);
		ApplyMenuSeason(_currentSeasonIndex, immediate: true);

		StartHeroAnimations();
		ScheduleNextSeasonCycle();

		const string menuBgmPath = "res://assets/audio/bgm/bgm_main_menu.ogg";
		if (_bgmPlayer != null && ResourceLoader.Exists(menuBgmPath))
		{
			_bgmPlayer.Stream = GD.Load<AudioStream>(menuBgmPath);
			_bgmPlayer.Play();
		}
	}

	private void ApplySeasonalPlanksToAllButtons(string biomeId)
	{
		WarmPasturePalette.ApplySeasonalWoodPlankButtonTheme(_storyButton, biomeId, fontSize: 15);
		WarmPasturePalette.ApplySeasonalWoodPlankButtonTheme(_mapButton, biomeId, fontSize: 15);
		WarmPasturePalette.ApplySeasonalWoodPlankButtonTheme(_endlessButton, biomeId, fontSize: 15);
		WarmPasturePalette.ApplySeasonalWoodPlankButtonTheme(_notebookButton, biomeId, fontSize: 15);
		WarmPasturePalette.ApplySeasonalWoodPlankButtonTheme(_quitButton, biomeId, fontSize: 15);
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

	private void OnStoryPressed()
	{
		if (_dialogueBox.IsActive)
			return;

		int resumeLevel = Mathf.Clamp(
			Math.Max(GameManager.CurrentLevelNumber, GameManager.HighestStoryLevelUnlocked),
			1,
			GameManager.TotalStoryLevels);

		GameManager.StartStoryMode(resumeLevel);
		GetTree().ChangeSceneToFile(GameManager.MainGameScenePath);
	}

	private void OnMapPressed()
	{
		if (_dialogueBox.IsActive)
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
		if (_dialogueBox.IsActive)
			return;

		GameManager.StartEndlessMode();
		GetTree().ChangeSceneToFile(GameManager.MainGameScenePath);
	}

	private void OnNotebookPressed()
	{
		if (_dialogueBox.IsActive)
			return;

		_dialogueBox.Play(GameManager.NotebookTutorialLines, cinematic: true);
	}

	private void OnQuitPressed()
	{
		if (_dialogueBox.IsActive)
			return;

		GetTree().Quit();
	}
}
