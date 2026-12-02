using Godot;
using System.Collections.Generic;

/// <summary>
/// Una línea de diálogo. <c>Speaker</c> y <c>Emotion</c> resuelven el busto por convención:
/// <c>res://assets/characters/{speaker}/{speaker}_{emotion}.png</c>
/// </summary>
public readonly record struct DialogueLine(string Speaker, string Emotion, string Text);

/// <summary>Perfil visual y de voz de un personaje.</summary>
public readonly record struct DialogueSpeaker(string DisplayName, Color PlateColor, float BlipPitch);

/// <summary>
/// Cuadro de diálogo RPG con busto ilustrado, placa de nombre y efecto máquina de escribir.
/// Uso: <c>dialogueBox.Play(new[] { new DialogueLine("kiwi", "happy", "¡Hola!") });</c>
/// </summary>
public partial class DialogueBox : Control
{
	[Signal] public delegate void LineStartedEventHandler(int index);
	[Signal] public delegate void LineCompletedEventHandler(int index);
	[Signal] public delegate void DialogueFinishedEventHandler();

	[Export] public float CharactersPerSecond { get; set; } = 35f;
	[Export] public int BlipEvery { get; set; } = 2;
	[Export] public float FadeDuration { get; set; } = 0.18f;

	private const string PortraitPathFormat = "res://assets/characters/{0}/{0}_{1}.png";
	private const string BlipPathFormat = "res://assets/audio/sfx/sfx_dialogue_{0}.wav";
	private const string BlipVariantPathFormat = "res://assets/audio/sfx/sfx_dialogue_{0}_{1}.wav";
	private const int VoiceSyllableVariants = 5;
	private const float GoldenAngle = 2.39996f;
	private const float IndicatorBob = 5f;

	private static readonly Dictionary<string, DialogueSpeaker> Speakers = new()
	{
		["kiwi"] = new("Kiwi", new Color("C68B59"), 1.25f),
		["zarigueya"] = new("Mr. Puffs", new Color("804670"), 0.85f),
	};

	private static readonly DialogueLine[] PreviewLines =
	{
		new("kiwi", "happy", "¡Hola! Para que el riego fluya, las zanahorias y el maíz deben formar un [b]rectángulo perfecto[/b]."),
		new("zarigueya", "smug", "Te presto una raíz de sombra... si me cedes un cultivo dorado en la [color=#804670][b]misma proporción[/b][/color]."),
		new("kiwi", "cheer", "¡Trato hecho! Uno de luz y uno de sombra: la cosecha no pierde su equilibrio."),
	};

	private ColorRect _dimmer;
	private TextureRect _portrait;
	private PanelContainer _namePlate;
	private Label _nameLabel;
	private RichTextLabel _body;
	private Label _continueIndicator;
	private AudioStreamPlayer _blipPlayer;
	private StyleBoxFlat _plateStyle;

	private IReadOnlyList<DialogueLine> _lines = System.Array.Empty<DialogueLine>();
	private int _index = -1;
	private int _lastBlipChar;
	private string _parsedText = "";
	private string _currentSpeaker = "";
	private float _basePitch = 1f;
	private readonly List<AudioStream> _speakerBlipVariants = new();
	private int _lastSyllableIdx = -1;
	private float _indicatorBaseY = float.NaN;
	private ulong _openedFrame;
	private ulong _lastAdvanceFrame;
	private Tween _typeTween;
	private Tween _fadeTween;
	private Tween _bobTween;

	public bool IsActive => _index >= 0;
	public bool IsTyping => _typeTween != null && _typeTween.IsValid() && _typeTween.IsRunning();

	/// <summary>Registra o reemplaza el perfil de un personaje (id en minúsculas).</summary>
	public static void RegisterSpeaker(string id, DialogueSpeaker speaker) => Speakers[id.ToLowerInvariant()] = speaker;

