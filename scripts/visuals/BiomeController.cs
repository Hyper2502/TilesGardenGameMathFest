using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// Perfil inmutable visual, de interfaz y sonoro de un bioma o modo de juego.
/// Incluye paleta completa para tarjetas, paneles, botones, pancartas y el tablero.
/// </summary>
public readonly record struct BiomeProfile(
	string Id,
	string DisplayName,
	Color BackdropColor,
	Color BoardParchmentColor,
	Color BoardBorderColor,
	Color HeaderBorderColor,
	Color HeaderTextColor,
	Color CardBgColor,
	Color CardBorderColor,
	Color PanelBgColor,
	Color PanelBorderColor,
	Color BannerHeaderBg,
	Color BannerHeaderBorder,
	Color BannerHeaderText,
	Color SignPlaqueBg,
	Color SignPlaqueBorder,
	Color EquationInkColor,
	Color SubtleTextColor,
	Color PrimaryBtnBg,
	Color PrimaryBtnHover,
	Color PrimaryBtnBorder,
	Color PrimaryBtnText,
	Color SecondaryBtnBg,
	Color SecondaryBtnHover,
	Color SecondaryBtnBorder,
	Color SecondaryBtnText,
	Color TertiaryBtnBg,
	Color TertiaryBtnHover,
	Color TertiaryBtnBorder,
	Color TertiaryBtnText,
	Color DisabledBtnBg,
	Color DisabledBtnBorder,
	Color DisabledBtnText,
	Color BannerNeutralBg,
	Color BannerNeutralBorder,
	Color BannerNeutralText,
	Color GridLineColor,
	Color HoverCellColor,
	Color SunbeamColor,
	Color BoardCornerAccentColor,
	float BoardParchmentAlpha);

/// <summary>
/// Controlador O(1) de rotación de biomas mediante <see cref="GameManager.GetBiomeIndex"/> (6 biomas, 50 niveles).
/// Carga automáticamente <c>res://assets/backgrounds/bg_menu_{id}.png</c> (Menú) o <c>bg_level_{id}.png</c> (Niveles)
/// y emite cambios completos de paleta visual para adaptar toda la interfaz y atmósfera al bioma o Modo Infinito.
/// </summary>
public partial class BiomeController : Node
{
	private const string MenuBackgroundPathFormat = "res://assets/backgrounds/bg_menu_{0}.png";
	private const string LevelBackgroundPathFormat = "res://assets/backgrounds/bg_level_{0}.png";
	private const float TransitionDuration = 0.35f;

