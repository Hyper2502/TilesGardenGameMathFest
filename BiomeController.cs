using Godot;
using System.Collections.Generic;

/// <summary>
/// Perfil inmutable visual y sonoro de un bioma/estación identificado exclusivamente por su paleta cromática.
/// </summary>
public readonly record struct BiomeProfile(
	string Id,
	string DisplayName,
	Color BackdropColor,
	Color BoardParchmentColor,
	Color BoardBorderColor,
	Color HeaderBorderColor,
	Color HeaderTextColor);

/// <summary>
/// Controlador O(1) de rotación de biomas y música cada 5 niveles: (levelNumber - 1) / 5.
/// Carga automáticamente <c>res://assets/backgrounds/bg_{id}.png</c> y
/// <c>res://assets/audio/bgm/bgm_{id}.ogg</c> cuando estén presentes en el proyecto,
/// y aplica una paleta estacional propia con transición suave.
/// </summary>
public partial class BiomeController : Node
{
	private const string BackgroundPathFormat = "res://assets/backgrounds/bg_{0}.png";
	private const string BgmPathFormat = "res://assets/audio/bgm/bgm_{0}.ogg";
	private const float TransitionDuration = 0.35f;

	private static readonly BiomeProfile[] StoryBiomes =
	{
		// 1. Niveles 01-05: Primavera Florida (Verde salvia y brote fresco)
		new("spring", "Primavera Florida",
			new Color("88A77E"), new Color("FAF5E8"), new Color("D9C5AC"), new Color("6BB343"), new Color("2E5A27")),
		// 2. Niveles 06-10: Verano Dorado (Trigo cálido y ámbar solar)
		new("summer", "Verano Dorado",
			new Color("B89E52"), new Color("FDF7E4"), new Color("DEC282"), new Color("D99B26"), new Color("6E4715")),
		// 3. Niveles 11-15: Otoño Brumoso (Terracota suave y hoja cobriza)
		new("autumn", "Otoño Brumoso",
			new Color("B37652"), new Color("FAF0E4"), new Color("D6B094"), new Color("C25953"), new Color("7A2E25")),
		// 4. Niveles 16-20: La Madriguera del Bosque (Musgo profundo y mora de Barnaby)
		new("burrow", "Madriguera del Bosque",
			new Color("566E5D"), new Color("F3F2E8"), new Color("967AA0"), new Color("804670"), new Color("542948")),
		// 5. Niveles 21-25: Helada Invernal (Azul escarcha y pizarra glaciar)
		new("winter", "Helada Invernal",
			new Color("7E9CAB"), new Color("F4F8FA"), new Color("B4C9D6"), new Color("4A7B96"), new Color("23495E")),
		// 6. Niveles 26-30: El Festival de la Cosecha (Carmesí festivo y dorado real)
		new("festival", "Festival de la Cosecha",
			new Color("9E6252"), new Color("FFF7EB"), new Color("E0B065"), new Color("D97736"), new Color("6B2C1A"))
	};

	private static readonly BiomeProfile EndlessTwilightBiome = new(
		"endless_twilight",
		"Noche de Cosecha",
		WarmPasturePalette.TwilightPlum,
		new Color("F6EFE8"),
		WarmPasturePalette.TwilightCrimson,
		WarmPasturePalette.TwilightAmber,
		new Color("6A244C"));

	public static BiomeProfile ActiveProfile { get; private set; } = StoryBiomes[0];

	private static readonly Dictionary<string, Texture2D> TextureCache = new();
	private static Texture2D _petalTexture;
	private static Texture2D _glowMoteTexture;
	private static Texture2D _diamondSparkTexture;

	private ColorRect _backdrop;
	private TextureRect _backgroundTexture;
	private Label _expressionLabel;
	private Control _board;
	private AudioStreamPlayer _bgmPlayer;
	private CpuParticles2D _weatherParticles;
	private Tween _transitionTween;
	private string _currentBiomeId = "";

	/// <summary>Carga una textura desde res:// o directamente desde el sistema de archivos si aún no tiene .import.</summary>
	public static Texture2D LoadTextureResilient(string resPath)
	{
		if (string.IsNullOrEmpty(resPath))
			return null;

		if (TextureCache.TryGetValue(resPath, out Texture2D cached) && cached != null)
			return cached;

		if (ResourceLoader.Exists(resPath))
		{
			Texture2D loaded = GD.Load<Texture2D>(resPath);
			if (loaded != null)
			{
				TextureCache[resPath] = loaded;
				return loaded;
			}
		}

		string globalPath = ProjectSettings.GlobalizePath(resPath);
		if (System.IO.File.Exists(globalPath))
		{
			Image img = Image.LoadFromFile(globalPath);
			if (img != null && !img.IsEmpty())
			{
				ImageTexture tex = ImageTexture.CreateFromImage(img);
				TextureCache[resPath] = tex;
				return tex;
			}
		}

		return null;
	}