	public override void _Ready()
	{
		_dimmer = GetNode<ColorRect>("Dimmer");
		_portrait = GetNode<TextureRect>("Frame/Portrait");
		_namePlate = GetNode<PanelContainer>("Frame/NamePlate");
		_nameLabel = GetNode<Label>("Frame/NamePlate/NameLabel");
		_body = GetNode<RichTextLabel>("Frame/TextPanel/Margin/Body");
		_continueIndicator = GetNode<Label>("Frame/ContinueIndicator");
		_blipPlayer = GetNode<AudioStreamPlayer>("BlipPlayer");

		// Copia propia de la placa para poder teñirla por personaje sin tocar el recurso compartido.
		_plateStyle = (StyleBoxFlat)_namePlate.GetThemeStylebox("panel").Duplicate();
		_namePlate.AddThemeStyleboxOverride("panel", _plateStyle);

		// Garantizar que ningún nodo hijo bloquee los clics dirigidos al DialogueBox.
		ConfigureChildMouseFilters(this);

		FocusMode = FocusModeEnum.All;
		MouseFilter = MouseFilterEnum.Ignore;
		Visible = false;
		SetProcessInput(false);
		SetProcessUnhandledInput(false);

		// Vista previa al ejecutar la escena sola (F6).
		Callable.From(() =>
		{
			if (GetTree().CurrentScene == this)
				Play(PreviewLines, cinematic: true);
		}).CallDeferred();
	}

	private void ConfigureChildMouseFilters(Node parent)
	{
		foreach (Node child in parent.GetChildren())
		{
			if (child is Control control)
				control.MouseFilter = MouseFilterEnum.Ignore;

			ConfigureChildMouseFilters(child);
		}
	}

	/// <summary>Inicia una secuencia. <paramref name="cinematic"/> atenúa el fondo (escenas de historia).</summary>
	public void Play(IReadOnlyList<DialogueLine> lines, bool cinematic = false)
	{
		if (lines == null || lines.Count == 0)
			return;

		_lines = lines;
		_currentSpeaker = "";
		_openedFrame = Engine.GetProcessFrames();
		_lastAdvanceFrame = 0;

		_dimmer.Visible = cinematic;
		MouseFilter = MouseFilterEnum.Stop;
		FocusMode = FocusModeEnum.All;
		Fade(1f);
		GrabFocus();
		SetProcessInput(true);
		SetProcessUnhandledInput(true);
		ShowLine(0);
	}

	/// <summary>Completa la línea en curso o pasa a la siguiente.</summary>
	public void Advance()
	{
		if (!IsActive)
			return;

		ulong currentFrame = Engine.GetProcessFrames();
		if (currentFrame == _openedFrame || currentFrame == _lastAdvanceFrame)
			return;

		_lastAdvanceFrame = currentFrame;

		if (IsTyping)
			CompleteLine();
		else if (_index + 1 < _lines.Count)
			ShowLine(_index + 1);
		else
			Finish();
	}

	public override void _Input(InputEvent @event)
	{
		if (!IsActive || !Visible)
			return;

		if (!IsAdvanceTrigger(@event))
			return;

		GetViewport().SetInputAsHandled();
		Advance();
	}

	public override void _GuiInput(InputEvent @event)
	{
		if (!IsActive || !Visible)
			return;

		if (!IsAdvanceTrigger(@event))
			return;

		AcceptEvent();
		Advance();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!IsActive || !Visible)
			return;

		if (!IsAdvanceTrigger(@event))
			return;