	private static readonly BiomeProfile[] StoryBiomes =
	{
		// 1. Pradera Primaveral: crema cálida, roble miel, verde brote
		new(
			Id: "spring", DisplayName: "Pradera Primaveral",
			BackdropColor: new Color("88A77E"), BoardParchmentColor: new Color("FAF5E8"),
			BoardBorderColor: new Color("8D5B35"), HeaderBorderColor: new Color("6BB343"), HeaderTextColor: new Color("4E341D"),
			CardBgColor: new Color("FFFDF9"), CardBorderColor: new Color("8D5B35"),
			PanelBgColor: new Color("FAF3E4"), PanelBorderColor: new Color("6E4222"),
			BannerHeaderBg: new Color("7C4D28"), BannerHeaderBorder: new Color("3D2412"), BannerHeaderText: new Color("FFF6E0"),
			SignPlaqueBg: new Color("F2E6D2"), SignPlaqueBorder: new Color("B89774"),
			EquationInkColor: new Color("1E3A1A"), SubtleTextColor: new Color("6E4B32"),
			PrimaryBtnBg: new Color("4E8E30"), PrimaryBtnHover: new Color("5FA63D"), PrimaryBtnBorder: new Color("254B14"), PrimaryBtnText: new Color("FFFDF9"),
			SecondaryBtnBg: new Color("F5E9D4"), SecondaryBtnHover: new Color("FFF6E6"), SecondaryBtnBorder: new Color("7C502D"), SecondaryBtnText: new Color("3D2718"),
			TertiaryBtnBg: new Color("EAE0D0"), TertiaryBtnHover: new Color("F6EFE2"), TertiaryBtnBorder: new Color("6E523B"), TertiaryBtnText: new Color("4A3525"),
			DisabledBtnBg: new Color("DED5C5"), DisabledBtnBorder: new Color("B5A692"), DisabledBtnText: new Color("8C7D6B"),
			BannerNeutralBg: new Color("FFFDF9"), BannerNeutralBorder: new Color("C69C72"), BannerNeutralText: new Color("3D2718"),
			GridLineColor: new Color("8D5B3524"), HoverCellColor: new Color(0.86f, 0.72f, 0.42f, 0.08f),
			SunbeamColor: new Color(1.0f, 0.97f, 0.84f, 1.0f), BoardCornerAccentColor: new Color("6BB343"), BoardParchmentAlpha: 0.88f),

		// 2. Jardín de Sakura: papel washi rosado suave, madera torii carmesí y flor de cerezo
		new(
			Id: "sakura", DisplayName: "Jardín de Sakura",
			BackdropColor: new Color("D6899D"), BoardParchmentColor: new Color("FFF5F8"),
			BoardBorderColor: new Color("9E2D4C"), HeaderBorderColor: new Color("E06288"), HeaderTextColor: new Color("5C1830"),
			CardBgColor: new Color("FFFAFC"), CardBorderColor: new Color("9E2D4C"),
			PanelBgColor: new Color("FCEBF1"), PanelBorderColor: new Color("7A1F3B"),
			BannerHeaderBg: new Color("8B2243"), BannerHeaderBorder: new Color("4A0E21"), BannerHeaderText: new Color("FFF2F6"),
			SignPlaqueBg: new Color("F7DCE6"), SignPlaqueBorder: new Color("C97291"),
			EquationInkColor: new Color("3B0F1F"), SubtleTextColor: new Color("6B2E45"),
			PrimaryBtnBg: new Color("3B8C52"), PrimaryBtnHover: new Color("48A662"), PrimaryBtnBorder: new Color("194D28"), PrimaryBtnText: new Color("FFFDF9"),
			SecondaryBtnBg: new Color("FCEAF0"), SecondaryBtnHover: new Color("FFF4F8"), SecondaryBtnBorder: new Color("913252"), SecondaryBtnText: new Color("451225"),
			TertiaryBtnBg: new Color("F2DAE3"), TertiaryBtnHover: new Color("FAE7EE"), TertiaryBtnBorder: new Color("7A3851"), TertiaryBtnText: new Color("4A1C2E"),
			DisabledBtnBg: new Color("E6D3DA"), DisabledBtnBorder: new Color("BD9EA9"), DisabledBtnText: new Color("8A6D78"),
			BannerNeutralBg: new Color("FFFAFC"), BannerNeutralBorder: new Color("D46B8E"), BannerNeutralText: new Color("451225"),
			GridLineColor: new Color("9E2D4C26"), HoverCellColor: new Color(0.96f, 0.56f, 0.72f, 0.11f),
			SunbeamColor: new Color(1.0f, 0.90f, 0.95f, 1.0f), BoardCornerAccentColor: new Color("E86E94"), BoardParchmentAlpha: 0.89f),

		// 3. Cañón del Ámbar: crema canela, cedro cobrizo, oliva otoñal
		new(
			Id: "autumn", DisplayName: "Cañón del Ámbar",
			BackdropColor: new Color("B37652"), BoardParchmentColor: new Color("FAF0E4"),
			BoardBorderColor: new Color("964B2C"), HeaderBorderColor: new Color("C25953"), HeaderTextColor: new Color("7A2E25"),
			CardBgColor: new Color("FDF7F0"), CardBorderColor: new Color("964B2C"),
			PanelBgColor: new Color("F7E8D8"), PanelBorderColor: new Color("6B2F18"),
			BannerHeaderBg: new Color("73341D"), BannerHeaderBorder: new Color("3D180B"), BannerHeaderText: new Color("FFF2E6"),
			SignPlaqueBg: new Color("EFE0CE"), SignPlaqueBorder: new Color("BA7E5A"),
			EquationInkColor: new Color("451E15"), SubtleTextColor: new Color("6E3E29"),
			PrimaryBtnBg: new Color("677E28"), PrimaryBtnHover: new Color("7B9434"), PrimaryBtnBorder: new Color("344210"), PrimaryBtnText: new Color("FFFDF7"),
			SecondaryBtnBg: new Color("F2DEC9"), SecondaryBtnHover: new Color("FCECE0"), SecondaryBtnBorder: new Color("874528"), SecondaryBtnText: new Color("452012"),
			TertiaryBtnBg: new Color("E8D0BA"), TertiaryBtnHover: new Color("F4E3D4"), TertiaryBtnBorder: new Color("75442E"), TertiaryBtnText: new Color("4A2B1D"),
			DisabledBtnBg: new Color("DFCEC0"), DisabledBtnBorder: new Color("B89E8E"), DisabledBtnText: new Color("8C7466"),
			BannerNeutralBg: new Color("FDF7F0"), BannerNeutralBorder: new Color("BF7349"), BannerNeutralText: new Color("452012"),
			GridLineColor: new Color("8E4A2A24"), HoverCellColor: new Color(0.88f, 0.56f, 0.34f, 0.085f),
			SunbeamColor: new Color(1.0f, 0.90f, 0.74f, 1.0f), BoardCornerAccentColor: new Color("C96436"), BoardParchmentAlpha: 0.88f),

		// 4. Gruta Bioluminiscente: interfaz nocturna pizarra-ciruela con bordes bioluminiscentes cian/violeta
		new(
			Id: "burrow", DisplayName: "Gruta Bioluminiscente",
			BackdropColor: new Color("1B3142"), BoardParchmentColor: new Color("E8F7F6"),
			BoardBorderColor: new Color("22B8B0"), HeaderBorderColor: new Color("33E6D8"), HeaderTextColor: new Color("82F7EC"),
			CardBgColor: new Color("132230"), CardBorderColor: new Color("28CFC4"),
			PanelBgColor: new Color("152434"), PanelBorderColor: new Color("27B8B0"),
			BannerHeaderBg: new Color("2E2252"), BannerHeaderBorder: new Color("8E74F2"), BannerHeaderText: new Color("ECFFFD"),
			SignPlaqueBg: new Color("1C3042"), SignPlaqueBorder: new Color("58A8BD"),
			EquationInkColor: new Color("EEFFFD"), SubtleTextColor: new Color("A4D8DE"),
			PrimaryBtnBg: new Color("1B9177"), PrimaryBtnHover: new Color("24AD8F"), PrimaryBtnBorder: new Color("0D4D42"), PrimaryBtnText: new Color("F5FFFD"),
			SecondaryBtnBg: new Color("1F384A"), SecondaryBtnHover: new Color("2B4B61"), SecondaryBtnBorder: new Color("32B8B2"), SecondaryBtnText: new Color("E0FAF8"),
			TertiaryBtnBg: new Color("232E47"), TertiaryBtnHover: new Color("303E5E"), TertiaryBtnBorder: new Color("7864BD"), TertiaryBtnText: new Color("E8E4FF"),
			DisabledBtnBg: new Color("20303B"), DisabledBtnBorder: new Color("3F5966"), DisabledBtnText: new Color("73909C"),
			BannerNeutralBg: new Color("162838"), BannerNeutralBorder: new Color("2AC4BA"), BannerNeutralText: new Color("E6FCFA"),
			GridLineColor: new Color("1A7A782A"), HoverCellColor: new Color(0.18f, 0.85f, 0.80f, 0.11f),
			SunbeamColor: new Color(0.55f, 0.96f, 1.0f, 1.0f), BoardCornerAccentColor: new Color("33E8DA"), BoardParchmentAlpha: 0.89f),

		// 5. Glaciar Invernal: hielo cristalino, azul glaciar, pino nórdico frío
		new(
			Id: "winter", DisplayName: "Glaciar Invernal",
			BackdropColor: new Color("7E9CAB"), BoardParchmentColor: new Color("F2F8FC"),
			BoardBorderColor: new Color("3B6A8A"), HeaderBorderColor: new Color("4A7B96"), HeaderTextColor: new Color("23495E"),
			CardBgColor: new Color("F3F9FD"), CardBorderColor: new Color("3B6A8A"),
			PanelBgColor: new Color("E5F1F8"), PanelBorderColor: new Color("244761"),
			BannerHeaderBg: new Color("2B506E"), BannerHeaderBorder: new Color("163047"), BannerHeaderText: new Color("F0F9FF"),
			SignPlaqueBg: new Color("DCEAF5"), SignPlaqueBorder: new Color("7EA3BE"),
			EquationInkColor: new Color("133045"), SubtleTextColor: new Color("335873"),
			PrimaryBtnBg: new Color("287C87"), PrimaryBtnHover: new Color("3495A2"), PrimaryBtnBorder: new Color("164D57"), PrimaryBtnText: new Color("F5FCFF"),
			SecondaryBtnBg: new Color("DFEEF7"), SecondaryBtnHover: new Color("EFF7FC"), SecondaryBtnBorder: new Color("3B6A8A"), SecondaryBtnText: new Color("1A3548"),
			TertiaryBtnBg: new Color("D2E4F0"), TertiaryBtnHover: new Color("E3EFF7"), TertiaryBtnBorder: new Color("4C738F"), TertiaryBtnText: new Color("223E52"),
			DisabledBtnBg: new Color("CAD7E0"), DisabledBtnBorder: new Color("96AAB8"), DisabledBtnText: new Color("6C7F8C"),
			BannerNeutralBg: new Color("F3F9FD"), BannerNeutralBorder: new Color("5C8DAE"), BannerNeutralText: new Color("1A3548"),
			GridLineColor: new Color("3B6A8A2A"), HoverCellColor: new Color(0.55f, 0.82f, 0.98f, 0.11f),
			SunbeamColor: new Color(0.86f, 0.95f, 1.0f, 1.0f), BoardCornerAccentColor: new Color("599BC4"), BoardParchmentAlpha: 0.89f),

		// 6. Santuario Celestial (Monte Olimpo): mármol marfil, oro olímpico y tipografía dorada imperial
		new(
			Id: "celestial", DisplayName: "Santuario Celestial",
			BackdropColor: new Color("3B4D82"), BoardParchmentColor: new Color("FFFBF0"),
			BoardBorderColor: new Color("B5851D"), HeaderBorderColor: new Color("E8B838"), HeaderTextColor: new Color("FFE680"),
			CardBgColor: new Color("FBF5E4"), CardBorderColor: new Color("D4A024"),
			PanelBgColor: new Color("FFFDF8"), PanelBorderColor: new Color("D4A024"),
			BannerHeaderBg: new Color("F7EBC8"), BannerHeaderBorder: new Color("C99218"), BannerHeaderText: new Color("FFE26A"),
			SignPlaqueBg: new Color("FAF5E8"), SignPlaqueBorder: new Color("D9A836"),
			EquationInkColor: new Color("FFE169"), SubtleTextColor: new Color("6E4E12"),
			PrimaryBtnBg: new Color("E8B838"), PrimaryBtnHover: new Color("F5CA4E"), PrimaryBtnBorder: new Color("A67514"), PrimaryBtnText: new Color("FFFDF2"),
			SecondaryBtnBg: new Color("FFFFFF"), SecondaryBtnHover: new Color("FFFDF5"), SecondaryBtnBorder: new Color("C9961A"), SecondaryBtnText: new Color("FFE26A"),
			TertiaryBtnBg: new Color("FAF4E4"), TertiaryBtnHover: new Color("FFFDF7"), TertiaryBtnBorder: new Color("C9961A"), TertiaryBtnText: new Color("FFE26A"),
			DisabledBtnBg: new Color("DED6C6"), DisabledBtnBorder: new Color("B0A48E"), DisabledBtnText: new Color("857A66"),
			BannerNeutralBg: new Color("FFFEF9"), BannerNeutralBorder: new Color("D4A232"), BannerNeutralText: new Color("3D2A06"),
			GridLineColor: new Color("B5851D26"), HoverCellColor: new Color(1.0f, 0.84f, 0.34f, 0.12f),
			SunbeamColor: new Color(1.0f, 0.95f, 0.72f, 1.0f), BoardCornerAccentColor: new Color("F0BC38"), BoardParchmentAlpha: 0.90f)
	};