	/// <summary>Obtiene el perfil de bioma en O(1) según el modo y número de nivel.</summary>
	public static BiomeProfile GetProfileForLevel(GameMode mode, int levelNumber)
	{
		if (mode == GameMode.Endless)
			return EndlessTwilightBiome;

		int index = Mathf.Clamp((levelNumber - 1) / GameManager.LevelsPerBiome, 0, StoryBiomes.Length - 1);
		return StoryBiomes[index];
	}

	public void BindNodes(
		ColorRect backdrop,
		TextureRect backgroundTexture,
		Label expressionLabel,
		Control board,
		AudioStreamPlayer bgmPlayer)
	{
		_backdrop = backdrop;
		_backgroundTexture = backgroundTexture;
		_expressionLabel = expressionLabel;
		_board = board;
		_bgmPlayer = bgmPlayer;

		EnsureWeatherParticles();
	}

	private void EnsureWeatherParticles()
	{
		if (_weatherParticles != null && IsInstanceValid(_weatherParticles))
			return;

		Node host = GetParent();
		if (host == null)
			return;

		EnsureProceduralParticleTextures();

		_weatherParticles = new CpuParticles2D
		{
			Name = "SeasonalWeatherParticles",
			ZIndex = 3,
			Amount = 30,
			Lifetime = 8.0f,
			Preprocess = 2.5f,
			Explosiveness = 0.0f,
			Randomness = 0.35f,
			LocalCoords = false,
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle
		};

		Gradient alphaRamp = new Gradient();
		alphaRamp.Offsets = new float[] { 0.0f, 0.15f, 0.85f, 1.0f };
		alphaRamp.Colors = new Color[]
		{
			new Color(1f, 1f, 1f, 0f),
			new Color(1f, 1f, 1f, 0.88f),
			new Color(1f, 1f, 1f, 0.88f),
			new Color(1f, 1f, 1f, 0f)
		};
		_weatherParticles.ColorRamp = alphaRamp;

		host.CallDeferred(Node.MethodName.AddChild, _weatherParticles);
	}

	private static void EnsureProceduralParticleTextures()
	{
		if (_petalTexture == null)
		{
			Image petalImg = Image.CreateEmpty(14, 10, false, Image.Format.Rgba8);
			for (int y = 0; y < 10; y++)
			{
				for (int x = 0; x < 14; x++)
				{
					float nx = (x - 6.5f) / 6.5f;
					float ny = (y - 4.5f) / 4.5f;
					float dist = nx * nx + ny * ny;
					if (dist <= 1.0f)
					{
						float alpha = Mathf.Clamp(1.0f - dist * 0.85f, 0f, 1f);
						petalImg.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
					}
				}
			}
			_petalTexture = ImageTexture.CreateFromImage(petalImg);
		}

		if (_glowMoteTexture == null)
		{
			Image glowImg = Image.CreateEmpty(14, 14, false, Image.Format.Rgba8);
			for (int y = 0; y < 14; y++)
			{
				for (int x = 0; x < 14; x++)
				{
					float nx = (x - 6.5f) / 6.5f;
					float ny = (y - 6.5f) / 6.5f;
					float r = Mathf.Sqrt(nx * nx + ny * ny);
					if (r <= 1.0f)
					{
						float alpha = Mathf.Pow(1.0f - r, 1.6f);
						glowImg.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
					}
				}
			}
			_glowMoteTexture = ImageTexture.CreateFromImage(glowImg);
		}

		if (_diamondSparkTexture == null)
		{
			Image sparkImg = Image.CreateEmpty(12, 12, false, Image.Format.Rgba8);
			for (int y = 0; y < 12; y++)
			{
				for (int x = 0; x < 12; x++)
				{
					float dx = Mathf.Abs(x - 5.5f) / 5.5f;
					float dy = Mathf.Abs(y - 5.5f) / 5.5f;
					float manhattan = dx + dy;
					if (manhattan <= 1.0f)
					{
						float alpha = 1.0f - manhattan * 0.8f;
						sparkImg.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
					}
				}
			}
			_diamondSparkTexture = ImageTexture.CreateFromImage(sparkImg);
		}
	}

