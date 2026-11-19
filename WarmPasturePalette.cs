using Godot;
using System.Collections.Generic;

/// <summary>
/// Paleta cromática, tipografía y generador O(1) de tablas de madera clásicas sin clavos
/// con adaptación cromática por estación.
/// </summary>
public static class WarmPasturePalette
{
	public const string ThemePath = "res://WarmPastureTheme.tres";

	// --- Superficies y Entorno ("Pradera Cálida") ---
	public static readonly Color SageMeadow = new("88A77E");
	public static readonly Color ParchmentCream = new("FAF5E8");
	public static readonly Color ParchmentRecess = new("F3EBDD");
	public static readonly Color IvoryCard = new("FFFDF9");
	public static readonly Color ParchmentBorder = new("EADBC8");
	public static readonly Color ToastedOak = new("C68B59");
	public static readonly Color OakBorder = new("8D5B35");
	public static readonly Color DarkCarvedWood = new("26150A");
	public static readonly Color EspressoText = new("4A3B32");
	public static readonly Color MutedEarthText = new("7A6555");
	public static readonly Color DeepBotanicalInk = new("1E3A1A");
	public static readonly Color SoilGridLine = new("8D5B3524");
	public static readonly Color BoardFrameBorder = new("D9C5AC");

	// --- Jerarquía Unificada de Botones del HUD ---
	public static readonly Color PrimaryBtnBg = new("4E8E30");
	public static readonly Color PrimaryBtnHover = new("5FA63D");
	public static readonly Color PrimaryBtnBorder = new("254B14");
	public static readonly Color PrimaryBtnText = new("FFFDF9");

	public static readonly Color SecondaryBtnBg = new("F5E9D4");
	public static readonly Color SecondaryBtnHover = new("FFF6E6");
	public static readonly Color SecondaryBtnBorder = new("7C502D");
	public static readonly Color SecondaryBtnText = new("3D2718");

	public static readonly Color TertiaryBtnBg = new("EAE0D0");
	public static readonly Color TertiaryBtnHover = new("F6EFE2");
	public static readonly Color TertiaryBtnBorder = new("6E523B");
	public static readonly Color TertiaryBtnText = new("4A3525");

	public static readonly Color DisabledBtnBg = new("DED5C5");
	public static readonly Color DisabledBtnBorder = new("B5A692");
	public static readonly Color DisabledBtnText = new("8C7D6B");

	// --- Mosaicos Algebraicos Armonizados ---
	public static readonly Color PositiveXSquared = new("5B9E7D"); // Salvia botánico (+x²)
	public static readonly Color NegativeXSquared = new("6A385C"); // Mora profunda (-x²)
	public static readonly Color PositiveX = new("EBC142");        // Trigo maduro dorado (+x)
	public static readonly Color NegativeX = new("824670");        // Ciruela de la madriguera (-x)
	public static readonly Color PositiveUnit = new("98CD6A");     // Brote tierno soleado (+1)
	public static readonly Color NegativeUnit = new("C45750");     // Terracota arcilla (-1)

	// --- Polaridad de Bordes Suavizada (Convención del Profesor: [+] y [-]) ---
	public static readonly Color PositiveEdge = new(0.16f, 0.62f, 0.22f, 0.68f);
	public static readonly Color NegativeEdge = new(0.78f, 0.27f, 0.24f, 0.68f);
	public static readonly Color MagneticSeamMatch = new(0.18f, 0.68f, 0.24f, 0.85f);
	public static readonly Color MagneticSeamConflict = new(0.82f, 0.28f, 0.25f, 0.85f);

	public static readonly Color SelectedOutline = new(1.0f, 0.97f, 0.86f, 0.48f);
	public static readonly Color TileOutline = new("4A3B3245");
	public static readonly Color FactorBannerGold = new("5C3314");

	// --- Estados Semánticos por Color (Banner de Notificación) ---
	public static readonly Color NeutralBannerBg = new("FFFDF9");
	public static readonly Color NeutralBannerBorder = new("C69C72");
	public static readonly Color NeutralBannerText = new("3D2718");

	public static readonly Color ErrorBannerBg = new("FDECEC");
	public static readonly Color ErrorBannerBorder = new("D6453D");
	public static readonly Color ErrorBannerText = new("7A1C24");

