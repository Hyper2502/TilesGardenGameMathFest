using Godot;
using System;

/// <summary>
/// Overlay ligero O(1) cero-GC montado sobre el HUD de Main.tscn.
/// Aporta vida orgánica, ornamentación estacional progresiva e identidad visual inconfundible
/// a las tarjetas, botones y bordes del tablero en cada bioma sin bloquear clics.
/// </summary>
public partial class BiomeLivingChrome : Control
{
	private const float Twopi = MathF.Tau;

	private Label _expressionLabel;
	private Label _stageBadgeLabel;
	private Label _instructionsLabel;
	private Control _board;
	private Control _barterStandPanel;
	private Control _barterHeaderBanner;
	private Button _checkButton;
	private Button _nextLevelButton;
	private Button _rotateButton;
	private Button _hintButton;
	private Button _menuButton;
	private Button _resetButton;

	private string _biomeId = "spring";
	private GameMode _mode = GameMode.Story;
	private int _levelNumber = 1;
	private float _celestialProgress = 0f;
	private float _clock = 0f;

	// Buffers pre-alocados para cero asignaciones en _Draw()
	private readonly Vector2[] _poly3 = new Vector2[3];
	private readonly Vector2[] _poly4 = new Vector2[4];
	private readonly Vector2[] _flamePts = new Vector2[7];
	private readonly Vector2[] _roundedRectPts = new Vector2[29];
	private readonly Color[] _shimmerCols = new Color[4];