	// 7. MODO INFINITO ARCADE ("Forja Nocturna de Obsidiana y Brasa") — Obsidiana profunda, cobre encendido y llamas reactivas
	private static readonly BiomeProfile EndlessTwilightBiome = new(
		Id: "endless_twilight", DisplayName: "Modo Infinito • Forja de Obsidiana",
		BackdropColor: WarmPasturePalette.TwilightPlum, BoardParchmentColor: new Color("F3EDF8"),
		BoardBorderColor: new Color("C87434"), HeaderBorderColor: new Color("D4823A"), HeaderTextColor: new Color("FFE6B8"),
		CardBgColor: new Color("1A1224"), CardBorderColor: new Color("C87434"),
		PanelBgColor: new Color("171122"), PanelBorderColor: new Color("A85E32"),
		BannerHeaderBg: new Color("261A36"), BannerHeaderBorder: new Color("C47338"), BannerHeaderText: new Color("FFEAD0"),
		SignPlaqueBg: new Color("21172E"), SignPlaqueBorder: new Color("7D4E38"),
		EquationInkColor: new Color("FFF6E5"), SubtleTextColor: new Color("D9B896"),
		PrimaryBtnBg: new Color("C95B24"), PrimaryBtnHover: new Color("E06E30"), PrimaryBtnBorder: new Color("5E210C"), PrimaryBtnText: new Color("FFF8EC"),
		SecondaryBtnBg: new Color("2A1E3B"), SecondaryBtnHover: new Color("38284E"), SecondaryBtnBorder: new Color("A66034"), SecondaryBtnText: new Color("F7E8D4"),
		TertiaryBtnBg: new Color("231932"), TertiaryBtnHover: new Color("312345"), TertiaryBtnBorder: new Color("8C5230"), TertiaryBtnText: new Color("EDD9C4"),
		DisabledBtnBg: new Color("352742"), DisabledBtnBorder: new Color("5C466E"), DisabledBtnText: new Color("9480A6"),
		BannerNeutralBg: new Color("1F152B"), BannerNeutralBorder: new Color("C47338"), BannerNeutralText: new Color("FFF3DC"),
		GridLineColor: new Color("7A4E7830"), HoverCellColor: new Color(0.96f, 0.65f, 0.25f, 0.12f),
		SunbeamColor: new Color(1.0f, 0.85f, 0.56f, 1.0f), BoardCornerAccentColor: new Color("E88838"), BoardParchmentAlpha: 0.85f);