	public static readonly Color SuccessBannerBg = new("ECF8E5");
	public static readonly Color SuccessBannerBorder = new("28B835");
	public static readonly Color SuccessBannerText = new("1E5E28");

	public static readonly Color LoanBannerBg = new("F5ECF2");
	public static readonly Color LoanBannerBorder = new("804670");
	public static readonly Color LoanBannerText = new("542948");

	// --- Atmósfera Modo Infinito ("Noche de Cosecha Crepuscular") ---
	public static readonly Color TwilightPlum = new("3B233F");
	public static readonly Color TwilightAmber = new("D97736");
	public static readonly Color TwilightCrimson = new("8B2635");

	private static Font _titleFont;
	private static Font _subtitleFont;
	private static Font _equationFont;
	private static Font _uiBoldFont;
	private static Font _menuPlankBoldFont;
	private static readonly Dictionary<string, StyleBoxTexture> PlankCache = new();
	private static readonly Dictionary<string, Texture2D> CropIconCache = new();

	/// <summary>Fuente Serif Display clásica para el título "TILES GARDEN".</summary>
	public static Font GetTitleFont()
	{
		if (_titleFont != null)
			return _titleFont;

		if (ResourceLoader.Exists("res://assets/fonts/title_font.ttf"))
		{
			_titleFont = GD.Load<Font>("res://assets/fonts/title_font.ttf");
			return _titleFont;
		}

		_titleFont = new SystemFont
		{
			FontNames = new string[] { "Palatino Linotype", "Georgia", "Book Antiqua", "Cambria", "Times New Roman" },
			FontWeight = 800,
			Antialiasing = TextServer.FontAntialiasing.Lcd
		};
		return _titleFont;
	}

	/// <summary>Fuente contrastante para el subtítulo "Math Fest Fall 2026 Edition".</summary>
	public static Font GetSubtitleFont()
	{
		if (_subtitleFont != null)
			return _subtitleFont;

		_subtitleFont = new SystemFont
		{
			FontNames = new string[] { "Segoe UI Semibold", "Trebuchet MS", "Candara", "Calibri", "Verdana" },
			FontWeight = 600,
			FontItalic = true,
			Antialiasing = TextServer.FontAntialiasing.Lcd
		};
		return _subtitleFont;
	}

	/// <summary>Fuente redondeada y amigable para la ecuación central y las piezas.</summary>
	public static Font GetEquationFont()
	{
		if (_equationFont != null)
			return _equationFont;

		if (ResourceLoader.Exists("res://assets/fonts/equation_font.ttf"))
		{
			_equationFont = GD.Load<Font>("res://assets/fonts/equation_font.ttf");
			return _equationFont;
		}

		_equationFont = new SystemFont
		{
			FontNames = new string[]
			{
				"Arial Rounded MT Bold",
				"Nunito",
				"Quicksand",
				"Fredoka",
				"Trebuchet MS",
				"Verdana"
			},
			FontWeight = 700,
			Antialiasing = TextServer.FontAntialiasing.Lcd
		};
		return _equationFont;
	}

	/// <summary>Fuente redondeada con cuerpo para los botones y encabezados de la UI.</summary>
	public static Font GetUiBoldFont()
	{
		if (_uiBoldFont != null)
			return _uiBoldFont;

		if (ResourceLoader.Exists("res://assets/fonts/ui_bold.ttf"))
		{
			_uiBoldFont = GD.Load<Font>("res://assets/fonts/ui_bold.ttf");
			return _uiBoldFont;
		}

		_uiBoldFont = new SystemFont
		{
			FontNames = new string[]
			{
				"Arial Rounded MT Bold",
				"Nunito",
				"Quicksand",
				"Trebuchet MS",
				"Segoe UI",
				"Verdana"
			},
			FontWeight = 800,
			Antialiasing = TextServer.FontAntialiasing.Lcd
		};
		return _uiBoldFont;
	}