	private void ConfigureParticlesForBiome(string biomeId)
	{
		EnsureWeatherParticles();
		if (_weatherParticles == null)
			return;

		switch (biomeId)
		{
			case "spring":
				// Pétalos de cerezo primaveral cayendo en brisa suave
				_weatherParticles.Texture = _petalTexture;
				_weatherParticles.Position = new Vector2(540f, 30f);
				_weatherParticles.EmissionRectExtents = new Vector2(600f, 180f);
				_weatherParticles.Direction = new Vector2(0.45f, 1.0f);
				_weatherParticles.Spread = 28f;
				_weatherParticles.Gravity = new Vector2(10f, 18f);
				_weatherParticles.InitialVelocityMin = 28f;
				_weatherParticles.InitialVelocityMax = 54f;
				_weatherParticles.AngularVelocityMin = -55f;
				_weatherParticles.AngularVelocityMax = 55f;
				_weatherParticles.ScaleAmountMin = 0.85f;
				_weatherParticles.ScaleAmountMax = 1.35f;
				_weatherParticles.Color = new Color(1.00f, 0.82f, 0.88f, 0.82f);
				break;

			case "summer":
				// Polen dorado flotando bajo el sol estival
				_weatherParticles.Texture = _glowMoteTexture;
				_weatherParticles.Position = new Vector2(576f, 324f);
				_weatherParticles.EmissionRectExtents = new Vector2(560f, 300f);
				_weatherParticles.Direction = new Vector2(0.8f, -0.35f);
				_weatherParticles.Spread = 65f;
				_weatherParticles.Gravity = new Vector2(4f, -5f);
				_weatherParticles.InitialVelocityMin = 12f;
				_weatherParticles.InitialVelocityMax = 28f;
				_weatherParticles.AngularVelocityMin = 0f;
				_weatherParticles.AngularVelocityMax = 0f;
				_weatherParticles.ScaleAmountMin = 0.75f;
				_weatherParticles.ScaleAmountMax = 1.40f;
				_weatherParticles.Color = new Color(1.00f, 0.95f, 0.58f, 0.80f);
				break;

			case "autumn":
				// Hojas secas de roble cobrizo y ámbar en ráfagas otoñales
				_weatherParticles.Texture = _petalTexture;
				_weatherParticles.Position = new Vector2(520f, 30f);
				_weatherParticles.EmissionRectExtents = new Vector2(600f, 180f);
				_weatherParticles.Direction = new Vector2(0.65f, 1.0f);
				_weatherParticles.Spread = 32f;
				_weatherParticles.Gravity = new Vector2(22f, 26f);
				_weatherParticles.InitialVelocityMin = 42f;
				_weatherParticles.InitialVelocityMax = 76f;
				_weatherParticles.AngularVelocityMin = -95f;
				_weatherParticles.AngularVelocityMax = 95f;
				_weatherParticles.ScaleAmountMin = 0.95f;
				_weatherParticles.ScaleAmountMax = 1.50f;
				_weatherParticles.Color = new Color(0.92f, 0.48f, 0.22f, 0.85f);
				break;

			case "burrow":
				// Esporas bioluminiscentes y luciérnagas en la Madriguera de Barnaby
				_weatherParticles.Texture = _glowMoteTexture;
				_weatherParticles.Position = new Vector2(576f, 350f);
				_weatherParticles.EmissionRectExtents = new Vector2(560f, 290f);
				_weatherParticles.Direction = new Vector2(0f, -1.0f);
				_weatherParticles.Spread = 75f;
				_weatherParticles.Gravity = new Vector2(0f, -8f);
				_weatherParticles.InitialVelocityMin = 10f;
				_weatherParticles.InitialVelocityMax = 24f;
				_weatherParticles.AngularVelocityMin = 0f;
				_weatherParticles.AngularVelocityMax = 0f;
				_weatherParticles.ScaleAmountMin = 0.85f;
				_weatherParticles.ScaleAmountMax = 1.55f;
				_weatherParticles.Color = new Color(0.84f, 0.58f, 1.00f, 0.85f);
				break;

			case "winter":
				// Copos de nieve cristalina descendiendo en calma
				_weatherParticles.Texture = _glowMoteTexture;
				_weatherParticles.Position = new Vector2(576f, 20f);
				_weatherParticles.EmissionRectExtents = new Vector2(600f, 160f);
				_weatherParticles.Direction = new Vector2(0.15f, 1.0f);
				_weatherParticles.Spread = 24f;
				_weatherParticles.Gravity = new Vector2(5f, 18f);
				_weatherParticles.InitialVelocityMin = 28f;
				_weatherParticles.InitialVelocityMax = 52f;
				_weatherParticles.AngularVelocityMin = -30f;
				_weatherParticles.AngularVelocityMax = 30f;
				_weatherParticles.ScaleAmountMin = 0.75f;
				_weatherParticles.ScaleAmountMax = 1.35f;
				_weatherParticles.Color = new Color(1.00f, 1.00f, 1.00f, 0.88f);
				break;

			case "festival":
				// Destellos dorados y confeti festivo en el Festival de la Cosecha
				_weatherParticles.Texture = _diamondSparkTexture;
				_weatherParticles.Position = new Vector2(576f, 120f);
				_weatherParticles.EmissionRectExtents = new Vector2(580f, 220f);
				_weatherParticles.Direction = new Vector2(0f, 1.0f);
				_weatherParticles.Spread = 45f;
				_weatherParticles.Gravity = new Vector2(0f, 14f);
				_weatherParticles.InitialVelocityMin = 20f;
				_weatherParticles.InitialVelocityMax = 45f;
				_weatherParticles.AngularVelocityMin = -80f;
				_weatherParticles.AngularVelocityMax = 80f;
				_weatherParticles.ScaleAmountMin = 0.85f;
				_weatherParticles.ScaleAmountMax = 1.40f;
				_weatherParticles.Color = new Color(1.00f, 0.86f, 0.36f, 0.86f);
				break;

			default:
				// Noche de Cosecha (Modo Infinito): ascuas crepusculares ascendiendo
				_weatherParticles.Texture = _glowMoteTexture;
				_weatherParticles.Position = new Vector2(576f, 480f);
				_weatherParticles.EmissionRectExtents = new Vector2(580f, 200f);
				_weatherParticles.Direction = new Vector2(0.12f, -1.0f);
				_weatherParticles.Spread = 35f;
				_weatherParticles.Gravity = new Vector2(3f, -14f);
				_weatherParticles.InitialVelocityMin = 20f;
				_weatherParticles.InitialVelocityMax = 44f;
				_weatherParticles.AngularVelocityMin = 0f;
				_weatherParticles.AngularVelocityMax = 0f;
				_weatherParticles.ScaleAmountMin = 0.80f;
				_weatherParticles.ScaleAmountMax = 1.45f;
				_weatherParticles.Color = new Color(1.00f, 0.68f, 0.28f, 0.86f);
				break;
		}

		_weatherParticles.Emitting = true;
	}