	public static BiomeProfile ActiveProfile { get; private set; } = StoryBiomes[0];
	public static GameMode ActiveMode { get; private set; } = GameMode.Story;

	public event Action<BiomeProfile, GameMode> BiomeApplied;

	private static readonly Dictionary<string, Texture2D> TextureCache = new();
	private static Texture2D _petalTexture;
	private static Texture2D _sakuraPetalTexture;
	private static Texture2D _autumnLeafTexture;
	private static Texture2D _snowflakeTexture;
	private static Texture2D _starburstTexture;
	private static Texture2D _glowMoteTexture;
	private static Gradient _defaultAlphaRamp;
	private static Gradient _burrowSporeRamp;
	private static Gradient _celestialGoldRamp;

	private ColorRect _backdrop;
	private TextureRect _backgroundTexture;
	private Label _expressionLabel;
	private Control _board;
	private AudioStreamPlayer _bgmPlayer;
	private CpuParticles2D _weatherParticles;
	private Tween _transitionTween;
	private string _currentBiomeId = "";
	private bool _useMenuCottageBackdrop;
	private string _lastLoadedBgPath = "";
	private int _lastEndlessStreak = -1;

	public string ActiveBackgroundResourcePath => _lastLoadedBgPath;

	public override void _Process(double delta)
	{
		if (_currentBiomeId == "endless_twilight")
		{
			int streak = GameManager.EndlessStreak;
			if (streak != _lastEndlessStreak)
				RefreshEndlessStreakAtmosphere(streak);
		}
	}