	/// <summary>Versión en negrita marcada de la fuente UI para las tablas de madera del menú principal.</summary>
	public static Font GetMenuPlankBoldFont()
	{
		if (_menuPlankBoldFont != null)
			return _menuPlankBoldFont;

		_menuPlankBoldFont = new FontVariation
		{
			BaseFont = GetUiBoldFont(),
			VariationEmbolden = 0.95f,
			SpacingGlyph = 1
		};
		return _menuPlankBoldFont;
	}

	private static float RoundedBoxSdf(Vector2 p, Vector2 halfSize, float radius)
	{
		Vector2 q = new Vector2(Mathf.Abs(p.X), Mathf.Abs(p.Y)) - (halfSize - new Vector2(radius, radius));
		return new Vector2(Mathf.Max(q.X, 0f), Mathf.Max(q.Y, 0f)).Length() + Mathf.Min(Mathf.Max(q.X, q.Y), 0f) - radius;
	}

	/// <summary>
	/// Genera en O(1) la tabla de madera clásica de 3 listones con vetas y bisel 3D,
	/// aplicando un border-radius moderado (9.5px) en las 4 esquinas para que no sea tan cuadrada
	/// ni llegue a parecer un óvalo.
	/// </summary>
	public static StyleBoxTexture CreateWoodPlankStyleBox(
		string cacheKey,
		Color baseWood,
		Color grainDark,
		Color grainLight,
		Color topBevel,
		Color bottomBevel,
		Color outlineCol,
		bool isPressed = false)
	{
		if (PlankCache.TryGetValue(cacheKey, out StyleBoxTexture cached) && cached != null)
			return cached;

		const int w = 220;
		const int h = 42;
		const float cornerRadius = 9.5f;

		Image img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
		Vector2 center = new Vector2(w * 0.5f, h * 0.5f);
		Vector2 halfSize = new Vector2(w * 0.5f - 1.0f, h * 0.5f - 1.0f);

		int topShift = isPressed ? 2 : 0;
		int bottomDepth = isPressed ? 3 : 6;

		for (int y = 0; y < h; y++)
		{
			for (int x = 0; x < w; x++)
			{
				Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
				float sdf = RoundedBoxSdf(p, halfSize, cornerRadius);

				// Exterior transparente con anti-aliasing suave en la curva de la esquina
				if (sdf > 0.5f)
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
					continue;
				}

				float edgeAlpha = Mathf.Clamp(0.5f - sdf, 0f, 1f);

				// Contorno exterior oscuro de corteza (2px siguiendo el radio redondeado)
				if (sdf > -2.0f)
				{
					img.SetPixel(x, y, new Color(outlineCol.R, outlineCol.G, outlineCol.B, edgeAlpha));
					continue;
				}

				// Bisel inferior 3D grueso de madera tallada
				if (y >= h - 2 - bottomDepth)
				{
					bool notch = ((x + 19) % 53 == 0 || (x + 7) % 71 == 0) && y >= h - 4;
					Color bevCol = notch ? outlineCol : bottomBevel;
					img.SetPixel(x, y, new Color(bevCol.R, bevCol.G, bevCol.B, edgeAlpha));
					continue;
				}

				// Bisel superior iluminado
				if (y <= 3 + topShift || sdf > -3.6f && y < h * 0.45f)
				{
					img.SetPixel(x, y, new Color(topBevel.R, topBevel.G, topBevel.B, edgeAlpha));
					continue;
				}

				// Bisel lateral izquierdo/derecho siguiendo la curvatura
				if (x <= 4)
				{
					Color leftCol = topBevel.Darkened(0.10f);
					img.SetPixel(x, y, new Color(leftCol.R, leftCol.G, leftCol.B, edgeAlpha));
					continue;
				}
				if (x >= w - 5)
				{
					Color rightCol = bottomBevel.Lightened(0.08f);
					img.SetPixel(x, y, new Color(rightCol.R, rightCol.G, rightCol.B, edgeAlpha));
					continue;
				}

				// Vetas horizontales de tabla de madera (3 listones internos sin clavos)
				int plankBand = (y - 4) / 11;
				float wave = Mathf.Sin(x * 0.09f + plankBand * 2.1f) * 1.6f;
				int fiberRow = (int)Mathf.PosMod(y + wave, 5.0f);

				Color pixelCol = baseWood;
				if (y == 15 || y == 26)
				{
					// Costura fina entre listones de la tabla
					pixelCol = grainDark.Darkened(0.12f);
				}
				else if (fiberRow == 0)
				{
					pixelCol = grainLight;
				}
				else if (fiberRow == 3)
				{
					pixelCol = grainDark;
				}

				float warmth = 0.03f * Mathf.Sin(x * 0.04f + y * 0.15f);
				pixelCol = warmth >= 0 ? pixelCol.Lightened(warmth) : pixelCol.Darkened(-warmth);

				img.SetPixel(x, y, new Color(pixelCol.R, pixelCol.G, pixelCol.B, edgeAlpha));
			}
		}