	/// <summary>Aplica el bioma correspondiente al nivel actual (con transición suave si cambió de estación).</summary>
	public void ApplyForLevel(GameMode mode, int levelNumber, bool immediate = false)
	{
		BiomeProfile profile = GetProfileForLevel(mode, levelNumber);
		ActiveProfile = profile;

		bool biomeChanged = _currentBiomeId != profile.Id;
		_currentBiomeId = profile.Id;

		if (_backdrop != null)
		{
			if (immediate || !biomeChanged)
			{
				_backdrop.Color = profile.BackdropColor;
			}
			else
			{
				_transitionTween?.Kill();
				_transitionTween = CreateTween();
				_transitionTween.TweenProperty(_backdrop, "color", profile.BackdropColor, TransitionDuration);
			}
		}

		if (_backgroundTexture != null && (biomeChanged || _backgroundTexture.Texture == null))
		{
			string bgPath = string.Format(BackgroundPathFormat, profile.Id);
			_backgroundTexture.Texture = LoadTextureResilient(bgPath);
			_backgroundTexture.Visible = _backgroundTexture.Texture != null;
			if (_backgroundTexture.Visible)
			{
				// Tinte suave para fundir la ilustración con la iluminación estacional
				_backgroundTexture.Modulate = new Color(1f, 1f, 1f, 0.90f);
			}
		}

		if (biomeChanged)
		{
			ConfigureParticlesForBiome(profile.Id);
		}

		if (_expressionLabel != null)
		{
			_expressionLabel.AddThemeColorOverride("font_color", WarmPasturePalette.DeepBotanicalInk);
			if (_expressionLabel.GetNodeOrNull<Label>("StageBadgeLabel") is Label stageBadge)
			{
				stageBadge.AddThemeColorOverride("font_color", profile.HeaderTextColor);
			}
			if (_expressionLabel.GetThemeStylebox("normal") is StyleBoxFlat headerStyle)
			{
				StyleBoxFlat copy = (StyleBoxFlat)headerStyle.Duplicate();
				copy.BgColor = WarmPasturePalette.IvoryCard;
				copy.BorderColor = WarmPasturePalette.OakBorder;
				copy.BorderWidthLeft = 4;
				copy.BorderWidthTop = 4;
				copy.BorderWidthRight = 4;
				copy.BorderWidthBottom = 6;
				_expressionLabel.AddThemeStyleboxOverride("normal", copy);
			}
		}

		if (biomeChanged && _bgmPlayer != null)
		{
			UpdateBgm(profile.Id);
		}

		_board?.QueueRedraw();
	}

	private void UpdateBgm(string biomeId)
	{
		string bgmPath = string.Format(BgmPathFormat, biomeId);
		if (!ResourceLoader.Exists(bgmPath))
		{
			_bgmPlayer.Stop();
			_bgmPlayer.Stream = null;
			return;
		}

		AudioStream nextStream = GD.Load<AudioStream>(bgmPath);
		if (_bgmPlayer.Stream == nextStream && _bgmPlayer.Playing)
			return;

		_bgmPlayer.Stream = nextStream;
		_bgmPlayer.Play();
	}
}