	public void RefreshEndlessStreakAtmosphere(int streak)
	{
		_lastEndlessStreak = streak;
		if (_currentBiomeId != "endless_twilight")
			return;

		if (_weatherParticles != null && IsInstanceValid(_weatherParticles))
		{
			if (streak >= 6)
			{
				_weatherParticles.Amount = 42;
				_weatherParticles.InitialVelocityMin = 40f;
				_weatherParticles.InitialVelocityMax = 82f;
				_weatherParticles.ScaleAmountMin = 0.80f;
				_weatherParticles.ScaleAmountMax = 1.38f;
				_weatherParticles.Color = new Color("FFD859") with { A = 0.80f };
			}
			else if (streak >= 3)
			{
				_weatherParticles.Amount = 32;
				_weatherParticles.InitialVelocityMin = 32f;
				_weatherParticles.InitialVelocityMax = 68f;
				_weatherParticles.ScaleAmountMin = 0.76f;
				_weatherParticles.ScaleAmountMax = 1.30f;
				_weatherParticles.Color = new Color("FF7024") with { A = 0.78f };
			}
			else if (streak >= 1)
			{
				_weatherParticles.Amount = 24;
				_weatherParticles.InitialVelocityMin = 26f;
				_weatherParticles.InitialVelocityMax = 54f;
				_weatherParticles.ScaleAmountMin = 0.72f;
				_weatherParticles.ScaleAmountMax = 1.24f;
				_weatherParticles.Color = new Color("FF942E") with { A = 0.76f };
			}
			else
			{
				_weatherParticles.Amount = 18;
				_weatherParticles.InitialVelocityMin = 18f;
				_weatherParticles.InitialVelocityMax = 40f;
				_weatherParticles.ScaleAmountMin = 0.68f;
				_weatherParticles.ScaleAmountMax = 1.18f;
				_weatherParticles.Color = new Color("FFAD42") with { A = 0.74f };
			}
		}

		if (_backgroundTexture != null && IsInstanceValid(_backgroundTexture) && _backgroundTexture.Visible)
		{
			_backgroundTexture.Modulate = streak >= 6
				? new Color(1.18f, 0.95f, 0.90f, 0.98f)
				: streak >= 3
					? new Color(1.13f, 0.94f, 0.86f, 0.96f)
					: streak >= 1
						? new Color(1.06f, 0.97f, 0.90f, 0.94f)
						: new Color(1.00f, 1.00f, 1.00f, 0.92f);
		}
	}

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