		ImageTexture tex = ImageTexture.CreateFromImage(img);
		StyleBoxTexture style = new StyleBoxTexture
		{
			Texture = tex,
			TextureMarginLeft = 18,
			TextureMarginRight = 18,
			TextureMarginTop = 10,
			TextureMarginBottom = 11,
			ContentMarginLeft = 18,
			ContentMarginRight = 18,
			ContentMarginTop = isPressed ? 9 : 7,
			ContentMarginBottom = isPressed ? 7 : 9
		};

		PlankCache[cacheKey] = style;
		return style;
	}

	/// <summary>
	/// Resuelve la paleta de madera correspondiente a la estación activa del fondo
	/// para que todas las tablas se adapten cromáticamente al paisaje.
	/// </summary>
	private static (Color BaseWood, Color GrainDark, Color GrainLight, Color TopBevel, Color BottomBevel, Color Outline) GetSeasonalWoodColors(string biomeId)
	{
		return biomeId switch
		{
			// 1. Primavera Florida: Roble miel cálido con brisa primaveral
			"spring" => (
				new Color("C87E3D"),
				new Color("B06729"),
				new Color("DA9250"),
				new Color("F2B574"),
				new Color("784217"),
				new Color("2A1407")),

			// 2. Verano Dorado: Madera ámbar trigo bañada por el sol estival
			"summer" => (
				new Color("D48836"),
				new Color("BA6F22"),
				new Color("E69E4B"),
				new Color("FAC478"),
				new Color("824813"),
				new Color("2B1505")),

			// 3. Otoño Brumoso: Cedro cobrizo / canela otoñal
			"autumn" => (
				new Color("C46C38"),
				new Color("A85424"),
				new Color("D6814D"),
				new Color("EDA674"),
				new Color("733414"),
				new Color("291105")),

			// 4. Madriguera del Bosque: Nogal crepuscular con sutil matiz ciruela/bosque
			"burrow" => (
				new Color("A66A56"),
				new Color("8C5340"),
				new Color("B87E6A"),
				new Color("D4A290"),
				new Color("5E3427"),
				new Color("24110B")),

			// 5. Helada Invernal: Roble escarchado / pino templado invernal
			"winter" => (
				new Color("A47B64"),
				new Color("8A634E"),
				new Color("B89079"),
				new Color("D4B5A1"),
				new Color("5C3F2F"),
				new Color("21150E")),

			// 6. Festival de la Cosecha: Caoba dorada festiva
			"festival" => (
				new Color("CE7432"),
				new Color("B35C1E"),
				new Color("E08A48"),
				new Color("F5B376"),
				new Color("7D3910"),
				new Color("2B1204")),

			_ => (
				new Color("C87D3B"),
				new Color("B06728"),
				new Color("DA914D"),
				new Color("F2B471"),
				new Color("784116"),
				new Color("2A1407"))
		};
	}

	/// <summary>
	/// Aplica el diseño de tabla de madera clásica (sin clavos y del mismo color para todos los botones),
	/// adaptando el tono de la madera a la estación indicada por <paramref name="biomeId"/>.
	/// </summary>
	public static void ApplySeasonalWoodPlankButtonTheme(Button button, string biomeId = "spring", int fontSize = 15, bool playDefaultClick = true)
	{
		string key = string.IsNullOrEmpty(biomeId) ? "spring" : biomeId;
		var (baseWood, grainDark, grainLight, topBevel, bottomBevel, outline) = GetSeasonalWoodColors(key);
		ApplyCustomWoodPlankButtonTheme(
			button,
			$"plank_r9_{key}",
			baseWood,
			grainDark,
			grainLight,
			topBevel,
			bottomBevel,
			outline,
			fontSize,
			playDefaultClick);
	}

	/// <summary>
	/// Aplica el diseño de tablón de madera verde cosecha para botones de acción principal en el mapa o trueque.
	/// </summary>
	public static void ApplyHarvestGreenWoodPlankButtonTheme(Button button, int fontSize = 16, bool playDefaultClick = true)
	{
		ApplyCustomWoodPlankButtonTheme(
			button,
			"plank_r9_harvest_green",
			baseWood: new Color("4B8B34"),
			grainDark: new Color("3B7227"),
			grainLight: new Color("61A548"),
			topBevel: new Color("82C468"),
			bottomBevel: new Color("2B541B"),
			outline: new Color("19310E"),
			fontSize,
			playDefaultClick);
	}

	/// <summary>
	/// Aplica el diseño de tablón de madera ciruela/nogal de Barnaby para acciones de saldo negativo (-x).
	/// </summary>
	public static void ApplyBarnabyWoodPlankButtonTheme(Button button, int fontSize = 14, bool playDefaultClick = false)
	{
		ApplyCustomWoodPlankButtonTheme(
			button,
			"plank_r9_barnaby",
			baseWood: new Color("7A4468"),
			grainDark: new Color("613252"),
			grainLight: new Color("91587E"),
			topBevel: new Color("B37B9F"),
			bottomBevel: new Color("47213B"),
			outline: new Color("240E1D"),
			fontSize,
			playDefaultClick);
	}

	/// <summary>
	/// Aplica el diseño de tablón de madera clara tostada (abedul/fresno) para utilidades o devolución.
	/// </summary>
	public static void ApplyWeatheredWoodPlankButtonTheme(Button button, int fontSize = 14, bool playDefaultClick = false)
	{
		ApplyCustomWoodPlankButtonTheme(
			button,
			"plank_r9_weathered",
			baseWood: new Color("A67E58"),
			grainDark: new Color("8C6643"),
			grainLight: new Color("BC946E"),
			topBevel: new Color("D8B491"),
			bottomBevel: new Color("5E4128"),
			outline: new Color("28190D"),
			fontSize,
			playDefaultClick);
	}

	private static void ApplyCustomWoodPlankButtonTheme(
		Button button,
		string cachePrefix,
		Color baseWood,
		Color grainDark,
		Color grainLight,
		Color topBevel,
		Color bottomBevel,
		Color outline,
		int fontSize,
		bool playDefaultClick = true)
	{
		if (button == null)
			return;

		StyleBoxTexture normal = CreateWoodPlankStyleBox(
			$"{cachePrefix}_normal",
			baseWood: baseWood,
			grainDark: grainDark,
			grainLight: grainLight,
			topBevel: topBevel,
			bottomBevel: bottomBevel,
			outlineCol: outline,
			isPressed: false);

		StyleBoxTexture hover = CreateWoodPlankStyleBox(
			$"{cachePrefix}_hover",
			baseWood: baseWood.Lightened(0.08f),
			grainDark: grainDark.Lightened(0.07f),
			grainLight: grainLight.Lightened(0.08f),
			topBevel: topBevel.Lightened(0.10f),
			bottomBevel: bottomBevel.Lightened(0.06f),
			outlineCol: outline,
			isPressed: false);

		StyleBoxTexture pressed = CreateWoodPlankStyleBox(
			$"{cachePrefix}_pressed",
			baseWood: baseWood.Darkened(0.09f),
			grainDark: grainDark.Darkened(0.09f),
			grainLight: grainLight.Darkened(0.08f),
			topBevel: topBevel.Darkened(0.10f),
			bottomBevel: bottomBevel.Darkened(0.10f),
			outlineCol: outline,
			isPressed: true);

		StyleBoxTexture disabled = CreateWoodPlankStyleBox(
			$"{cachePrefix}_disabled",
			baseWood: new Color("B8AA96"),
			grainDark: new Color("A39581"),
			grainLight: new Color("C7B9A5"),
			topBevel: new Color("D6C9B8"),
			bottomBevel: new Color("7D705F"),
			outlineCol: new Color("4A3F33"),
			isPressed: true);

		button.AddThemeStyleboxOverride("normal", normal);
		button.AddThemeStyleboxOverride("hover", hover);
		button.AddThemeStyleboxOverride("pressed", pressed);
		button.AddThemeStyleboxOverride("focus", hover);
		button.AddThemeStyleboxOverride("disabled", disabled);

		Color titleTextColor = new(1.0f, 0.96f, 0.84f, 1.0f);
		Color titleOutlineColor = new(0.22f, 0.12f, 0.06f, 1.0f);

		button.AddThemeFontOverride("font", GetMenuPlankBoldFont());
		button.AddThemeFontSizeOverride("font_size", fontSize);
		button.AddThemeColorOverride("font_color", titleTextColor);
		button.AddThemeColorOverride("font_focus_color", titleTextColor);
		button.AddThemeColorOverride("font_hover_color", titleTextColor.Lightened(0.15f));
		button.AddThemeColorOverride("font_pressed_color", titleTextColor.Darkened(0.06f));
		button.AddThemeColorOverride("font_hover_pressed_color", titleTextColor.Darkened(0.06f));
		button.AddThemeColorOverride("font_disabled_color", new Color(0.88f, 0.84f, 0.76f, 0.72f));
		button.AddThemeColorOverride("font_outline_color", titleOutlineColor);
		button.AddThemeConstantOverride("outline_size", 5);

		button.AddThemeColorOverride("icon_normal_color", Colors.White);
		button.AddThemeColorOverride("icon_hover_color", new Color(1.08f, 1.08f, 1.08f, 1f));
		button.AddThemeColorOverride("icon_pressed_color", new Color(0.92f, 0.92f, 0.92f, 1f));
		button.AddThemeColorOverride("icon_disabled_color", new Color(1f, 1f, 1f, 0.45f));

		AttachButtonJuice(button, 1.035f, overrideFont: false, playDefaultClick: playDefaultClick);
	}

	/// <summary>Sobrecarga retrocompatible que delega en la tabla estacional unificada.</summary>
	public static void ApplyWoodPlankButtonTheme(Button button, bool isHeroHarvest = false, int fontSize = 15, bool playDefaultClick = true) =>
		ApplySeasonalWoodPlankButtonTheme(button, BiomeController.ActiveProfile.Id, fontSize, playDefaultClick);

	/// <summary>Agrega micro-animaciones de escala y respuesta táctil y sonora a cualquier botón.</summary>
	public static void AttachButtonJuice(Button button, float hoverScale = 1.03f, bool overrideFont = true, bool playDefaultClick = true)
	{
		if (button == null)
			return;

		button.SetMeta("play_default_click", playDefaultClick);

		if (overrideFont)
			button.AddThemeFontOverride("font", GetUiBoldFont());

		if (button.HasMeta("juice_attached"))
			return;

		button.SetMeta("juice_attached", true);

		Callable.From(() =>
		{
			if (GodotObject.IsInstanceValid(button))
				button.PivotOffset = button.Size * 0.5f;
		}).CallDeferred();

		button.Resized += () =>
		{
			if (GodotObject.IsInstanceValid(button))
				button.PivotOffset = button.Size * 0.5f;
		};

		button.MouseEntered += () =>
		{
			if (button.Disabled)
				return;
			AudioManager.PlaySfx("sfx_ui_hover", 0.02f, -4f);
			button.PivotOffset = button.Size * 0.5f;
			Tween t = button.CreateTween();
			t.TweenProperty(button, "scale", new Vector2(hoverScale, hoverScale), 0.11f)
				.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		};

		button.MouseExited += () =>
		{
			button.PivotOffset = button.Size * 0.5f;
			Tween t = button.CreateTween();
			t.TweenProperty(button, "scale", Vector2.One, 0.13f)
				.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		};

		button.ButtonDown += () =>
		{
			if (button.Disabled)
				return;
			if (button.GetMeta("play_default_click", true).AsBool())
				AudioManager.PlayRandomVariant("sfx_ui_click", 4, 0.008f);
			button.PivotOffset = button.Size * 0.5f;
			Tween t = button.CreateTween();
			t.TweenProperty(button, "scale", new Vector2(0.97f, 0.97f), 0.05f);
		};

		button.ButtonUp += () =>
		{
			if (button.Disabled)
				return;
			button.PivotOffset = button.Size * 0.5f;
			Tween t = button.CreateTween();
			t.TweenProperty(button, "scale", new Vector2(hoverScale, hoverScale), 0.09f);
		};
	}

	private static Image LoadSvgOrFallbackImage(string svgResPath, string fallbackPngResPath, int targetSizePx)
	{
		Image raw = null;
		string svgGlobal = ProjectSettings.GlobalizePath(svgResPath);
		if (FileAccess.FileExists(svgResPath) || System.IO.File.Exists(svgGlobal))
		{
			string svgText = FileAccess.FileExists(svgResPath)
				? FileAccess.GetFileAsString(svgResPath)
				: System.IO.File.ReadAllText(svgGlobal);

			if (!string.IsNullOrEmpty(svgText))
			{
				Image parsed = new Image();
				if (parsed.LoadSvgFromString(svgText, 2.0f) == Error.Ok && parsed.GetWidth() > 0 && parsed.GetHeight() > 0)
					raw = parsed;
			}
		}

		if (raw == null && !string.IsNullOrEmpty(fallbackPngResPath))
		{
			if (BiomeController.LoadTextureResilient(fallbackPngResPath) is Texture2D fallbackTex)
				raw = fallbackTex.GetImage();
		}

		if (raw == null || raw.GetWidth() <= 0 || raw.GetHeight() <= 0)
			return null;

		if (raw.GetFormat() != Image.Format.Rgba8)
			raw.Convert(Image.Format.Rgba8);

		int srcW = raw.GetWidth();
		int srcH = raw.GetHeight();
		float scale = (float)targetSizePx / Mathf.Max(srcW, srcH);
		int dstW = Mathf.Max(1, Mathf.RoundToInt(srcW * scale));
		int dstH = Mathf.Max(1, Mathf.RoundToInt(srcH * scale));
		raw.Resize(dstW, dstH, Image.Interpolation.Lanczos);

		Image square = Image.CreateEmpty(targetSizePx, targetSizePx, false, Image.Format.Rgba8);
		int offX = (targetSizePx - dstW) / 2;
		int offY = (targetSizePx - dstH) / 2;
		square.BlitRect(raw, new Rect2I(0, 0, dstW, dstH), new Vector2I(offX, offY));
		return square;
	}

	/// <summary>
	/// Devuelve un icono nítido y cacheado en O(1) a partir de los cultivos SVG oficiales
	/// (<c>carrot.svg</c> o <c>cassava.svg</c>) para botones del Puesto de Trueque.
	/// </summary>
	public static Texture2D GetCropIconTexture(string cropName, int sizePx = 22)
	{
		string key = $"{cropName}_{sizePx}";
		if (CropIconCache.TryGetValue(key, out Texture2D cached) && cached != null)
			return cached;

		(string svgPath, string fallbackPath) = cropName switch
		{
			"carrot" => ("res://assets/tiles/carrot.svg", "res://assets/tiles/tile_pos_x_v.png"),
			"cassava" => ("res://assets/tiles/cassava.svg", "res://assets/tiles/tile_neg_x_v.png"),
			_ => ("res://assets/tiles/carrot.svg", "res://assets/tiles/tile_pos_x_v.png")
		};

		Image img = LoadSvgOrFallbackImage(svgPath, fallbackPath, sizePx);
		if (img == null)
			return null;

		ImageTexture tex = ImageTexture.CreateFromImage(img);
		CropIconCache[key] = tex;
		return tex;
	}

	/// <summary>
	/// Devuelve un icono compuesto horizontal combinando zanahoria (+x) y yuca (-x)
	/// para el botón protagonista "Par Nulo (+x / -x)".
	/// </summary>
	public static Texture2D GetNullPairIconTexture(int sizePx = 20)
	{
		string key = $"null_pair_{sizePx}";
		if (CropIconCache.TryGetValue(key, out Texture2D cached) && cached != null)
			return cached;

		Image carrot = LoadSvgOrFallbackImage("res://assets/tiles/carrot.svg", "res://assets/tiles/tile_pos_x_v.png", sizePx);
		Image cassava = LoadSvgOrFallbackImage("res://assets/tiles/cassava.svg", "res://assets/tiles/tile_neg_x_v.png", sizePx);
		if (carrot == null && cassava == null)
			return null;

		int width = sizePx * 2 + 4;
		Image combined = Image.CreateEmpty(width, sizePx, false, Image.Format.Rgba8);
		if (carrot != null)
			combined.BlitRect(carrot, new Rect2I(0, 0, sizePx, sizePx), new Vector2I(0, 0));
		if (cassava != null)
			combined.BlitRect(cassava, new Rect2I(0, 0, sizePx, sizePx), new Vector2I(sizePx + 4, 0));

		ImageTexture tex = ImageTexture.CreateFromImage(combined);
		CropIconCache[key] = tex;
		return tex;
	}

	public static Color GetTileFillColor(AlgebraTile tile) => tile.Type switch
	{
		AlgebraTileType.XSquared => PositiveXSquared,
		AlgebraTileType.NegativeXSquared => NegativeXSquared,
		AlgebraTileType.X => PositiveX,
		AlgebraTileType.NegativeX => NegativeX,
		AlgebraTileType.Unit => tile.AreaSign < 0 ? NegativeUnit : PositiveUnit,
		_ => IvoryCard
	};

	public static Color GetTileTextColor(AlgebraTile tile) => tile.Type switch
	{
		AlgebraTileType.X => EspressoText,
		AlgebraTileType.Unit when tile.AreaSign >= 0 => EspressoText,
		_ => IvoryCard
	};

	public static string GetTileLabel(AlgebraTile tile) => tile.Type switch
	{
		AlgebraTileType.XSquared => "+x²",
		AlgebraTileType.NegativeXSquared => "-x²",
		AlgebraTileType.X => "+x",
		AlgebraTileType.NegativeX => "-x",
		AlgebraTileType.Unit => tile.AreaSign < 0 ? "-1" : "+1",
		_ => "?"
	};

	public static EdgeSign GetEffectiveEdgeSign(AlgebraTile tile, string edge)
	{
		if (tile.Type == AlgebraTileType.Unit)
		{
			return edge switch
			{
				"Top" => tile.Top,
				"Bottom" => tile.Bottom,
				"Left" => tile.Left,
				"Right" => tile.Right,
				_ => EdgeSign.Positive
			};
		}

		return tile.Type switch
		{
			AlgebraTileType.NegativeX => EdgeSign.Negative,
			AlgebraTileType.NegativeXSquared => EdgeSign.Negative,
			_ => EdgeSign.Positive
		};
	}

	public static Color GetEdgeColor(EdgeSign sign) =>
		sign == EdgeSign.Positive ? PositiveEdge : NegativeEdge;

	/// <summary>
	/// Obtiene en O(1) la textura ilustrada del cultivo correspondiente a la pieza y su orientación:
	/// Kiwi (Positivos): +x² = Sandías, +x = Zanahorias, +1 = Tomates.
	/// Barnaby (Negativos): -x² = Calabaza Nocturna, -x = Remolachas, -1 = Rábano Morado.
	/// </summary>
	public static Texture2D GetTileCropTexture(AlgebraTile tile)
	{
		if (tile == null)
			return null;

		bool isVertical = tile.Size.Y > tile.Size.X;

		string path = tile.Type switch
		{
			AlgebraTileType.XSquared => "res://assets/tiles/tile_pos_x2.png",
			AlgebraTileType.NegativeXSquared => "res://assets/tiles/tile_neg_x2.png",
			AlgebraTileType.X => isVertical
				? "res://assets/tiles/tile_pos_x_v.png"
				: "res://assets/tiles/tile_pos_x_h.png",
			AlgebraTileType.NegativeX => isVertical
				? "res://assets/tiles/tile_neg_x_v.png"
				: "res://assets/tiles/tile_neg_x_h.png",
			AlgebraTileType.Unit => tile.AreaSign < 0
				? "res://assets/tiles/tile_neg_unit.png"
				: "res://assets/tiles/tile_pos_unit.png",
			_ => null
		};

		return BiomeController.LoadTextureResilient(path);
	}
}