		GetViewport().SetInputAsHandled();
		Advance();
	}

	private static bool IsAdvanceTrigger(InputEvent @event)
	{
		if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
			return true;

		if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter or Key.Space })
			return true;

		return @event.IsActionPressed("ui_accept") || @event.IsActionPressed("ui_select");
	}

	private void ShowLine(int index)
	{
		_index = index;
		DialogueLine line = _lines[index];

		SetSpeaker(line.Speaker, line.Emotion);
		SetIndicatorTypingState();

		_body.Text = line.Text;
		_parsedText = _body.GetParsedText();
		int adaptiveFontSize = _parsedText.Length > 200
			? 16
			: _parsedText.Length > 155
				? 17
				: 19;
		_body.AddThemeFontSizeOverride("normal_font_size", adaptiveFontSize);
		_body.AddThemeFontSizeOverride("bold_font_size", adaptiveFontSize);
		_body.AddThemeFontSizeOverride("italics_font_size", adaptiveFontSize);
		_body.VisibleCharacters = 0;
		_lastBlipChar = 0;

		EmitSignal(SignalName.LineStarted, index);

		int total = _parsedText.Length;
		if (total == 0)
		{
			CompleteLine();
			return;
		}

		// Un único tween interpola el contador de caracteres: sin bucles por frame.
		_typeTween?.Kill();
		_typeTween = CreateTween();
		_typeTween.TweenMethod(Callable.From<float>(OnTypeStep), 0f, (float)total, total / CharactersPerSecond);
		_typeTween.Finished += CompleteLine;
	}

	private void OnTypeStep(float value)
	{
		int shown = (int)value;
		if (shown <= _body.VisibleCharacters)
			return;

		_body.VisibleCharacters = shown;

		if (shown - _lastBlipChar >= BlipEvery && !char.IsWhiteSpace(_parsedText[shown - 1]))
		{
			_lastBlipChar = shown;
			PlayBlip(shown);
		}
	}

	private void CompleteLine()
	{
		if (!IsActive || _body.VisibleCharacters == -1)
			return;

		_typeTween?.Kill();
		_typeTween = null;
		_body.VisibleCharacters = -1;

		StartIndicator();
		EmitSignal(SignalName.LineCompleted, _index);
	}

	private void Finish()
	{
		_index = -1;
		_typeTween?.Kill();
		_typeTween = null;
		StopIndicator();
		MouseFilter = MouseFilterEnum.Ignore;
		ReleaseFocus();
		SetProcessInput(false);
		SetProcessUnhandledInput(false);
		Fade(0f);
		EmitSignal(SignalName.DialogueFinished);
	}

	private void SetSpeaker(string speakerId, string emotion)
	{
		string id = speakerId.ToLowerInvariant();
		DialogueSpeaker profile = Speakers.TryGetValue(id, out DialogueSpeaker known)
			? known
			: new DialogueSpeaker(speakerId, new Color("C68B59"), 1f);

		_nameLabel.Text = profile.DisplayName;
		_plateStyle.BgColor = profile.PlateColor;
		_continueIndicator.AddThemeColorOverride("font_color", profile.PlateColor);
		_basePitch = profile.BlipPitch;
		string portraitPath = string.Format(PortraitPathFormat, id, emotion.ToLowerInvariant());
		_portrait.Texture = BiomeController.LoadTextureResilient(portraitPath)
			?? BiomeController.LoadTextureResilient(string.Format(PortraitPathFormat, id, "happy"))
			?? BiomeController.LoadTextureResilient(string.Format(PortraitPathFormat, id, "neutral"));

		if (id == _currentSpeaker)
			return;

		_currentSpeaker = id;
		_speakerBlipVariants.Clear();
		_lastSyllableIdx = -1;
		for (int v = 1; v <= VoiceSyllableVariants; v++)
		{
			AudioStream variant = LoadOrNull<AudioStream>(string.Format(BlipVariantPathFormat, id, v));
			if (variant != null)
				_speakerBlipVariants.Add(variant);
		}
		AudioStream baseBlip = LoadOrNull<AudioStream>(string.Format(BlipPathFormat, id));
		if (_speakerBlipVariants.Count == 0 && baseBlip != null)
			_speakerBlipVariants.Add(baseBlip);
		_blipPlayer.Stream = _speakerBlipVariants.Count > 0 ? _speakerBlipVariants[0] : baseBlip;
		AnimatePortraitEntrance();
	}

	private void PlayBlip(int charIndex)
	{
		if (_speakerBlipVariants.Count == 0 && _blipPlayer.Stream == null)
			return;

		char ch = (charIndex > 0 && charIndex <= _parsedText.Length)
			? char.ToLowerInvariant(_parsedText[charIndex - 1])
			: 'a';

		if (_speakerBlipVariants.Count > 1)
		{
			int syl = ch switch
			{
				'a' or 'á' => 0,
				'e' or 'é' => 1,
				'i' or 'í' or 'y' => 2,
				'o' or 'ó' => 3,
				'u' or 'ú' => 4,
				_ => (charIndex + (int)ch) % _speakerBlipVariants.Count
			};
			syl = Mathf.Clamp(syl, 0, _speakerBlipVariants.Count - 1);
			if (syl == _lastSyllableIdx)
				syl = (syl + 1) % _speakerBlipVariants.Count;
			_lastSyllableIdx = syl;
			_blipPlayer.Stream = _speakerBlipVariants[syl];
		}

		// Cadencia conversacional suave estilo Animal Crossing / Zelda
		float prosodyOffset = 0.038f * Mathf.Sin(charIndex * GoldenAngle);
		if (_parsedText.Length > 4 && charIndex >= _parsedText.Length - 4)
		{
			prosodyOffset += _parsedText.EndsWith("?") ? 0.035f : -0.025f;
		}
		_blipPlayer.PitchScale = _basePitch * (1f + prosodyOffset);
		_blipPlayer.Play();
	}

	private void AnimatePortraitEntrance()
	{
		_portrait.Scale = new Vector2(0.88f, 0.88f);
		_portrait.Modulate = new Color(1f, 1f, 1f, 0f);

		Tween tween = CreateTween().SetParallel();
		tween.TweenProperty(_portrait, "scale", Vector2.One, 0.35f)
			.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		tween.TweenProperty(_portrait, "modulate:a", 1f, 0.2f);
	}

	private void SetIndicatorTypingState()
	{
		if (float.IsNaN(_indicatorBaseY))
			_indicatorBaseY = _continueIndicator.Position.Y;

		_bobTween?.Kill();
		_bobTween = null;
		_continueIndicator.Position = new Vector2(_continueIndicator.Position.X, _indicatorBaseY);
		_continueIndicator.Text = "Saltar [Enter / Clic]";
		_continueIndicator.Visible = true;
	}

	private void StartIndicator()
	{
		if (float.IsNaN(_indicatorBaseY))
			_indicatorBaseY = _continueIndicator.Position.Y;

		bool isLastLine = _index + 1 >= _lines.Count;
		_continueIndicator.Text = isLastLine
			? "Cerrar [Enter / Clic]"
			: "Siguiente [Enter / Clic]";
		_continueIndicator.Visible = true;

		_bobTween?.Kill();
		_bobTween = CreateTween().SetLoops().SetTrans(Tween.TransitionType.Sine);
		_bobTween.TweenProperty(_continueIndicator, "position:y", _indicatorBaseY - IndicatorBob, 0.4f);
		_bobTween.TweenProperty(_continueIndicator, "position:y", _indicatorBaseY, 0.4f);
	}

	private void StopIndicator()
	{
		_bobTween?.Kill();
		_bobTween = null;
		_continueIndicator.Visible = false;

		if (!float.IsNaN(_indicatorBaseY))
			_continueIndicator.Position = new Vector2(_continueIndicator.Position.X, _indicatorBaseY);
	}

	private void Fade(float targetAlpha)
	{
		_fadeTween?.Kill();

		if (targetAlpha > 0f)
		{
			Modulate = new Color(1f, 1f, 1f, 0f);
			Show();
		}

		_fadeTween = CreateTween();
		_fadeTween.TweenProperty(this, "modulate:a", targetAlpha, FadeDuration);

		if (targetAlpha <= 0f)
			_fadeTween.TweenCallback(Callable.From(Hide));
	}

	private static T LoadOrNull<T>(string path) where T : Resource
		=> ResourceLoader.Exists(path) ? GD.Load<T>(path) : null;
}