		int index = Mathf.Clamp(GameManager.GetBiomeIndex(levelNumber), 0, StoryBiomes.Length - 1);
		return StoryBiomes[index];
	}

	public void BindNodes(
		ColorRect backdrop,
		TextureRect backgroundTexture,
		Label expressionLabel,
		Control board,
		AudioStreamPlayer bgmPlayer,
		bool useMenuCottageBackdrop = false)
	{
		_backdrop = backdrop;
		_backgroundTexture = backgroundTexture;
		_expressionLabel = expressionLabel;
		_board = board;
		_bgmPlayer = bgmPlayer;
		_useMenuCottageBackdrop = useMenuCottageBackdrop;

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
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			ColorRamp = _defaultAlphaRamp
		};

		host.CallDeferred(Node.MethodName.AddChild, _weatherParticles);
	}

	private static void EnsureProceduralParticleTextures()
	{
		if (_defaultAlphaRamp == null)
		{
			_defaultAlphaRamp = new Gradient
			{
				Offsets = new float[] { 0.0f, 0.15f, 0.85f, 1.0f },
				Colors = new Color[]
				{
					new Color(1f, 1f, 1f, 0f),
					new Color(1f, 1f, 1f, 0.88f),
					new Color(1f, 1f, 1f, 0.88f),
					new Color(1f, 1f, 1f, 0f)
				}
			};
		}

		if (_burrowSporeRamp == null)
		{
			_burrowSporeRamp = new Gradient
			{
				Offsets = new float[] { 0.0f, 0.18f, 0.56f, 0.86f, 1.0f },
				Colors = new Color[]
				{
					new Color(0.28f, 0.96f, 0.92f, 0f),
					new Color(0.33f, 1.00f, 0.95f, 0.90f),
					new Color(0.68f, 0.58f, 1.00f, 0.86f),
					new Color(0.75f, 0.52f, 1.00f, 0.78f),
					new Color(0.75f, 0.52f, 1.00f, 0f)
				}
			};
		}

		if (_celestialGoldRamp == null)
		{
			_celestialGoldRamp = new Gradient
			{
				Offsets = new float[] { 0.0f, 0.18f, 0.55f, 0.86f, 1.0f },
				Colors = new Color[]
				{
					new Color(1.00f, 0.84f, 0.32f, 0f),
					new Color(1.00f, 0.88f, 0.40f, 0.92f),
					new Color(1.00f, 0.98f, 0.84f, 0.95f),
					new Color(1.00f, 0.92f, 0.52f, 0.82f),
					new Color(1.00f, 0.92f, 0.52f, 0f)
				}
			};
		}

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

		if (_sakuraPetalTexture == null)
		{
			Image sakuraImg = Image.CreateEmpty(16, 14, false, Image.Format.Rgba8);
			for (int y = 0; y < 14; y++)
			{
				for (int x = 0; x < 16; x++)
				{
					float nx = (x - 7.5f) / 6.2f;
					float ny = (y - 7.0f) / 5.4f;
					// Forma ovalada con muesca superior de pétalo de cerezo y ligero estrechamiento basal
					float taper = 1.0f - 0.18f * Mathf.Clamp(ny, 0f, 1f);
					float xEff = nx / taper;
					float notch = (ny < -0.15f) ? 0.42f * Mathf.Exp(-xEff * xEff * 12f) * (-ny - 0.15f) : 0f;
					float r = Mathf.Sqrt(xEff * xEff + ny * ny) + notch;
					if (r <= 1.0f)
					{
						float alpha = Mathf.Clamp((1.0f - r) * 3.4f, 0f, 1f) * 0.94f;
						sakuraImg.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
					}
				}
			}
			_sakuraPetalTexture = ImageTexture.CreateFromImage(sakuraImg);
		}

		if (_autumnLeafTexture == null)
		{
			Image leafImg = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
			for (int y = 0; y < 16; y++)
			{
				for (int x = 0; x < 16; x++)
				{
					float rx = x - 7.5f;
					float ry = 7.5f - y; // + arriba
					float r = Mathf.Sqrt(rx * rx + ry * ry);
					bool inStem = Mathf.Abs(rx) <= 0.7f && ry >= -6.8f && ry < -2.2f;
					bool inLobes = false;
					if (r >= 0.4f && r <= 6.8f && ry >= -3.6f)
					{
						float angle = Mathf.Atan2(rx, ry); // 0 = punta central superior
						float normDeg = Mathf.RadToDeg(Mathf.Abs(angle));
						float lobeLimit = 3.2f
							+ 3.3f * Mathf.Exp(-Mathf.Pow(normDeg / 22f, 2f))
							+ 3.0f * Mathf.Exp(-Mathf.Pow((normDeg - 56f) / 20f, 2f))
							+ 1.6f * Mathf.Exp(-Mathf.Pow((normDeg - 102f) / 18f, 2f));
						inLobes = r <= lobeLimit;
					}
					if (inStem || inLobes)
					{
						float shade = inStem ? 0.78f : Mathf.Clamp(1.0f - r / 9.0f, 0.72f, 1.0f);
						leafImg.SetPixel(x, y, new Color(1f, 1f, 1f, shade));
					}
				}
			}
			_autumnLeafTexture = ImageTexture.CreateFromImage(leafImg);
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

		if (_snowflakeTexture == null)
		{
			Image snowImg = Image.CreateEmpty(18, 18, false, Image.Format.Rgba8);
			for (int y = 0; y < 18; y++)
			{
				for (int x = 0; x < 18; x++)
				{
					float rx = x - 8.5f;
					float ry = y - 8.5f;
					float r = Mathf.Sqrt(rx * rx + ry * ry);
					if (r > 8.4f)
						continue;

					float alpha = 0f;
					// Simetría hexagonal de 6 brazos
					for (int k = 0; k < 6; k++)
					{
						float ang = k * Mathf.Pi / 3.0f;
						float ca = Mathf.Cos(ang);
						float sa = Mathf.Sin(ang);
						float proj = rx * ca + ry * sa;
						float perp = Mathf.Abs(-rx * sa + ry * ca);
						if (proj >= 0f && proj <= 7.8f && perp <= 0.85f)
						{
							alpha = Mathf.Max(alpha, Mathf.Clamp(1.1f - perp * 0.65f, 0f, 1f));
						}
						// Barbas cristalinas laterales a mitad del brazo
						if (proj >= 3.2f && proj <= 5.8f)
						{
							float barbDist = Mathf.Abs(perp - (proj - 3.2f) * 0.85f);
							if (barbDist <= 0.72f)
								alpha = Mathf.Max(alpha, 0.82f);
						}
					}
					if (r <= 1.8f)
						alpha = Mathf.Max(alpha, 1.0f);

					if (alpha > 0.01f)
						snowImg.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
				}
			}
			_snowflakeTexture = ImageTexture.CreateFromImage(snowImg);
		}

		if (_starburstTexture == null)
		{
			Image starImg = Image.CreateEmpty(18, 18, false, Image.Format.Rgba8);
			for (int y = 0; y < 18; y++)
			{
				for (int x = 0; x < 18; x++)
				{
					float dx = Mathf.Abs(x - 8.5f);
					float dy = Mathf.Abs(y - 8.5f);
					float r = Mathf.Sqrt(dx * dx + dy * dy);
					// Estrella afilada de 4 puntas + aura luminosa central
					float crossV = (dx <= 1.15f && dy <= 8.2f) ? (1.0f - dy / 8.5f) * (1.0f - dx / 1.4f) : 0f;
					float crossH = (dy <= 1.15f && dx <= 8.2f) ? (1.0f - dx / 8.5f) * (1.0f - dy / 1.4f) : 0f;
					float diagDiamond = Mathf.Max(0f, 1.0f - (dx + dy) / 3.8f);
					float halo = Mathf.Max(0f, 1.0f - r / 5.5f) * 0.42f;
					float alpha = Mathf.Clamp(Mathf.Max(Mathf.Max(crossV, crossH), Mathf.Max(diagDiamond, halo)), 0f, 1f);
					if (alpha > 0.01f)
						starImg.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
				}
			}
			_starburstTexture = ImageTexture.CreateFromImage(starImg);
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
				// Pétalos y motas suaves de pradera en brisa tranquila
				_weatherParticles.Amount = 24;
				_weatherParticles.Texture = _petalTexture;
				_weatherParticles.ColorRamp = _defaultAlphaRamp;
				_weatherParticles.Position = new Vector2(540f, 30f);
				_weatherParticles.EmissionRectExtents = new Vector2(600f, 180f);
				_weatherParticles.Direction = new Vector2(0.45f, 1.0f);
				_weatherParticles.Spread = 28f;
				_weatherParticles.Gravity = new Vector2(10f, 18f);
				_weatherParticles.InitialVelocityMin = 28f;
				_weatherParticles.InitialVelocityMax = 52f;
				_weatherParticles.AngularVelocityMin = -55f;
				_weatherParticles.AngularVelocityMax = 55f;
				_weatherParticles.ScaleAmountMin = 0.85f;
				_weatherParticles.ScaleAmountMax = 1.30f;
				_weatherParticles.Color = new Color("FFF6DE");
				break;

			case "sakura":
				// Pétalos de cerezo cayendo en diagonal con giro suave
				_weatherParticles.Amount = 36;
				_weatherParticles.Texture = _sakuraPetalTexture;
				_weatherParticles.ColorRamp = _defaultAlphaRamp;
				_weatherParticles.Position = new Vector2(540f, 30f);
				_weatherParticles.EmissionRectExtents = new Vector2(600f, 180f);
				_weatherParticles.Direction = new Vector2(0.62f, 1.0f);
				_weatherParticles.Spread = 34f;
				_weatherParticles.Gravity = new Vector2(14f, 16f);
				_weatherParticles.InitialVelocityMin = 30f;
				_weatherParticles.InitialVelocityMax = 58f;
				_weatherParticles.AngularVelocityMin = -110f;
				_weatherParticles.AngularVelocityMax = 110f;
				_weatherParticles.ScaleAmountMin = 0.85f;
				_weatherParticles.ScaleAmountMax = 1.45f;
				_weatherParticles.Color = new Color("FFA8C8");
				break;

			case "autumn":
				// Hojas de arce cobrizas en ráfagas cálidas
				_weatherParticles.Amount = 32;
				_weatherParticles.Texture = _autumnLeafTexture;
				_weatherParticles.ColorRamp = _defaultAlphaRamp;
				_weatherParticles.Position = new Vector2(520f, 30f);
				_weatherParticles.EmissionRectExtents = new Vector2(600f, 180f);
				_weatherParticles.Direction = new Vector2(0.78f, 1.0f);
				_weatherParticles.Spread = 30f;
				_weatherParticles.Gravity = new Vector2(28f, 26f);
				_weatherParticles.InitialVelocityMin = 44f;
				_weatherParticles.InitialVelocityMax = 78f;
				_weatherParticles.AngularVelocityMin = -130f;
				_weatherParticles.AngularVelocityMax = 130f;
				_weatherParticles.ScaleAmountMin = 0.90f;
				_weatherParticles.ScaleAmountMax = 1.45f;
				_weatherParticles.Color = new Color("E8702C");
				break;

			case "burrow":
				// Esporas bioluminiscentes cian/violeta y luciérnagas ascendiendo
				_weatherParticles.Amount = 36;
				_weatherParticles.Texture = _glowMoteTexture;
				_weatherParticles.ColorRamp = _burrowSporeRamp;
				_weatherParticles.Position = new Vector2(576f, 355f);
				_weatherParticles.EmissionRectExtents = new Vector2(560f, 290f);
				_weatherParticles.Direction = new Vector2(0f, -1.0f);
				_weatherParticles.Spread = 72f;
				_weatherParticles.Gravity = new Vector2(0f, -9f);
				_weatherParticles.InitialVelocityMin = 10f;
				_weatherParticles.InitialVelocityMax = 24f;
				_weatherParticles.AngularVelocityMin = 0f;
				_weatherParticles.AngularVelocityMax = 0f;
				_weatherParticles.ScaleAmountMin = 0.85f;
				_weatherParticles.ScaleAmountMax = 1.65f;
				_weatherParticles.Color = new Color(1.0f, 1.0f, 1.0f, 0.94f);
				break;

			case "winter":
				// Copos de nieve geométricos de 6 puntas descendiendo con giro calmo
				_weatherParticles.Amount = 42;
				_weatherParticles.Texture = _snowflakeTexture;
				_weatherParticles.ColorRamp = _defaultAlphaRamp;
				_weatherParticles.Position = new Vector2(576f, 20f);
				_weatherParticles.EmissionRectExtents = new Vector2(600f, 160f);
				_weatherParticles.Direction = new Vector2(0.16f, 1.0f);
				_weatherParticles.Spread = 24f;
				_weatherParticles.Gravity = new Vector2(5f, 17f);
				_weatherParticles.InitialVelocityMin = 28f;
				_weatherParticles.InitialVelocityMax = 52f;
				_weatherParticles.AngularVelocityMin = -45f;
				_weatherParticles.AngularVelocityMax = 45f;
				_weatherParticles.ScaleAmountMin = 0.72f;
				_weatherParticles.ScaleAmountMax = 1.32f;
				_weatherParticles.Color = new Color("F2FAFF");
				break;

			case "celestial":
				// Polvo estelar dorado y destellos astrales flotando hacia lo alto
				_weatherParticles.Amount = 40;
				_weatherParticles.Texture = _starburstTexture;
				_weatherParticles.ColorRamp = _celestialGoldRamp;
				_weatherParticles.Position = new Vector2(576f, 340f);
				_weatherParticles.EmissionRectExtents = new Vector2(580f, 265f);
				_weatherParticles.Direction = new Vector2(0f, -1.0f);
				_weatherParticles.Spread = 48f;
				_weatherParticles.Gravity = new Vector2(0f, -7f);
				_weatherParticles.InitialVelocityMin = 12f;
				_weatherParticles.InitialVelocityMax = 30f;
				_weatherParticles.AngularVelocityMin = -65f;
				_weatherParticles.AngularVelocityMax = 65f;
				_weatherParticles.ScaleAmountMin = 0.80f;
				_weatherParticles.ScaleAmountMax = 1.42f;
				_weatherParticles.Color = new Color(1.0f, 0.96f, 0.86f, 0.94f);
				break;

			default:
				// Noche de Cosecha (Modo Infinito): ascuas crepusculares ascendiendo con densidad moderada
				_weatherParticles.Amount = 18;
				_weatherParticles.Texture = _glowMoteTexture;
				_weatherParticles.ColorRamp = _defaultAlphaRamp;
				_weatherParticles.Position = new Vector2(576f, 480f);
				_weatherParticles.EmissionRectExtents = new Vector2(580f, 200f);
				_weatherParticles.Direction = new Vector2(0.12f, -1.0f);
				_weatherParticles.Spread = 35f;
				_weatherParticles.Gravity = new Vector2(3f, -14f);
				_weatherParticles.InitialVelocityMin = 18f;
				_weatherParticles.InitialVelocityMax = 40f;
				_weatherParticles.AngularVelocityMin = 0f;
				_weatherParticles.AngularVelocityMax = 0f;
				_weatherParticles.ScaleAmountMin = 0.68f;
				_weatherParticles.ScaleAmountMax = 1.18f;
				_weatherParticles.Color = new Color("FFAD42") with { A = 0.74f };
				break;
		}

		_weatherParticles.Emitting = true;
	}

	/// <summary>Aplica el bioma correspondiente al nivel actual (con transición suave si cambió de estación).</summary>
	public void ApplyForLevel(GameMode mode, int levelNumber, bool immediate = false)
	{
		BiomeProfile profile = GetProfileForLevel(mode, levelNumber);
		ActiveProfile = profile;
		ActiveMode = mode;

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

		if (_backgroundTexture != null && (biomeChanged || _backgroundTexture.Texture == null || string.IsNullOrEmpty(_lastLoadedBgPath)))
		{
			string primaryFormat = _useMenuCottageBackdrop ? MenuBackgroundPathFormat : LevelBackgroundPathFormat;
			string[] candidates =
			{
				string.Format(primaryFormat, profile.Id),
				string.Format(MenuBackgroundPathFormat, profile.Id),
				string.Format(primaryFormat, "spring"),
			};

			Texture2D resolvedTex = null;
			string resolvedPath = "";
			foreach (string candidate in candidates)
			{
				if (ResourceLoader.Exists(candidate) || System.IO.File.Exists(ProjectSettings.GlobalizePath(candidate)))
				{
					resolvedTex = LoadTextureResilient(candidate);
					if (resolvedTex != null)
					{
						resolvedPath = candidate;
						break;
					}
				}
			}

			_lastLoadedBgPath = resolvedPath;
			_backgroundTexture.Texture = resolvedTex;
			_backgroundTexture.Visible = _backgroundTexture.Texture != null;
			if (_backgroundTexture.Visible)
			{
				_backgroundTexture.Modulate = new Color(1f, 1f, 1f, 0.92f);
			}
		}

		if (biomeChanged)
		{
			ConfigureParticlesForBiome(profile.Id);
		}
		if (profile.Id == "endless_twilight")
			RefreshEndlessStreakAtmosphere(GameManager.EndlessStreak);
		else
			_lastEndlessStreak = -1;

		if (_expressionLabel != null)
		{
			bool isCelestial = profile.Id == "celestial";
			Color eqShadow = (mode == GameMode.Endless || profile.Id == "burrow")
				? new Color(0.04f, 0.09f, 0.14f, 0.72f)
				: isCelestial
					? new Color(0.78f, 0.50f, 0.06f, 0.52f)
					: new Color(profile.CardBorderColor.R, profile.CardBorderColor.G, profile.CardBorderColor.B, 0.25f);

			_expressionLabel.AddThemeColorOverride("font_color", profile.EquationInkColor);
			_expressionLabel.AddThemeColorOverride("font_shadow_color", eqShadow);
			if (isCelestial)
			{
				Color bronzeOutline = new("4A2E04");
				_expressionLabel.AddThemeColorOverride("font_outline_color", bronzeOutline);
				_expressionLabel.AddThemeConstantOverride("outline_size", 5);
				if (_expressionLabel.GetNodeOrNull<Label>("StageBadgeLabel") is Label stageBadge)
				{
					stageBadge.AddThemeColorOverride("font_color", profile.HeaderTextColor);
					stageBadge.AddThemeColorOverride("font_outline_color", bronzeOutline);
					stageBadge.AddThemeConstantOverride("outline_size", 3);
				}
			}
			else
			{
				_expressionLabel.AddThemeConstantOverride("outline_size", 0);
				if (_expressionLabel.GetNodeOrNull<Label>("StageBadgeLabel") is Label stageBadge)
				{
					stageBadge.AddThemeColorOverride("font_color", profile.HeaderTextColor);
					stageBadge.AddThemeConstantOverride("outline_size", 0);
				}
			}

			if (_expressionLabel.GetThemeStylebox("normal") is StyleBoxFlat headerStyle)
			{
				StyleBoxFlat copy = (StyleBoxFlat)headerStyle.Duplicate();
				copy.BgColor = profile.CardBgColor;
				copy.BorderColor = profile.CardBorderColor;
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
		BiomeApplied?.Invoke(profile, mode);
	}

	private void UpdateBgm(string biomeId)
	{
		if (_bgmPlayer != null)
		{
			_bgmPlayer.Stop();
			_bgmPlayer.Stream = null;
		}
		AudioManager.PlayBiomeBgm(biomeId, GameManager.CurrentLevelNumber);
	}
}