	public string ActiveBiomeId => _biomeId;
	public float CelestialProgression => _celestialProgress;
	public float AnimClock => _clock;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		ClipContents = false;
	}

	public void BindTargets(
		Label expressionLabel,
		Label stageBadgeLabel,
		Label instructionsLabel,
		Control board,
		Control barterStandPanel,
		Control barterHeaderBanner,
		Button checkButton,
		Button nextLevelButton,
		Button rotateButton,
		Button hintButton,
		Button menuButton,
		Button resetButton)
	{
		_expressionLabel = expressionLabel;
		_stageBadgeLabel = stageBadgeLabel;
		_instructionsLabel = instructionsLabel;
		_board = board;
		_barterStandPanel = barterStandPanel;
		_barterHeaderBanner = barterHeaderBanner;
		_checkButton = checkButton;
		_nextLevelButton = nextLevelButton;
		_rotateButton = rotateButton;
		_hintButton = hintButton;
		_menuButton = menuButton;
		_resetButton = resetButton;
	}

	public void Configure(BiomeProfile profile, GameMode mode, int levelNumber)
	{
		_biomeId = string.IsNullOrEmpty(profile.Id) ? "spring" : profile.Id;
		_mode = mode;
		_levelNumber = levelNumber;
		_celestialProgress = _biomeId == "celestial"
			? Mathf.Clamp((levelNumber - 41) / 9.0f, 0f, 1f)
			: 0f;

		if (IsInstanceValid(_expressionLabel))
			_expressionLabel.SelfModulate = Colors.White;
		if (IsInstanceValid(_stageBadgeLabel))
			_stageBadgeLabel.SelfModulate = Colors.White;

		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		_clock += (float)delta;

		if (_biomeId == "celestial" && IsInstanceValid(_stageBadgeLabel))
		{
			float pulse = 0.5f + 0.5f * MathF.Sin(_clock * 2.4f);
			float k = pulse * (0.45f + 0.55f * _celestialProgress);
			_stageBadgeLabel.SelfModulate = new Color(1.0f + 0.10f * k, 1.0f + 0.06f * k, 1.0f - 0.02f * k, 1.0f);
		}
		else if (_biomeId == "endless_twilight")
		{
			int streak = GameManager.EndlessStreak;
			if (IsInstanceValid(_expressionLabel))
			{
				if (streak >= 6)
				{
					// Fénix: oro blanco solar -> magma encendido -> magenta-oro radiante
					float cyc = Mathf.PosMod(_clock * 0.55f, 3.0f);
					Color a = new(1.0f, 0.95f, 0.55f, 1.0f);
					Color b = new(1.0f, 0.55f, 0.25f, 1.0f);
					Color c = new(1.0f, 0.62f, 0.88f, 1.0f);
					_expressionLabel.SelfModulate = cyc < 1f ? a.Lerp(b, cyc) : (cyc < 2f ? b.Lerp(c, cyc - 1f) : c.Lerp(a, cyc - 2f));
				}
				else if (streak >= 3)
				{
					// Combustión: oro solar -> naranja fuego -> carmesí coral
					float cyc = Mathf.PosMod(_clock * 0.45f, 3.0f);
					Color a = new(1.0f, 0.88f, 0.32f, 1.0f);
					Color b = new(1.0f, 0.60f, 0.22f, 1.0f);
					Color c = new(1.0f, 0.48f, 0.38f, 1.0f);
					_expressionLabel.SelfModulate = cyc < 1f ? a.Lerp(b, cyc) : (cyc < 2f ? b.Lerp(c, cyc - 1f) : c.Lerp(a, cyc - 2f));
				}
				else if (streak >= 1)
				{
					// Ámbar encendido: blanco crema -> oro ámbar vivo
					float p = 0.5f + 0.5f * MathF.Sin(_clock * 2.6f);
					_expressionLabel.SelfModulate = new Color(1.0f, Mathf.Lerp(0.76f, 0.92f, p), Mathf.Lerp(0.34f, 0.62f, p), 1.0f);
				}
				else
				{
					_expressionLabel.SelfModulate = Colors.White;
				}
			}

			if (IsInstanceValid(_stageBadgeLabel))
			{
				if (streak >= 3)
				{
					float bp = 0.5f + 0.5f * MathF.Sin(_clock * 3.2f);
					_stageBadgeLabel.SelfModulate = new Color(1.0f, Mathf.Lerp(0.84f, 0.98f, bp), Mathf.Lerp(0.54f, 0.82f, bp), 1.0f);
				}
				else
				{
					_stageBadgeLabel.SelfModulate = Colors.White;
				}
			}
		}

		QueueRedraw();
	}

	public override void _Draw()
	{
		if (!IsVisibleInTree() || !TryGetLocalRect(_expressionLabel, out Rect2 exprRect))
			return;

		Vector2 origin = GetGlobalRect().Position;
		bool hasInstr = TryGetLocalRect(_instructionsLabel, origin, out Rect2 instrRect);
		bool hasBoard = TryGetLocalRect(_board, origin, out Rect2 boardRect);
		bool hasStand = TryGetLocalRect(_barterStandPanel, origin, out Rect2 standRect);
		bool hasBanner = TryGetLocalRect(_barterHeaderBanner, origin, out Rect2 bannerRect);
		bool hasCheck = TryGetLocalRect(_checkButton, origin, out Rect2 checkRect);
		bool hasNext = TryGetLocalRect(_nextLevelButton, origin, out Rect2 nextRect);
		bool hasRotate = TryGetLocalRect(_rotateButton, origin, out Rect2 rotateRect);
		bool hasHint = TryGetLocalRect(_hintButton, origin, out Rect2 hintRect);
		bool hasMenu = TryGetLocalRect(_menuButton, origin, out Rect2 menuRect);
		bool hasReset = TryGetLocalRect(_resetButton, origin, out Rect2 resetRect);

		switch (_biomeId)
		{
			case "spring":
				DrawSpringChrome(exprRect, hasBoard, boardRect, hasStand, standRect, hasCheck, checkRect, hasMenu, menuRect, hasReset, resetRect, hasRotate, rotateRect, hasHint, hintRect);
				break;
			case "sakura":
				DrawSakuraChrome(exprRect, hasBoard, boardRect, hasStand, standRect, hasBanner, bannerRect, hasCheck, checkRect, hasMenu, menuRect, hasReset, resetRect, hasRotate, rotateRect, hasHint, hintRect);
				break;
			case "autumn":
				DrawAutumnChrome(exprRect, hasBoard, boardRect, hasStand, standRect, hasCheck, checkRect, hasMenu, menuRect, hasReset, resetRect, hasRotate, rotateRect, hasHint, hintRect);
				break;
			case "burrow":
				DrawBurrowChrome(exprRect, hasInstr, instrRect, hasBoard, boardRect, hasStand, standRect, hasBanner, bannerRect, hasCheck, checkRect, hasRotate, rotateRect, hasHint, hintRect, hasMenu, menuRect, hasReset, resetRect);
				break;
			case "winter":
				DrawWinterChrome(exprRect, hasInstr, instrRect, hasBoard, boardRect, hasStand, standRect, hasBanner, bannerRect, hasCheck, checkRect, hasRotate, rotateRect, hasHint, hintRect, hasMenu, menuRect, hasReset, resetRect, hasNext, nextRect);
				break;
			case "celestial":
				DrawCelestialChrome(exprRect, hasBoard, boardRect, hasStand, standRect, hasBanner, bannerRect, hasCheck, checkRect, hasNext, nextRect, hasMenu, menuRect, hasReset, resetRect, hasRotate, rotateRect, hasHint, hintRect);
				break;
			default:
				DrawEndlessChrome(exprRect, hasBoard, boardRect, hasStand, standRect, hasBanner, bannerRect, hasCheck, checkRect, hasNext, nextRect, hasMenu, menuRect, hasReset, resetRect, hasRotate, rotateRect, hasHint, hintRect);
				break;
		}
	}

	private bool TryGetLocalRect(Control target, out Rect2 rect) =>
		TryGetLocalRect(target, GetGlobalRect().Position, out rect);

	private static bool TryGetLocalRect(Control target, Vector2 selfGlobalPos, out Rect2 rect)
	{
		if (target == null || !IsInstanceValid(target) || !target.IsVisibleInTree())
		{
			rect = default;
			return false;
		}

		Rect2 g = target.GetGlobalRect();
		rect = new Rect2(g.Position - selfGlobalPos, g.Size);
		return rect.Size.X > 1f && rect.Size.Y > 1f;
	}

	// =========================================================================
	// BIOMA 1: PRADERA PRIMAVERAL (Limpio y acogedor con brotes tiernos)
	// =========================================================================

	private void DrawSpringChrome(
		Rect2 exprRect,
		bool hasBoard, Rect2 boardRect,
		bool hasStand, Rect2 standRect,
		bool hasCheck, Rect2 checkRect,
		bool hasMenu, Rect2 menuRect,
		bool hasReset, Rect2 resetRect,
		bool hasRotate, Rect2 rotateRect,
		bool hasHint, Rect2 hintRect)
	{
		Color stemCol = new("548F3A");
		Color leafDark = new("6BB343");
		Color leafLight = new("91D463");
		Color veinCol = new("E4FAD0");

		float swayL = MathF.Sin(_clock * 1.7f) * 0.14f;
		float swayR = MathF.Sin(_clock * 1.7f + 1.8f) * 0.14f;

		DrawSprout(new Vector2(exprRect.Position.X + 18f, exprRect.Position.Y + 4f), new Vector2(0.55f, -0.85f).Rotated(swayL), 10f, stemCol, leafDark, leafLight, veinCol);
		DrawSprout(new Vector2(exprRect.End.X - 18f, exprRect.Position.Y + 4f), new Vector2(-0.55f, -0.85f).Rotated(swayR), 10f, stemCol, leafDark, leafLight, veinCol);

		if (hasStand)
		{
			float swayS = MathF.Sin(_clock * 1.5f + 2.7f) * 0.14f;
			DrawSprout(new Vector2(standRect.End.X - 14f, standRect.Position.Y + 4f), new Vector2(-0.45f, -0.90f).Rotated(swayS), 8.5f, stemCol, leafDark, leafLight, veinCol);
		}

		if (hasCheck)
		{
			float swayC = MathF.Sin(_clock * 2.0f + 0.9f) * 0.12f;
			DrawSprout(new Vector2(checkRect.Position.X + 14f, checkRect.Position.Y + 2f), new Vector2(-0.5f, -0.85f).Rotated(swayC), 7.5f, stemCol, leafDark, leafLight, veinCol);
		}

		if (hasMenu) DrawSpringTopButtonAccent(menuRect, 0, stemCol, leafDark, leafLight, veinCol);
		if (hasReset) DrawSpringTopButtonAccent(resetRect, 1, stemCol, leafDark, leafLight, veinCol);
		if (hasRotate) DrawSpringTopButtonAccent(rotateRect, 2, stemCol, leafDark, leafLight, veinCol);
		if (hasHint) DrawSpringTopButtonAccent(hintRect, 3, stemCol, leafDark, leafLight, veinCol);

		if (hasBoard)
		{
			DrawCircle(new Vector2(boardRect.Position.X + 26f, boardRect.Position.Y + 2f), 2.2f, leafLight with { A = 0.72f });
			DrawCircle(new Vector2(boardRect.End.X - 26f, boardRect.Position.Y + 2f), 2.2f, leafLight with { A = 0.72f });
		}
	}

	// =========================================================================
	// BIOMA 2: JARDÍN DE SAKURA (Ramitas de cerezo y flores de 5 pétalos)
	// =========================================================================

	private void DrawSakuraChrome(
		Rect2 exprRect,
		bool hasBoard, Rect2 boardRect,
		bool hasStand, Rect2 standRect,
		bool hasBanner, Rect2 bannerRect,
		bool hasCheck, Rect2 checkRect,
		bool hasMenu, Rect2 menuRect,
		bool hasReset, Rect2 resetRect,
		bool hasRotate, Rect2 rotateRect,
		bool hasHint, Rect2 hintRect)
	{
		Color woodDark = new("5C2133");
		Color petalSoft = new("FFBCD5");
		Color petalMid = new("FF96BE");
		Color centerGold = new("FFE280");

		float breeze = MathF.Sin(_clock * 1.5f) * 2.6f;

		// Rama izquierda en placa de ecuación
		Vector2 l0 = new(exprRect.Position.X + 4f, exprRect.Position.Y + 22f);
		Vector2 l1 = new(exprRect.Position.X + 22f, exprRect.Position.Y + 7f + breeze * 0.25f);
		Vector2 l2 = new(exprRect.Position.X + 48f, exprRect.Position.Y + 4f + breeze * 0.45f);
		Vector2 l3 = new(exprRect.Position.X + 12f, exprRect.Position.Y + 42f + breeze * 0.35f);
		DrawLine(l0, l1, woodDark, 2.4f);
		DrawLine(l1, l2, woodDark, 1.8f);
		DrawLine(l0, l3, woodDark, 1.8f);
		DrawSakuraBlossom(l1, 7.2f, _clock * 0.22f, petalSoft, petalMid, centerGold);
		DrawSakuraBlossom(l2, 5.2f, -_clock * 0.28f + 0.8f, petalSoft, petalMid, centerGold);
		DrawSakuraBlossom(l3, 5.4f, _clock * 0.20f + 1.5f, petalSoft, petalMid, centerGold);

		// Rama derecha en placa de ecuación
		float breezeR = MathF.Sin(_clock * 1.5f + 1.3f) * 2.6f;
		Vector2 r0 = new(exprRect.End.X - 4f, exprRect.Position.Y + 20f);
		Vector2 r1 = new(exprRect.End.X - 24f, exprRect.Position.Y + 6f + breezeR * 0.25f);
		Vector2 r2 = new(exprRect.End.X - 50f, exprRect.Position.Y + 4f + breezeR * 0.45f);
		Vector2 r3 = new(exprRect.End.X - 11f, exprRect.Position.Y + 40f + breezeR * 0.35f);
		DrawLine(r0, r1, woodDark, 2.4f);
		DrawLine(r1, r2, woodDark, 1.8f);
		DrawLine(r0, r3, woodDark, 1.8f);
		DrawSakuraBlossom(r1, 7.4f, -_clock * 0.22f + 0.5f, petalSoft, petalMid, centerGold);
		DrawSakuraBlossom(r2, 5.0f, _clock * 0.26f + 1.2f, petalSoft, petalMid, centerGold);
		DrawSakuraBlossom(r3, 5.6f, -_clock * 0.18f + 2.0f, petalSoft, petalMid, centerGold);

		// Ramita llorona sobre cabecera de Puesto de Trueque
		if (hasStand && hasBanner)
		{
			float sBreeze = MathF.Sin(_clock * 1.35f + 2.4f) * 2.4f;
			Vector2 s0 = new(standRect.End.X - 4f, standRect.Position.Y + 18f);
			Vector2 s1 = new(bannerRect.End.X - 16f, bannerRect.Position.Y + 4f + sBreeze * 0.2f);
			Vector2 s2 = new(bannerRect.End.X - 40f, bannerRect.Position.Y + 12f + sBreeze * 0.5f);
			DrawLine(s0, s1, woodDark, 2.2f);
			DrawLine(s1, s2, woodDark, 1.6f);
			DrawSakuraBlossom(s1, 6.4f, _clock * 0.2f + 2.1f, petalSoft, petalMid, centerGold);
			DrawSakuraBlossom(s2, 4.8f, -_clock * 0.25f, petalSoft, petalMid, centerGold);
		}

		if (hasCheck)
			DrawSakuraBlossom(new Vector2(checkRect.End.X - 8f, checkRect.Position.Y + 5f), 5.0f, _clock * 0.3f, petalSoft, petalMid, centerGold);
		if (hasMenu) DrawSakuraTopButtonAccent(menuRect, 0, woodDark, petalSoft, petalMid, centerGold);
		if (hasReset) DrawSakuraTopButtonAccent(resetRect, 1, woodDark, petalSoft, petalMid, centerGold);
		if (hasRotate) DrawSakuraTopButtonAccent(rotateRect, 2, woodDark, petalSoft, petalMid, centerGold);
		if (hasHint) DrawSakuraTopButtonAccent(hintRect, 3, woodDark, petalSoft, petalMid, centerGold);

		if (hasBoard)
		{
			DrawSakuraBlossom(new Vector2(boardRect.Position.X + 42f, boardRect.Position.Y + 3f), 4.8f, _clock * 0.2f + 0.4f, petalSoft, petalMid, centerGold);
			DrawSakuraBlossom(new Vector2(boardRect.End.X - 42f, boardRect.Position.Y + 3f), 4.8f, -_clock * 0.2f + 1.1f, petalSoft, petalMid, centerGold);
		}
	}

	// =========================================================================
	// BIOMA 3: CAÑÓN DEL ÁMBAR (Roca tallada, cristal ámbar y enredaderas)
	// =========================================================================

	private void DrawAutumnChrome(
		Rect2 exprRect,
		bool hasBoard, Rect2 boardRect,
		bool hasStand, Rect2 standRect,
		bool hasCheck, Rect2 checkRect,
		bool hasMenu, Rect2 menuRect,
		bool hasReset, Rect2 resetRect,
		bool hasRotate, Rect2 rotateRect,
		bool hasHint, Rect2 hintRect)
	{
		Color vineStem = new("6E331A");
		Color leafCopper = new("D95E26");
		Color leafAmber = new("F09635");
		Color leafCrimson = new("B53B2D");
		Color veinCol = new("FFE2AD");

		// Enredadera serpentina izquierda y derecha en ExpressionLabel
		DrawWavyVine(
			new Vector2(exprRect.Position.X + 8f, exprRect.Position.Y + 32f),
			new Vector2(exprRect.Position.X + 78f, exprRect.Position.Y + 3f),
			amplitude: 3.4f, segments: 6, phase: 0.2f, vineStem, leafCopper, leafAmber, veinCol);

		DrawWavyVine(
			new Vector2(exprRect.End.X - 8f, exprRect.Position.Y + 30f),
			new Vector2(exprRect.End.X - 78f, exprRect.Position.Y + 3f),
			amplitude: -3.4f, segments: 6, phase: 1.9f, vineStem, leafCrimson, leafAmber, veinCol);

		// Enredaderas sobre el borde superior del Tablero
		if (hasBoard)
		{
			DrawWavyVine(
				new Vector2(boardRect.Position.X + 24f, boardRect.Position.Y + 2f),
				new Vector2(boardRect.Position.X + 160f, boardRect.Position.Y + 2f),
				amplitude: 3.2f, segments: 8, phase: 0.7f, vineStem, leafCopper, leafAmber, veinCol);

			DrawWavyVine(
				new Vector2(boardRect.End.X - 24f, boardRect.Position.Y + 2f),
				new Vector2(boardRect.End.X - 160f, boardRect.Position.Y + 2f),
				amplitude: -3.2f, segments: 8, phase: 2.5f, vineStem, leafCrimson, leafAmber, veinCol);
		}

		// Enredadera vertical descendiendo por la esquina superior derecha de Puesto de Trueque
		if (hasStand)
		{
			DrawWavyVine(
				new Vector2(standRect.End.X - 5f, standRect.Position.Y + 12f),
				new Vector2(standRect.End.X - 5f, standRect.Position.Y + 96f),
				amplitude: 3.0f, segments: 6, phase: 3.3f, vineStem, leafCopper, leafAmber, veinCol);
		}

		float gust = MathF.Sin(_clock * 1.4f) * 0.65f + MathF.Sin(_clock * 3.1f) * 0.35f;
		if (hasCheck)
		{
			Vector2 cp = new(checkRect.Position.X + 10f, checkRect.Position.Y + 3f);
			DrawLeafPoly(cp, new Vector2(-0.6f, -0.8f).Rotated(gust * 0.22f), 9f, 3.2f, leafAmber, veinCol);
			DrawLeafPoly(cp, new Vector2(0.55f, -0.7f).Rotated(-gust * 0.18f), 7.5f, 2.7f, leafCopper, veinCol);
		}

		if (hasMenu) DrawAutumnTopButtonAccent(menuRect, 0, gust, leafCopper, leafAmber, veinCol);
		if (hasReset) DrawAutumnTopButtonAccent(resetRect, 1, gust, leafCrimson, leafAmber, veinCol);
		if (hasRotate) DrawAutumnTopButtonAccent(rotateRect, 2, gust, leafCopper, leafAmber, veinCol);
		if (hasHint) DrawAutumnTopButtonAccent(hintRect, 3, gust, leafCrimson, leafAmber, veinCol);
	}

	// =========================================================================
	// BIOMA 4: GRUTA BIOLUMINISCENTE (Musgo cian/violeta y cristales)
	// =========================================================================

	private void DrawBurrowChrome(
		Rect2 exprRect,
		bool hasInstr, Rect2 instrRect,
		bool hasBoard, Rect2 boardRect,
		bool hasStand, Rect2 standRect,
		bool hasBanner, Rect2 bannerRect,
		bool hasCheck, Rect2 checkRect,
		bool hasRotate, Rect2 rotateRect,
		bool hasHint, Rect2 hintRect,
		bool hasMenu, Rect2 menuRect,
		bool hasReset, Rect2 resetRect)
	{
		Color mossTeal = new("1CA39C");
		Color cyanGlow = new("42FFF2");
		Color violetGlow = new("B884FF");

		float exprRad = ResolveControlCornerRadius(_expressionLabel, "normal", 20f);
		float standRad = ResolveControlCornerRadius(_barterStandPanel, "panel", 18f);

		// Halo suave redondeado en bordes clave
		DrawRoundedRectOutline(exprRect.Grow(-1.5f), MathF.Max(2f, exprRad - 1.5f), cyanGlow with { A = 0.24f }, 1.5f);
		if (hasStand)
			DrawRoundedRectOutline(standRect.Grow(-1.5f), MathF.Max(2f, standRad - 1.5f), violetGlow with { A = 0.20f }, 1.4f);

		// Zarcillos bioluminiscentes en ExpressionLabel
		DrawMossTendril(new Vector2(exprRect.Position.X + 6f, exprRect.Position.Y + 36f), new Vector2(exprRect.Position.X + 54f, exprRect.Position.Y + 5f), 0.3f, mossTeal, cyanGlow, violetGlow);
		DrawMossTendril(new Vector2(exprRect.End.X - 6f, exprRect.Position.Y + 36f), new Vector2(exprRect.End.X - 54f, exprRect.Position.Y + 5f), 2.1f, mossTeal, violetGlow, cyanGlow);

		if (hasInstr)
		{
			DrawGlowingOrb(new Vector2(instrRect.Position.X + 8f, instrRect.Position.Y + 8f), 3.0f, cyanGlow, 0.4f);
			DrawGlowingOrb(new Vector2(instrRect.End.X - 8f, instrRect.Position.Y + 8f), 3.0f, violetGlow, 1.9f);
		}

		if (hasStand && hasBanner)
		{
			DrawMossTendril(new Vector2(standRect.Position.X + 6f, bannerRect.End.Y + 2f), new Vector2(standRect.Position.X + 6f, standRect.Position.Y + 104f), 1.4f, mossTeal, cyanGlow, violetGlow);
			DrawGlowingOrb(new Vector2(bannerRect.Position.X + 10f, bannerRect.Position.Y + 8f), 2.6f, violetGlow, 0.8f);
			DrawGlowingOrb(new Vector2(bannerRect.End.X - 10f, bannerRect.Position.Y + 8f), 2.6f, cyanGlow, 2.5f);
		}

		if (hasBoard)
		{
			DrawGlowingOrb(new Vector2(boardRect.GetCenter().X - 90f, boardRect.Position.Y + 2f), 2.8f, cyanGlow, 0.2f);
			DrawGlowingOrb(new Vector2(boardRect.GetCenter().X + 90f, boardRect.Position.Y + 2f), 2.8f, violetGlow, 2.2f);
		}

		if (hasCheck)
			DrawGlowingOrb(new Vector2(checkRect.End.X - 8f, checkRect.Position.Y + 6f), 2.7f, cyanGlow, 1.1f);
		if (hasMenu) DrawBurrowTopButtonAccent(menuRect, 0, cyanGlow, violetGlow);
		if (hasReset) DrawBurrowTopButtonAccent(resetRect, 1, cyanGlow, violetGlow);
		if (hasRotate) DrawBurrowTopButtonAccent(rotateRect, 2, violetGlow, cyanGlow);
		if (hasHint) DrawBurrowTopButtonAccent(hintRect, 3, violetGlow, cyanGlow);
	}

	// =========================================================================
	// BIOMA 5: GLACIAR INVERNAL (Carámbanos translúcidos, escarcha y copos)
	// =========================================================================

	private void DrawWinterChrome(
		Rect2 exprRect,
		bool hasInstr, Rect2 instrRect,
		bool hasBoard, Rect2 boardRect,
		bool hasStand, Rect2 standRect,
		bool hasBanner, Rect2 bannerRect,
		bool hasCheck, Rect2 checkRect,
		bool hasRotate, Rect2 rotateRect,
		bool hasHint, Rect2 hintRect,
		bool hasMenu, Rect2 menuRect,
		bool hasReset, Rect2 resetRect,
		bool hasNext, Rect2 nextRect)
	{
		Color frostTrim = new(0.84f, 0.96f, 1.0f, 0.72f);
		Color frostHighlight = new(1.0f, 1.0f, 1.0f, 0.88f);
		Color icicleBody = new(0.62f, 0.85f, 0.98f, 0.78f);
		Color icicleSpec = new(0.95f, 0.99f, 1.0f, 0.92f);

		// Ribete de escarcha en bordes superiores
		DrawFrostEdge(exprRect, inset: 14f, frostTrim, frostHighlight);
		if (hasInstr)
			DrawFrostEdge(instrRect, inset: 18f, frostTrim with { A = 0.52f }, frostHighlight with { A = 0.70f });
		if (hasStand)
			DrawFrostEdge(standRect, inset: 14f, frostTrim, frostHighlight);
		if (hasCheck)
			DrawFrostEdge(checkRect, inset: 12f, frostTrim, frostHighlight);

		// Carámbanos cortos bajo Menu/Reset (respetan la fila inferior Rotate/Hint)
		if (hasMenu)
			DrawIcicleRow(menuRect.Position.X + 16f, menuRect.End.X - 16f, menuRect.End.Y - 1f, count: 4, minLen: 4.0f, maxLen: 6.2f, icicleBody, icicleSpec);
		if (hasReset)
			DrawIcicleRow(resetRect.Position.X + 16f, resetRect.End.X - 16f, resetRect.End.Y - 1f, count: 4, minLen: 4.0f, maxLen: 6.2f, icicleBody, icicleSpec);

		// Carámbanos en fila inferior de controles superiores, botón Comprobar y Siguiente
		if (hasRotate)
			DrawIcicleRow(rotateRect.Position.X + 14f, rotateRect.End.X - 14f, rotateRect.End.Y - 1f, count: 5, minLen: 5.5f, maxLen: 9.5f, icicleBody, icicleSpec);
		if (hasHint)
			DrawIcicleRow(hintRect.Position.X + 14f, hintRect.End.X - 14f, hintRect.End.Y - 1f, count: 5, minLen: 5.5f, maxLen: 9.5f, icicleBody, icicleSpec);
		if (hasCheck)
			DrawIcicleRow(checkRect.Position.X + 18f, checkRect.End.X - 18f, checkRect.End.Y - 1f, count: 5, minLen: 4.2f, maxLen: 6.5f, icicleBody, icicleSpec);
		if (hasNext)
			DrawIcicleRow(nextRect.Position.X + 16f, nextRect.End.X - 16f, nextRect.End.Y - 1f, count: 6, minLen: 5.5f, maxLen: 9.5f, icicleBody, icicleSpec);

		// Carámbanos en alas izquierda/derecha de ExpressionLabel (dejando limpio el centro)
		float wingWidth = MathF.Min(92f, exprRect.Size.X * 0.22f);
		DrawIcicleRow(exprRect.Position.X + 20f, exprRect.Position.X + 20f + wingWidth, exprRect.End.Y - 1f, count: 5, minLen: 6.5f, maxLen: 12.0f, icicleBody, icicleSpec);
		DrawIcicleRow(exprRect.End.X - 20f - wingWidth, exprRect.End.X - 20f, exprRect.End.Y - 1f, count: 5, minLen: 6.5f, maxLen: 12.0f, icicleBody, icicleSpec);

		// Carámbanos bajo cabecera de Puesto de Trueque
		if (hasBanner)
			DrawIcicleRow(bannerRect.Position.X + 16f, bannerRect.End.X - 16f, bannerRect.End.Y - 1f, count: 7, minLen: 5.0f, maxLen: 9.0f, icicleBody, icicleSpec);

		// Copos de nieve geométricos de 6 puntas girando en esquinas
		float spin = _clock * 0.42f;
		if (hasMenu) DrawWinterTopButtonAccent(menuRect, 0, frostTrim, frostHighlight, spin);
		if (hasReset) DrawWinterTopButtonAccent(resetRect, 1, frostTrim, frostHighlight, spin);
		if (hasRotate) DrawWinterTopButtonAccent(rotateRect, 2, frostTrim, frostHighlight, spin);
		if (hasHint) DrawWinterTopButtonAccent(hintRect, 3, frostTrim, frostHighlight, spin);

		DrawSnowflake6(new Vector2(exprRect.Position.X + 16f, exprRect.Position.Y + 14f), 8.2f, spin, frostHighlight, 1.3f);
		DrawSnowflake6(new Vector2(exprRect.End.X - 16f, exprRect.Position.Y + 14f), 8.2f, -spin + 0.5f, frostHighlight, 1.3f);
		if (hasStand)
		{
			DrawSnowflake6(new Vector2(standRect.Position.X + 14f, standRect.Position.Y + 14f), 6.8f, spin * 0.8f + 1.1f, frostHighlight, 1.15f);
			DrawSnowflake6(new Vector2(standRect.End.X - 14f, standRect.Position.Y + 14f), 6.8f, -spin * 0.8f + 2.0f, frostHighlight, 1.15f);
		}
		if (hasBoard)
		{
			DrawSnowflake6(new Vector2(boardRect.Position.X + 34f, boardRect.Position.Y + 2f), 6.2f, spin + 0.7f, frostHighlight, 1.1f);
			DrawSnowflake6(new Vector2(boardRect.End.X - 34f, boardRect.Position.Y + 2f), 6.2f, -spin + 1.3f, frostHighlight, 1.1f);
		}
	}

	// =========================================================================
	// BIOMA 6: SANTUARIO CELESTIAL (Rayos de Zeus, oro olímpico y mármol)
	// =========================================================================

	private void DrawCelestialChrome(
		Rect2 exprRect,
		bool hasBoard, Rect2 boardRect,
		bool hasStand, Rect2 standRect,
		bool hasBanner, Rect2 bannerRect,
		bool hasCheck, Rect2 checkRect,
		bool hasNext, Rect2 nextRect,
		bool hasMenu, Rect2 menuRect,
		bool hasReset, Rect2 resetRect,
		bool hasRotate, Rect2 rotateRect,
		bool hasHint, Rect2 hintRect)
	{
		Color goldCol = new("E8B93C");
		Color goldBright = new("FFE98F");
		Color silverCol = new("EAF1FF");

		float exprRad = ResolveControlCornerRadius(_expressionLabel, "normal", 20f);
		float checkRad = ResolveControlCornerRadius(_checkButton, "normal", 14f);
		float nextRad = ResolveControlCornerRadius(_nextLevelButton, "normal", 14f);
		float standRad = ResolveControlCornerRadius(_barterStandPanel, "panel", 18f);
		float bannerRad = ResolveControlCornerRadius(_barterHeaderBanner, "panel", 12f);

		// 1. Halo divino y rayos de Zeus redondeados siguiendo el border_radius real de cada tarjeta/botón
		float boltAlpha = 0.86f + 0.14f * _celestialProgress;
		DrawZeusLightningRoundedRect(exprRect.Grow(1.0f), exprRad + 1.0f, hSegs: 12, vSegs: 2, maxJitter: 3.2f + _celestialProgress * 1.1f, seedBase: 1.1f, alphaScale: boltAlpha, drawForks: true);
		if (hasCheck)
			DrawZeusLightningRoundedRect(checkRect.Grow(1.0f), checkRad + 1.0f, hSegs: 5, vSegs: 1, maxJitter: 2.3f, seedBase: 5.3f, alphaScale: 0.90f, drawForks: true);
		if (hasNext && IsInstanceValid(_nextLevelButton) && !_nextLevelButton.Disabled)
			DrawZeusLightningRoundedRect(nextRect.Grow(1.0f), nextRad + 1.0f, hSegs: 5, vSegs: 1, maxJitter: 2.1f, seedBase: 7.7f, alphaScale: 0.85f, drawForks: true);

		if (hasStand)
		{
			DrawRoundedRectOutline(standRect.Grow(2.2f), standRad + 2.2f, goldCol with { A = 0.24f }, 5.0f);
			DrawRoundedRectOutline(standRect.Grow(0.8f), standRad + 0.8f, goldCol with { A = 0.84f }, 1.8f);
			DrawRoundedRectOutline(standRect.Grow(-2.5f), MathF.Max(2f, standRad - 2.5f), silverCol with { A = 0.72f }, 1.1f);
		}
		if (hasBanner)
		{
			float bxTrim = MathF.Min(bannerRad * 0.75f, bannerRect.Size.X * 0.18f);
			DrawZeusLightningBolt(bannerRect.Position + new Vector2(bxTrim, 0f), new Vector2(bannerRect.End.X - bxTrim, bannerRect.Position.Y), Vector2.Up, segments: 5, maxJitter: 2.0f, seed: 3.9f, alphaScale: 0.80f, drawFork: false);
			DrawZeusLightningBolt(new Vector2(bannerRect.End.X - bxTrim, bannerRect.End.Y), new Vector2(bannerRect.Position.X + bxTrim, bannerRect.End.Y), Vector2.Down, segments: 5, maxJitter: 1.8f, seed: 6.1f, alphaScale: 0.76f, drawFork: false);
		}

		// 2. Destello luminoso diagonal periódico sobre ExpressionLabel (y secundario en BarterHeader)
		DrawShimmerSweep(exprRect, inset: 7.5f, period: 4.2f, activeDur: 1.35f, phaseOffset: 0.0f, goldBright);
		if (hasBanner)
			DrawShimmerSweep(bannerRect, inset: 4.5f, period: 4.2f, activeDur: 1.0f, phaseOffset: 1.85f, goldBright with { A = 0.14f });

		// 3. Laureles dorados y plateados creciendo en riqueza de Lv 41 a Lv 50
		int leafPairs = 3 + (int)MathF.Round(_celestialProgress * 3f); // 3 en Lv41 -> 6 en Lv50
		DrawLaurelArc(
			new Vector2(exprRect.Position.X + 12f, exprRect.End.Y - 12f),
			new Vector2(exprRect.Position.X + 44f, exprRect.Position.Y + 12f),
			bend: -12f, leafPairs, flipNormal: false, goldCol, silverCol, goldBright);
		DrawLaurelArc(
			new Vector2(exprRect.End.X - 12f, exprRect.End.Y - 12f),
			new Vector2(exprRect.End.X - 44f, exprRect.Position.Y + 12f),
			bend: 12f, leafPairs, flipNormal: true, goldCol, silverCol, goldBright);

		if (hasBanner)
		{
			int bannerPairs = 2 + (int)MathF.Round(_celestialProgress * 2f);
			DrawLaurelArc(
				new Vector2(bannerRect.Position.X + 8f, bannerRect.End.Y - 5f),
				new Vector2(bannerRect.Position.X + 26f, bannerRect.Position.Y + 5f),
				bend: -5f, bannerPairs, flipNormal: false, goldCol, silverCol, goldBright);
			DrawLaurelArc(
				new Vector2(bannerRect.End.X - 8f, bannerRect.End.Y - 5f),
				new Vector2(bannerRect.End.X - 26f, bannerRect.Position.Y + 5f),
				bend: 5f, bannerPairs, flipNormal: true, goldCol, silverCol, goldBright);
		}

		// Corona astral en borde superior central de la placa de ecuación para el clímax (Lv 46–50)
		if (_celestialProgress > 0.45f)
		{
			float crownStrength = (_celestialProgress - 0.45f) / 0.55f;
			Vector2 topCenter = new(exprRect.GetCenter().X, exprRect.Position.Y - 1.0f);
			float pulse = 0.72f + 0.28f * MathF.Sin(_clock * 1.5f);
			DrawLeafPoly(topCenter + new Vector2(-10f, 2f), new Vector2(-0.92f, -0.35f), 11f, 3.0f, goldCol, goldBright);
			DrawLeafPoly(topCenter + new Vector2(10f, 2f), new Vector2(0.92f, -0.35f), 11f, 3.0f, goldCol, goldBright);
			DrawStar4(topCenter + new Vector2(0f, -1.5f), 5.8f + crownStrength * 1.6f, 1.7f, goldBright with { A = pulse });
		}

		// 4. Estrellas de 4 puntas y chispas en nubes superiores izquierdas
		if (hasMenu) DrawCelestialTopButtonAccent(menuRect, 0, goldCol, goldBright, silverCol);
		if (hasReset) DrawCelestialTopButtonAccent(resetRect, 1, goldCol, goldBright, silverCol);
		if (hasRotate) DrawCelestialTopButtonAccent(rotateRect, 2, goldCol, goldBright, silverCol);
		if (hasHint) DrawCelestialTopButtonAccent(hintRect, 3, goldCol, goldBright, silverCol);

		int borderStars = 4 + (int)MathF.Round(_celestialProgress * 6f);
		for (int i = 0; i < borderStars; i++)
		{
			float twinkle = 0.35f + 0.65f * MathF.Sin(_clock * 1.6f + i * 1.37f);
			Color c = (i % 3 == 0 && _celestialProgress > 0.3f) ? silverCol : goldBright;
			float t = (i + 0.5f) / borderStars;
			if (hasBoard)
			{
				Vector2 p = new(Mathf.Lerp(boardRect.Position.X + 46f, boardRect.End.X - 46f, t), boardRect.Position.Y - 0.5f);
				DrawStar4(p, 4.4f + _celestialProgress * 1.3f, 1.3f, c with { A = 0.25f + 0.75f * twinkle });
			}
		}

		float twinkleCorner = 0.55f + 0.45f * MathF.Sin(_clock * 1.4f);
		DrawStar4(new Vector2(exprRect.Position.X + 10f, exprRect.Position.Y + 10f), 5.2f, 1.5f, goldBright with { A = twinkleCorner });
		DrawStar4(new Vector2(exprRect.End.X - 10f, exprRect.Position.Y + 10f), 5.2f, 1.5f, goldBright with { A = twinkleCorner });
		if (hasCheck)
			DrawStar4(new Vector2(checkRect.Position.X + 8f, checkRect.Position.Y + 6f), 4.6f, 1.3f, silverCol with { A = twinkleCorner });
	}

	// =========================================================================
	// MODO INFINITO ARCADE (Acentos cálidos y llamas en controles superiores)
	// =========================================================================

	private static Color SampleEndlessStreakColor(float phase, int streak, float offset)
	{
		float p = 0.5f + 0.5f * MathF.Sin(phase * 2.1f + offset);
		if (streak >= 6)
		{
			Color violet = new("B238E8");
			Color crimson = new("FF365E");
			Color whiteGold = new("FFF09C");
			return p < 0.5f ? violet.Lerp(crimson, p * 2.0f) : crimson.Lerp(whiteGold, (p - 0.5f) * 2.0f);
		}
		if (streak >= 3)
		{
			Color crimson = new("E63238");
			Color orange = new("FF6E1A");
			Color gold = new("FFE14D");
			return p < 0.5f ? crimson.Lerp(orange, p * 2.0f) : orange.Lerp(gold, (p - 0.5f) * 2.0f);
		}
		if (streak >= 1)
			return new Color("F57622").Lerp(new Color("FFC247"), p);
		return new Color("B86634").Lerp(new Color("E88B38"), p);
	}

	private static Color SampleEndlessStreakCoreColor(int streak)
	{
		if (streak >= 6)
			return new Color(1.00f, 0.99f, 0.90f, 0.98f);
		if (streak >= 3)
			return new Color(1.00f, 0.95f, 0.50f, 0.96f);
		if (streak >= 1)
			return new Color(1.00f, 0.90f, 0.43f, 0.94f);
		return new Color(1.00f, 0.82f, 0.40f, 0.90f);
	}

	private void DrawEndlessChrome(
		Rect2 exprRect,
		bool hasBoard, Rect2 boardRect,
		bool hasStand, Rect2 standRect,
		bool hasBanner, Rect2 bannerRect,
		bool hasCheck, Rect2 checkRect,
		bool hasNext, Rect2 nextRect,
		bool hasMenu, Rect2 menuRect,
		bool hasReset, Rect2 resetRect,
		bool hasRotate, Rect2 rotateRect,
		bool hasHint, Rect2 hintRect)
	{
		int streak = GameManager.EndlessStreak;
		Color firePrimary = SampleEndlessStreakColor(_clock, streak, 0.0f);
		Color fireSecondary = SampleEndlessStreakColor(_clock, streak, 1.8f);
		Color fireCore = SampleEndlessStreakCoreColor(streak);
		float pulse = 0.65f + 0.35f * MathF.Sin(_clock * 3.4f);

		float exprRad = ResolveControlCornerRadius(_expressionLabel, "normal", 20f);
		float checkRad = ResolveControlCornerRadius(_checkButton, "normal", 14f);
		float nextRad = ResolveControlCornerRadius(_nextLevelButton, "normal", 14f);
		float standRad = ResolveControlCornerRadius(_barterStandPanel, "panel", 18f);

		// 1. Halo ambiental redondeado en racha 2+ y ascuas laterales
		if (streak >= 2)
		{
			float auraAlpha = streak >= 6 ? 0.22f : (streak >= 3 ? 0.17f : 0.12f);
			DrawRoundedRectOutline(exprRect.Grow(6.5f), exprRad + 6.5f, firePrimary with { A = auraAlpha * pulse }, 9.5f);
			if (hasBoard)
			{
				for (int m = 0; m < 4; m++)
				{
					float r = Mathf.PosMod(_clock * 0.42f + m * 0.25f, 1.0f);
					float my = Mathf.Lerp(boardRect.End.Y - 24f, boardRect.Position.Y + 24f, r);
					DrawCircle(new Vector2(boardRect.Position.X - 6f + MathF.Sin(_clock * 3.5f + m) * 2.5f, my), 2.2f, fireCore with { A = (1f - r) * 0.85f });
					DrawCircle(new Vector2(boardRect.End.X + 6f + MathF.Cos(_clock * 3.5f + m) * 2.5f, my), 2.2f, firePrimary with { A = (1f - r) * 0.85f });
				}
			}
		}

		// 2. Placa central de ecuación: marco de fuego redondeado, destello y llamas ancladas al arco curvo
		DrawEndlessFireRoundedFrame(exprRect, exprRad, streak, firePrimary, fireSecondary, fireCore);
		if (streak >= 1)
			DrawShimmerSweep(exprRect, inset: 7.5f, period: 3.6f, activeDur: 1.15f, phaseOffset: 0.4f, fireCore with { A = streak >= 6 ? 0.24f : 0.16f });

		float cW = streak >= 6 ? 12.2f : (streak >= 3 ? 10.8f : (streak >= 1 ? 9.6f : 8.4f));
		float cH = streak >= 6 ? 16.2f : (streak >= 3 ? 13.8f : (streak >= 1 ? 11.8f : 10.0f));
		float exprArc45 = exprRad * 0.2928932f;
		DrawDirectionalFlame(exprRect.Position + new Vector2(exprArc45, exprArc45), new Vector2(0.7071f, 0.7071f), cW, cH, MathF.Sin(_clock * 5.2f) * 1.6f, firePrimary with { A = 0.92f }, fireCore);
		DrawDirectionalFlame(new Vector2(exprRect.End.X - exprArc45, exprRect.Position.Y + exprArc45), new Vector2(-0.7071f, 0.7071f), cW, cH, MathF.Sin(_clock * 5.2f + 1.4f) * 1.6f, firePrimary with { A = 0.92f }, fireCore);
		if (streak >= 1)
		{
			DrawDirectionalFlame(new Vector2(exprRect.Position.X + exprArc45, exprRect.End.Y - exprArc45), new Vector2(0.7071f, -0.7071f), cW * 0.92f, cH * 0.90f, MathF.Sin(_clock * 5.4f + 2.8f) * 1.5f, fireSecondary with { A = 0.90f }, fireCore);
			DrawDirectionalFlame(exprRect.End - new Vector2(exprArc45, exprArc45), new Vector2(-0.7071f, -0.7071f), cW * 0.92f, cH * 0.90f, MathF.Sin(_clock * 5.4f + 4.1f) * 1.5f, fireSecondary with { A = 0.90f }, fireCore);
		}

		float minShoulderX = exprRect.Position.X + exprRad + 6f;
		float maxShoulderX = exprRect.End.X - exprRad - 6f;
		if (streak >= 6)
		{
			// Corona fénix en hombros izquierdo/derecho respetando el tramo recto superior/inferior
			for (int i = 0; i < 8; i++)
			{
				float t = i < 4 ? Mathf.Lerp(0.02f, 0.20f, i / 3.0f) : Mathf.Lerp(0.80f, 0.98f, (i - 4) / 3.0f);
				float fx = Mathf.Lerp(minShoulderX, maxShoulderX, t);
				float wave = 0.5f + 0.5f * MathF.Sin(_clock * 7.2f + i * 1.1f);
				float sway = MathF.Sin(_clock * 5.0f + i * 1.5f) * 2.2f;
				DrawDirectionalFlame(new Vector2(fx, exprRect.Position.Y + 2f), Vector2.Up, 10.6f, Mathf.Lerp(8.0f, 11.4f, wave), sway, firePrimary with { A = 0.94f }, fireCore);
				DrawDirectionalFlame(new Vector2(fx, exprRect.End.Y - 2f), Vector2.Down, 10.0f, Mathf.Lerp(7.6f, 10.8f, wave), -sway, fireSecondary with { A = 0.90f }, fireCore);
			}
			DrawDirectionalFlame(new Vector2(exprRect.Position.X + 2f, exprRect.Position.Y + exprRad + 10f), Vector2.Left, 10.8f, 12.6f, -1.8f, fireSecondary with { A = 0.94f }, fireCore);
			DrawDirectionalFlame(new Vector2(exprRect.Position.X + 2f, exprRect.End.Y - exprRad - 10f), Vector2.Left, 10.4f, 11.8f, -1.5f, firePrimary with { A = 0.92f }, fireCore);
			DrawDirectionalFlame(new Vector2(exprRect.End.X - 2f, exprRect.Position.Y + exprRad + 10f), Vector2.Right, 10.8f, 12.6f, 1.8f, fireSecondary with { A = 0.94f }, fireCore);
			DrawDirectionalFlame(new Vector2(exprRect.End.X - 2f, exprRect.End.Y - exprRad - 10f), Vector2.Right, 10.4f, 11.8f, 1.5f, firePrimary with { A = 0.92f }, fireCore);
		}
		else if (streak >= 3)
		{
			for (int i = 0; i < 6; i++)
			{
				float t = i < 3 ? Mathf.Lerp(0.02f, 0.19f, i / 2.0f) : Mathf.Lerp(0.81f, 0.98f, (i - 3) / 2.0f);
				float fx = Mathf.Lerp(minShoulderX, maxShoulderX, t);
				float wave = 0.5f + 0.5f * MathF.Sin(_clock * 6.8f + i * 1.3f);
				float sway = MathF.Sin(_clock * 4.8f + i * 1.6f) * 1.9f;
				DrawDirectionalFlame(new Vector2(fx, exprRect.Position.Y + 2f), Vector2.Up, 9.6f, Mathf.Lerp(7.2f, 10.4f, wave), sway, firePrimary with { A = 0.92f }, fireCore);
			}
			DrawDirectionalFlame(new Vector2(exprRect.Position.X + 2f, exprRect.GetCenter().Y), Vector2.Left, 10.0f, 11.5f, -1.5f, fireSecondary with { A = 0.90f }, fireCore);
			DrawDirectionalFlame(new Vector2(exprRect.End.X - 2f, exprRect.GetCenter().Y), Vector2.Right, 10.0f, 11.5f, 1.5f, fireSecondary with { A = 0.90f }, fireCore);
		}
		else if (streak >= 1)
		{
			for (int i = 0; i < 4; i++)
			{
				float t = i < 2 ? Mathf.Lerp(0.03f, 0.16f, i) : Mathf.Lerp(0.84f, 0.97f, i - 2);
				float fx = Mathf.Lerp(minShoulderX, maxShoulderX, t);
				float wave = 0.5f + 0.5f * MathF.Sin(_clock * 6.2f + i * 1.4f);
				float sway = MathF.Sin(_clock * 4.5f + i * 1.2f) * 1.5f;
				DrawDirectionalFlame(new Vector2(fx, exprRect.Position.Y + 2f), Vector2.Up, 9.0f, Mathf.Lerp(6.2f, 9.2f, wave), sway, firePrimary with { A = 0.88f }, fireCore);
			}
		}

		// 3. Botón Comprobar y Siguiente nivel
		if (hasCheck)
		{
			if (streak >= 1)
			{
				DrawEndlessFireRoundedFrame(checkRect, checkRad, streak, firePrimary, fireSecondary, fireCore);
				float cw = streak >= 6 ? 9.2f : 8.2f;
				float ch = streak >= 6 ? 11.5f : (streak >= 3 ? 9.8f : 8.0f);
				float checkArc45 = checkRad * 0.2928932f;
				DrawDirectionalFlame(checkRect.Position + new Vector2(checkArc45, checkArc45), new Vector2(0.7071f, 0.7071f), cw, ch, 1.0f, firePrimary with { A = 0.92f }, fireCore);
				DrawDirectionalFlame(new Vector2(checkRect.End.X - checkArc45, checkRect.Position.Y + checkArc45), new Vector2(-0.7071f, 0.7071f), cw, ch, -1.0f, firePrimary with { A = 0.92f }, fireCore);
			}
			int checkFlames = streak >= 6 ? 4 : (streak >= 3 ? 2 : 0);
			for (int f = 0; f < checkFlames; f++)
			{
				float fx = f < checkFlames / 2
					? Mathf.Lerp(checkRect.Position.X + checkRad + 8f, checkRect.Position.X + checkRad + 34f, f)
					: Mathf.Lerp(checkRect.End.X - checkRad - 34f, checkRect.End.X - checkRad - 8f, f - checkFlames / 2);
				float fh = streak >= 6 ? 10.0f : 8.4f;
				float sway = MathF.Sin(_clock * 5.8f + f * 1.4f) * 1.6f;
				DrawDirectionalFlame(new Vector2(fx, checkRect.Position.Y + 2f), Vector2.Up, 8.8f, fh, sway, firePrimary with { A = 0.92f }, fireCore);
			}
			if (streak >= 6)
			{
				DrawDirectionalFlame(new Vector2(checkRect.Position.X + 2f, checkRect.GetCenter().Y), Vector2.Left, 9.0f, 10.5f, -1.2f, fireSecondary with { A = 0.92f }, fireCore);
				DrawDirectionalFlame(new Vector2(checkRect.End.X - 2f, checkRect.GetCenter().Y), Vector2.Right, 9.0f, 10.5f, 1.2f, fireSecondary with { A = 0.92f }, fireCore);
			}
			else if (streak == 0)
			{
				DrawStar4(new Vector2(checkRect.End.X - checkRad * 0.7f - 4f, checkRect.Position.Y + 6f), 4.2f, 1.2f, fireCore with { A = 0.80f * pulse });
			}
		}

		if (hasNext && IsInstanceValid(_nextLevelButton) && !_nextLevelButton.Disabled && streak >= 1)
		{
			DrawEndlessFireRoundedFrame(nextRect, nextRad, streak, firePrimary, fireSecondary, fireCore);
			float nw = streak >= 6 ? 8.8f : 7.8f;
			float nh = streak >= 6 ? 10.8f : 8.5f;
			float nextArc45 = nextRad * 0.2928932f;
			DrawDirectionalFlame(nextRect.Position + new Vector2(nextArc45, nextArc45), new Vector2(0.7071f, 0.7071f), nw, nh, 0.9f, firePrimary with { A = 0.90f }, fireCore);
			DrawDirectionalFlame(new Vector2(nextRect.End.X - nextArc45, nextRect.Position.Y + nextArc45), new Vector2(-0.7071f, 0.7071f), nw, nh, -0.9f, firePrimary with { A = 0.90f }, fireCore);
		}

		// 4. Puesto de Trueque Arcade (borde redondeado y llamas de 7 vértices desde Racha 2+)
		if (hasStand && hasBanner)
		{
			DrawLine(new Vector2(bannerRect.Position.X + 12f, bannerRect.End.Y + 2f), new Vector2(bannerRect.End.X - 12f, bannerRect.End.Y + 2f), firePrimary with { A = 0.55f * pulse }, 1.6f);
			if (streak >= 2)
			{
				DrawRoundedRectOutline(standRect.Grow(1.5f), standRad + 1.5f, firePrimary with { A = (streak >= 6 ? 0.36f : 0.24f) * pulse }, streak >= 6 ? 4.4f : 2.8f);
				float sw = streak >= 6 ? 10.4f : 9.0f;
				float sh = streak >= 6 ? 12.2f : (streak >= 3 ? 10.0f : 8.4f);
				DrawDirectionalFlame(new Vector2(standRect.Position.X + standRad + 6f, standRect.Position.Y + 2f), Vector2.Up, sw, sh, -1.1f, firePrimary with { A = 0.92f }, fireCore);
				DrawDirectionalFlame(new Vector2(standRect.End.X - standRad - 6f, standRect.Position.Y + 2f), Vector2.Up, sw, sh, 1.1f, firePrimary with { A = 0.92f }, fireCore);
				if (streak >= 3)
				{
					DrawDirectionalFlame(new Vector2(bannerRect.Position.X + 26f, bannerRect.Position.Y + 3f), Vector2.Up, sw * 0.92f, sh * 0.92f, -0.8f, fireSecondary with { A = 0.90f }, fireCore);
					DrawDirectionalFlame(new Vector2(bannerRect.End.X - 26f, bannerRect.Position.Y + 3f), Vector2.Up, sw * 0.92f, sh * 0.92f, 0.8f, fireSecondary with { A = 0.90f }, fireCore);
				}
				if (streak >= 6)
				{
					DrawDirectionalFlame(new Vector2(standRect.GetCenter().X - 42f, standRect.Position.Y + 2f), Vector2.Up, 9.6f, 11.2f, 0.7f, firePrimary with { A = 0.92f }, fireCore);
					DrawDirectionalFlame(new Vector2(standRect.GetCenter().X + 42f, standRect.Position.Y + 2f), Vector2.Up, 9.6f, 11.2f, -0.7f, firePrimary with { A = 0.92f }, fireCore);
				}
			}
		}

		// 5. Los 4 botones-llama superiores izquierdos escalando con la racha
		if (hasMenu) DrawEndlessTopButtonAccent(menuRect, 0, streak, firePrimary, fireSecondary, fireCore);
		if (hasReset) DrawEndlessTopButtonAccent(resetRect, 1, streak, firePrimary, fireSecondary, fireCore);
		if (hasRotate) DrawEndlessTopButtonAccent(rotateRect, 2, streak, firePrimary, fireSecondary, fireCore);
		if (hasHint) DrawEndlessTopButtonAccent(hintRect, 3, streak, firePrimary, fireSecondary, fireCore);
	}

	// =========================================================================
	// ORNAMENTOS POR BIOMA PARA LOS 4 BOTONES SUPERIORES IZQUIERDOS (CERO-GC)
	// =========================================================================

	private void DrawSpringTopButtonAccent(Rect2 rect, int idx, Color stemCol, Color leafDark, Color leafLight, Color veinCol)
	{
		bool isLeftCol = (idx % 2) == 0;
		bool isTopRow = idx < 2;
		float phase = idx * 0.9f;
		float sway = MathF.Sin(_clock * 1.8f + phase) * 0.14f;

		float anchorX = isLeftCol ? rect.Position.X + 11f : rect.End.X - 11f;
		float anchorY = isTopRow ? rect.Position.Y + 2.5f : rect.Position.Y + 10f;
		Vector2 dir = isLeftCol
			? (isTopRow ? new Vector2(-0.52f, -0.86f) : new Vector2(-0.88f, -0.45f))
			: (isTopRow ? new Vector2(0.52f, -0.86f) : new Vector2(0.88f, -0.45f));

		DrawSprout(new Vector2(anchorX, anchorY), dir.Rotated(sway), 6.2f, stemCol, leafDark, leafLight, veinCol);

		float budX = isLeftCol ? rect.Position.X + 22f : rect.End.X - 22f;
		float budY = isTopRow ? rect.Position.Y + 3.0f : rect.End.Y - 3.5f;
		DrawCircle(new Vector2(budX, budY), 1.9f, leafLight with { A = 0.85f });
	}

	private void DrawSakuraTopButtonAccent(Rect2 rect, int idx, Color woodDark, Color petalSoft, Color petalMid, Color centerGold)
	{
		bool isLeftCol = (idx % 2) == 0;
		bool isTopRow = idx < 2;
		float spin = (isLeftCol ? 1f : -1f) * _clock * 0.28f + idx * 0.7f;
		float swayY = MathF.Sin(_clock * 1.5f + idx * 1.1f) * 1.1f;

		Vector2 root = new(isLeftCol ? rect.Position.X + 3f : rect.End.X - 3f, rect.Position.Y + 13f);
		Vector2 tip = new(isLeftCol ? rect.Position.X + 10.5f : rect.End.X - 10.5f, rect.Position.Y + 5f + swayY * 0.4f);
		DrawLine(root, tip, woodDark, 1.8f);
		DrawSakuraBlossom(tip, 4.4f, spin, petalSoft, petalMid, centerGold);

		Vector2 oppCorner = new(isLeftCol ? rect.Position.X + 11f : rect.End.X - 11f, isTopRow ? rect.End.Y - 4f : rect.End.Y - 5f);
		DrawCircle(oppCorner, 2.2f, petalSoft with { A = 0.85f });
	}

	private void DrawAutumnTopButtonAccent(Rect2 rect, int idx, float gust, Color leafMain, Color leafAmber, Color veinCol)
	{
		bool isLeftCol = (idx % 2) == 0;
		Color chiselLit = new(1.0f, 0.82f, 0.56f, 0.64f);
		Color amberGlow = new("FFBE42");
		Color amberSpec = new("FFF5C8");

		// Borde biselado de piedra tallada en esquina opuesta
		Vector2 corner = new(isLeftCol ? rect.End.X - 9f : rect.Position.X + 9f, rect.Position.Y + 3f);
		float dir = isLeftCol ? 1f : -1f;
		DrawLine(corner, corner + new Vector2(-dir * 7f, 0f), chiselLit, 1.4f);
		DrawLine(corner, corner + new Vector2(dir * 5f, 5f), chiselLit, 1.4f);

		// Micro-cristal de ámbar en esquina inferior exterior
		Vector2 shard = new(isLeftCol ? rect.Position.X + 9f : rect.End.X - 9f, rect.End.Y - 6f);
		DrawCrystalShard(shard, new Vector2(dir * -0.4f, -0.9f), 4.6f, 2.1f, amberGlow, amberSpec);

		// Hoja otoñal cobriza/ámbar en esquina superior exterior
		Vector2 leafAnchor = new(isLeftCol ? rect.Position.X + 10f : rect.End.X - 10f, rect.Position.Y + 4f);
		Vector2 leafDir = (isLeftCol ? new Vector2(-0.72f, -0.68f) : new Vector2(0.72f, -0.68f)).Rotated(gust * 0.22f);
		DrawLeafPoly(leafAnchor, leafDir, 6.8f, 2.4f, leafMain, veinCol);
	}

	private void DrawBurrowTopButtonAccent(Rect2 rect, int idx, Color primaryGlow, Color secondaryGlow)
	{
		bool isLeftCol = (idx % 2) == 0;
		Color crystalCore = Colors.White with { A = 0.78f };
		float sx = isLeftCol ? rect.Position.X + 8.5f : rect.End.X - 8.5f;
		float sy = rect.Position.Y + 9f;
		Vector2 tilt = isLeftCol ? new Vector2(-0.42f, -0.90f) : new Vector2(0.42f, -0.90f);

		DrawCrystalShard(new Vector2(sx, sy), tilt, 5.4f, 2.0f, primaryGlow with { A = 0.88f }, crystalCore);
		DrawCrystalShard(new Vector2(sx + (isLeftCol ? 3.5f : -3.5f), sy - 2f), tilt.Rotated(isLeftCol ? 0.38f : -0.38f), 4.0f, 1.5f, secondaryGlow with { A = 0.85f }, crystalCore);

		Vector2 orbPos = new(isLeftCol ? rect.End.X - 8f : rect.Position.X + 8f, rect.End.Y - 6f);
		DrawGlowingOrb(orbPos, 2.1f, secondaryGlow, 0.7f + idx * 1.15f);
	}

	private void DrawWinterTopButtonAccent(Rect2 rect, int idx, Color frostTrim, Color frostHighlight, float spin)
	{
		DrawFrostEdge(rect, inset: 12f, frostTrim, frostHighlight);
		bool isLeftCol = (idx % 2) == 0;
		float dir = isLeftCol ? 1f : -1f;
		Vector2 flakeCenter = new(isLeftCol ? rect.Position.X + 9.5f : rect.End.X - 9.5f, rect.Position.Y + 8.5f);
		DrawSnowflake6(flakeCenter, 4.4f, dir * spin + idx * 0.55f, frostHighlight, 1.05f);
	}

	private void DrawCelestialTopButtonAccent(Rect2 rect, int idx, Color goldCol, Color goldBright, Color silverCol)
	{
		bool isLeftCol = (idx % 2) == 0;
		float twinkle = 0.55f + 0.45f * MathF.Sin(_clock * 1.5f + idx * 1.25f);
		float moteAlpha = 0.45f + 0.40f * MathF.Sin(_clock * 1.2f + idx * 1.85f);

		// Estrella olímpica serena acunada sobre la curva superior de la nueva nube 360°
		Vector2 starPos = new(isLeftCol ? rect.Position.X + 18f : rect.End.X - 18f, rect.Position.Y + 9f);
		DrawStar4(starPos, 4.0f, 1.2f, goldBright with { A = twinkle });

		// Destello suave plateado-dorado en el hombro opuesto de la nube
		Vector2 motePos = new(isLeftCol ? rect.End.X - 19f : rect.Position.X + 19f, rect.Position.Y + 10f);
		Color moteCol = goldCol.Lerp(silverCol, 0.55f);
		DrawCircle(motePos, 2.8f, goldBright with { A = 0.18f * moteAlpha });
		DrawCircle(motePos, 1.5f, moteCol with { A = moteAlpha });
	}

	private static float ResolveControlCornerRadius(Control target, string styleName, float fallback)
	{
		if (target != null && IsInstanceValid(target) && target.GetThemeStylebox(styleName) is StyleBoxFlat sb)
			return MathF.Max(0f, sb.CornerRadiusTopLeft);
		return fallback;
	}

	private void DrawRoundedRectOutline(Rect2 r, float cornerRadius, Color col, float width)
	{
		if (r.Size.X <= 1f || r.Size.Y <= 1f || col.A <= 0.002f)
			return;

		float rad = Mathf.Clamp(cornerRadius, 0f, MathF.Min(r.Size.X, r.Size.Y) * 0.5f);
		if (rad <= 0.5f)
		{
			DrawRect(r, col, false, width);
			return;
		}

		const int steps = 6;
		float left = r.Position.X;
		float top = r.Position.Y;
		float right = r.End.X;
		float bottom = r.End.Y;

		int idx = 0;
		void AddArc(float cx, float cy, float a0, float a1)
		{
			for (int i = 0; i <= steps; i++)
			{
				float a = Mathf.Lerp(a0, a1, i / (float)steps);
				_roundedRectPts[idx++] = new Vector2(cx + MathF.Cos(a) * rad, cy + MathF.Sin(a) * rad);
			}
		}

		AddArc(left + rad, top + rad, MathF.PI, MathF.PI * 1.5f);
		AddArc(right - rad, top + rad, -MathF.PI * 0.5f, 0f);
		AddArc(right - rad, bottom - rad, 0f, MathF.PI * 0.5f);
		AddArc(left + rad, bottom - rad, MathF.PI * 0.5f, MathF.PI);
		_roundedRectPts[idx] = _roundedRectPts[0];

		DrawPolyline(_roundedRectPts, col, width, antialiased: true);
	}

	private void DrawEndlessFireRoundedFrame(Rect2 r, float cornerRadius, int streak, Color firePrimary, Color fireSecondary, Color fireCore)
	{
		float pulse = 0.72f + 0.28f * MathF.Sin(_clock * (3.2f + MathF.Min(streak, 8) * 0.4f));
		if (streak >= 6)
		{
			DrawRoundedRectOutline(r.Grow(2.5f), cornerRadius + 2.5f, fireSecondary with { A = 0.30f * pulse }, 5.5f);
			DrawRoundedRectOutline(r.Grow(0.5f), cornerRadius + 0.5f, firePrimary with { A = 0.72f * pulse }, 2.4f);
			DrawRoundedRectOutline(r.Grow(-1.0f), MathF.Max(2f, cornerRadius - 1.0f), fireCore with { A = 0.88f }, 1.2f);
		}
		else if (streak >= 3)
		{
			DrawRoundedRectOutline(r.Grow(1.8f), cornerRadius + 1.8f, firePrimary with { A = 0.36f * pulse }, 4.2f);
			DrawRoundedRectOutline(r.Grow(-1.0f), MathF.Max(2f, cornerRadius - 1.0f), fireSecondary with { A = 0.72f }, 1.8f);
		}
		else if (streak >= 1)
		{
			DrawRoundedRectOutline(r.Grow(1.0f), cornerRadius + 1.0f, firePrimary with { A = 0.34f * pulse }, 3.0f);
			DrawRoundedRectOutline(r.Grow(-1.2f), MathF.Max(2f, cornerRadius - 1.2f), fireCore with { A = 0.56f * pulse }, 1.4f);
		}
		else
		{
			DrawRoundedRectOutline(r.Grow(-1.5f), MathF.Max(2f, cornerRadius - 1.5f), firePrimary with { A = 0.38f * pulse }, 1.5f);
		}
	}

	private void DrawEndlessTopButtonAccent(Rect2 rect, int idx, int streak, Color firePrimary, Color fireSecondary, Color fireCore)
	{
		bool isLeftCol = (idx % 2) == 0;
		float calmTwinkle = 0.50f + 0.50f * MathF.Sin(_clock * 1.8f + idx * 1.35f);
		float glowBoost = streak >= 6 ? 1.0f : (streak >= 3 ? 0.88f : 0.72f);

		Color starGold = new("FFE28A");
		Color highlightTint = new Color(0.86f, 0.74f, 0.96f, 0.30f * glowBoost)
			.Lerp(new Color(0.95f, 0.72f, 0.42f, 0.34f * glowBoost), streak >= 1 ? 0.5f : 0.2f);

		// Destello interior sutil en el borde superior de la placa nocturna
		DrawLine(
			new Vector2(rect.Position.X + 14f, rect.Position.Y + 3.0f),
			new Vector2(rect.End.X - 14f, rect.Position.Y + 3.0f),
			highlightTint,
			1.2f);

		// Estrella serena de 4 puntas en la esquina superior exterior (cero cuernos/flamas)
		Vector2 starPos = new(isLeftCol ? rect.Position.X + 9f : rect.End.X - 9f, rect.Position.Y + 8f);
		DrawStar4(starPos, 4.0f, 1.25f, starGold with { A = 0.42f + 0.52f * calmTwinkle });

		// Chispa de luz dorada ascendiendo suavemente junto al flanco exterior
		float rise = Mathf.PosMod(_clock * 0.48f + idx * 0.27f, 1.0f);
		float moteX = (isLeftCol ? rect.Position.X + 6f : rect.End.X - 6f) + MathF.Sin(_clock * 1.6f + idx * 1.7f) * 2.0f;
		float moteY = rect.Position.Y + 18f - rise * 14f;
		Color moteCol = fireCore.Lerp(starGold, 0.6f);
		DrawCircle(new Vector2(moteX, moteY), 1.6f, moteCol with { A = (1.0f - rise) * 0.55f * glowBoost });
	}

	private void DrawDirectionalFlame(Vector2 baseCenter, Vector2 dir, float width, float height, float sway, Color outerCol, Color coreCol)
	{
		Vector2 fwd = dir.Normalized();
		Vector2 side = new(-fwd.Y, fwd.X);
		float halfW = width * 0.5f;

		// Silueta curva orgánica de 7 vértices (igual a Board.DrawCornerFlame)
		_flamePts[0] = baseCenter - side * halfW;
		_flamePts[1] = baseCenter + fwd * (height * 0.42f) - side * (halfW * 0.85f);
		_flamePts[2] = baseCenter + fwd * (height * 0.78f) - side * (halfW * 0.35f) + side * (sway * 0.5f);
		_flamePts[3] = baseCenter + fwd * height + side * sway;
		_flamePts[4] = baseCenter + fwd * (height * 0.72f) + side * (halfW * 0.45f) + side * (sway * 0.5f);
		_flamePts[5] = baseCenter + fwd * (height * 0.38f) + side * (halfW * 0.88f);
		_flamePts[6] = baseCenter + side * halfW;
		DrawColoredPolygon(_flamePts, outerCol);

		float ih = height * 0.62f;
		float ihw = halfW * 0.50f;
		_flamePts[0] = baseCenter - side * ihw;
		_flamePts[1] = baseCenter + fwd * (ih * 0.40f) - side * (ihw * 0.82f);
		_flamePts[2] = baseCenter + fwd * (ih * 0.75f) - side * (ihw * 0.30f);
		_flamePts[3] = baseCenter + fwd * ih + side * (sway * 0.45f);
		_flamePts[4] = baseCenter + fwd * (ih * 0.70f) + side * (ihw * 0.38f);
		_flamePts[5] = baseCenter + fwd * (ih * 0.35f) + side * (ihw * 0.82f);
		_flamePts[6] = baseCenter + side * ihw;
		DrawColoredPolygon(_flamePts, coreCol);
	}

	private void DrawCrystalShard(Vector2 baseCenter, Vector2 dir, float length, float halfWidth, Color fillCol, Color coreCol)
	{
		Vector2 d = dir.Normalized();
		Vector2 n = new(-d.Y, d.X);
		_poly4[0] = baseCenter - n * (halfWidth * 0.6f);
		_poly4[1] = baseCenter + d * (length * 0.45f) + n * halfWidth;
		_poly4[2] = baseCenter + d * length;
		_poly4[3] = baseCenter + d * (length * 0.45f) - n * halfWidth;
		DrawColoredPolygon(_poly4, fillCol);
		DrawLine(baseCenter + d * (length * 0.15f), baseCenter + d * (length * 0.85f), coreCol, 1.0f);
	}

	private void DrawZeusLightningBolt(
		Vector2 p0,
		Vector2 p1,
		Vector2 outwardDir,
		int segments,
		float maxJitter,
		float seed,
		float alphaScale,
		bool drawFork)
	{
		if (segments < 2 || alphaScale <= 0.01f)
			return;

		Vector2 delta = p1 - p0;
		float len = delta.Length();
		if (len < 4f)
			return;

		Vector2 fwd = delta / len;
		Vector2 outward = outwardDir.Normalized();
		float rawTick = _clock * 0.85f;
		float tick0 = MathF.Floor(rawTick);
		float tick1 = tick0 + 1.0f;
		float frac = rawTick - tick0;
		float blend = frac * frac * (3.0f - 2.0f * frac);
		float gentleWave = MathF.Sin(_clock * 1.6f + seed * 2.3f) * 0.14f;

		Color haloCol = new(1.00f, 0.78f, 0.18f, 0.28f * alphaScale);
		Color bodyCol = new(1.00f, 0.90f, 0.42f, 0.88f * alphaScale);
		Color coreCol = new(1.00f, 0.99f, 0.92f, 0.96f * alphaScale);

		Vector2 prev = p0;
		for (int i = 1; i <= segments; i++)
		{
			float t = (float)i / segments;
			Vector2 basePos = p0 + delta * t;
			Vector2 cur = basePos;
			float h = 0f;
			if (i < segments)
			{
				float h0 = MathF.Sin(i * 19.1f + tick0 * 8.3f + seed * 10.7f) * 0.65f
					+ MathF.Cos(i * 29.7f - tick0 * 5.9f + seed * 4.1f) * 0.35f;
				float h1 = MathF.Sin(i * 19.1f + tick1 * 8.3f + seed * 10.7f) * 0.65f
					+ MathF.Cos(i * 29.7f - tick1 * 5.9f + seed * 4.1f) * 0.35f;
				h = Mathf.Lerp(h0, h1, blend);
				float offset = (h * 0.62f + 0.38f + gentleWave) * maxJitter;
				cur += outward * offset;
			}

			DrawLine(prev, cur, haloCol, 5.2f);
			DrawLine(prev, cur, bodyCol, 2.4f);
			DrawLine(prev, cur, coreCol, 1.1f);

			if (drawFork && i < segments && MathF.Abs(h) > 0.72f)
			{
				float forkStrength = Mathf.Clamp((MathF.Abs(h) - 0.72f) / 0.28f, 0f, 1f);
				float forkSign = h >= 0f ? 1f : -1f;
				Vector2 forkDir = (outward * 0.80f + fwd * (0.60f * forkSign)).Normalized();
				float forkLen = 8.5f + 3.5f * forkStrength;
				Vector2 mid = cur + forkDir * (forkLen * 0.52f) + fwd * (-1.8f * forkSign);
				Vector2 tip = cur + forkDir * forkLen;
				DrawLine(cur, mid, haloCol with { A = haloCol.A * 0.75f * forkStrength }, 3.4f);
				DrawLine(mid, tip, haloCol with { A = haloCol.A * 0.65f * forkStrength }, 2.6f);
				DrawLine(cur, mid, bodyCol with { A = bodyCol.A * 0.82f * forkStrength }, 1.6f);
				DrawLine(mid, tip, bodyCol with { A = bodyCol.A * 0.72f * forkStrength }, 1.2f);
				DrawLine(cur, mid, coreCol with { A = coreCol.A * 0.85f * forkStrength }, 0.8f);
				DrawLine(mid, tip, coreCol with { A = coreCol.A * 0.75f * forkStrength }, 0.65f);
			}

			prev = cur;
		}
	}

	private void DrawZeusLightningCornerArc(
		Vector2 arcCenter,
		float radius,
		float startAng,
		float endAng,
		int segments,
		float maxJitter,
		float seed,
		float alphaScale)
	{
		if (segments < 1 || radius <= 1f || alphaScale <= 0.01f)
			return;

		float rawTick = _clock * 0.85f;
		float tick0 = MathF.Floor(rawTick);
		float tick1 = tick0 + 1.0f;
		float frac = rawTick - tick0;
		float blend = frac * frac * (3.0f - 2.0f * frac);

		Color haloCol = new(1.00f, 0.78f, 0.18f, 0.28f * alphaScale);
		Color bodyCol = new(1.00f, 0.90f, 0.42f, 0.88f * alphaScale);
		Color coreCol = new(1.00f, 0.99f, 0.92f, 0.96f * alphaScale);

		Vector2 prev = arcCenter + new Vector2(MathF.Cos(startAng), MathF.Sin(startAng)) * radius;
		for (int i = 1; i <= segments; i++)
		{
			float t = (float)i / segments;
			float ang = Mathf.Lerp(startAng, endAng, t);
			Vector2 outward = new(MathF.Cos(ang), MathF.Sin(ang));
			Vector2 cur = arcCenter + outward * radius;
			if (i < segments)
			{
				float h0 = MathF.Sin(i * 19.1f + tick0 * 8.3f + seed * 10.7f) * 0.65f
					+ MathF.Cos(i * 29.7f - tick0 * 5.9f + seed * 4.1f) * 0.35f;
				float h1 = MathF.Sin(i * 19.1f + tick1 * 8.3f + seed * 10.7f) * 0.65f
					+ MathF.Cos(i * 29.7f - tick1 * 5.9f + seed * 4.1f) * 0.35f;
				float h = Mathf.Lerp(h0, h1, blend);
				cur += outward * ((h * 0.55f + 0.35f) * maxJitter);
			}

			DrawLine(prev, cur, haloCol, 5.0f, antialiased: true);
			DrawLine(prev, cur, bodyCol, 2.3f, antialiased: true);
			DrawLine(prev, cur, coreCol, 1.1f, antialiased: true);
			prev = cur;
		}
	}

	private void DrawZeusLightningRoundedRect(
		Rect2 r,
		float cornerRadius,
		int hSegs,
		int vSegs,
		float maxJitter,
		float seedBase,
		float alphaScale,
		bool drawForks)
	{
		float rad = Mathf.Clamp(cornerRadius, 2f, MathF.Min(r.Size.X, r.Size.Y) * 0.46f);

		DrawRoundedRectOutline(r.Grow(2.5f), rad + 2.5f, new Color(1.00f, 0.82f, 0.24f, 0.24f * alphaScale), 6.0f);
		DrawRoundedRectOutline(r.Grow(0.5f), rad + 0.5f, new Color(1.00f, 0.90f, 0.44f, 0.66f * alphaScale), 2.5f);

		float left = r.Position.X;
		float top = r.Position.Y;
		float right = r.End.X;
		float bottom = r.End.Y;

		// 4 tramos rectos recortados por rad + 4 arcos redondeados en las esquinas
		DrawZeusLightningBolt(new Vector2(left + rad, top), new Vector2(right - rad, top), Vector2.Up, hSegs, maxJitter, seedBase, alphaScale, drawForks);
		DrawZeusLightningCornerArc(new Vector2(right - rad, top + rad), rad, -MathF.PI * 0.5f, 0f, 4, maxJitter * 0.78f, seedBase + 0.7f, alphaScale);

		DrawZeusLightningBolt(new Vector2(right, top + rad), new Vector2(right, bottom - rad), Vector2.Right, vSegs, maxJitter, seedBase + 1.4f, alphaScale, drawForks);
		DrawZeusLightningCornerArc(new Vector2(right - rad, bottom - rad), rad, 0f, MathF.PI * 0.5f, 4, maxJitter * 0.78f, seedBase + 2.1f, alphaScale);

		DrawZeusLightningBolt(new Vector2(right - rad, bottom), new Vector2(left + rad, bottom), Vector2.Down, hSegs, maxJitter, seedBase + 2.8f, alphaScale, drawForks);
		DrawZeusLightningCornerArc(new Vector2(left + rad, bottom - rad), rad, MathF.PI * 0.5f, MathF.PI, 4, maxJitter * 0.78f, seedBase + 3.5f, alphaScale);

		DrawZeusLightningBolt(new Vector2(left, bottom - rad), new Vector2(left, top + rad), Vector2.Left, vSegs, maxJitter, seedBase + 4.2f, alphaScale, drawForks);
		DrawZeusLightningCornerArc(new Vector2(left + rad, top + rad), rad, MathF.PI, MathF.PI * 1.5f, 4, maxJitter * 0.78f, seedBase + 4.9f, alphaScale);
	}

	// =========================================================================
	// PRIMITIVAS VECTORIALES CERO-GC COMPARTIDAS
	// =========================================================================

	private void DrawSprout(Vector2 root, Vector2 dir, float size, Color stem, Color leafA, Color leafB, Color vein)
	{
		Vector2 d = dir.Normalized();
		Vector2 tip = root + d * (size * 0.48f);
		DrawLine(root, tip, stem, 1.7f);
		DrawLeafPoly(tip, d.Rotated(-0.58f), size, size * 0.34f, leafA, vein);
		DrawLeafPoly(tip, d.Rotated(0.58f), size * 0.88f, size * 0.30f, leafB, vein);
	}

	private void DrawSakuraBlossom(Vector2 center, float radius, float angle, Color petalOuter, Color petalInner, Color goldCenter)
	{
		float offset = radius * 0.56f;
		float blobR = radius * 0.42f;
		for (int p = 0; p < 5; p++)
		{
			float a = angle + p * (Twopi / 5.0f);
			Vector2 pt = center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * offset;
			DrawCircle(pt, blobR, petalOuter);
			DrawCircle(center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (offset * 0.65f), blobR * 0.55f, petalInner);
		}
		DrawCircle(center, radius * 0.28f, goldCenter);
	}

	private void DrawLeafPoly(Vector2 origin, Vector2 dir, float length, float halfWidth, Color fill, Color vein)
	{
		Vector2 d = dir.Normalized();
		Vector2 n = new(-d.Y, d.X);
		_poly4[0] = origin;
		_poly4[1] = origin + d * (length * 0.42f) + n * halfWidth;
		_poly4[2] = origin + d * length;
		_poly4[3] = origin + d * (length * 0.42f) - n * halfWidth;
		DrawColoredPolygon(_poly4, fill);
		DrawLine(origin + d * (length * 0.14f), origin + d * (length * 0.80f), vein, 1.0f);
	}

	private void DrawWavyVine(
		Vector2 start, Vector2 end, float amplitude, int segments, float phase,
		Color stemCol, Color leafA, Color leafB, Color veinCol)
	{
		Vector2 span = end - start;
		float len = span.Length();
		if (len < 4f)
			return;
		Vector2 fwd = span / len;
		Vector2 nrm = new(-fwd.Y, fwd.X);
		float gust = MathF.Sin(_clock * 1.4f + phase) * 0.65f + MathF.Sin(_clock * 3.1f + phase * 1.7f) * 0.35f;

		Vector2 prev = start;
		for (int i = 1; i <= segments; i++)
		{
			float t = (float)i / segments;
			float wave = MathF.Sin(t * MathF.PI * 2.2f + phase) * amplitude + gust * 1.6f * MathF.Sin(t * MathF.PI);
			Vector2 cur = start + span * t + nrm * wave;
			DrawLine(prev, cur, stemCol, 1.9f);

			if (i < segments)
			{
				bool side = (i % 2 == 0);
				Vector2 leafDir = (fwd * 0.45f + nrm * (side ? 0.90f : -0.90f)).Rotated(gust * 0.16f);
				Color lc = (i % 3 == 0) ? leafB : leafA;
				DrawLeafPoly(cur, leafDir, 8.2f, 2.8f, lc, veinCol);
			}
			prev = cur;
		}
	}

	private void DrawMossTendril(Vector2 start, Vector2 end, float phase, Color stemCol, Color orbA, Color orbB)
	{
		Vector2 span = end - start;
		float len = span.Length();
		if (len < 4f)
			return;
		Vector2 fwd = span / len;
		Vector2 nrm = new(-fwd.Y, fwd.X);

		Vector2 prev = start;
		for (int i = 1; i <= 5; i++)
		{
			float t = i / 5.0f;
			float sway = MathF.Sin(_clock * 1.9f + phase + t * 2.6f) * 2.4f;
			Vector2 cur = start + span * t + nrm * sway;
			DrawLine(prev, cur, stemCol, 1.7f);
			if (i == 2 || i == 4 || i == 5)
			{
				Color oc = (i == 4) ? orbB : orbA;
				DrawGlowingOrb(cur, i == 5 ? 2.6f : 2.1f, oc, phase + i * 1.2f);
			}
			prev = cur;
		}
	}

	private void DrawGlowingOrb(Vector2 center, float coreRadius, Color col, float phase)
	{
		float pulse = 0.55f + 0.45f * MathF.Sin(_clock * 2.6f + phase);
		DrawCircle(center, coreRadius * (2.0f + 0.5f * pulse), col with { A = 0.22f * pulse });
		DrawCircle(center, coreRadius, col with { A = 0.72f + 0.26f * pulse });
	}

	private void DrawFrostEdge(Rect2 r, float inset, Color trimCol, Color highlightCol)
	{
		float x0 = r.Position.X + inset;
		float x1 = r.End.X - inset;
		if (x1 <= x0)
			return;
		float y = r.Position.Y + 2.0f;
		DrawLine(new Vector2(x0, y), new Vector2(x1, y), trimCol, 2.6f);
		DrawLine(new Vector2(x0 + 6f, y + 1.5f), new Vector2(x1 - 6f, y + 1.5f), highlightCol, 1.2f);
	}

	private void DrawIcicleRow(
		float xStart, float xEnd, float yBase, int count, float minLen, float maxLen,
		Color bodyCol, Color specCol)
	{
		if (count <= 0 || xEnd <= xStart + 4f)
			return;

		for (int i = 0; i < count; i++)
		{
			float t = count == 1 ? 0.5f : (float)i / (count - 1);
			float x = Mathf.Lerp(xStart, xEnd, t);
			float wave = 0.5f + 0.5f * MathF.Sin(i * 2.15f + 0.6f);
			float len = Mathf.Lerp(minLen, maxLen, wave);
			float hw = 2.6f + wave * 1.4f;

			_poly3[0] = new Vector2(x - hw, yBase);
			_poly3[1] = new Vector2(x + hw, yBase);
			_poly3[2] = new Vector2(x, yBase + len);
			DrawColoredPolygon(_poly3, bodyCol);
			DrawLine(new Vector2(x - hw * 0.35f, yBase + 0.5f), new Vector2(x, yBase + len * 0.85f), specCol, 1.1f);
		}
	}

	private void DrawSnowflake6(Vector2 center, float radius, float angle, Color col, float thickness)
	{
		for (int k = 0; k < 3; k++)
		{
			float a = angle + k * (MathF.PI / 3.0f);
			Vector2 arm = new(MathF.Cos(a), MathF.Sin(a));
			DrawLine(center - arm * radius, center + arm * radius, col, thickness);
		}

		float barbOrigin = radius * 0.54f;
		float barbLen = radius * 0.34f;
		for (int k = 0; k < 6; k++)
		{
			float a = angle + k * (MathF.PI / 3.0f);
			Vector2 dir = new(MathF.Cos(a), MathF.Sin(a));
			Vector2 root = center + dir * barbOrigin;
			Vector2 bLeft = new(MathF.Cos(a + 0.62f), MathF.Sin(a + 0.62f));
			Vector2 bRight = new(MathF.Cos(a - 0.62f), MathF.Sin(a - 0.62f));
			DrawLine(root, root + bLeft * barbLen, col, thickness * 0.85f);
			DrawLine(root, root + bRight * barbLen, col, thickness * 0.85f);
		}
	}

	private void DrawLaurelArc(
		Vector2 start, Vector2 end, float bend, int pairs, bool flipNormal,
		Color goldCol, Color silverCol, Color goldBright)
	{
		Vector2 span = end - start;
		float len = span.Length();
		if (len < 4f)
			return;
		Vector2 fwd = span / len;
		Vector2 nrm = new(-fwd.Y, fwd.X);
		if (flipNormal)
			nrm = -nrm;

		Vector2 prev = start;
		for (int i = 1; i <= pairs; i++)
		{
			float t = (float)i / (pairs + 0.3f);
			Vector2 cur = start + span * t + nrm * (MathF.Sin(t * MathF.PI) * bend);
			DrawLine(prev, cur, goldCol, 1.8f);

			bool silverAccent = (i % 2 == 0) && _celestialProgress > 0.35f;
			Color fill = silverAccent ? silverCol : goldCol;
			Color vein = silverAccent ? goldCol : goldBright;
			float leafSize = 7.6f + _celestialProgress * 1.6f;

			DrawLeafPoly(cur, (fwd * 0.52f + nrm * 0.85f), leafSize, 2.5f, fill, vein);
			DrawLeafPoly(cur, (fwd * 0.52f - nrm * 0.85f), leafSize * 0.90f, 2.3f, fill, vein);
			prev = cur;
		}
	}

	private void DrawShimmerSweep(Rect2 hostRect, float inset, float period, float activeDur, float phaseOffset, Color shimmerTint)
	{
		float cycle = Mathf.PosMod(_clock + phaseOffset, period);
		if (cycle > activeDur)
			return;

		Rect2 r = hostRect.Grow(-inset);
		if (r.Size.X <= 16f || r.Size.Y <= 6f)
			return;

		float t = cycle / activeDur;
		float halfBand = 28f;
		float slant = 18f;
		float minX = r.Position.X;
		float maxX = r.End.X;
		float xCenter = Mathf.Lerp(minX - halfBand, maxX + halfBand + slant, t);
		float edgeFade = MathF.Sin(t * MathF.PI);
		float peakAlpha = MathF.Min(0.20f, shimmerTint.A > 0.25f ? 0.18f : shimmerTint.A) * edgeFade;

		float topMid = Mathf.Clamp(xCenter, minX, maxX);
		float topL = Mathf.Clamp(xCenter - halfBand, minX, maxX);
		float topR = Mathf.Clamp(xCenter + halfBand, minX, maxX);
		float botMid = Mathf.Clamp(xCenter - slant, minX, maxX);
		float botL = Mathf.Clamp(xCenter - halfBand - slant, minX, maxX);
		float botR = Mathf.Clamp(xCenter + halfBand - slant, minX, maxX);

		Color colZero = new(shimmerTint.R, shimmerTint.G, shimmerTint.B, 0f);
		Color colPeak = new(shimmerTint.R, shimmerTint.G, shimmerTint.B, peakAlpha);

		if (topMid - topL >= 1f || botMid - botL >= 1f)
		{
			_poly4[0] = new Vector2(topL, r.Position.Y);
			_poly4[1] = new Vector2(topMid, r.Position.Y);
			_poly4[2] = new Vector2(botMid, r.End.Y);
			_poly4[3] = new Vector2(botL, r.End.Y);
			_shimmerCols[0] = colZero;
			_shimmerCols[1] = colPeak;
			_shimmerCols[2] = colPeak;
			_shimmerCols[3] = colZero;
			DrawPolygon(_poly4, _shimmerCols);
		}

		if (topR - topMid >= 1f || botR - botMid >= 1f)
		{
			_poly4[0] = new Vector2(topMid, r.Position.Y);
			_poly4[1] = new Vector2(topR, r.Position.Y);
			_poly4[2] = new Vector2(botR, r.End.Y);
			_poly4[3] = new Vector2(botMid, r.End.Y);
			_shimmerCols[0] = colPeak;
			_shimmerCols[1] = colZero;
			_shimmerCols[2] = colZero;
			_shimmerCols[3] = colPeak;
			DrawPolygon(_poly4, _shimmerCols);
		}
	}

	private void DrawStar4(Vector2 center, float outerR, float innerR, Color col)
	{
		_poly4[0] = center + new Vector2(0f, -outerR);
		_poly4[1] = center + new Vector2(innerR, 0f);
		_poly4[2] = center + new Vector2(0f, outerR);
		_poly4[3] = center + new Vector2(-innerR, 0f);
		DrawColoredPolygon(_poly4, col);

		_poly4[0] = center + new Vector2(-outerR, 0f);
		_poly4[1] = center + new Vector2(0f, innerR);
		_poly4[2] = center + new Vector2(outerR, 0f);
		_poly4[3] = center + new Vector2(0f, -innerR);
		DrawColoredPolygon(_poly4, col);
	}
}
