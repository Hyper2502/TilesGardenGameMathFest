using Godot;
using System;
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
	public static readonly Color NegativeEdgePastelBlue = new(0.38f, 0.70f, 0.91f, 0.72f);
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
	private static readonly Dictionary<int, Texture2D> MapMedallionCache = new();
	private static readonly Dictionary<int, Texture2D> MapStarBadgeCache = new();
	private static readonly Dictionary<int, Texture2D> MapCheckBadgeCache = new();
	private static readonly Dictionary<int, Texture2D> MapRoadStoneCache = new();
	private static readonly Dictionary<int, Texture2D> MapRoadAccentCache = new();
	private static Texture2D _mapBotanicalLockTex;
	private static Texture2D _mapPinUnlockedTex;
	private static Texture2D _mapPinLockedTex;
	private static Texture2D _professorEmblemTex;
	private static readonly Dictionary<string, StyleBoxTexture> ProfessorPlaqueCache = new();
	private static StyleBoxFlat _professorModalCardStyle;
	private static readonly string[] TileFileNames =
	{
		"tile_pos_x2.png",
		"tile_neg_x2.png",
		"tile_pos_x_h.png",
		"tile_pos_x_v.png",
		"tile_neg_x_h.png",
		"tile_neg_x_v.png",
		"tile_pos_unit.png",
		"tile_neg_unit.png"
	};
	private static readonly Dictionary<string, Texture2D[]> BiomeTileTextureCache = new();
	private static string _cachedTileBiomeKey;
	private static Texture2D[] _cachedTileBiomeArray;

	/// <summary>Fuente Serif Display clásica para el título "TILES GARDEN".</summary>
	public static Font GetTitleFont()
	{
		if (_titleFont != null)
			return _titleFont;

		_titleFont = new SystemFont
		{
			FontNames = new string[] { "Palatino Linotype", "Georgia", "Book Antiqua", "Cambria", "Times New Roman" },
			FontWeight = 800,
			Antialiasing = TextServer.FontAntialiasing.Lcd
		};
		return _titleFont;
	}

	/// <summary>Fuente contrastante y recta de molde redondeado (Nunito SemiBold) para el subtítulo "Math Fest Fall 2026 Edition".</summary>
	public static Font GetSubtitleFont()
	{
		if (_subtitleFont != null)
			return _subtitleFont;

		Font loadedFont = LoadFontAsset("res://assets/fonts/Nunito-Variable.ttf");

		if (loadedFont != null)
		{
			var variation = new FontVariation
			{
				BaseFont = loadedFont,
				SpacingGlyph = 1
			};

			if (TextServerManager.GetPrimaryInterface() is TextServer ts)
			{
				long wghtTag = ts.NameToTag("wght");
				variation.VariationOpentype = new Godot.Collections.Dictionary { { wghtTag, 650 } };
			}

			_subtitleFont = variation;
			return _subtitleFont;
		}

		_subtitleFont = new SystemFont
		{
			FontNames = new string[] { "Nunito", "Arial Rounded MT Bold", "Century Gothic", "Trebuchet MS", "Segoe UI" },
			FontWeight = 600,
			FontItalic = false,
			Antialiasing = TextServer.FontAntialiasing.Lcd
		};
		return _subtitleFont;
	}

	private static Font LoadFontAsset(string resPath)
	{
		if (ResourceLoader.Exists(resPath))
		{
			if (GD.Load<Font>(resPath) is Font resFont)
				return resFont;
		}

		string globalPath = ProjectSettings.GlobalizePath(resPath);
		if (System.IO.File.Exists(globalPath))
		{
			byte[] bytes = System.IO.File.ReadAllBytes(globalPath);
			if (bytes.Length > 0)
			{
				var ff = new FontFile { Data = bytes };
				return ff;
			}
		}

		return null;
	}

	/// <summary>Fuente redondeada y amigable para la ecuación central y las piezas.</summary>
	public static Font GetEquationFont()
	{
		if (_equationFont != null)
			return _equationFont;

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
	/// Genera en O(1) una tabla de madera vectorial estilizada (cel-shaded)
	/// con suavizado 2x2 y sombreado orgánico direccional inspirado en los pinos
	/// y arbustos del fondo, manteniendo limpia la franja central del texto.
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

		const int w = 252;
		const int h = 46;
		const float cornerRadius = 12.0f;

		Image img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
		Vector2 center = new Vector2(w * 0.5f, h * 0.5f);
		Vector2 halfSize = new Vector2(w * 0.5f - 1.0f, h * 0.5f - 1.0f);

		int topShift = isPressed ? 2 : 0;
		int bottomDepth = isPressed ? 3 : 6;

		for (int y = 0; y < h; y++)
		{
			float vNorm = y / (float)(h - 1);
			for (int x = 0; x < w; x++)
			{
				float uNorm = x / (float)(w - 1);

				// 2x2 SSAA sobre cobertura exterior y borde nítido de esquina redondeada
				float covSum = 0f;
				float outSum = 0f;
				float sdfSum = 0f;
				for (int sy = 0; sy < 2; sy++)
				{
					float py = y + 0.25f + sy * 0.5f;
					for (int sx = 0; sx < 2; sx++)
					{
						float px = x + 0.25f + sx * 0.5f;
						float s = RoundedBoxSdf(new Vector2(px, py) - center, halfSize, cornerRadius);
						sdfSum += s;
						if (s <= 0f)
						{
							covSum += 1f;
							if (s > -2.0f)
								outSum += 1f;
						}
					}
				}

				if (covSum <= 0.001f)
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
					continue;
				}

				float edgeAlpha = covSum * 0.25f;
				float outFrac = outSum / covSum;
				float sdf = sdfSum * 0.25f;

				// Sombreado base orgánico direccional (luz arriba-izquierda -> sombra abajo-derecha)
				float diag = 0.22f * uNorm + 0.78f * vNorm;
				Color bodyCol;
				if (y >= h - 2 - bottomDepth)
				{
					bodyCol = bottomBevel;
				}
				else if (y <= 4 + topShift || (sdf > -4.0f && diag < 0.45f))
				{
					float topGlow = Mathf.Clamp(1.0f - diag * 0.55f, 0.55f, 1.0f);
					bodyCol = baseWood.Lerp(topBevel, topGlow);
				}
				else if (x <= 4)
				{
					bodyCol = baseWood.Lerp(topBevel, 0.42f);
				}
				else if (x >= w - 5)
				{
					bodyCol = baseWood.Lerp(bottomBevel, 0.36f);
				}
				else
				{
					// Degradado orgánico estilo pino/arbusto manteniendo calma en la banda central de texto
					float lightMix = Mathf.Clamp((0.38f - diag) / 0.38f, 0f, 1f) * 0.30f;
					bodyCol = baseWood.Lerp(grainLight, lightMix);

					float aoPocket = Mathf.Clamp((vNorm - 0.60f) / 0.40f, 0f, 1f);
					bodyCol = bodyCol.Lerp(grainDark, aoPocket * 0.36f);

					// Suave reflejo especular superior-izquierdo en el bisel interior
					float innerDist = -sdf - 2.0f;
					if (innerDist >= 0f && innerDist < 4.5f && diag < 0.46f)
					{
						float rim = (1.0f - innerDist / 4.5f) * (1.0f - diag / 0.46f);
						bodyCol = bodyCol.Lerp(topBevel, rim * 0.26f);
					}

					// Dos vetas longitudinales sutiles sin saturar el texto central
					float ribbonA = Mathf.Abs((y - 14.5f) - Mathf.Sin(x * 0.032f + 0.4f) * 2.2f);
					float ribbonB = Mathf.Abs((y - 30.5f) - Mathf.Sin(x * 0.026f + 2.1f) * 1.8f);
					if (ribbonA < 1.35f)
					{
						float k = (1.35f - ribbonA) / 1.35f;
						bodyCol = bodyCol.Lerp(grainDark, 0.11f * k);
					}
					else if (ribbonB < 1.35f)
					{
						float k = (1.35f - ribbonB) / 1.35f;
						bodyCol = bodyCol.Lerp(grainLight, 0.13f * k);
					}
				}

				Color finalCol = outFrac > 0.001f ? bodyCol.Lerp(outlineCol, outFrac) : bodyCol;
				img.SetPixel(x, y, new Color(finalCol.R, finalCol.G, finalCol.B, edgeAlpha));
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
	/// en tonos vectoriales suaves y satinados para integrarse con las ilustraciones.
	/// </summary>
	private static (Color BaseWood, Color GrainDark, Color GrainLight, Color TopBevel, Color BottomBevel, Color Outline) GetSeasonalWoodColors(string biomeId)
	{
		return biomeId switch
		{
			// 1. Pradera Primaveral: Madera salvia-musgo botánica en armonía con pinos y colinas
			"spring" => (
				new Color("5F8A5B"),
				new Color("416640"),
				new Color("7CA675"),
				new Color("B8DBA4"),
				new Color("2F4F32"),
				new Color("192E1C")),

			// 2. Jardín de Sakura: Palisandro rosado cerezo con bisel de pétalo en flor
			"sakura" => (
				new Color("9E4E68"),
				new Color("78344B"),
				new Color("BA6883"),
				new Color("F5B8CE"),
				new Color("521F32"),
				new Color("290B17")),

			// 3. Cañón del Ámbar: Cedro cobrizo en armonía con arces otoñales
			"autumn" => (
				new Color("B8633C"),
				new Color("8C4426"),
				new Color("D17D54"),
				new Color("F0AC86"),
				new Color("6B2D17"),
				new Color("33130A")),

			// 4. Gruta Bioluminiscente: Madera mineral aguamarina profunda con filo cian luminoso
			"burrow" => (
				new Color("2B616B"),
				new Color("1C454D"),
				new Color("3F7D87"),
				new Color("7EE0D8"),
				new Color("112E36"),
				new Color("091B21")),

			// 5. Glaciar Invernal: Pino escarchado frío y azulado
			"winter" => (
				new Color("68899E"),
				new Color("4A6A80"),
				new Color("83A5BA"),
				new Color("C7E2F2"),
				new Color("345066"),
				new Color("172B3B")),

			// 6. Santuario Celestial: Bronce laureado olímpico con destello de oro celestial
			"celestial" => (
				new Color("9E7222"),
				new Color("785212"),
				new Color("BA8D36"),
				new Color("FFE28A"),
				new Color("4F3407"),
				new Color("241603")),

			// 7. Modo Infinito Arcade ("Crepúsculo Índigo"): Índigo real nocturno con destello amatista
			"endless_twilight" => (
				new Color("382A66"),
				new Color("271C4D"),
				new Color("4D3C85"),
				new Color("9A84DB"),
				new Color("1B1238"),
				new Color("0E081F")),

			_ => (
				new Color("5F8A5B"),
				new Color("416640"),
				new Color("7CA675"),
				new Color("B8DBA4"),
				new Color("2F4F32"),
				new Color("192E1C"))
		};
	}

	/// <summary>
	/// Aplica el diseño de tabla de madera clásica (sin clavos y del mismo color para todos los botones),
	/// adaptando el tono de la madera a la estación indicada por <paramref name="biomeId"/>.
	/// </summary>
	public static void ApplySeasonalWoodPlankButtonTheme(
		Button button,
		string biomeId = "spring",
		int fontSize = 15,
		bool playDefaultClick = true,
		bool animateScale = true)
	{
		string key = string.IsNullOrEmpty(biomeId) ? "spring" : biomeId;
		var (baseWood, grainDark, grainLight, topBevel, bottomBevel, outline) = GetSeasonalWoodColors(key);
		ApplyCustomWoodPlankButtonTheme(
			button,
			$"plank_r10_{key}",
			baseWood,
			grainDark,
			grainLight,
			topBevel,
			bottomBevel,
			outline,
			fontSize,
			playDefaultClick,
			animateScale);
	}

	private static (Color BaseWood, Color GrainDark, Color GrainLight, Color TopBevel, Color BottomBevel, Color Outline) GetMainMenuSubtleWoodColors(string biomeId)
	{
		return biomeId switch
		{
			"spring" => (
				new Color("63834E"),
				new Color("496638"),
				new Color("7CA164"),
				new Color("B8D49E"),
				new Color("354C29"),
				new Color("1C2B15")),
			"sakura" => (
				new Color("9A556A"),
				new Color("783D50"),
				new Color("B57085"),
				new Color("EBC0CE"),
				new Color("542536"),
				new Color("2B101A")),
			"autumn" => (
				new Color("B3643B"),
				new Color("8C4825"),
				new Color("CC7E54"),
				new Color("EBB58F"),
				new Color("662F16"),
				new Color("301408")),
			"burrow" => (
				new Color("336A73"),
				new Color("224F57"),
				new Color("49868F"),
				new Color("8FD4D1"),
				new Color("16363D"),
				new Color("0A1D21")),
			"winter" => (
				new Color("5E8199"),
				new Color("45657A"),
				new Color("789CB5"),
				new Color("C2DDF0"),
				new Color("2F495C"),
				new Color("152533")),
			_ => (
				new Color("63834E"),
				new Color("496638"),
				new Color("7CA164"),
				new Color("B8D49E"),
				new Color("354C29"),
				new Color("1C2B15"))
		};
	}

	/// <summary>
	/// Aplica tablón de madera estacional claramente discernible y armónico al Menú Principal.
	/// </summary>
	public static void ApplyMainMenuSubtleWoodPlankTheme(
		Button button,
		string biomeId = "spring",
		int fontSize = 16,
		bool playDefaultClick = true,
		bool animateScale = false)
	{
		string key = string.IsNullOrEmpty(biomeId) ? "spring" : biomeId;
		var (baseWood, grainDark, grainLight, topBevel, bottomBevel, outline) = GetMainMenuSubtleWoodColors(key);
		ApplyCustomWoodPlankButtonTheme(
			button,
			$"plank_r13_menu_season_{key}",
			baseWood,
			grainDark,
			grainLight,
			topBevel,
			bottomBevel,
			outline,
			fontSize,
			playDefaultClick,
			animateScale);
	}

	/// <summary>
	/// Genera en O(1) un ícono vectorial nítido (2x2 SSAA + mipmaps) de silueta de usuario para fichas de perfil.
	/// </summary>
	public static Texture2D GetUserAvatarIconTexture(int sizePx = 48)
	{
		int effective = sizePx < 24 ? 48 : sizePx;
		string key = $"ui_user_avatar_{effective}";
		if (CropIconCache.TryGetValue(key, out Texture2D cached) && cached != null)
			return cached;

		Image img = Image.CreateEmpty(effective, effective, false, Image.Format.Rgba8);
		Color fillTop = new("FFFFFF");
		Color fillBot = new("EDE4D4");
		Color rimCol = new("2A1E16");

		float cx = effective * 0.50f;
		float headCy = effective * 0.31f;
		float headR = effective * 0.165f;
		float torsoCy = effective * 0.69f;
		float torsoHalfW = effective * 0.295f;
		float torsoHalfH = effective * 0.155f;
		float torsoRTop = effective * 0.145f;
		float torsoRBot = effective * 0.055f;

		for (int y = 0; y < effective; y++)
		{
			float vNorm = y / (float)(effective - 1);
			for (int x = 0; x < effective; x++)
			{
				float cov = 0f;
				float edge = 0f;
				for (int sy = 0; sy < 2; sy++)
				{
					float py = y + 0.25f + sy * 0.5f;
					for (int sx = 0; sx < 2; sx++)
					{
						float px = x + 0.25f + sx * 0.5f;
						Vector2 p = new(px, py);
						float sHead = CircleSdf(p, cx, headCy, headR);
						float rCorner = py < torsoCy ? torsoRTop : torsoRBot;
						float sTorso = RoundedBoxSdf(p - new Vector2(cx, torsoCy), new Vector2(torsoHalfW, torsoHalfH), rCorner);
						float s = Mathf.Min(sHead, sTorso);
						if (s <= 0f)
						{
							cov += 1f;
							if (s > -1.35f)
								edge += 1f;
						}
					}
				}

				if (cov <= 0.001f)
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
					continue;
				}

				float alpha = cov * 0.25f;
				float rimFrac = edge / cov;
				Color body = fillTop.Lerp(fillBot, Mathf.Clamp(vNorm, 0f, 1f));
				Color finalCol = rimFrac > 0.001f ? body.Lerp(rimCol, rimFrac * 0.85f) : body;
				img.SetPixel(x, y, new Color(finalCol.R, finalCol.G, finalCol.B, alpha));
			}
		}

		img.GenerateMipmaps();
		ImageTexture tex = ImageTexture.CreateFromImage(img);
		CropIconCache[key] = tex;
		return tex;
	}

	/// <summary>
	/// Genera en O(1) un ícono vectorial nítido (2x2 SSAA + mipmaps) de bote de basura para eliminar perfiles.
	/// </summary>
	public static Texture2D GetTrashIconTexture(int sizePx = 48)
	{
		int effective = sizePx < 24 ? 48 : sizePx;
		string key = $"ui_trash_icon_{effective}";
		if (CropIconCache.TryGetValue(key, out Texture2D cached) && cached != null)
			return cached;

		Image img = Image.CreateEmpty(effective, effective, false, Image.Format.Rgba8);
		Color fillTop = new("FFF5F7");
		Color fillBot = new("E6D5DC");
		Color rimCol = new("2A111A");
		Color grooveCol = new("6E2D45");

		float cx = effective * 0.50f;
		float handleCy = effective * 0.205f;
		float lidCy = effective * 0.275f;
		float topY = effective * 0.355f;
		float botY = effective * 0.825f;
		float midY = (topY + botY) * 0.5f;
		float binHalfH = (botY - topY) * 0.5f;

		for (int y = 0; y < effective; y++)
		{
			float vNorm = y / (float)(effective - 1);
			for (int x = 0; x < effective; x++)
			{
				float cov = 0f;
				float edge = 0f;
				float grooveSum = 0f;
				for (int sy = 0; sy < 2; sy++)
				{
					float py = y + 0.25f + sy * 0.5f;
					for (int sx = 0; sx < 2; sx++)
					{
						float px = x + 0.25f + sx * 0.5f;
						float sHandle = RoundedBoxSdf(
							new Vector2(px - cx, py - handleCy),
							new Vector2(effective * 0.11f, effective * 0.045f),
							effective * 0.032f);
						float sLid = RoundedBoxSdf(
							new Vector2(px - cx, py - lidCy),
							new Vector2(effective * 0.305f, effective * 0.046f),
							effective * 0.032f);

						float vTap = Mathf.Clamp((py - topY) / (botY - topY), 0f, 1f);
						float halfW = Mathf.Lerp(effective * 0.235f, effective * 0.182f, vTap);
						float sBin = RoundedBoxSdf(
							new Vector2(px - cx, py - midY),
							new Vector2(halfW, binHalfH),
							effective * 0.055f);

						float s = Mathf.Min(Mathf.Min(sHandle, sLid), sBin);
						if (s <= 0f)
						{
							cov += 1f;
							if (s > -1.25f)
								edge += 1f;
							else if (py >= topY + effective * 0.09f && py <= botY - effective * 0.09f)
							{
								float dL = Mathf.Abs(px - (cx - effective * 0.075f));
								float dR = Mathf.Abs(px - (cx + effective * 0.075f));
								if (Mathf.Min(dL, dR) < effective * 0.028f)
									grooveSum += 1f;
							}
						}
					}
				}

				if (cov <= 0.001f)
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
					continue;
				}

				float alpha = cov * 0.25f;
				float rimFrac = edge / cov;
				float grooveFrac = grooveSum / cov;
				Color body = fillTop.Lerp(fillBot, Mathf.Clamp(vNorm, 0f, 1f));
				if (grooveFrac > 0.001f)
					body = body.Lerp(grooveCol, grooveFrac * 0.72f);
				Color finalCol = rimFrac > 0.001f ? body.Lerp(rimCol, rimFrac * 0.85f) : body;
				img.SetPixel(x, y, new Color(finalCol.R, finalCol.G, finalCol.B, alpha));
			}
		}

		img.GenerateMipmaps();
		ImageTexture tex = ImageTexture.CreateFromImage(img);
		CropIconCache[key] = tex;
		return tex;
	}

	private static StyleBoxTexture CreateMainMenuProfilePlaqueStyleBox(
		string cacheKey,
		Color baseWood,
		Color grainDark,
		Color grainLight,
		Color topBevel,
		bool isPressed)
	{
		if (PlankCache.TryGetValue(cacheKey, out StyleBoxTexture cached) && cached != null)
			return cached;

		const int w = 160;
		const int h = 34;
		const float cornerRadius = 5.0f;

		Image img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
		Vector2 center = new(w * 0.5f, h * 0.5f);
		Vector2 halfSize = new(w * 0.5f - 1.0f, h * 0.5f - 1.0f);
		Color outlineCol = grainDark.Darkened(0.18f);
		Color softBotCol = baseWood.Darkened(0.12f);

		for (int y = 0; y < h; y++)
		{
			float vNorm = y / (float)(h - 1);
			for (int x = 0; x < w; x++)
			{
				float covSum = 0f;
				float outSum = 0f;
				float sdfSum = 0f;
				for (int sy = 0; sy < 2; sy++)
				{
					float py = y + 0.25f + sy * 0.5f;
					for (int sx = 0; sx < 2; sx++)
					{
						float px = x + 0.25f + sx * 0.5f;
						float s = RoundedBoxSdf(new Vector2(px, py) - center, halfSize, cornerRadius);
						sdfSum += s;
						if (s <= 0f)
						{
							covSum += 1f;
							if (s > -1.5f)
								outSum += 1f;
						}
					}
				}

				if (covSum <= 0.001f)
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
					continue;
				}

				float edgeAlpha = covSum * 0.25f;
				float outFrac = outSum / covSum;
				float sdf = sdfSum * 0.25f;
				float innerDist = Mathf.Max(0f, -sdf - 1.5f);

				Color bodyCol = baseWood.Lerp(grainLight, 0.24f * (1f - vNorm));
				bodyCol = bodyCol.Lerp(grainDark, 0.20f * vNorm);

				float ribbonA = Mathf.Abs((y - 10.5f) - Mathf.Sin(x * 0.042f + 0.5f) * 1.4f);
				float ribbonB = Mathf.Abs((y - 23.0f) - Mathf.Sin(x * 0.036f + 1.9f) * 1.2f);
				if (ribbonA < 1.15f)
					bodyCol = bodyCol.Lerp(grainDark, 0.09f * (1f - ribbonA / 1.15f));
				else if (ribbonB < 1.15f)
					bodyCol = bodyCol.Lerp(grainLight, 0.11f * (1f - ribbonB / 1.15f));

				if (vNorm > 0.80f)
					bodyCol = bodyCol.Lerp(softBotCol, Mathf.Clamp((vNorm - 0.80f) / 0.20f, 0f, 1f) * 0.55f);

				if (innerDist < 1.35f && vNorm < 0.45f)
					bodyCol = bodyCol.Lerp(topBevel, (1f - innerDist / 1.35f) * 0.65f);

				Color finalCol = outFrac > 0.001f ? bodyCol.Lerp(outlineCol, outFrac) : bodyCol;
				img.SetPixel(x, y, new Color(finalCol.R, finalCol.G, finalCol.B, edgeAlpha));
			}
		}

		ImageTexture tex = ImageTexture.CreateFromImage(img);
		StyleBoxTexture style = new()
		{
			Texture = tex,
			TextureMarginLeft = 10,
			TextureMarginRight = 10,
			TextureMarginTop = 8,
			TextureMarginBottom = 8,
			ContentMarginLeft = 11,
			ContentMarginRight = 11,
			ContentMarginTop = isPressed ? 5 : 4,
			ContentMarginBottom = isPressed ? 3 : 4
		};
		PlankCache[cacheKey] = style;
		return style;
	}

	/// <summary>
	/// Estiliza ProfileChipButton con placa más cuadrada, sin borde inferior oscuro,
	/// y adaptación cromática dinámica según la estación del Menú Principal.
	/// </summary>
	public static void ApplyMainMenuProfilePlaqueTheme(Button button, string biomeId = "spring", int fontSize = 12)
	{
		if (button == null)
			return;

		string key = string.IsNullOrEmpty(biomeId) ? "spring" : biomeId;
		var (baseWood, grainDark, grainLight, topBevel, _, _) = GetMainMenuSubtleWoodColors(key);
		string prefix = $"profile_r13_plaque_{key}";

		StyleBoxTexture normal = CreateMainMenuProfilePlaqueStyleBox($"{prefix}_normal", baseWood, grainDark, grainLight, topBevel, isPressed: false);
		StyleBoxTexture hover = CreateMainMenuProfilePlaqueStyleBox($"{prefix}_hover", baseWood.Lightened(0.09f), grainDark.Lightened(0.06f), grainLight.Lightened(0.10f), topBevel.Lightened(0.10f), isPressed: false);
		StyleBoxTexture pressed = CreateMainMenuProfilePlaqueStyleBox($"{prefix}_pressed", baseWood.Darkened(0.08f), grainDark.Darkened(0.06f), grainLight.Darkened(0.07f), topBevel.Darkened(0.08f), isPressed: true);

		button.AddThemeStyleboxOverride("normal", normal);
		button.AddThemeStyleboxOverride("hover", hover);
		button.AddThemeStyleboxOverride("pressed", pressed);
		button.AddThemeStyleboxOverride("focus", hover);

		Color textColor = new("FFFDF5");
		button.AddThemeFontOverride("font", GetMenuPlankBoldFont());
		button.AddThemeFontSizeOverride("font_size", fontSize);
		button.AddThemeColorOverride("font_color", textColor);
		button.AddThemeColorOverride("font_focus_color", textColor);
		button.AddThemeColorOverride("font_hover_color", Colors.White);
		button.AddThemeColorOverride("font_pressed_color", textColor.Darkened(0.05f));
		button.AddThemeColorOverride("font_outline_color", grainDark.Darkened(0.40f));
		button.AddThemeConstantOverride("outline_size", 2);
		button.AddThemeColorOverride("icon_normal_color", Colors.White);
		button.AddThemeColorOverride("icon_hover_color", Colors.White);

		AttachButtonJuice(button, 1.035f, overrideFont: false, playDefaultClick: true, animateScale: true);
	}

	/// <summary>
	/// Estiliza el botón discreto de sesión docente usando la misma placa limpia del botón de jugador ("Jugador 1"),
	/// con madera verde botánica profunda y tipografía Nunito centrada sin íconos distractores.
	/// </summary>
	public static void ApplyProfessorSessionBadgeTheme(Button button, int fontSize = 13)
	{
		if (button == null)
			return;

		Color baseWood = new("3D6B49");
		Color grainDark = new("2C5036");
		Color grainLight = new("528760");
		Color topBevel = new("8ED19E");
		const string prefix = "prof_badge_r14_sage";

		StyleBoxTexture normal = CreateMainMenuProfilePlaqueStyleBox($"{prefix}_normal", baseWood, grainDark, grainLight, topBevel, isPressed: false);
		StyleBoxTexture hover = CreateMainMenuProfilePlaqueStyleBox($"{prefix}_hover", baseWood.Lightened(0.09f), grainDark.Lightened(0.06f), grainLight.Lightened(0.10f), topBevel.Lightened(0.10f), isPressed: false);
		StyleBoxTexture pressed = CreateMainMenuProfilePlaqueStyleBox($"{prefix}_pressed", baseWood.Darkened(0.08f), grainDark.Darkened(0.06f), grainLight.Darkened(0.07f), topBevel.Darkened(0.08f), isPressed: true);

		button.AddThemeStyleboxOverride("normal", normal);
		button.AddThemeStyleboxOverride("hover", hover);
		button.AddThemeStyleboxOverride("pressed", pressed);
		button.AddThemeStyleboxOverride("focus", hover);

		Color textColor = new("FFFDF5");
		button.AddThemeFontOverride("font", GetMenuPlankBoldFont());
		button.AddThemeFontSizeOverride("font_size", fontSize);
		button.AddThemeColorOverride("font_color", textColor);
		button.AddThemeColorOverride("font_focus_color", textColor);
		button.AddThemeColorOverride("font_hover_color", Colors.White);
		button.AddThemeColorOverride("font_pressed_color", textColor.Darkened(0.05f));
		button.AddThemeColorOverride("font_outline_color", grainDark.Darkened(0.40f));
		button.AddThemeConstantOverride("outline_size", 2);

		AttachButtonJuice(button, 1.035f, overrideFont: false, playDefaultClick: false, animateScale: true);
	}

	/// <summary>
	/// Aplica el diseño de tablón de madera verde cosecha para botones de acción principal en el mapa o trueque.
	/// </summary>
	public static void ApplyHarvestGreenWoodPlankButtonTheme(Button button, int fontSize = 16, bool playDefaultClick = true)
	{
		ApplyCustomWoodPlankButtonTheme(
			button,
			"plank_r10_harvest_green",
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
			"plank_r10_barnaby",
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
			"plank_r10_weathered",
			baseWood: new Color("A67E58"),
			grainDark: new Color("8C6643"),
			grainLight: new Color("BC946E"),
			topBevel: new Color("D8B491"),
			bottomBevel: new Color("5E4128"),
			outline: new Color("28190D"),
			fontSize,
			playDefaultClick);
	}

	/// <summary>Aplica tema de tablón al botón Par Nulo (+x / -x) adaptado a cada bioma o Modo Infinito.</summary>
	public static void ApplyBarterNullPairTheme(Button button, string biomeId, int fontSize = 14, bool playDefaultClick = false)
	{
		switch (biomeId)
		{
			case "sakura":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r10_null_sakura",
					baseWood: new Color("3D8A5F"), grainDark: new Color("2B6B47"), grainLight: new Color("52A676"),
					topBevel: new Color("A6E8C1"), bottomBevel: new Color("1C4A30"), outline: new Color("102B1C"),
					fontSize, playDefaultClick);
				break;
			case "autumn":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r10_null_autumn",
					baseWood: new Color("6A8228"), grainDark: new Color("50661A"), grainLight: new Color("829E38"),
					topBevel: new Color("C6DE7A"), bottomBevel: new Color("394A10"), outline: new Color("1E2907"),
					fontSize, playDefaultClick);
				break;
			case "burrow":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r10_null_burrow",
					baseWood: new Color("158C7B"), grainDark: new Color("0D6B5E"), grainLight: new Color("23AD99"),
					topBevel: new Color("70F7E4"), bottomBevel: new Color("08473F"), outline: new Color("042421"),
					fontSize, playDefaultClick);
				break;
			case "winter":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r10_null_winter",
					baseWood: new Color("2C7E87"), grainDark: new Color("21646C"), grainLight: new Color("3D959E"),
					topBevel: new Color("74C5CF"), bottomBevel: new Color("16454C"), outline: new Color("0C262B"),
					fontSize, playDefaultClick);
				break;
			case "celestial":
				ApplyCelestialMarbleBarterButtonTheme(button, "null_pair", new Color("68D89B"), fontSize, playDefaultClick);
				break;
			case "endless_twilight":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r13_null_arcade",
					baseWood: new Color("2B3466"), grainDark: new Color("1D244D"), grainLight: new Color("3D4985"),
					topBevel: new Color("7C92D6"), bottomBevel: new Color("131838"), outline: new Color("0A0D21"),
					fontSize, playDefaultClick);
				break;
			default:
				ApplyHarvestGreenWoodPlankButtonTheme(button, fontSize, playDefaultClick);
				break;
		}
	}

	/// <summary>Aplica tema de botón al botón Pedir +x adaptado a cada bioma o Modo Infinito.</summary>
	public static void ApplyBarterPositiveXTheme(Button button, string biomeId, int fontSize = 14, bool playDefaultClick = false)
	{
		if (biomeId == "celestial")
		{
			ApplyCelestialMarbleBarterButtonTheme(button, "pos_x", new Color("FFE066"), fontSize, playDefaultClick);
			return;
		}
		if (biomeId == "endless_twilight")
		{
			ApplyCustomWoodPlankButtonTheme(
				button, "plank_r13_pos_arcade",
				baseWood: new Color("382A66"), grainDark: new Color("271C4D"), grainLight: new Color("4D3C85"),
				topBevel: new Color("9A84DB"), bottomBevel: new Color("1B1238"), outline: new Color("0E081F"),
				fontSize, playDefaultClick);
			return;
		}
		ApplySeasonalWoodPlankButtonTheme(button, biomeId, fontSize, playDefaultClick);
	}

	/// <summary>Aplica tema de tablón al botón Pedir -x adaptado a cada bioma o Modo Infinito.</summary>
	public static void ApplyBarterNegativeXTheme(Button button, string biomeId, int fontSize = 14, bool playDefaultClick = false)
	{
		switch (biomeId)
		{
			case "sakura":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r10_neg_sakura",
					baseWood: new Color("8A2E54"), grainDark: new Color("6B1E3E"), grainLight: new Color("A6426B"),
					topBevel: new Color("ED9DC0"), bottomBevel: new Color("4A112A"), outline: new Color("260715"),
					fontSize, playDefaultClick);
				break;
			case "autumn":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r10_neg_autumn",
					baseWood: new Color("8C3B38"), grainDark: new Color("6E2927"), grainLight: new Color("A84E4B"),
					topBevel: new Color("E8A09B"), bottomBevel: new Color("4D1917"), outline: new Color("290B0A"),
					fontSize, playDefaultClick);
				break;
			case "burrow":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r10_neg_burrow",
					baseWood: new Color("5C3D8C"), grainDark: new Color("452B6E"), grainLight: new Color("7453AB"),
					topBevel: new Color("C4A6FF"), bottomBevel: new Color("2E1A4D"), outline: new Color("170C29"),
					fontSize, playDefaultClick);
				break;
			case "winter":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r10_neg_winter",
					baseWood: new Color("595680"), grainDark: new Color("464369"), grainLight: new Color("6E6B96"),
					topBevel: new Color("A3A0C9"), bottomBevel: new Color("312F4F"), outline: new Color("19172B"),
					fontSize, playDefaultClick);
				break;
			case "celestial":
				ApplyCelestialMarbleBarterButtonTheme(button, "neg_x", new Color("8EB2F2"), fontSize, playDefaultClick);
				break;
			case "endless_twilight":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r13_neg_arcade",
					baseWood: new Color("4B2B69"), grainDark: new Color("361C4F"), grainLight: new Color("613C85"),
					topBevel: new Color("B28CE0"), bottomBevel: new Color("241138"), outline: new Color("12071F"),
					fontSize, playDefaultClick);
				break;
			default:
				ApplyBarnabyWoodPlankButtonTheme(button, fontSize, playDefaultClick);
				break;
		}
	}

	/// <summary>Aplica tema de tablón al botón Devolver piezas adaptado a cada bioma o Modo Infinito.</summary>
	public static void ApplyBarterReturnTheme(Button button, string biomeId, int fontSize = 13, bool playDefaultClick = false)
	{
		switch (biomeId)
		{
			case "sakura":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r10_ret_sakura",
					baseWood: new Color("9E727C"), grainDark: new Color("805862"), grainLight: new Color("B88B95"),
					topBevel: new Color("E6C5CC"), bottomBevel: new Color("593B43"), outline: new Color("2E1C21"),
					fontSize, playDefaultClick);
				break;
			case "autumn":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r10_ret_autumn",
					baseWood: new Color("8F6445"), grainDark: new Color("734D32"), grainLight: new Color("A87A59"),
					topBevel: new Color("D9B091"), bottomBevel: new Color("4F321E"), outline: new Color("29180D"),
					fontSize, playDefaultClick);
				break;
			case "burrow":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r10_ret_burrow",
					baseWood: new Color("3D5566"), grainDark: new Color("2B404F"), grainLight: new Color("526E82"),
					topBevel: new Color("9AC2D6"), bottomBevel: new Color("1D2C38"), outline: new Color("0E171F"),
					fontSize, playDefaultClick);
				break;
			case "winter":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r10_ret_winter",
					baseWood: new Color("7A94A8"), grainDark: new Color("627C90"), grainLight: new Color("92ABC0"),
					topBevel: new Color("BFD5E6"), bottomBevel: new Color("475D6E"), outline: new Color("21303B"),
					fontSize, playDefaultClick);
				break;
			case "celestial":
				ApplyCelestialMarbleBarterButtonTheme(button, "return", new Color("E6D29E"), fontSize, playDefaultClick);
				break;
			case "endless_twilight":
				ApplyCustomWoodPlankButtonTheme(
					button, "plank_r13_ret_arcade",
					baseWood: new Color("342B47"), grainDark: new Color("241D33"), grainLight: new Color("473C5E"),
					topBevel: new Color("8678A6"), bottomBevel: new Color("181224"), outline: new Color("0C0814"),
					fontSize, playDefaultClick);
				break;
			default:
				ApplyWeatheredWoodPlankButtonTheme(button, fontSize, playDefaultClick);
				break;
		}
	}

	/// <summary>
	/// Aplica tema de tablón esculpido Índigo-Violeta con bisel dorado crepuscular al botón Salón en Modo Infinito.
	/// </summary>
	public static void ApplyBarterArcadeSalonTheme(Button button, int fontSize = 13, bool playDefaultClick = true)
	{
		ApplyCustomWoodPlankButtonTheme(
			button, "plank_r13_salon_arcade",
			baseWood: new Color("2F1F47"), grainDark: new Color("201433"), grainLight: new Color("422D61"),
			topBevel: new Color("E0A85C"), bottomBevel: new Color("160D24"), outline: new Color("0C0614"),
			fontSize, playDefaultClick);
	}

	private static StyleBoxTexture CreateCelestialMarbleBarterStyleBox(
		string cacheKey,
		Color topWhite,
		Color bottomIvory,
		Color veinTint,
		Color accentFillet,
		Color goldOutline,
		bool isPressed = false)
	{
		if (PlankCache.TryGetValue(cacheKey, out StyleBoxTexture cached) && cached != null)
			return cached;

		const int w = 252;
		const int h = 46;
		const float cornerRadius = 12.0f;

		Image img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
		Vector2 center = new(w * 0.5f, h * 0.5f);
		Vector2 halfSize = new(w * 0.5f - 1.0f, h * 0.5f - 1.0f);
		Color midMarble = new("FAF5E8");
		Color bottomBevel = new("C9AE74");
		int topShift = isPressed ? 2 : 0;
		int bottomDepth = isPressed ? 3 : 6;

		for (int y = 0; y < h; y++)
		{
			float vNorm = y / (float)(h - 1);
			for (int x = 0; x < w; x++)
			{
				float covSum = 0f;
				float outSum = 0f;
				float sdfSum = 0f;
				for (int sy = 0; sy < 2; sy++)
				{
					float py = y + 0.25f + sy * 0.5f;
					for (int sx = 0; sx < 2; sx++)
					{
						float px = x + 0.25f + sx * 0.5f;
						float s = RoundedBoxSdf(new Vector2(px, py) - center, halfSize, cornerRadius);
						sdfSum += s;
						if (s <= 0f)
						{
							covSum += 1f;
							if (s > -2.0f)
								outSum += 1f;
						}
					}
				}

				if (covSum <= 0.001f)
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
					continue;
				}

				float edgeAlpha = covSum * 0.25f;
				float outFrac = outSum / covSum;
				float sdf = sdfSum * 0.25f;
				float innerDist = Mathf.Max(0.0f, -sdf - 2.0f);

				Color bodyCol = vNorm <= 0.45f
					? topWhite.Lerp(midMarble, vNorm / 0.45f)
					: midMarble.Lerp(bottomIvory, (vNorm - 0.45f) / 0.55f);

				float vein = Mathf.Sin(x * 0.045f + y * 0.09f + Mathf.Sin(x * 0.018f) * 1.4f);
				if (Mathf.Abs(vein) > 0.86f)
				{
					float vk = (Mathf.Abs(vein) - 0.86f) / 0.14f;
					bodyCol = bodyCol.Lerp(veinTint, vk * 0.14f);
				}

				if (y >= h - 2 - bottomDepth)
					bodyCol = bottomBevel;
				else if (y <= 3 + topShift)
					bodyCol = Colors.White;

				if (innerDist >= 1.4f && innerDist <= 2.8f)
					bodyCol = bodyCol.Lerp(accentFillet, 0.76f);

				Color finalCol = outFrac > 0.001f ? bodyCol.Lerp(goldOutline, outFrac) : bodyCol;
				img.SetPixel(x, y, new Color(finalCol.R, finalCol.G, finalCol.B, edgeAlpha));
			}
		}

		ImageTexture tex = ImageTexture.CreateFromImage(img);
		StyleBoxTexture style = new()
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

	private static void ApplyCelestialMarbleBarterButtonTheme(
		Button button,
		string roleKey,
		Color accentFillet,
		int fontSize,
		bool playDefaultClick)
	{
		if (button == null)
			return;

		string prefix = $"marble_r12_celestial_{roleKey}";
		Color veinCol = new("D9CBA8");
		Color goldRim = new("C4901A");
		Color bronzeOutline = new("4A2E04");

		StyleBoxTexture normal = CreateCelestialMarbleBarterStyleBox(
			$"{prefix}_normal",
			topWhite: Colors.White,
			bottomIvory: new Color("EAE0C8"),
			veinTint: veinCol,
			accentFillet: accentFillet,
			goldOutline: goldRim,
			isPressed: false);

		StyleBoxTexture hover = CreateCelestialMarbleBarterStyleBox(
			$"{prefix}_hover",
			topWhite: Colors.White,
			bottomIvory: new Color("FFF5D8"),
			veinTint: veinCol.Lightened(0.08f),
			accentFillet: accentFillet.Lightened(0.14f),
			goldOutline: new Color("D9A626"),
			isPressed: false);

		StyleBoxTexture pressed = CreateCelestialMarbleBarterStyleBox(
			$"{prefix}_pressed",
			topWhite: new Color("F5EFE0"),
			bottomIvory: new Color("DED2B5"),
			veinTint: veinCol.Darkened(0.08f),
			accentFillet: accentFillet.Darkened(0.10f),
			goldOutline: goldRim,
			isPressed: true);

		StyleBoxTexture disabled = CreateCelestialMarbleBarterStyleBox(
			$"{prefix}_disabled",
			topWhite: new Color("EAE5DA"),
			bottomIvory: new Color("D2CCBE"),
			veinTint: new Color("BFB8A8"),
			accentFillet: new Color("C9C0AC"),
			goldOutline: new Color("9E927C"),
			isPressed: true);

		button.AddThemeStyleboxOverride("normal", normal);
		button.AddThemeStyleboxOverride("hover", hover);
		button.AddThemeStyleboxOverride("pressed", pressed);
		button.AddThemeStyleboxOverride("focus", hover);
		button.AddThemeStyleboxOverride("disabled", disabled);

		Color goldText = new("FFE26A");
		Color goldHover = new("FFF4B2");
		Color goldPressed = new("E6C040");
		Color goldDisabled = new(0.55f, 0.50f, 0.36f, 0.65f);

		button.AddThemeFontOverride("font", GetMenuPlankBoldFont());
		button.AddThemeFontSizeOverride("font_size", fontSize);
		button.AddThemeColorOverride("font_color", goldText);
		button.AddThemeColorOverride("font_focus_color", goldText);
		button.AddThemeColorOverride("font_hover_color", goldHover);
		button.AddThemeColorOverride("font_pressed_color", goldPressed);
		button.AddThemeColorOverride("font_hover_pressed_color", goldPressed);
		button.AddThemeColorOverride("font_disabled_color", goldDisabled);
		button.AddThemeColorOverride("font_outline_color", bronzeOutline);
		button.AddThemeConstantOverride("outline_size", 4);

		button.AddThemeColorOverride("icon_normal_color", Colors.White);
		button.AddThemeColorOverride("icon_hover_color", new Color(1.08f, 1.08f, 1.08f, 1f));
		button.AddThemeColorOverride("icon_pressed_color", new Color(0.92f, 0.92f, 0.92f, 1f));
		button.AddThemeColorOverride("icon_disabled_color", new Color(1f, 1f, 1f, 0.45f));

		AttachButtonJuice(button, 1.035f, overrideFont: false, playDefaultClick: playDefaultClick, animateScale: true);
	}

	private static string NormalizeTopHudBiomeId(string biomeId)
	{
		string resolved = NormalizeTileBiomeId(biomeId);
		return resolved switch
		{
			"spring" or "sakura" or "autumn" or "burrow" or "winter" or "celestial" or "endless_twilight" => resolved,
			_ => "spring"
		};
	}

	private static (Color Text, Color HoverText, Color PressedText, Color DisabledText, Color Outline) GetTopHudButtonTextPalette(string resolvedBiome)
	{
		return resolvedBiome switch
		{
			"celestial" => (
				new Color("FFE26A"),
				new Color("FFF4B2"),
				new Color("E6C040"),
				new Color(0.55f, 0.50f, 0.36f, 0.65f),
				new Color("4A2E04")),
			"endless_twilight" => (
				new Color("FFF5E0"),
				new Color("FFFFFF"),
				new Color("EBD09B"),
				new Color(0.62f, 0.56f, 0.69f, 0.60f),
				new Color("12091F")),
			"winter" => (
				new Color("FFFFFF"),
				new Color("F0FAFF"),
				new Color("D6ECFA"),
				new Color(0.78f, 0.86f, 0.94f, 0.60f),
				new Color("0F283D")),
			"burrow" => (
				new Color("ECFFFF"),
				new Color("FFFFFF"),
				new Color("B5F5EE"),
				new Color(0.72f, 0.84f, 0.86f, 0.58f),
				new Color("08121C")),
			"autumn" => (
				new Color("FFF7E8"),
				new Color("FFFFFF"),
				new Color("F0DEC0"),
				new Color(0.84f, 0.78f, 0.72f, 0.58f),
				new Color("2B1006")),
			"sakura" => (
				new Color("FFF8FB"),
				new Color("FFFFFF"),
				new Color("F7DCE7"),
				new Color(0.86f, 0.80f, 0.84f, 0.58f),
				new Color("2E0A18")),
			_ => (
				new Color("FFFDF5"),
				new Color("FFFFFF"),
				new Color("EDE4CE"),
				new Color(0.84f, 0.86f, 0.88f, 0.56f),
				new Color("24170B"))
		};
	}

	/// <summary>
	/// Aplica un tema artesanal por bioma con silueta SDF única y textura 2x2 SSAA (122x42 px)
	/// a los 4 botones del clúster superior izquierdo (Menú, Reiniciar, Rotar, Pista).
	/// </summary>
	public static void ApplyTopHudClusterButtonTheme(
		Button button,
		string biomeId,
		bool isToolRow,
		int fontSize = 15,
		bool playDefaultClick = false)
	{
		if (button == null)
			return;

		string resolved = NormalizeTopHudBiomeId(biomeId);
		string prefix = $"tophud_r14_{resolved}_{(isToolRow ? "tool" : "nav")}";

		StyleBoxTexture normal = CreateTopHudButtonStyleBox($"{prefix}_normal", resolved, isToolRow, 0.0f, isPressed: false, isDisabled: false);
		StyleBoxTexture hover = CreateTopHudButtonStyleBox($"{prefix}_hover", resolved, isToolRow, 0.09f, isPressed: false, isDisabled: false);
		StyleBoxTexture pressed = CreateTopHudButtonStyleBox($"{prefix}_pressed", resolved, isToolRow, -0.08f, isPressed: true, isDisabled: false);
		StyleBoxTexture disabled = CreateTopHudButtonStyleBox($"{prefix}_disabled", resolved, isToolRow, -0.10f, isPressed: true, isDisabled: true);

		button.AddThemeStyleboxOverride("normal", normal);
		button.AddThemeStyleboxOverride("hover", hover);
		button.AddThemeStyleboxOverride("pressed", pressed);
		button.AddThemeStyleboxOverride("focus", hover);
		button.AddThemeStyleboxOverride("disabled", disabled);

		var (textCol, hoverCol, pressedCol, disabledCol, outlineCol) = GetTopHudButtonTextPalette(resolved);
		button.AddThemeFontOverride("font", GetMenuPlankBoldFont());
		button.AddThemeFontSizeOverride("font_size", fontSize);
		button.AddThemeColorOverride("font_color", textCol);
		button.AddThemeColorOverride("font_focus_color", textCol);
		button.AddThemeColorOverride("font_hover_color", hoverCol);
		button.AddThemeColorOverride("font_pressed_color", pressedCol);
		button.AddThemeColorOverride("font_hover_pressed_color", pressedCol);
		button.AddThemeColorOverride("font_disabled_color", disabledCol);
		button.AddThemeColorOverride("font_outline_color", outlineCol);
		button.AddThemeConstantOverride("outline_size", 4);

		AttachButtonJuice(button, 1.035f, overrideFont: false, playDefaultClick: playDefaultClick, animateScale: true);
	}

	private static float OctagonalBevelSdf(Vector2 p, Vector2 halfSize, float chamfer)
	{
		float ax = Mathf.Abs(p.X);
		float ay = Mathf.Abs(p.Y);
		float dBox = Mathf.Max(ax - halfSize.X, ay - halfSize.Y);
		float dDiag = (ax + ay - (halfSize.X + halfSize.Y - chamfer)) * 0.70710678f;
		return Mathf.Max(dBox, dDiag);
	}

	private static float ChiselVNotchSdf(Vector2 p, float cx, float edgeY, float halfWidth, float depth, bool fromTop)
	{
		float dy = fromTop ? (p.Y - edgeY) : (edgeY - p.Y);
		return depth - (Mathf.Abs(p.X - cx) * (depth / halfWidth) + dy);
	}

	private static float TopHudSpringPlankSdf(Vector2 p)
	{
		float plank = RoundedBoxSdf(p, new Vector2(59.2f, 18.6f), 10.2f);
		float nTop = ChiselVNotchSdf(new Vector2(Mathf.Abs(p.X), p.Y), 37.0f, -18.6f, 2.9f, 1.7f, fromTop: true);
		float nBot = ChiselVNotchSdf(new Vector2(Mathf.Abs(p.X), p.Y), 37.0f, 18.6f, 2.9f, 1.5f, fromTop: false);
		return Mathf.Max(plank, Mathf.Max(nTop, nBot));
	}

	private static float TopHudSakuraMokkoSdf(Vector2 p)
	{
		float bow = 0.85f * Mathf.Cos(Mathf.Clamp(p.X / 54.0f, -1.0f, 1.0f) * 1.57f);
		float plaque = RoundedBoxSdf(p, new Vector2(59.2f, 18.0f + bow), 8.4f);
		float bite = 3.9f - new Vector2(Mathf.Abs(p.X) - 57.2f, Mathf.Abs(p.Y) - 17.6f).Length();
		return Mathf.Max(plaque, bite);
	}

	private static float TopHudCanyonRockSdf(Vector2 p)
	{
		float stone = OctagonalBevelSdf(p, new Vector2(59.4f, 18.8f), 7.8f);
		float cTopL = ChiselVNotchSdf(p, -35.0f, -18.8f, 3.0f, 2.4f, fromTop: true);
		float cTopR = ChiselVNotchSdf(p, 34.0f, -18.8f, 2.8f, 2.1f, fromTop: true);
		float cBotL = ChiselVNotchSdf(p, -23.0f, 18.8f, 2.9f, 2.2f, fromTop: false);
		float cBotR = ChiselVNotchSdf(p, 27.0f, 18.8f, 3.0f, 2.3f, fromTop: false);
		return Mathf.Max(stone, Mathf.Max(Mathf.Max(cTopL, cTopR), Mathf.Max(cBotL, cBotR)));
	}

	private static float TopHudBurrowStoneSdf(Vector2 p)
	{
		float oct = OctagonalBevelSdf(p, new Vector2(59.4f, 18.8f), 7.2f);
		float sideFacet = Mathf.Abs(p.X) * 0.96f + Mathf.Abs(p.Y) * 0.28f - 59.5f;
		return Mathf.Max(oct, sideFacet);
	}

	private static float TopHudWinterIceSdf(Vector2 p)
	{
		float waveTop = p.Y < -6f ? 0.55f * Mathf.Sin(p.X * 0.17f + 0.5f) : 0f;
		float block = OctagonalBevelSdf(new Vector2(p.X, p.Y + waveTop), new Vector2(59.2f, 18.4f), 6.5f);
		return block;
	}

	private static float CircleSdf(Vector2 pxPos, float cx, float cy, float r) =>
		new Vector2(pxPos.X - cx, pxPos.Y - cy).Length() - r;

	private static float SmoothMin(float a, float b, float k)
	{
		float h = Mathf.Max(k - Mathf.Abs(a - b), 0.0f) / k;
		return Mathf.Min(a, b) - h * h * k * 0.25f;
	}

	private static float TopHudCloudSdf(Vector2 pxPos)
	{
		// Nube olímpica holgada sobre 136x48: núcleo rectangular amplio para que el texto respire y ondas suaves 360°
		float rectCore = RoundedBoxSdf(pxPos - new Vector2(68.0f, 24.5f), new Vector2(58.0f, 17.0f), 13.0f);

		float domeL = CircleSdf(pxPos, 28.0f, 15.0f, 11.4f);
		float domeCL = CircleSdf(pxPos, 54.0f, 13.8f, 12.2f);
		float domeCR = CircleSdf(pxPos, 82.0f, 13.8f, 12.2f);
		float domeR = CircleSdf(pxPos, 108.0f, 15.0f, 11.4f);

		float botL = CircleSdf(pxPos, 29.0f, 33.4f, 11.0f);
		float botCL = CircleSdf(pxPos, 55.0f, 34.2f, 11.6f);
		float botCR = CircleSdf(pxPos, 81.0f, 34.2f, 11.6f);
		float botR = CircleSdf(pxPos, 107.0f, 33.4f, 11.0f);

		float leftPuff = CircleSdf(pxPos, 16.5f, 24.5f, 14.8f);
		float rightPuff = CircleSdf(pxPos, 119.5f, 24.5f, 14.8f);

		float topCrown = SmoothMin(SmoothMin(domeL, domeCL, 4.4f), SmoothMin(domeCR, domeR, 4.4f), 4.4f);
		float botBelly = SmoothMin(SmoothMin(botL, botCL, 4.4f), SmoothMin(botCR, botR, 4.4f), 4.4f);
		float sides = SmoothMin(leftPuff, rightPuff, 2.0f);
		float cloudShell = SmoothMin(SmoothMin(topCrown, botBelly, 4.2f), sides, 4.2f);
		return SmoothMin(rectCore, cloudShell, 3.6f);
	}

	private static float TopHudEndlessPlaqueSdf(Vector2 p)
	{
		return RoundedBoxSdf(p, new Vector2(59.0f, 18.2f), 10.5f);
	}

	private static float EvalTopHudBiomeSdf(string resolvedBiome, Vector2 pxPos)
	{
		Vector2 p = pxPos - new Vector2(61.0f, 21.0f);
		return resolvedBiome switch
		{
			"sakura" => TopHudSakuraMokkoSdf(p),
			"autumn" => TopHudCanyonRockSdf(p),
			"burrow" => TopHudBurrowStoneSdf(p),
			"winter" => TopHudWinterIceSdf(p),
			"celestial" => TopHudCloudSdf(pxPos),
			"endless_twilight" => TopHudEndlessPlaqueSdf(p),
			_ => TopHudSpringPlankSdf(p)
		};
	}

	private static float Hash2D(float x, float y)
	{
		float dot = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f;
		return dot - Mathf.Floor(dot);
	}

	private static Color ApplyButtonStateShift(Color c, float lightShift, bool isDisabled)
	{
		if (isDisabled)
		{
			Color slate = new(0.36f, 0.39f, 0.45f, 1.0f);
			return c.Lerp(slate, 0.54f).Darkened(0.10f);
		}
		if (lightShift > 0.001f)
			return c.Lightened(lightShift);
		if (lightShift < -0.001f)
			return c.Darkened(-lightShift);
		return c;
	}

	private static Color ShadeTopHudBiomePixel(
		string resolvedBiome,
		int x, int y, int w, int h,
		float sdf, float outFrac,
		bool isToolRow, float lightShift, bool isPressed, bool isDisabled)
	{
		float uNorm = x / (float)(w - 1);
		float vNorm = y / (float)(h - 1);
		float innerDist = Mathf.Max(0.0f, -sdf - 1.9f);
		float diag = 0.24f * uNorm + 0.76f * vNorm;
		int topShift = isPressed ? 2 : 0;

		Color bodyCol;
		Color outlineCol;

		switch (resolvedBiome)
		{
			case "sakura":
			{
				Color baseCol = isToolRow ? new Color("A64466") : new Color("8E3553");
				Color darkCol = isToolRow ? new Color("7D2C49") : new Color("662039");
				Color lightCol = isToolRow ? new Color("C25C80") : new Color("AB4D6D");
				Color goldFillet = new("F2CA74");
				Color topBevel = new("FFC4DA");
				Color botBevel = new("4A1528");
				outlineCol = new Color("260914");

				bodyCol = baseCol.Lerp(lightCol, Mathf.Clamp((0.40f - vNorm) / 0.40f, 0f, 1f) * 0.28f);
				bodyCol = bodyCol.Lerp(darkCol, Mathf.Clamp((vNorm - 0.62f) / 0.38f, 0f, 1f) * 0.38f);
				// Satinado diagonal papel washi
				float washi = Mathf.Sin(x * 0.85f + y * 0.42f) * Mathf.Sin(x * 0.38f - y * 0.88f);
				bodyCol = washi > 0f ? bodyCol.Lerp(lightCol, washi * 0.06f) : bodyCol.Lerp(darkCol, -washi * 0.06f);

				if (y >= h - 5 - (isPressed ? 0 : 2))
					bodyCol = botBevel;
				else if (y <= 4 + topShift && innerDist > 2.2f)
					bodyCol = bodyCol.Lerp(topBevel, 0.55f);

				// Doble filete interior dorado maki-e
				if (innerDist >= 1.2f && innerDist <= 2.5f && !isDisabled)
					bodyCol = bodyCol.Lerp(goldFillet, 0.78f);
				break;
			}

			case "autumn":
			{
				Color baseCol = isToolRow ? new Color("C76B35") : new Color("B35932");
				Color strataWarm = new("E08A4F");
				Color strataDeep = isToolRow ? new Color("96431D") : new Color("8A3818");
				Color strataDark = new("752E14");
				Color topBevel = new("F2B07E");
				Color botBevel = new("57210E");
				outlineCol = new Color("2B1006");

				// Estratos geológicos oblicuos de arenisca
				float strataWave = Mathf.Sin((y * 0.38f + x * 0.052f) + Mathf.Sin(x * 0.09f) * 0.55f);
				if (strataWave > 0.35f)
					bodyCol = baseCol.Lerp(strataWarm, (strataWave - 0.35f) * 0.55f);
				else if (strataWave < -0.25f)
					bodyCol = baseCol.Lerp(strataDeep, (-strataWave - 0.25f) * 0.58f);
				else
					bodyCol = baseCol;

				if (Mathf.Abs(y - 29.0f - Mathf.Sin(x * 0.07f) * 1.6f) < 1.2f)
					bodyCol = bodyCol.Lerp(strataDark, 0.36f);

				// Textura mineral granulada sutil de arenisca
				float grain = Hash2D(x, y) - 0.5f;
				bodyCol = grain > 0f ? bodyCol.Lerp(strataWarm, grain * 0.14f) : bodyCol.Lerp(strataDark, -grain * 0.16f);

				// Grietas cortas desde las 4 muescas cinceladas
				float crackTopL = Mathf.Abs((x - 26f) - (y - 3f) * 0.55f);
				float crackTopR = Mathf.Abs((x - 95f) + (y - 3f) * 0.45f);
				if ((y < 10 && crackTopL < 0.75f) || (y < 9 && crackTopR < 0.75f))
					bodyCol = bodyCol.Lerp(outlineCol, 0.45f);

				if (y >= h - 5 - (isPressed ? 0 : 2) || (innerDist < 1.8f && vNorm > 0.58f))
					bodyCol = bodyCol.Lerp(botBevel, 0.85f);
				else if (y <= 5 + topShift || (innerDist < 2.2f && diag < 0.48f))
					bodyCol = bodyCol.Lerp(topBevel, 0.64f);
				break;
			}

			case "burrow":
			{
				Color baseCol = isToolRow ? new Color("26244A") : new Color("1D333D");
				Color basaltDark = new("111C26");
				Color cyanVein = new("42FFF2");
				Color violetVein = new("B884FF");
				Color topSpec = isToolRow ? new Color("B58CFF") : new Color("68E8DD");
				outlineCol = new Color("070D14");

				bodyCol = baseCol.Lerp(basaltDark, Mathf.Clamp((vNorm - 0.50f) / 0.50f, 0f, 1f) * 0.52f);
				float stoneNoise = Hash2D(Mathf.Floor(x * 0.5f), Mathf.Floor(y * 0.5f));
				bodyCol = bodyCol.Lerp(basaltDark, stoneNoise * 0.14f);

				// Vetas internas bioluminiscentes en los flancos (centro despejado para el texto)
				if (uNorm < 0.25f || uNorm > 0.75f)
				{
					float vein1 = Mathf.Abs((y - 18f) - Mathf.Sin(x * 0.22f) * 6.5f);
					float vein2 = Mathf.Abs((y - 26f) + Mathf.Cos(x * 0.19f) * 5.0f);
					if (vein1 < 1.35f)
					{
						float glow = (1.35f - vein1) / 1.35f;
						bodyCol = bodyCol.Lerp(uNorm < 0.5f ? cyanVein : violetVein, glow * 0.65f);
					}
					else if (vein2 < 1.15f)
					{
						float glow = (1.15f - vein2) / 1.15f;
						bodyCol = bodyCol.Lerp(uNorm < 0.5f ? violetVein : cyanVein, glow * 0.45f);
					}
				}

				if (y >= h - 5 - (isPressed ? 0 : 2))
					bodyCol = new Color("0D1721");
				else if (innerDist <= 1.8f && vNorm < 0.50f)
					bodyCol = bodyCol.Lerp(topSpec, 0.72f);
				else if (y <= 4 + topShift)
					bodyCol = bodyCol.Lerp(topSpec, 0.36f);
				break;
			}

			case "winter":
			{
				Color baseCol = isToolRow ? new Color("387096") : new Color("4682A6");
				Color prismLight = new("8ED5F7");
				Color prismDark = new("29587A");
				Color frostWhite = new("F2FBFF");
				Color frostBlue = new("C4EBFF");
				Color botDeep = new("1D425E");
				outlineCol = new Color("10283B");

				// Facetas diagonales de refracción cristalina
				float facet = uNorm * 1.45f + vNorm * 0.75f;
				float band = facet - Mathf.Floor(facet * 2.5f) / 2.5f;
				if (band < 0.12f)
					bodyCol = baseCol.Lerp(prismLight, 0.34f);
				else if (band > 0.28f)
					bodyCol = baseCol.Lerp(prismDark, 0.28f);
				else
					bodyCol = baseCol;

				// Sombra de profundidad inferior de hielo
				bodyCol = bodyCol.Lerp(botDeep, Mathf.Clamp((vNorm - 0.68f) / 0.32f, 0f, 1f) * 0.58f);

				// Escarcha y nieve acumulada en los 5-6px superiores con borde ondulado
				float snowFloor = 6.2f + Mathf.Sin(x * 0.20f) * 1.15f + Mathf.Cos(x * 0.43f) * 0.55f + (isPressed ? 1.0f : 0.0f);
				if (y < snowFloor)
				{
					float blend = Mathf.Clamp((snowFloor - y) / 2.0f, 0f, 1f);
					Color frostCol = y <= 3.5f ? frostWhite : frostBlue;
					bodyCol = bodyCol.Lerp(frostCol, blend * 0.92f);
				}
				else if (y >= h - 5 - (isPressed ? 0 : 2))
				{
					bodyCol = botDeep;
				}
				break;
			}

			case "celestial":
			{
				Color crestWhite = new("FFFFFF");
				Color bodyIvory = isToolRow ? new Color("F9F1DC") : new Color("FCF6E6");
				Color shadowCream = new("E3D1AE");
				Color champagneBase = new("CCA964");
				Color goldRimGlow = new("FFE98C");
				outlineCol = new Color("BD8816"); // Ribete exterior continuo de Oro Olímpico

				// Sombreado volumétrico esponjoso 360° siguiendo la curvatura de la nube cúmulo
				float puffLight = Mathf.Clamp(1.0f - vNorm * 1.12f, 0f, 1f);
				bodyCol = bodyIvory.Lerp(crestWhite, puffLight * 0.78f);

				float lowerCloudShade = Mathf.Clamp((vNorm - 0.54f) / 0.46f, 0f, 1f);
				bodyCol = bodyCol.Lerp(shadowCream, lowerCloudShade * 0.62f);

				if (vNorm > 0.76f && innerDist > 1.2f)
					bodyCol = bodyCol.Lerp(champagneBase, (vNorm - 0.76f) / 0.24f * 0.42f);

				// Aureola interior dorada abrazando todo el perímetro curvo
				if (innerDist <= 2.1f && !isDisabled)
					bodyCol = bodyCol.Lerp(goldRimGlow, (2.1f - innerDist) / 2.1f * 0.70f);
				break;
			}

			case "endless_twilight":
			{
				Color baseCol = isToolRow ? new Color("2D1D47") : new Color("231638");
				Color darkCol = isToolRow ? new Color("1C1130") : new Color("160D26");
				Color lightCol = isToolRow ? new Color("422C66") : new Color("352354");
				Color topSheen = isToolRow ? new Color("8563B8") : new Color("6C4D9E");
				Color goldFillet = new("E8A658");
				Color darkSeam = new("10081C");
				outlineCol = new Color("C87434"); // Cobre crepuscular armónico con los bordes del Modo Infinito

				// Gradiente vertical satinado en armonía con el morado/índigo nocturno (#1A1224 / #261A36)
				bodyCol = baseCol.Lerp(lightCol, Mathf.Clamp((0.46f - vNorm) / 0.46f, 0f, 1f) * 0.42f);
				bodyCol = bodyCol.Lerp(darkCol, Mathf.Clamp((vNorm - 0.56f) / 0.44f, 0f, 1f) * 0.62f);

				// Reflejo estelar diagonal suave
				float diagGloss = Mathf.Max(0f, 1f - Mathf.Abs((uNorm - vNorm * 0.5f) - 0.25f) * 3.2f);
				bodyCol = bodyCol.Lerp(lightCol, diagGloss * 0.14f);

				if (y <= 5 + topShift && innerDist > 2.2f)
					bodyCol = bodyCol.Lerp(topSheen, 0.44f);
				else if (y >= h - 6 - (isPressed ? 0 : 1) && innerDist > 2.0f)
					bodyCol = darkCol;

				if (innerDist < 0.8f)
					bodyCol = bodyCol.Lerp(darkSeam, 0.70f);
				else if (innerDist >= 0.8f && innerDist <= 2.1f && !isDisabled)
					bodyCol = bodyCol.Lerp(goldFillet, 0.58f);
				break;
			}

			default:
			{
				// spring: Tablilla de madera de granja artesanal con nudos botánicos
				Color baseCol = isToolRow ? new Color("598249") : new Color("87603C");
				Color grainDark = isToolRow ? new Color("3F6332") : new Color("664326");
				Color grainLight = isToolRow ? new Color("78A664") : new Color("A3784E");
				Color topBevel = isToolRow ? new Color("AEE089") : new Color("D9B584");
				Color botBevel = isToolRow ? new Color("2E4A22") : new Color("4A311A");
				outlineCol = new Color("24170B");

				bodyCol = baseCol.Lerp(grainLight, Mathf.Clamp((0.40f - diag) / 0.40f, 0f, 1f) * 0.30f);
				bodyCol = bodyCol.Lerp(grainDark, Mathf.Clamp((vNorm - 0.60f) / 0.40f, 0f, 1f) * 0.38f);

				// Anillos de nudos botánicos en los extremos izquierdo y derecho
				float knotL = new Vector2((x - 16f) * 0.55f, y - 22f).Length();
				float knotR = new Vector2((x - 106f) * 0.55f, y - 20f).Length();
				if (knotL < 7.5f)
					bodyCol = bodyCol.Lerp(grainDark, (0.5f + 0.5f * Mathf.Sin(knotL * 1.4f)) * 0.22f);
				else if (knotR < 7.5f)
					bodyCol = bodyCol.Lerp(grainDark, (0.5f + 0.5f * Mathf.Sin(knotR * 1.4f)) * 0.22f);

				float grainWave = Mathf.Abs((y - 16f) - Mathf.Sin(x * 0.045f + 0.3f) * 1.8f);
				if (grainWave < 1.2f)
					bodyCol = bodyCol.Lerp(grainDark, 0.14f);

				if (y >= h - 5 - (isPressed ? 0 : 2))
					bodyCol = botBevel;
				else if (y <= 4 + topShift)
					bodyCol = bodyCol.Lerp(topBevel, 0.72f);
				break;
			}
		}

		bodyCol = ApplyButtonStateShift(bodyCol, lightShift, isDisabled);
		Color shiftedOutline = ApplyButtonStateShift(outlineCol, lightShift * 0.25f, isDisabled);
		return outFrac > 0.001f ? bodyCol.Lerp(shiftedOutline, outFrac) : bodyCol;
	}

	private static StyleBoxTexture CreateTopHudButtonStyleBox(
		string cacheKey,
		string resolvedBiome,
		bool isToolRow,
		float lightShift,
		bool isPressed,
		bool isDisabled)
	{
		if (PlankCache.TryGetValue(cacheKey, out StyleBoxTexture cached) && cached != null)
			return cached;

		bool isCloud = resolvedBiome == "celestial";
		int resScale = isCloud ? 2 : 1;
		int logicalW = isCloud ? 136 : 122;
		int logicalH = isCloud ? 48 : 42;
		int w = logicalW * resScale;
		int h = logicalH * resScale;
		float invScale = 1.0f / resScale;
		Image img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);

		for (int y = 0; y < h; y++)
		{
			for (int x = 0; x < w; x++)
			{
				float covSum = 0f;
				float outSum = 0f;
				float sdfSum = 0f;
				for (int sy = 0; sy < 2; sy++)
				{
					float py = (y + 0.25f + sy * 0.5f) * invScale;
					for (int sx = 0; sx < 2; sx++)
					{
						float px = (x + 0.25f + sx * 0.5f) * invScale;
						float s = EvalTopHudBiomeSdf(resolvedBiome, new Vector2(px, py));
						sdfSum += s;
						if (s <= 0f)
						{
							covSum += 1f;
							if (s > -1.9f)
								outSum += 1f;
						}
					}
				}

				if (covSum <= 0.001f)
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
					continue;
				}

				float edgeAlpha = covSum * 0.25f;
				float outFrac = outSum / covSum;
				float sdf = sdfSum * 0.25f;

				int lx = Mathf.Clamp((int)(x * invScale), 0, logicalW - 1);
				int ly = Mathf.Clamp((int)(y * invScale), 0, logicalH - 1);
				Color col = ShadeTopHudBiomePixel(resolvedBiome, lx, ly, logicalW, logicalH, sdf, outFrac, isToolRow, lightShift, isPressed, isDisabled);
				img.SetPixel(x, y, new Color(col.R, col.G, col.B, edgeAlpha));
			}
		}

		img.GenerateMipmaps();
		ImageTexture tex = ImageTexture.CreateFromImage(img);
		StyleBoxTexture style = new StyleBoxTexture
		{
			Texture = tex,
			TextureMarginLeft = isCloud ? 0 : 18,
			TextureMarginRight = isCloud ? 0 : 18,
			TextureMarginTop = isCloud ? 0 : 10,
			TextureMarginBottom = isCloud ? 0 : 10,
			ContentMarginLeft = isCloud ? 16 : 10,
			ContentMarginRight = isCloud ? 16 : 10,
			ContentMarginTop = isCloud ? (isPressed ? 10 : 8) : (isPressed ? 7 : 5),
			ContentMarginBottom = isCloud ? (isPressed ? 8 : 10) : (isPressed ? 5 : 7)
		};

		PlankCache[cacheKey] = style;
		return style;
	}

	public static void ApplyCustomWoodPlankButtonTheme(
		Button button,
		string cachePrefix,
		Color baseWood,
		Color grainDark,
		Color grainLight,
		Color topBevel,
		Color bottomBevel,
		Color outline,
		int fontSize,
		bool playDefaultClick = true,
		bool animateScale = true)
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

		Color slate = new(0.30f, 0.32f, 0.38f, 1.0f);
		Color disabledBase = baseWood.Lerp(slate, 0.56f).Darkened(0.16f);
		Color disabledOutline = outline.Lerp(slate, 0.42f).Darkened(0.18f);
		StyleBoxTexture disabled = CreateWoodPlankStyleBox(
			$"{cachePrefix}_disabled",
			baseWood: disabledBase,
			grainDark: disabledBase.Darkened(0.14f),
			grainLight: disabledBase.Lightened(0.08f),
			topBevel: disabledBase.Lightened(0.16f),
			bottomBevel: disabledBase.Darkened(0.28f),
			outlineCol: disabledOutline,
			isPressed: true);

		button.AddThemeStyleboxOverride("normal", normal);
		button.AddThemeStyleboxOverride("hover", hover);
		button.AddThemeStyleboxOverride("pressed", pressed);
		button.AddThemeStyleboxOverride("focus", hover);
		button.AddThemeStyleboxOverride("disabled", disabled);

		Color titleTextColor = new(1.0f, 0.97f, 0.89f, 1.0f);
		Color titleOutlineColor = new(outline.R * 0.78f, outline.G * 0.78f, outline.B * 0.78f, 0.94f);

		button.AddThemeFontOverride("font", GetMenuPlankBoldFont());
		button.AddThemeFontSizeOverride("font_size", fontSize);
		button.AddThemeColorOverride("font_color", titleTextColor);
		button.AddThemeColorOverride("font_focus_color", titleTextColor);
		button.AddThemeColorOverride("font_hover_color", titleTextColor.Lightened(0.12f));
		button.AddThemeColorOverride("font_pressed_color", titleTextColor.Darkened(0.06f));
		button.AddThemeColorOverride("font_hover_pressed_color", titleTextColor.Darkened(0.06f));
		button.AddThemeColorOverride("font_disabled_color", new Color(0.84f, 0.86f, 0.90f, 0.56f));
		button.AddThemeColorOverride("font_outline_color", titleOutlineColor);
		button.AddThemeConstantOverride("outline_size", 4);

		button.AddThemeColorOverride("icon_normal_color", Colors.White);
		button.AddThemeColorOverride("icon_hover_color", new Color(1.08f, 1.08f, 1.08f, 1f));
		button.AddThemeColorOverride("icon_pressed_color", new Color(0.92f, 0.92f, 0.92f, 1f));
		button.AddThemeColorOverride("icon_disabled_color", new Color(1f, 1f, 1f, 0.45f));

		AttachButtonJuice(button, 1.035f, overrideFont: false, playDefaultClick: playDefaultClick, animateScale: animateScale);
	}

	/// <summary>Agrega micro-animaciones de escala y respuesta táctil y sonora a cualquier botón.</summary>
	public static void AttachButtonJuice(
		Button button,
		float hoverScale = 1.03f,
		bool overrideFont = true,
		bool playDefaultClick = true,
		bool animateScale = true)
	{
		if (button == null)
			return;

		button.SetMeta("play_default_click", playDefaultClick);
		button.SetMeta("animate_scale", animateScale);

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
			if (button.GetMeta("animate_scale", true).AsBool())
			{
				Tween t = button.CreateTween();
				t.TweenProperty(button, "scale", new Vector2(hoverScale, hoverScale), 0.11f)
					.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
			}
		};

		button.MouseExited += () =>
		{
			button.PivotOffset = button.Size * 0.5f;
			if (button.GetMeta("animate_scale", true).AsBool())
			{
				Tween t = button.CreateTween();
				t.TweenProperty(button, "scale", Vector2.One, 0.13f)
					.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
			}
		};

		button.ButtonDown += () =>
		{
			if (button.Disabled)
				return;
			if (button.GetMeta("play_default_click", true).AsBool())
				AudioManager.PlayRandomVariant("sfx_ui_click", 4, 0.008f);
			button.PivotOffset = button.Size * 0.5f;
			if (button.GetMeta("animate_scale", true).AsBool())
			{
				Tween t = button.CreateTween();
				t.TweenProperty(button, "scale", new Vector2(0.97f, 0.97f), 0.05f);
			}
		};

		button.ButtonUp += () =>
		{
			if (button.Disabled)
				return;
			button.PivotOffset = button.Size * 0.5f;
			if (button.GetMeta("animate_scale", true).AsBool())
			{
				Tween t = button.CreateTween();
				t.TweenProperty(button, "scale", new Vector2(hoverScale, hoverScale), 0.09f);
			}
		};
	}

	private static string NormalizeTileBiomeId(string biomeId)
	{
		string raw = string.IsNullOrEmpty(biomeId) ? BiomeController.ActiveProfile.Id : biomeId;
		return string.IsNullOrEmpty(raw) ? "spring" : raw;
	}

	private static Image LoadBiomeCropIconImage(string cropName, string biomeId, int targetSizePx)
	{
		string resolvedBiome = NormalizeTileBiomeId(biomeId);
		string iconFile = cropName == "cassava" ? "icon_cassava.png" : "icon_carrot.png";
		string biomeIconPath = $"res://assets/tiles/{resolvedBiome}/{iconFile}";

		if (ResourceLoader.Exists(biomeIconPath) || System.IO.File.Exists(ProjectSettings.GlobalizePath(biomeIconPath)))
		{
			if (BiomeController.LoadTextureResilient(biomeIconPath) is Texture2D tex)
			{
				Image img = (Image)tex.GetImage()?.Duplicate();
				if (img != null && img.GetWidth() > 0 && img.GetHeight() > 0)
				{
					if (img.GetFormat() != Image.Format.Rgba8)
						img.Convert(Image.Format.Rgba8);
					if (img.GetWidth() != targetSizePx || img.GetHeight() != targetSizePx)
						img.Resize(targetSizePx, targetSizePx, Image.Interpolation.Lanczos);
					return img;
				}
			}
		}

		string fallbackIconPath = $"res://assets/tiles/spring/{iconFile}";
		if (BiomeController.LoadTextureResilient(fallbackIconPath) is Texture2D fallbackTex)
		{
			Image img = (Image)fallbackTex.GetImage()?.Duplicate();
			if (img != null && img.GetWidth() > 0 && img.GetHeight() > 0)
			{
				if (img.GetFormat() != Image.Format.Rgba8)
					img.Convert(Image.Format.Rgba8);
				if (img.GetWidth() != targetSizePx || img.GetHeight() != targetSizePx)
					img.Resize(targetSizePx, targetSizePx, Image.Interpolation.Lanczos);
				return img;
			}
		}
		return null;
	}

	/// <summary>
	/// Devuelve un icono nítido HiDPI con mipmaps y cacheado en O(1) del cultivo adaptado al bioma activo
	/// para los botones del Puesto de Trueque.
	/// </summary>
	public static Texture2D GetCropIconTexture(string cropName, int sizePx = 128, string biomeId = null)
	{
		int effectiveSize = sizePx < 64 ? 128 : sizePx;
		string resolvedBiome = NormalizeTileBiomeId(biomeId);
		string key = $"{resolvedBiome}_{cropName}_{effectiveSize}";
		if (CropIconCache.TryGetValue(key, out Texture2D cached) && cached != null)
			return cached;

		Image img = LoadBiomeCropIconImage(cropName, resolvedBiome, effectiveSize);
		if (img == null)
			return null;

		img.GenerateMipmaps();
		ImageTexture tex = ImageTexture.CreateFromImage(img);
		CropIconCache[key] = tex;
		return tex;
	}

	/// <summary>
	/// Devuelve un icono compuesto HiDPI (268x128 por defecto) combinando zanahoria (+x) y yuca (-x)
	/// del bioma activo para el botón protagonista "Par Nulo (+x / -x)".
	/// </summary>
	public static Texture2D GetNullPairIconTexture(int sizePx = 128, string biomeId = null)
	{
		int effectiveSize = sizePx < 64 ? 128 : sizePx;
		string resolvedBiome = NormalizeTileBiomeId(biomeId);
		string key = $"{resolvedBiome}_null_pair_{effectiveSize}";
		if (CropIconCache.TryGetValue(key, out Texture2D cached) && cached != null)
			return cached;

		Image carrot = LoadBiomeCropIconImage("carrot", resolvedBiome, effectiveSize);
		Image cassava = LoadBiomeCropIconImage("cassava", resolvedBiome, effectiveSize);
		if (carrot == null && cassava == null)
			return null;

		const int gap = 12;
		int width = effectiveSize * 2 + gap;
		Image combined = Image.CreateEmpty(width, effectiveSize, false, Image.Format.Rgba8);
		if (carrot != null)
			combined.BlitRect(carrot, new Rect2I(0, 0, effectiveSize, effectiveSize), new Vector2I(0, 0));
		if (cassava != null)
			combined.BlitRect(cassava, new Rect2I(0, 0, effectiveSize, effectiveSize), new Vector2I(effectiveSize + gap, 0));

		combined.GenerateMipmaps();
		ImageTexture tex = ImageTexture.CreateFromImage(combined);
		CropIconCache[key] = tex;
		return tex;
	}

	// =========================================================================
	// ATLAS HD SSAA 2x2: MEDALLONES DEL MAPA, CANDADO BOTÁNICO E IDENTIDAD DOCENTE
	// =========================================================================

	private static Color BlendOver(Color dst, Color src)
	{
		float sa = Mathf.Clamp(src.A, 0f, 1f);
		if (sa <= 0.0005f)
			return dst;
		float da = Mathf.Clamp(dst.A, 0f, 1f);
		float outA = sa + da * (1f - sa);
		if (outA <= 0.0005f)
			return new Color(0f, 0f, 0f, 0f);
		float r = (src.R * sa + dst.R * da * (1f - sa)) / outA;
		float g = (src.G * sa + dst.G * da * (1f - sa)) / outA;
		float b = (src.B * sa + dst.B * da * (1f - sa)) / outA;
		return new Color(r, g, b, outA);
	}

	private static float CoverageFromSdf(float sdf, float feather = 1.0f) =>
		Mathf.Clamp(0.5f - sdf / Mathf.Max(0.25f, feather), 0f, 1f);

	private static float SegmentSdf(Vector2 p, Vector2 a, Vector2 b)
	{
		Vector2 pa = p - a;
		Vector2 ba = b - a;
		float denom = ba.LengthSquared();
		float h = denom > 0.00001f ? Mathf.Clamp(pa.Dot(ba) / denom, 0f, 1f) : 0f;
		return (pa - ba * h).Length();
	}

	private static float BotanicalLeafSdf(Vector2 p, Vector2 root, Vector2 dir, float len, float halfWidth)
	{
		Vector2 fwd = dir.Normalized();
		Vector2 side = new(-fwd.Y, fwd.X);
		Vector2 rel = p - root;
		float u = rel.Dot(fwd);
		float v = MathF.Abs(rel.Dot(side));
		float t = Mathf.Clamp(u / MathF.Max(1f, len), 0f, 1f);
		float widthAtT = halfWidth * MathF.Sin(t * MathF.PI) * (1.12f - 0.18f * t);
		if (u < 0f)
			return (p - root).Length();
		if (u > len)
			return (p - (root + fwd * len)).Length();
		return v - widthAtT;
	}

	private static float Star5Sdf(Vector2 p, float rOuter, float rInner)
	{
		const int n = 10;
		Span<Vector2> v = stackalloc Vector2[n];
		for (int i = 0; i < n; i++)
		{
			float ang = -MathF.PI * 0.5f + i * (MathF.PI / 5f);
			float rad = (i & 1) == 0 ? rOuter : rInner;
			v[i] = new Vector2(MathF.Cos(ang) * rad, MathF.Sin(ang) * rad);
		}

		float dSq = float.MaxValue;
		bool inside = false;
		for (int i = 0, j = n - 1; i < n; j = i++)
		{
			Vector2 a = v[j];
			Vector2 b = v[i];
			Vector2 ab = b - a;
			float denom = ab.LengthSquared();
			float h = denom > 0.00001f ? Mathf.Clamp((p - a).Dot(ab) / denom, 0f, 1f) : 0f;
			dSq = MathF.Min(dSq, (p - (a + ab * h)).LengthSquared());

			if ((a.Y > p.Y) != (b.Y > p.Y))
			{
				float intersectX = (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X;
				if (p.X < intersectX)
					inside = !inside;
			}
		}

		float d = MathF.Sqrt(dSq);
		return inside ? -d : d;
	}

	/// <summary>
	/// Medallón HD (128x128 SSAA 2x2) para los nodos del mapa (radián lógico 46 sobre 128).
	/// </summary>
	public static Texture2D GetMapMedallionTexture(int biomeIdx, bool isUnlocked, bool isHovered, Color accentCol, Color borderCol)
	{
		int key = (biomeIdx << 2) | (isUnlocked ? 2 : 0) | (isHovered ? 1 : 0);
		if (MapMedallionCache.TryGetValue(key, out Texture2D cached) && cached != null)
			return cached;

		const int size = 128;
		const float cx = 64f;
		const float cy = 60f;
		const float outerR = 46f;
		const float innerR = 37.2f;

		Color effectiveBorder = isUnlocked ? borderCol : new Color("454B54");
		Color rimFill = !isUnlocked
			? new Color("D7DDE5")
			: (biomeIdx == 4 ? new Color("EFF8FF") : new Color("FFFDF7"));
		Color faceBase = isUnlocked
			? accentCol
			: accentCol.Darkened(0.42f).Lerp(new Color("5B636E"), 0.72f);
		if (isHovered)
			faceBase = faceBase.Lightened(isUnlocked ? 0.11f : 0.06f);

		Color rimHighlight = rimFill.Lightened(0.18f);
		Color rimShadow = rimFill.Darkened(0.14f);
		Color faceLight = faceBase.Lightened(isUnlocked ? 0.22f : 0.14f);
		Color faceDark = faceBase.Darkened(isUnlocked ? 0.24f : 0.22f);
		Color pedDark = effectiveBorder.Darkened(0.16f);

		Image img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);

		for (int y = 0; y < size; y++)
		{
			for (int x = 0; x < size; x++)
			{
				Color acc = new(0f, 0f, 0f, 0f);
				for (int sy = 0; sy < 2; sy++)
				{
					float py = y + 0.25f + sy * 0.5f;
					for (int sx = 0; sx < 2; sx++)
					{
						float px = x + 0.25f + sx * 0.5f;
						Color c = new(0f, 0f, 0f, 0f);

						// 1. Sombra suave proyectada
						float dShadow = new Vector2((px - cx) / 51f, (py - (cy + 8.5f)) / 47f).Length() - 1f;
						if (dShadow < 0.08f)
						{
							float sa = Mathf.Clamp((0.08f - dShadow) / 0.22f, 0f, 1f);
							sa = sa * sa * 0.30f;
							c = BlendOver(c, new Color(0.06f, 0.04f, 0.02f, sa));
						}

						// 2. Pedestal cilíndrico 3D
						float dPed = CircleSdf(new Vector2(px, py), cx, cy + 7.2f, outerR);
						float aPed = CoverageFromSdf(dPed, 1.3f);
						if (aPed > 0.001f)
						{
							float uNorm = Mathf.Clamp((px - cx) / outerR, -1f, 1f);
							Color pedCol = effectiveBorder.Lerp(pedDark, Mathf.Abs(uNorm) * 0.45f);
							c = BlendOver(c, new Color(pedCol.R, pedCol.G, pedCol.B, aPed));
						}

						// 3. Aro exterior esmaltado con contorno suave
						float dRim = CircleSdf(new Vector2(px, py), cx, cy, outerR);
						float aRim = CoverageFromSdf(dRim, 1.3f);
						if (aRim > 0.001f)
						{
							float vGrad = Mathf.Clamp((py - (cy - outerR)) / (outerR * 2f), 0f, 1f);
							Color rimCol = rimHighlight.Lerp(rimShadow, vGrad * 0.72f);
							if (dRim > -3.4f)
							{
								float strokeT = CoverageFromSdf(-dRim - 3.4f, 1.1f);
								rimCol = rimCol.Lerp(effectiveBorder, 1f - strokeT);
							}
							c = BlendOver(c, new Color(rimCol.R, rimCol.G, rimCol.B, aRim));
						}

						// 4. Disco interior volumétrico + brillo especular
						float dFace = CircleSdf(new Vector2(px, py), cx, cy, innerR);
						float aFace = CoverageFromSdf(dFace, 1.25f);
						if (aFace > 0.001f)
						{
							float radial = Mathf.Clamp(new Vector2(px - (cx - 7f), py - (cy - 10f)).Length() / (innerR * 1.45f), 0f, 1f);
							Color fCol = faceLight.Lerp(faceDark, radial * radial * 0.85f);

							// Bisel interior suave
							if (dFace > -2.4f)
							{
								float inBevel = CoverageFromSdf(-dFace - 2.4f, 1.0f);
								fCol = fCol.Lerp(effectiveBorder.Darkened(0.08f), (1f - inBevel) * 0.85f);
							}

							// Brillo especular superior izquierdo
							float dGloss = CircleSdf(new Vector2(px, py), cx - 10.5f, cy - 12.0f, innerR * 0.43f);
							float aGloss = CoverageFromSdf(dGloss, 3.2f) * (isUnlocked ? 0.24f : 0.12f);
							fCol = BlendOver(fCol, new Color(1f, 1f, 1f, aGloss));

							c = BlendOver(c, new Color(fCol.R, fCol.G, fCol.B, aFace));
						}

						acc.R += c.R * c.A;
						acc.G += c.G * c.A;
						acc.B += c.B * c.A;
						acc.A += c.A;
					}
				}

				if (acc.A > 0.001f)
				{
					float inv = 1f / acc.A;
					img.SetPixel(x, y, new Color(acc.R * inv, acc.G * inv, acc.B * inv, acc.A * 0.25f));
				}
				else
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
				}
			}
		}

		img.GenerateMipmaps();
		ImageTexture tex = ImageTexture.CreateFromImage(img);
		MapMedallionCache[key] = tex;
		return tex;
	}

	/// <summary>
	/// Insignia candado botánico SSAA 2x2 (64x64): medalla pergamino con candado escudo en latón y brote verde.
	/// </summary>
	public static Texture2D GetMapBotanicalLockBadgeTexture()
	{
		if (_mapBotanicalLockTex != null)
			return _mapBotanicalLockTex;

		const int size = 64;
		Image img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);

		Color badgeEdge = new("454B54");
		Color badgeCreamTop = new("FAF8F3");
		Color badgeCreamBot = new("E4E9EF");
		Color shackleDark = new("4A4D56");
		Color shackleLit = new("A6B0BD");
		Color brassTop = new("F6CB5B");
		Color brassBot = new("C9851C");
		Color brassOutline = new("54360B");
		Color keyholeInk = new("2D1C06");
		Color leafDark = new("3E7E2B");
		Color leafLight = new("8AD15A");
		Color leafOutline = new("1D4715");

		for (int y = 0; y < size; y++)
		{
			for (int x = 0; x < size; x++)
			{
				Color acc = new(0f, 0f, 0f, 0f);
				for (int sy = 0; sy < 2; sy++)
				{
					float py = y + 0.25f + sy * 0.5f;
					for (int sx = 0; sx < 2; sx++)
					{
						float px = x + 0.25f + sx * 0.5f;
						Vector2 p = new(px, py);
						Color c = new(0f, 0f, 0f, 0f);

						// Sombra suave inferior
						float dSh = CircleSdf(p, 32f, 35.5f, 26f);
						float aSh = CoverageFromSdf(dSh, 3.5f) * 0.26f;
						c = BlendOver(c, new Color(0.06f, 0.05f, 0.04f, aSh));

						// Medalla circular
						float dDisc = CircleSdf(p, 32f, 32f, 25f);
						float aDisc = CoverageFromSdf(dDisc, 1.25f);
						if (aDisc > 0.001f)
						{
							float g = Mathf.Clamp((py - 7f) / 50f, 0f, 1f);
							Color discCol = badgeCreamTop.Lerp(badgeCreamBot, g);
							if (dDisc > -3.6f)
							{
								float t = CoverageFromSdf(-dDisc - 3.6f, 1.0f);
								discCol = discCol.Lerp(badgeEdge, 1f - t);
							}
							c = BlendOver(c, new Color(discCol.R, discCol.G, discCol.B, aDisc));
						}

						// Arco metálico del candado
						Vector2 shCenter = new(30f, 26.5f);
						float dArch;
						if (py <= shCenter.Y)
							dArch = MathF.Abs((p - shCenter).Length() - 7.5f) - 2.1f;
						else
						{
							float dL = SegmentSdf(p, new Vector2(22.5f, shCenter.Y), new Vector2(22.5f, 32f)) - 2.1f;
							float dR = SegmentSdf(p, new Vector2(37.5f, shCenter.Y), new Vector2(37.5f, 32f)) - 2.1f;
							dArch = MathF.Min(dL, dR);
						}
						float aArch = CoverageFromSdf(dArch, 1.15f);
						if (aArch > 0.001f)
						{
							float sheen = Mathf.Clamp(1f - MathF.Abs(dArch + 1.0f) / 1.4f, 0f, 1f) * (py < 24f ? 0.55f : 0.25f);
							Color aCol = shackleDark.Lerp(shackleLit, sheen);
							c = BlendOver(c, new Color(aCol.R, aCol.G, aCol.B, aArch));
						}

						// Cuerpo escudo en latón cálido
						float dBody = RoundedBoxSdf(p - new Vector2(30f, 37.8f), new Vector2(10.8f, 8.2f), 3.6f);
						float aBody = CoverageFromSdf(dBody, 1.2f);
						if (aBody > 0.001f)
						{
							float vg = Mathf.Clamp((py - 29.6f) / 16.4f, 0f, 1f);
							Color bCol = brassTop.Lerp(brassBot, vg);
							if (dBody > -2.0f)
							{
								float t = CoverageFromSdf(-dBody - 2.0f, 1.0f);
								bCol = bCol.Lerp(brassOutline, 1f - t);
							}
							// Cerradura
							float dKeyCircle = CircleSdf(p, 30f, 36.2f, 2.1f);
							float dKeySlot = SegmentSdf(p, new Vector2(30f, 36.8f), new Vector2(30f, 40.5f)) - 1.15f;
							float aKey = CoverageFromSdf(MathF.Min(dKeyCircle, dKeySlot), 0.9f);
							bCol = bCol.Lerp(keyholeInk, aKey);

							c = BlendOver(c, new Color(bCol.R, bCol.G, bCol.B, aBody));
						}

						// Brote de hoja de hiedra botánico en la esquina superior derecha del candado
						float dLeaf = BotanicalLeafSdf(p, new Vector2(36.2f, 27.6f), new Vector2(0.74f, -0.67f), 13.5f, 4.6f);
						float aLeaf = CoverageFromSdf(dLeaf, 1.15f);
						if (aLeaf > 0.001f)
						{
							float inner = CoverageFromSdf(-dLeaf - 1.4f, 0.9f);
							float vShade = Mathf.Clamp((py - 18f) / 10f, 0f, 1f);
							Color lCol = leafLight.Lerp(leafDark, vShade);
							float dVein = SegmentSdf(p, new Vector2(37.5f, 26.4f), new Vector2(44.5f, 20.0f)) - 0.55f;
							float aVein = CoverageFromSdf(dVein, 0.8f) * inner;
							lCol = lCol.Lerp(new Color("E6FAD1"), aVein * 0.72f);
							lCol = leafOutline.Lerp(lCol, inner);
							c = BlendOver(c, new Color(lCol.R, lCol.G, lCol.B, aLeaf));
						}

						acc.R += c.R * c.A;
						acc.G += c.G * c.A;
						acc.B += c.B * c.A;
						acc.A += c.A;
					}
				}

				if (acc.A > 0.001f)
				{
					float inv = 1f / acc.A;
					img.SetPixel(x, y, new Color(acc.R * inv, acc.G * inv, acc.B * inv, acc.A * 0.25f));
				}
				else
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
				}
			}
		}

		img.GenerateMipmaps();
		_mapBotanicalLockTex = ImageTexture.CreateFromImage(img);
		return _mapBotanicalLockTex;
	}

	/// <summary>
	/// Insignia Checkmark ✓ HD SSAA 2x2 (64x64) para niveles completados en el mapa.
	/// </summary>
	public static Texture2D GetMapCheckBadgeTexture(int biomeIdx, Color ringColor)
	{
		if (MapCheckBadgeCache.TryGetValue(biomeIdx, out Texture2D cached) && cached != null)
			return cached;

		const int size = 64;
		Image img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
		Color fillTop = new("35C25C");
		Color fillBot = new("1E803A");

		for (int y = 0; y < size; y++)
		{
			for (int x = 0; x < size; x++)
			{
				Color acc = new(0f, 0f, 0f, 0f);
				for (int sy = 0; sy < 2; sy++)
				{
					float py = y + 0.25f + sy * 0.5f;
					for (int sx = 0; sx < 2; sx++)
					{
						float px = x + 0.25f + sx * 0.5f;
						Vector2 p = new(px, py);
						Color c = new(0f, 0f, 0f, 0f);

						float dSh = CircleSdf(p, 32f, 35f, 24.5f);
						c = BlendOver(c, new Color(0.06f, 0.04f, 0.02f, CoverageFromSdf(dSh, 3.2f) * 0.24f));

						float dDisc = CircleSdf(p, 32f, 32f, 24f);
						float aDisc = CoverageFromSdf(dDisc, 1.25f);
						if (aDisc > 0.001f)
						{
							Color body = fillTop.Lerp(fillBot, Mathf.Clamp((py - 8f) / 48f, 0f, 1f));
							if (dDisc > -3.6f)
							{
								float t = CoverageFromSdf(-dDisc - 3.6f, 1.0f);
								body = body.Lerp(ringColor, 1f - t);
							}
							float dTick = MathF.Min(
								SegmentSdf(p, new Vector2(21.5f, 32.5f), new Vector2(28.5f, 39.5f)) - 2.8f,
								SegmentSdf(p, new Vector2(28.5f, 39.5f), new Vector2(42.5f, 24.0f)) - 2.8f);
							body = body.Lerp(Colors.White, CoverageFromSdf(dTick, 1.05f));
							c = BlendOver(c, new Color(body.R, body.G, body.B, aDisc));
						}

						acc.R += c.R * c.A;
						acc.G += c.G * c.A;
						acc.B += c.B * c.A;
						acc.A += c.A;
					}
				}

				if (acc.A > 0.001f)
				{
					float inv = 1f / acc.A;
					img.SetPixel(x, y, new Color(acc.R * inv, acc.G * inv, acc.B * inv, acc.A * 0.25f));
				}
				else
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
				}
			}
		}

		img.GenerateMipmaps();
		ImageTexture tex = ImageTexture.CreateFromImage(img);
		MapCheckBadgeCache[biomeIdx] = tex;
		return tex;
	}

	/// <summary>
	/// Insignia Estrella ★ HD SSAA 2x2 (64x64) para hitos activos de bioma en el mapa.
	/// </summary>
	public static Texture2D GetMapStarBadgeTexture(int biomeIdx, Color ringColor)
	{
		if (MapStarBadgeCache.TryGetValue(biomeIdx, out Texture2D cached) && cached != null)
			return cached;

		const int size = 64;
		Image img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
		Color starTop = new("FFE27A");
		Color starBot = new("DF971C");
		Color starEdge = new("7E4C0F");

		for (int y = 0; y < size; y++)
		{
			for (int x = 0; x < size; x++)
			{
				Color acc = new(0f, 0f, 0f, 0f);
				for (int sy = 0; sy < 2; sy++)
				{
					float py = y + 0.25f + sy * 0.5f;
					for (int sx = 0; sx < 2; sx++)
					{
						float px = x + 0.25f + sx * 0.5f;
						Vector2 p = new(px, py);
						Color c = new(0f, 0f, 0f, 0f);

						float dSh = CircleSdf(p, 32f, 35f, 24.5f);
						c = BlendOver(c, new Color(0.06f, 0.04f, 0.02f, CoverageFromSdf(dSh, 3.2f) * 0.24f));

						float dDisc = CircleSdf(p, 32f, 32f, 24f);
						float aDisc = CoverageFromSdf(dDisc, 1.25f);
						if (aDisc > 0.001f)
						{
							Color body = new("FFFDF7");
							if (dDisc > -3.5f)
							{
								float t = CoverageFromSdf(-dDisc - 3.5f, 1.0f);
								body = body.Lerp(ringColor, 1f - t);
							}
							float dStar = Star5Sdf(p - new Vector2(32f, 32.8f), 14.5f, 6.6f);
							float aStar = CoverageFromSdf(dStar, 1.05f);
							if (aStar > 0.001f)
							{
								float syNorm = Mathf.Clamp((py - 18.3f) / 26.5f, 0f, 1f);
								Color gradGold = starTop.Lerp(starBot, syNorm);
								float inner = CoverageFromSdf(-dStar - 1.55f, 0.85f);
								Color sCol = starEdge.Lerp(gradGold, inner);
								body = body.Lerp(sCol, aStar);
							}
							c = BlendOver(c, new Color(body.R, body.G, body.B, aDisc));
						}

						acc.R += c.R * c.A;
						acc.G += c.G * c.A;
						acc.B += c.B * c.A;
						acc.A += c.A;
					}
				}

				if (acc.A > 0.001f)
				{
					float inv = 1f / acc.A;
					img.SetPixel(x, y, new Color(acc.R * inv, acc.G * inv, acc.B * inv, acc.A * 0.25f));
				}
				else
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
				}
			}
		}

		img.GenerateMipmaps();
		ImageTexture tex = ImageTexture.CreateFromImage(img);
		MapStarBadgeCache[biomeIdx] = tex;
		return tex;
	}

	/// <summary>
	/// Pin clásico de mapa HD SSAA 2x2 (64x80) sin bordes pixelados.
	/// </summary>
	public static Texture2D GetMapPinTexture(bool isUnlocked)
	{
		if (isUnlocked && _mapPinUnlockedTex != null)
			return _mapPinUnlockedTex;
		if (!isUnlocked && _mapPinLockedTex != null)
			return _mapPinLockedTex;

		const int w = 64;
		const int h = 80;
		const float cx = 32f;
		const float cy = 28f;
		const float headR = 21f;
		Vector2 tip = new(cx, 72f);

		Color bodyBase = isUnlocked ? new Color("E04838") : new Color("6B7482");
		Color bodyHi = isUnlocked ? new Color("FF8B7D") : new Color("9BA4B3");
		Color bodyEdge = isUnlocked ? new Color("5C1810") : new Color("2E333B");

		// Puntos de tangencia exactos desde tip hacia círculo (cx, cy, headR)
		float dy = tip.Y - cy;
		float sinAlpha = headR / dy;
		float cosAlpha = MathF.Sqrt(MathF.Max(0.01f, 1f - sinAlpha * sinAlpha));
		Vector2 tanR = new(cx + headR * cosAlpha, cy + headR * sinAlpha);
		Vector2 tanL = new(cx - headR * cosAlpha, cy + headR * sinAlpha);

		float SignedSegDist(Vector2 p, Vector2 a, Vector2 b)
		{
			Vector2 ba = b - a;
			Vector2 pa = p - a;
			float len = ba.Length();
			Vector2 n = new(ba.Y / len, -ba.X / len);
			float side = pa.Dot(n);
			float proj = pa.Dot(ba / len);
			if (proj >= 0f && proj <= len)
				return side;
			return side > 0f ? MathF.Min((p - a).Length(), (p - b).Length()) : -MathF.Min((p - a).Length(), (p - b).Length());
		}

		Image img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);

		for (int y = 0; y < h; y++)
		{
			for (int x = 0; x < w; x++)
			{
				Color acc = new(0f, 0f, 0f, 0f);
				for (int sy = 0; sy < 2; sy++)
				{
					float py = y + 0.25f + sy * 0.5f;
					for (int sx = 0; sx < 2; sx++)
					{
						float px = x + 0.25f + sx * 0.5f;
						Vector2 p = new(px, py);
						Color c = new(0f, 0f, 0f, 0f);

						// Distancia SDF de gota invertida
						float dHead = CircleSdf(p, cx, cy, headR);
						float dCone;
						if (py > tanL.Y)
						{
							// Dentro de las tangentes de la punta
							float dEdgeL = ((tanL.Y - tip.Y) * (px - tip.X) - (tanL.X - tip.X) * (py - tip.Y)) / (tanL - tip).Length();
							float dEdgeR = ((tip.Y - tanR.Y) * (px - tanR.X) - (tip.X - tanR.X) * (py - tanR.Y)) / (tip - tanR).Length();
							dCone = MathF.Max(dEdgeL, dEdgeR);
							if (py > tip.Y)
								dCone = (p - tip).Length();
						}
						else
						{
							dCone = dHead;
						}
						float dPin = MathF.Min(dHead, py > tanL.Y ? dCone : dHead);
						if (py > cy)
						{
							float dL = MathF.Abs(((tanL.Y - tip.Y) * (px - tip.X) - (tanL.X - tip.X) * (py - tip.Y)) / (tanL - tip).Length());
							float dR = MathF.Abs(((tip.Y - tanR.Y) * (px - tanR.X) - (tip.X - tanR.X) * (py - tanR.Y)) / (tip - tanR).Length());
							float tSegL = Mathf.Clamp((p - tip).Dot(tanL - tip) / (tanL - tip).LengthSquared(), 0f, 1f);
							float tSegR = Mathf.Clamp((p - tip).Dot(tanR - tip) / (tanR - tip).LengthSquared(), 0f, 1f);
							float outsideDist = MathF.Min((p - (tip + (tanL - tip) * tSegL)).Length(), (p - (tip + (tanR - tip) * tSegR)).Length());
							bool insideTriangle = SignedSegDist(p, tip, tanL) <= 0f && SignedSegDist(p, tanR, tip) <= 0f && py >= tanL.Y;
							float dTri = insideTriangle ? -outsideDist : outsideDist;
							dPin = MathF.Min(dHead, dTri);
						}

						float aPin = CoverageFromSdf(dPin, 1.3f);
						if (aPin > 0.001f)
						{
							float dSpec = CircleSdf(p, cx - 5.2f, cy - 5.5f, headR * 0.45f);
							Color pCol = bodyBase.Lerp(bodyHi, CoverageFromSdf(dSpec, 3.0f) * 0.55f);
							if (dPin > -3.4f)
							{
								float edgeT = CoverageFromSdf(-dPin - 3.4f, 1.0f);
								pCol = pCol.Lerp(bodyEdge, 1f - edgeT);
							}

							float dHole = CircleSdf(p, cx, cy, 8.6f);
							float aHole = CoverageFromSdf(dHole, 1.1f);
							if (aHole > 0.001f)
							{
								float hBorder = CoverageFromSdf(-dHole - 2.0f, 0.9f);
								Color holeCol = bodyEdge.Lerp(IvoryCard, hBorder);
								pCol = pCol.Lerp(holeCol, aHole);
							}

							c = BlendOver(c, new Color(pCol.R, pCol.G, pCol.B, aPin));
						}

						acc.R += c.R * c.A;
						acc.G += c.G * c.A;
						acc.B += c.B * c.A;
						acc.A += c.A;
					}
				}

				if (acc.A > 0.001f)
				{
					float inv = 1f / acc.A;
					img.SetPixel(x, y, new Color(acc.R * inv, acc.G * inv, acc.B * inv, acc.A * 0.25f));
				}
				else
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
				}
			}
		}

		img.GenerateMipmaps();
		ImageTexture tex = ImageTexture.CreateFromImage(img);
		if (isUnlocked)
			_mapPinUnlockedTex = tex;
		else
			_mapPinLockedTex = tex;
		return tex;
	}

	/// <summary>
	/// Emblema dorado SSAA 2x2 de sello botánico con llave docente para el Modo Profesor.
	/// </summary>
	public static Texture2D GetProfessorEmblemTexture(int outputSize = 64)
	{
		if (_professorEmblemTex != null)
			return _professorEmblemTex;

		int size = Mathf.Max(64, outputSize);
		float sScale = size / 64f;
		Image img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);

		Color walnutCenter = new("2B1D14");
		Color brassLight = new("FCE492");
		Color brassMid = new("DDA942");
		Color brassDark = new("785212");

		for (int y = 0; y < size; y++)
		{
			for (int x = 0; x < size; x++)
			{
				Color acc = new(0f, 0f, 0f, 0f);
				for (int sy = 0; sy < 2; sy++)
				{
					float py = (y + 0.25f + sy * 0.5f) / sScale;
					for (int sx = 0; sx < 2; sx++)
					{
						float px = (x + 0.25f + sx * 0.5f) / sScale;
						Vector2 p = new(px, py);
						Color c = new(0f, 0f, 0f, 0f);

						float dMed = CircleSdf(p, 32f, 32f, 26f);
						float aMed = CoverageFromSdf(dMed, 1.25f);
						if (aMed > 0.001f)
						{
							Color mCol = walnutCenter;
							float ring = MathF.Abs(CircleSdf(p, 32f, 32f, 23.5f)) - 1.9f;
							float aRing = CoverageFromSdf(ring, 1.0f);
							Color ringCol = brassLight.Lerp(brassDark, Mathf.Clamp((py - 8f) / 48f, 0f, 1f));
							mCol = mCol.Lerp(ringCol, aRing);

							// Llave maestra diagonal dorada (anillo en (24,40) -> punta en (44,20))
							float dBowOuter = CircleSdf(p, 23.5f, 40.5f, 7.6f);
							float dBowInner = CircleSdf(p, 23.5f, 40.5f, 3.6f);
							float dBow = MathF.Max(dBowOuter, -dBowInner);
							float dShaft = SegmentSdf(p, new Vector2(28.5f, 35.5f), new Vector2(44.5f, 19.5f)) - 2.1f;
							float dTooth1 = SegmentSdf(p, new Vector2(40.5f, 23.5f), new Vector2(44.8f, 27.8f)) - 1.8f;
							float dTooth2 = SegmentSdf(p, new Vector2(36.2f, 27.8f), new Vector2(39.4f, 31.0f)) - 1.6f;
							float dLeafAccent = BotanicalLeafSdf(p, new Vector2(18f, 35f), new Vector2(-0.4f, -0.9f), 9.0f, 3.1f);
							float dKey = MathF.Min(MathF.Min(dBow, dShaft), MathF.Min(MathF.Min(dTooth1, dTooth2), dLeafAccent));
							float aKey = CoverageFromSdf(dKey, 1.0f);
							if (aKey > 0.001f)
							{
								float kGrad = Mathf.Clamp((py - 16f) / 32f, 0f, 1f);
								Color kCol = brassLight.Lerp(brassMid, kGrad);
								mCol = mCol.Lerp(kCol, aKey);
							}

							c = BlendOver(c, new Color(mCol.R, mCol.G, mCol.B, aMed));
						}

						acc.R += c.R * c.A;
						acc.G += c.G * c.A;
						acc.B += c.B * c.A;
						acc.A += c.A;
					}
				}

				if (acc.A > 0.001f)
				{
					float inv = 1f / acc.A;
					img.SetPixel(x, y, new Color(acc.R * inv, acc.G * inv, acc.B * inv, acc.A * 0.25f));
				}
				else
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
				}
			}
		}

		img.GenerateMipmaps();
		_professorEmblemTex = ImageTexture.CreateFromImage(img);
		return _professorEmblemTex;
	}

	/// <summary>
	/// Placa de Nogal Oscuro & Latón Bruñido exclusiva del Modo Profesor (para botón de sesión y tarjetas).
	/// </summary>
	public static StyleBoxTexture CreateProfessorPlaqueStyleBox(bool isHover, bool isPressed)
	{
		string key = isPressed ? "prof_plaque_press" : (isHover ? "prof_plaque_hover" : "prof_plaque_idle");
		if (ProfessorPlaqueCache.TryGetValue(key, out StyleBoxTexture cached) && cached != null)
			return cached;

		const int w = 220;
		const int h = 44;
		Image img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);

		Color baseWalnut = isPressed ? new Color("22160F") : (isHover ? new Color("3D2B20") : new Color("2E2017"));
		Color topBevel = isHover ? new Color("5A3F2D") : new Color("473122");
		Color darkGrain = new("1D120C");
		Color brassBorder = isHover ? new Color("F3D47E") : new Color("D6A84C");
		Color innerFillet = new Color("F4D688") with { A = 0.72f };
		Color outlineInk = new("160D08");

		for (int y = 0; y < h; y++)
		{
			for (int x = 0; x < w; x++)
			{
				Vector2 p = new(x - w * 0.5f + 0.5f, y - h * 0.5f + 0.5f);
				float sdf = RoundedBoxSdf(p, new Vector2(w * 0.5f - 1.5f, h * 0.5f - 1.5f), 11f);
				float alpha = CoverageFromSdf(sdf, 1.15f);
				if (alpha <= 0.001f)
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
					continue;
				}

				float vNorm = y / (float)(h - 1);
				Color col = topBevel.Lerp(baseWalnut, Mathf.Clamp(vNorm * 1.15f, 0f, 1f));
				float grain = Mathf.Sin(y * 0.55f + Mathf.Sin(x * 0.045f) * 1.5f);
				col = col.Lerp(darkGrain, (0.5f - 0.5f * grain) * 0.22f);

				float innerDist = -sdf;
				if (innerDist < 1.3f)
					col = outlineInk;
				else if (innerDist < 3.0f || (y >= h - 4 && innerDist < 4.5f))
					col = brassBorder;
				else if (innerDist >= 4.4f && innerDist <= 5.5f)
					col = col.Lerp(innerFillet, innerFillet.A);

				img.SetPixel(x, y, new Color(col.R, col.G, col.B, alpha));
			}
		}

		img.GenerateMipmaps();
		StyleBoxTexture style = new()
		{
			Texture = ImageTexture.CreateFromImage(img),
			TextureMarginLeft = 16,
			TextureMarginRight = 16,
			TextureMarginTop = 10,
			TextureMarginBottom = 10,
			ContentMarginLeft = 14,
			ContentMarginRight = 14,
			ContentMarginTop = isPressed ? 7 : 5,
			ContentMarginBottom = isPressed ? 5 : 7
		};
		ProfessorPlaqueCache[key] = style;
		return style;
	}

	/// <summary>Estilo unificado Nogal Oscuro & Latón Bruñido para tarjetas/modales del Modo Profesor.</summary>
	public static StyleBoxFlat CreateProfessorModalCardStyleBox()
	{
		if (_professorModalCardStyle != null)
			return _professorModalCardStyle;

		_professorModalCardStyle = new StyleBoxFlat
		{
			BgColor = new Color("2B1E16"),
			BorderColor = new Color("D6A84C"),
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
			ShadowColor = new Color(0.06f, 0.03f, 0.01f, 0.55f),
			ShadowSize = 18,
			ShadowOffset = new Vector2(0, 8)
		};
		return _professorModalCardStyle;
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

	public static bool UsesBlueNegativeEdge(string biomeId) =>
		biomeId == "spring" || biomeId == "sakura" || biomeId == "autumn" || biomeId == "endless_twilight";

	public static string GetNegativeEdgeDisplayName(string biomeId = null) =>
		UsesBlueNegativeEdge(string.IsNullOrEmpty(biomeId) ? BiomeController.ActiveProfile.Id : biomeId) ? "azul" : "rojo";

	public static Color GetNegativeEdgeLegendColor(string biomeId, bool isDarkHud)
	{
		if (UsesBlueNegativeEdge(biomeId))
			return isDarkHud ? new Color("8CCCF2") : new Color("2B6EA3");

		return isDarkHud ? new Color("FF7E75") : new Color(0.62f, 0.16f, 0.14f, 1f);
	}

	public static Color GetEdgeColor(EdgeSign sign, string biomeId = null)
	{
		string activeId = string.IsNullOrEmpty(biomeId) ? BiomeController.ActiveProfile.Id : biomeId;
		if (sign == EdgeSign.Positive)
			return PositiveEdge;

		return UsesBlueNegativeEdge(activeId) ? NegativeEdgePastelBlue : NegativeEdge;
	}

	/// <summary>
	/// Obtiene en O(1) cero-GC la textura ilustrada de parcela y cultivo reactiva al bioma activo.
	/// </summary>
	public static Texture2D GetTileCropTexture(AlgebraTile tile, string biomeId = null)
	{
		if (tile == null)
			return null;

		int slot = tile.Type switch
		{
			AlgebraTileType.XSquared => 0,
			AlgebraTileType.NegativeXSquared => 1,
			AlgebraTileType.X => tile.Size.Y > tile.Size.X ? 3 : 2,
			AlgebraTileType.NegativeX => tile.Size.Y > tile.Size.X ? 5 : 4,
			AlgebraTileType.Unit => tile.AreaSign < 0 ? 7 : 6,
			_ => -1
		};

		if (slot < 0)
			return null;

		string key = string.IsNullOrEmpty(biomeId) ? BiomeController.ActiveProfile.Id : biomeId;
		if ((ReferenceEquals(key, _cachedTileBiomeKey) || key == _cachedTileBiomeKey) && _cachedTileBiomeArray != null)
			return _cachedTileBiomeArray[slot];

		string resolvedBiome = NormalizeTileBiomeId(key);
		if (!BiomeTileTextureCache.TryGetValue(resolvedBiome, out Texture2D[] textures))
		{
			textures = new Texture2D[TileFileNames.Length];
			for (int i = 0; i < TileFileNames.Length; i++)
			{
				string file = TileFileNames[i];
				string biomePath = $"res://assets/tiles/{resolvedBiome}/{file}";
				Texture2D tex = (ResourceLoader.Exists(biomePath) || System.IO.File.Exists(ProjectSettings.GlobalizePath(biomePath)))
					? BiomeController.LoadTextureResilient(biomePath)
					: null;
				textures[i] = tex ?? BiomeController.LoadTextureResilient($"res://assets/tiles/spring/{file}");
			}
			BiomeTileTextureCache[resolvedBiome] = textures;
		}

		_cachedTileBiomeKey = key;
		_cachedTileBiomeArray = textures;
		return textures[slot];
	}

	// =========================================================================
	// CAMINO DE PIEDRA ESTILIZADO HD SSAA 2x2 ADAPTATIVO POR BIOMA (MAPA 1->50)
	// =========================================================================

	public readonly record struct MapRoadBiomePalette(
		Color CurbOuter,
		Color CurbHighlight,
		Color MortarCenter,
		Color MortarEdge,
		Color StoneLight,
		Color StoneMid,
		Color StoneDark,
		Color StoneOutline,
		Color DetailTint)
	{
		public static MapRoadBiomePalette Lerp(in MapRoadBiomePalette a, in MapRoadBiomePalette b, float t)
		{
			return new MapRoadBiomePalette(
				a.CurbOuter.Lerp(b.CurbOuter, t),
				a.CurbHighlight.Lerp(b.CurbHighlight, t),
				a.MortarCenter.Lerp(b.MortarCenter, t),
				a.MortarEdge.Lerp(b.MortarEdge, t),
				a.StoneLight.Lerp(b.StoneLight, t),
				a.StoneMid.Lerp(b.StoneMid, t),
				a.StoneDark.Lerp(b.StoneDark, t),
				a.StoneOutline.Lerp(b.StoneOutline, t),
				a.DetailTint.Lerp(b.DetailTint, t));
		}
	}

	private static readonly MapRoadBiomePalette[] MapRoadBiomePalettes =
	{
		// 0. Pradera Primaveral (caliza cálida y musgo tierno)
		new(
			CurbOuter: new Color("4C3A24"),
			CurbHighlight: new Color("F2E4C6"),
			MortarCenter: new Color("DEC9A3"),
			MortarEdge: new Color("B39B73"),
			StoneLight: new Color("F4EBDC"),
			StoneMid: new Color("DCCCB3"),
			StoneDark: new Color("AE987C"),
			StoneOutline: new Color("594630"),
			DetailTint: new Color("6BA84A")),
		// 1. Jardín de Sakura (lajas zen pálidas y pétalos rosados)
		new(
			CurbOuter: new Color("5E3845"),
			CurbHighlight: new Color("F8E8EC"),
			MortarCenter: new Color("E2D5CC"),
			MortarEdge: new Color("B8A3A2"),
			StoneLight: new Color("F7EFF0"),
			StoneMid: new Color("DECED1"),
			StoneDark: new Color("B29BA3"),
			StoneOutline: new Color("63424E"),
			DetailTint: new Color("F29CB8")),
		// 2. Cañón del Ámbar (arenisca dorada tallada)
		new(
			CurbOuter: new Color("572E1B"),
			CurbHighlight: new Color("F4D7A8"),
			MortarCenter: new Color("D6AC80"),
			MortarEdge: new Color("A6784D"),
			StoneLight: new Color("F2D5AE"),
			StoneMid: new Color("D7A777"),
			StoneDark: new Color("A87145"),
			StoneOutline: new Color("5E341D"),
			DetailTint: new Color("D9682B")),
		// 3. Gruta Bioluminiscente (basalto oscuro con liquen cian)
		new(
			CurbOuter: new Color("13333D"),
			CurbHighlight: new Color("75AEB8"),
			MortarCenter: new Color("476067"),
			MortarEdge: new Color("293D44"),
			StoneLight: new Color("8CA9B3"),
			StoneMid: new Color("627E89"),
			StoneDark: new Color("3E5560"),
			StoneOutline: new Color("19303A"),
			DetailTint: new Color("42E6D6")),
		// 4. Glaciar Invernal (pizarra escarchada y nieve)
		new(
			CurbOuter: new Color("345066"),
			CurbHighlight: new Color("FFFFFF"),
			MortarCenter: new Color("C9DBE8"),
			MortarEdge: new Color("96AFC4"),
			StoneLight: new Color("F1F8FD"),
			StoneMid: new Color("CADCEB"),
			StoneDark: new Color("95B0C7"),
			StoneOutline: new Color("3D5A73"),
			DetailTint: new Color("FFFFFF")),
		// 5. Santuario Celestial (mármol crema e incrustación áurea)
		new(
			CurbOuter: new Color("8E651C"),
			CurbHighlight: new Color("FFF9DE"),
			MortarCenter: new Color("E6D19E"),
			MortarEdge: new Color("BFA062"),
			StoneLight: new Color("FFFDF4"),
			StoneMid: new Color("EFE2BE"),
			StoneDark: new Color("CBB582"),
			StoneOutline: new Color("8A631E"),
			DetailTint: new Color("F7C948")),
	};

	public static MapRoadBiomePalette GetRoadBiomePalette(int biomeIdx) =>
		MapRoadBiomePalettes[Mathf.Clamp(biomeIdx, 0, MapRoadBiomePalettes.Length - 1)];

	/// <summary>
	/// Devuelve la paleta del camino interpolada suavemente a través de los bordes entre biomas (niveles 1..50).
	/// </summary>
	public static MapRoadBiomePalette GetInterpolatedRoadPalette(float continuousLevel)
	{
		float lv = Mathf.Clamp(continuousLevel, 1f, 50f);
		ReadOnlySpan<float> boundaries = stackalloc float[] { 8.5f, 16.5f, 24.5f, 32.5f, 40.5f };
		const float halfBlend = 1.15f;

		int baseBiome = 0;
		for (int i = 0; i < boundaries.Length; i++)
		{
			float b = boundaries[i];
			if (MathF.Abs(lv - b) < halfBlend)
			{
				float u = (lv - (b - halfBlend)) / (halfBlend * 2f);
				float smooth = u * u * (3f - 2f * u);
				return MapRoadBiomePalette.Lerp(MapRoadBiomePalettes[i], MapRoadBiomePalettes[i + 1], smooth);
			}
			if (lv >= b)
				baseBiome = i + 1;
		}
		return MapRoadBiomePalettes[baseBiome];
	}

	private static float RoadHash2D(int ix, int iy)
	{
		uint h = (uint)(ix * 374761393 + iy * 668265263);
		h = (h ^ (h >> 13)) * 1274126177u;
		return ((h ^ (h >> 16)) & 0xFFFFu) / 65535f;
	}

	private static float RoadValueNoise(float x, float y)
	{
		int ix = (int)MathF.Floor(x);
		int iy = (int)MathF.Floor(y);
		float fx = x - ix;
		float fy = y - iy;
		float u = fx * fx * (3f - 2f * fx);
		float v = fy * fy * (3f - 2f * fy);
		float a = RoadHash2D(ix, iy);
		float b = RoadHash2D(ix + 1, iy);
		float c = RoadHash2D(ix, iy + 1);
		float d = RoadHash2D(ix + 1, iy + 1);
		return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
	}

	private static float OrganicRoadStoneSdf(Vector2 p, int variantIdx)
	{
		Vector2 q = p - new Vector2(44f, 32f);
		switch (variantIdx)
		{
			case 0: // Laja protagonista convexa de jardín (ligero trapecio con corona abombada)
			{
				float xN = q.X / 33f;
				float yN = q.Y / 21f;
				float taperX = 1f - 0.075f * yN;
				float crownY = 1f + 0.065f * (1f - xN * xN);
				Vector2 w = new(q.X / taperX, q.Y / crownY);
				return RoundedBoxSdf(w, new Vector2(32.5f, 20.5f), 8.6f) * 0.94f;
			}
			case 1: // Canto rodado ovalado y mullido
			{
				float xN = q.X / 29f;
				float yN = q.Y / 21f;
				Vector2 w = new(q.X * (1f - 0.04f * yN), q.Y * (1f - 0.03f * xN));
				return RoundedBoxSdf(w, new Vector2(28.5f, 21.0f), 14.5f) * 0.96f;
			}
			case 2: // Losa alargada de paso (bisel convexo limpio)
			{
				float xN = q.X / 34f;
				float crownY = 1f + 0.055f * (1f - xN * xN);
				Vector2 w = new(q.X, q.Y / crownY + q.X * 0.032f);
				return RoundedBoxSdf(w, new Vector2(33.5f, 17.6f), 7.4f) * 0.95f;
			}
			case 3: // Cuña / dovela pentagonal suavizada
			{
				float xN = Mathf.Clamp(q.X / 29f, -1f, 1f);
				float wedgeY = 1f + 0.13f * xN;
				Vector2 w = new(q.X, q.Y / wedgeY);
				return RoundedBoxSdf(w, new Vector2(29.0f, 19.0f), 9.6f) * 0.92f;
			}
			case 4: // Guijarro compacto redondeado de encaje
			{
				float xN = q.X / 23f;
				float crownY = 1f + 0.05f * (1f - xN * xN);
				Vector2 w = new(q.X + 0.6f * (q.Y / 19f), q.Y / crownY);
				return RoundedBoxSdf(w, new Vector2(22.8f, 18.8f), 11.8f) * 0.95f;
			}
			default: // Losa insignia artesanal de cada bioma
			{
				float xN = q.X / 33f;
				float yN = q.Y / 21f;
				float taperX = 1f + 0.055f * yN;
				float crownY = 1f + 0.055f * (1f - xN * xN);
				Vector2 w = new(q.X / taperX, q.Y / crownY);
				return RoundedBoxSdf(w, new Vector2(33.0f, 20.4f), 8.2f) * 0.94f;
			}
		}
	}

	/// <summary>
	/// Losa/piedra artesanal HD SSAA 2x2 (88x64) adaptada al bioma y cacheada en O(1) para el camino del mapa.
	/// </summary>
	public static Texture2D GetMapRoadStoneTexture(int biomeIdx, int variantIdx)
	{
		int b = Mathf.Clamp(biomeIdx, 0, MapRoadBiomePalettes.Length - 1);
		int v = Math.Clamp(variantIdx, 0, 5);
		int key = (b << 4) | v;
		if (MapRoadStoneCache.TryGetValue(key, out Texture2D cached) && cached != null)
			return cached;

		const int w = 88;
		const int h = 64;
		MapRoadBiomePalette pal = MapRoadBiomePalettes[b];
		Color shadowTint = b is 3 or 4 ? new Color(0.03f, 0.06f, 0.11f, 1f) : new Color(0.08f, 0.05f, 0.03f, 1f);
		Color bevelTint = pal.StoneLight.Lightened(0.28f);
		Image img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);

		for (int y = 0; y < h; y++)
		{
			for (int x = 0; x < w; x++)
			{
				Color acc = new(0f, 0f, 0f, 0f);
				for (int sy = 0; sy < 2; sy++)
				{
					float py = y + 0.25f + sy * 0.5f;
					for (int sx = 0; sx < 2; sx++)
					{
						float px = x + 0.25f + sx * 0.5f;
						Vector2 p = new(px, py);
						Vector2 q = p - new Vector2(44f, 32f);
						Color c = new(0f, 0f, 0f, 0f);

						// 1. Sombra suave de contacto sobre el mortero
						float dShadow = OrganicRoadStoneSdf(p - new Vector2(2.0f, 4.2f), v);
						float aShadow = CoverageFromSdf(dShadow - 1.4f, 5.4f) * 0.34f;
						if (aShadow > 0.001f)
							c = BlendOver(c, new Color(shadowTint.R, shadowTint.G, shadowTint.B, aShadow));

						// 2. Cuerpo tallado de la piedra + biselado superior izquierdo + veta suave
						float dStone = OrganicRoadStoneSdf(p, v);
						float aStone = CoverageFromSdf(dStone, 2.0f);
						if (aStone > 0.001f)
						{
							float uLight = Mathf.Clamp((q.X / 34f + q.Y / 22f) * 0.36f + 0.46f, 0f, 1f);
							Color faceCol = uLight < 0.5f
								? pal.StoneLight.Lerp(pal.StoneMid, uLight * 2f)
								: pal.StoneMid.Lerp(pal.StoneDark, (uLight - 0.5f) * 2f);

							float texNoise = RoadValueNoise(px * 0.13f + v * 17.3f, py * 0.15f + b * 11.1f);
							float patina = (texNoise - 0.5f) * 0.10f;
							faceCol = patina >= 0f
								? faceCol.Lerp(pal.StoneLight, patina)
								: faceCol.Lerp(pal.StoneDark, -patina);

							// Bisel iluminado en borde superior izquierdo
							float topLeft = Mathf.Clamp((-q.X * 0.42f - q.Y) / 26f, 0f, 1f);
							float dBevelRing = MathF.Abs(dStone + 7.2f) - 2.3f;
							float aBevel = CoverageFromSdf(dBevelRing, 2.4f) * topLeft * 0.40f;
							faceCol = faceCol.Lerp(bevelTint, aBevel);

							// Detalles propios del bioma sobre la losa insignia (variante 5)
							if (v == 5)
							{
								if (b == 0) // Brote de musgo en esquina
								{
									float dMoss = MathF.Min(
										CircleSdf(p, 21f, 41f, 8.2f),
										CircleSdf(p, 28f, 45f, 6.0f));
									float aMoss = CoverageFromSdf(dMoss, 3.2f) * CoverageFromSdf(-dStone - 4.8f, 1.8f) * 0.62f;
									faceCol = faceCol.Lerp(pal.DetailTint, aMoss);
								}
								else if (b == 1) // Veta suave cuarzo rosado
								{
									float dPetal = CircleSdf(p, 52f, 25f, 6.5f);
									float aPetal = CoverageFromSdf(dPetal, 2.8f) * 0.34f;
									faceCol = faceCol.Lerp(pal.DetailTint, aPetal);
								}
								else if (b == 2) // Ranura de arenisca cálida
								{
									float dGroove = SegmentSdf(p, new Vector2(28f, 34f), new Vector2(56f, 29f)) - 1.6f;
									float aGroove = CoverageFromSdf(dGroove, 1.8f) * 0.28f;
									faceCol = faceCol.Lerp(pal.StoneOutline, aGroove);
								}
								else if (b == 3) // Destello mineral bioluminiscente
								{
									float dGlow = MathF.Min(
										CircleSdf(p, 35f, 27f, 4.4f),
										CircleSdf(p, 52f, 36f, 3.2f));
									float aGlow = CoverageFromSdf(dGlow, 3.0f) * 0.68f;
									faceCol = faceCol.Lerp(pal.DetailTint, aGlow);
								}
								else if (b == 4) // Nieve escarchada en borde superior
								{
									float dSnow = RoundedBoxSdf(q - new Vector2(-1f, -13.5f), new Vector2(24f, 6.5f), 5.5f);
									float aSnow = CoverageFromSdf(dSnow, 2.6f) * CoverageFromSdf(-dStone - 4.8f, 1.6f) * 0.85f;
									faceCol = faceCol.Lerp(pal.DetailTint, aSnow);
								}
								else if (b == 5) // Filete áureo olímpico interior sutil
								{
									float dGoldFillet = MathF.Abs(dStone + 9.4f) - 1.35f;
									float aGold = CoverageFromSdf(dGoldFillet, 1.5f) * 0.56f;
									faceCol = faceCol.Lerp(new Color("D6A438"), aGold);
								}
							}

							// Contorno entintado nítido (sin bordes dentados al escalar)
							if (dStone > -5.4f)
							{
								float innerT = CoverageFromSdf(-dStone - 5.4f, 1.9f);
								faceCol = faceCol.Lerp(pal.StoneOutline, 1f - innerT);
							}

							c = BlendOver(c, new Color(faceCol.R, faceCol.G, faceCol.B, aStone));
						}

						acc.R += c.R * c.A;
						acc.G += c.G * c.A;
						acc.B += c.B * c.A;
						acc.A += c.A;
					}
				}

				if (acc.A > 0.001f)
				{
					float inv = 1f / acc.A;
					img.SetPixel(x, y, new Color(acc.R * inv, acc.G * inv, acc.B * inv, acc.A * 0.25f));
				}
				else
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
				}
			}
		}

		img.GenerateMipmaps();
		ImageTexture tex = ImageTexture.CreateFromImage(img);
		MapRoadStoneCache[key] = tex;
		return tex;
	}

	/// <summary>
	/// Micro-detalle botánico o mineral SSAA 2x2 (32x32) para adornar los hombros del camino según el bioma.
	/// </summary>
	public static Texture2D GetMapRoadAccentTexture(int biomeIdx, int variant)
	{
		int b = Mathf.Clamp(biomeIdx, 0, MapRoadBiomePalettes.Length - 1);
		int v = variant & 1;
		int key = (b << 2) | v;
		if (MapRoadAccentCache.TryGetValue(key, out Texture2D cached) && cached != null)
			return cached;

		const int size = 32;
		MapRoadBiomePalette pal = MapRoadBiomePalettes[b];
		Image img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);

		for (int y = 0; y < size; y++)
		{
			for (int x = 0; x < size; x++)
			{
				Color acc = new(0f, 0f, 0f, 0f);
				for (int sy = 0; sy < 2; sy++)
				{
					float py = y + 0.25f + sy * 0.5f;
					for (int sx = 0; sx < 2; sx++)
					{
						float px = x + 0.25f + sx * 0.5f;
						Vector2 p = new(px, py);
						Color c = new(0f, 0f, 0f, 0f);

						if (b == 0) // Primavera: matita de pasto fresco o florecilla de pradera luminosa
						{
							if (v == 0)
							{
								float d1 = BotanicalLeafSdf(p, new Vector2(16f, 24f), new Vector2(-0.55f, -0.84f), 13f, 3.6f);
								float d2 = BotanicalLeafSdf(p, new Vector2(16f, 24f), new Vector2(0.05f, -1.0f), 15f, 3.8f);
								float d3 = BotanicalLeafSdf(p, new Vector2(16f, 24f), new Vector2(0.60f, -0.80f), 12f, 3.5f);
								float dGrass = MathF.Min(d1, MathF.Min(d2, d3));
								float aGrass = CoverageFromSdf(dGrass, 1.15f);
								if (aGrass > 0.001f)
								{
									float inner = CoverageFromSdf(-dGrass - 1.2f, 0.9f);
									Color gCol = new Color("356E2A").Lerp(new Color("79CC56").Lerp(new Color("4A9635"), Mathf.Clamp((py - 9f) / 15f, 0f, 1f)), inner);
									c = BlendOver(c, new Color(gCol.R, gCol.G, gCol.B, aGrass * 0.90f));
								}
							}
							else
							{
								// Florecilla de margarita crema con centro dorado soleado (cero puntos oscuros)
								float dPet = float.MaxValue;
								for (int k = 0; k < 5; k++)
								{
									float ang = k * Mathf.Tau / 5f - MathF.PI * 0.5f;
									Vector2 pc = new Vector2(16f, 16f) + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 4.5f;
									dPet = MathF.Min(dPet, CircleSdf(p, pc.X, pc.Y, 3.7f));
								}
								float aPet = CoverageFromSdf(dPet, 1.15f);
								if (aPet > 0.001f)
								{
									float inner = CoverageFromSdf(-dPet - 1.0f, 0.85f);
									Color pCol = new Color("6A5A42").Lerp(new Color("FFFDF2"), inner);
									float dCenter = CircleSdf(p, 16f, 16f, 2.5f);
									pCol = pCol.Lerp(new Color("F5C242"), CoverageFromSdf(dCenter, 0.85f));
									c = BlendOver(c, new Color(pCol.R, pCol.G, pCol.B, aPet * 0.92f));
								}
							}
						}
						else if (b == 1) // Sakura: flor de 5 pétalos o par de pétalos sueltos
						{
							if (v == 0)
							{
								float dPet = float.MaxValue;
								for (int k = 0; k < 5; k++)
								{
									float ang = k * Mathf.Tau / 5f - MathF.PI * 0.5f;
									Vector2 pc = new Vector2(16f, 16f) + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 5.2f;
									dPet = MathF.Min(dPet, CircleSdf(p, pc.X, pc.Y, 4.4f));
								}
								float aPet = CoverageFromSdf(dPet, 1.2f);
								if (aPet > 0.001f)
								{
									float inner = CoverageFromSdf(-dPet - 1.2f, 0.9f);
									Color pCol = new Color("994565").Lerp(new Color("FFB8CF"), inner);
									float dCenter = CircleSdf(p, 16f, 16f, 2.8f);
									pCol = pCol.Lerp(new Color("FFF0A6"), CoverageFromSdf(dCenter, 0.9f));
									c = BlendOver(c, new Color(pCol.R, pCol.G, pCol.B, aPet));
								}
							}
							else
							{
								float d1 = BotanicalLeafSdf(p, new Vector2(9f, 19f), new Vector2(0.8f, -0.6f), 9f, 3.2f);
								float d2 = BotanicalLeafSdf(p, new Vector2(17f, 23f), new Vector2(0.95f, -0.3f), 7.5f, 2.6f);
								float a = CoverageFromSdf(MathF.Min(d1, d2), 1.15f);
								if (a > 0.001f)
									c = BlendOver(c, new Color(0.98f, 0.68f, 0.78f, a * 0.90f));
							}
						}
						else if (b == 2) // Otoño: hojitas ámbar y guijarro cálido
						{
							float dL1 = BotanicalLeafSdf(p, new Vector2(12f, 21f), new Vector2(0.55f, -0.84f), 11f, 3.8f);
							float dL2 = BotanicalLeafSdf(p, new Vector2(17f, 22f), new Vector2(0.88f, -0.48f), 9.5f, 3.3f);
							float dLeaf = v == 0 ? MathF.Min(dL1, dL2) : dL1;
							float aLeaf = CoverageFromSdf(dLeaf, 1.15f);
							if (aLeaf > 0.001f)
							{
								float inner = CoverageFromSdf(-dLeaf - 1.2f, 0.9f);
								Color lCol = new Color("5C2612").Lerp(v == 0 ? new Color("E86A2A") : new Color("F0A637"), inner);
								c = BlendOver(c, new Color(lCol.R, lCol.G, lCol.B, aLeaf));
							}
						}
						else if (b == 3) // Madriguera: esporas bioluminiscentes suaves
						{
							Color glowCol = v == 0 ? new Color("42F0DF") : new Color("B688FF");
							float dA = CircleSdf(p, 14f, 16f, 6.2f);
							float aHalo = CoverageFromSdf(dA, 4.2f) * 0.45f;
							float dCore = CircleSdf(p, 14f, 16f, 2.3f);
							float dCore2 = CircleSdf(p, 21f, 12f, 1.6f);
							c = BlendOver(c, new Color(glowCol.R, glowCol.G, glowCol.B, aHalo));
							float aCores = CoverageFromSdf(MathF.Min(dCore, dCore2), 1.1f);
							c = BlendOver(c, new Color(0.94f, 1.0f, 1.0f, aCores * 0.92f));
						}
						else if (b == 4) // Invierno: copo/almohadilla de nieve
						{
							float dSnow = MathF.Min(CircleSdf(p, 14f, 17f, 5.2f), CircleSdf(p, 19.5f, 18f, 4.2f));
							float aSnow = CoverageFromSdf(dSnow, 1.3f);
							if (aSnow > 0.001f)
							{
								float inner = CoverageFromSdf(-dSnow - 1.4f, 1.0f);
								Color sCol = new Color("7D9DB8").Lerp(new Color("F5FAFF"), inner);
								c = BlendOver(c, new Color(sCol.R, sCol.G, sCol.B, aSnow * 0.92f));
							}
						}
						else // Celestial: destello áureo estelar
						{
							Vector2 q = p - new Vector2(16f, 16f);
							float dH = SegmentSdf(q, new Vector2(-7f, 0f), new Vector2(7f, 0f)) - MathF.Max(0.4f, 2.2f - MathF.Abs(q.X) * 0.25f);
							float dV = SegmentSdf(q, new Vector2(0f, -8f), new Vector2(0f, 8f)) - MathF.Max(0.4f, 2.2f - MathF.Abs(q.Y) * 0.22f);
							float dHalo = CircleSdf(p, 16f, 16f, 5.5f);
							c = BlendOver(c, new Color(1.0f, 0.88f, 0.42f, CoverageFromSdf(dHalo, 4.0f) * 0.38f));
							float aStar = CoverageFromSdf(MathF.Min(dH, dV), 1.05f);
							c = BlendOver(c, new Color(1.0f, 0.96f, 0.72f, aStar * 0.95f));
						}

						acc.R += c.R * c.A;
						acc.G += c.G * c.A;
						acc.B += c.B * c.A;
						acc.A += c.A;
					}
				}

				if (acc.A > 0.001f)
				{
					float inv = 1f / acc.A;
					img.SetPixel(x, y, new Color(acc.R * inv, acc.G * inv, acc.B * inv, acc.A * 0.25f));
				}
				else
				{
					img.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
				}
			}
		}

		img.GenerateMipmaps();
		ImageTexture tex = ImageTexture.CreateFromImage(img);
		MapRoadAccentCache[key] = tex;
		return tex;
	}
}
