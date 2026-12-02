using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// Modal "Salón Arcade / Selección de Jugador" de estilo máquina arcade nocturna.
/// Permite consultar el Top 8 histórico de Noche de Cosecha, crear perfil sin PIN,
/// aislar perfiles en Modo Estudiante y auditar/gestionar cuentas (•••, eliminar,
/// políticas de aula y resets) en Modo Profesor.
/// </summary>
public partial class ArcadeProfileModal : Control
{
	private const int MaxVisibleLeaderboardRows = 8;
	private const float ConfirmTimeoutSeconds = 4.5f;

	public event Action PlayEndlessRequested;
	public event Action ProfileChanged;
	public event Action ModalClosed;

	public bool IsOpen => Visible;

	private PanelContainer _modalCard;
	private Label _modalTitleLabel;
	private Label _modalSubtitleLabel;
	private Button _closeModalButton;
	private Label _leaderboardTitleLabel;
	private VBoxContainer _leaderboardRowsVBox;
	private Label _activeHeaderLabel;
	private Label _activePlayerLabel;
	private Label _activeStatsLabel;
	private VBoxContainer _summaryVBox;
	private VBoxContainer _profVBox;
	private Label _profilesTitleLabel;
	private PanelContainer _profilesListFrame;
	private Label _createTitleLabel;
	private Control _createRow;
	private Control _dangerResetRow;
	private Label _createPolicyNoteLabel;
	private ScrollContainer _profilesScroll;
	private VBoxContainer _profilesListVBox;
	private LineEdit _newPlayerNameInput;
	private Button _createPlayerButton;
	private Label _modalFeedbackLabel;
	private Button _playEndlessModalButton;
	private Button _resetStreakButton;
	private Button _resetLeaderboardButton;

	private PanelContainer _auditDetailsPanel;
	private Label _auditTitleLabel;
	private Label _auditBodyLabel;
	private Label _auditWarningLabel;
	private HBoxContainer _adminClassroomRow;
	private Button _lockCreationToggleButton;
	private Button _singleModeToggleButton;

	private bool _confirmStreakArmed = false;
	private bool _confirmLeaderboardArmed = false;
	private string _pendingDeleteProfileId = "";
	private string _inspectedProfileId = "";
	private float _confirmCountdown = 0f;

	public override void _Ready()
	{
		_modalCard = FindUiNode<PanelContainer>("ModalCard");
		_modalTitleLabel = FindUiNode<Label>("ModalTitleLabel");
		_modalSubtitleLabel = FindUiNode<Label>("ModalSubtitleLabel");
		_closeModalButton = FindUiNode<Button>("CloseModalButton");
		_leaderboardTitleLabel = FindUiNode<Label>("LeaderboardTitleLabel");
		_leaderboardRowsVBox = FindUiNode<VBoxContainer>("LeaderboardRowsVBox");
		_activeHeaderLabel = FindUiNode<Label>("ActiveHeaderLabel");
		_activePlayerLabel = FindUiNode<Label>("ActivePlayerLabel");
		_summaryVBox = FindUiNode<VBoxContainer>("SummaryVBox");
		_profVBox = FindUiNode<VBoxContainer>("ProfVBox");
		_profilesTitleLabel = FindUiNode<Label>("ProfilesTitleLabel");
		_profilesListFrame = FindUiNode<PanelContainer>("ProfilesListFrame");
		_createTitleLabel = FindUiNode<Label>("CreateTitleLabel");
		_createRow = FindUiNode<Control>("CreateRow");
		_dangerResetRow = FindUiNode<Control>("DangerResetRow");
		_profilesScroll = FindUiNode<ScrollContainer>("ProfilesScroll");
		_profilesListVBox = FindUiNode<VBoxContainer>("ProfilesListVBox");
		_newPlayerNameInput = FindUiNode<LineEdit>("NewPlayerNameInput");
		_createPlayerButton = FindUiNode<Button>("CreatePlayerButton");
		_modalFeedbackLabel = FindUiNode<Label>("ModalFeedbackLabel");
		_playEndlessModalButton = FindUiNode<Button>("PlayEndlessModalButton");
		_resetStreakButton = FindUiNode<Button>("ResetStreakButton");
		_resetLeaderboardButton = FindUiNode<Button>("ResetLeaderboardButton");

		Font boldFont = WarmPasturePalette.GetUiBoldFont();
		_modalTitleLabel?.AddThemeFontOverride("font", boldFont);
		_leaderboardTitleLabel?.AddThemeFontOverride("font", boldFont);
		_activeHeaderLabel?.AddThemeFontOverride("font", boldFont);
		_activePlayerLabel?.AddThemeFontOverride("font", boldFont);
		_profilesTitleLabel?.AddThemeFontOverride("font", boldFont);
		_createTitleLabel?.AddThemeFontOverride("font", boldFont);
		_modalSubtitleLabel?.AddThemeFontOverride("font", boldFont);
		_modalFeedbackLabel?.AddThemeFontOverride("font", boldFont);

		BuildDynamicClassroomControls(boldFont);
		ApplyStaticThemeStyles();

		if (_closeModalButton != null)
			_closeModalButton.Pressed += CloseModal;
		if (_createPlayerButton != null)
			_createPlayerButton.Pressed += OnCreateProfilePressed;
		if (_newPlayerNameInput != null)
			_newPlayerNameInput.TextSubmitted += _ => OnCreateProfilePressed();
		if (_playEndlessModalButton != null)
			_playEndlessModalButton.Pressed += OnPlayEndlessPressed;
		if (_resetStreakButton != null)
			_resetStreakButton.Pressed += OnResetStreakPressed;
		if (_resetLeaderboardButton != null)
			_resetLeaderboardButton.Pressed += OnResetLeaderboardPressed;

		SaveManager.StateChanged += OnSaveStateChanged;
		GameManager.AdminModeChanged += OnSaveStateChanged;
		Visible = false;
	}

	public override void _ExitTree()
	{
		SaveManager.StateChanged -= OnSaveStateChanged;
		GameManager.AdminModeChanged -= OnSaveStateChanged;
	}

	private void BuildDynamicClassroomControls(Font boldFont)
	{
		if (_summaryVBox != null)
		{
			_activeStatsLabel = new Label
			{
				Name = "ActiveStatsLabel",
				Text = "Historia: Nivel 1/50  •  Récord Infinito: x0"
			};
			_activeStatsLabel.AddThemeFontOverride("font", boldFont);
			_activeStatsLabel.AddThemeFontSizeOverride("font_size", 12);
			_activeStatsLabel.AddThemeColorOverride("font_color", new Color("D7C2ED"));
			_summaryVBox.AddChild(_activeStatsLabel);
		}

		if (_profVBox != null)
		{
			_auditDetailsPanel = new PanelContainer
			{
				Name = "AuditDetailsPanel",
				Visible = false
			};
			_auditDetailsPanel.AddThemeStyleboxOverride("panel", BuildFlatBox(new Color("1B0F2C"), new Color("F2B449"), 2, 10, 10, 6, borderBottom: 3));

			VBoxContainer auditVBox = new() { Name = "AuditVBox" };
			auditVBox.AddThemeConstantOverride("separation", 3);
			_auditDetailsPanel.AddChild(auditVBox);

			HBoxContainer auditHeader = new() { Name = "AuditHeader" };
			auditHeader.AddThemeConstantOverride("separation", 6);
			auditVBox.AddChild(auditHeader);

			_auditTitleLabel = new Label
			{
				Name = "AuditTitleLabel",
				Text = "Ficha de Auditoría",
				SizeFlagsHorizontal = SizeFlags.ExpandFill,
				ClipText = true
			};
			_auditTitleLabel.AddThemeFontOverride("font", boldFont);
			_auditTitleLabel.AddThemeFontSizeOverride("font_size", 12);
			_auditTitleLabel.AddThemeColorOverride("font_color", new Color("FFE066"));
			auditHeader.AddChild(_auditTitleLabel);

			Button closeAuditBtn = new()
			{
				Name = "CloseAuditDetailsButton",
				Text = "✕",
				CustomMinimumSize = new Vector2(24f, 22f),
				TooltipText = "Ocultar detalles"
			};
			ApplyArcadeActionButtonStyle(closeAuditBtn, new Color("351F4D"), new Color("4E2F70"), new Color("9D73C2"), new Color("F5EEFF"), 11);
			closeAuditBtn.Pressed += () =>
			{
				_inspectedProfileId = "";
				RefreshUi();
			};
			auditHeader.AddChild(closeAuditBtn);

			_auditBodyLabel = new Label
			{
				Name = "AuditBodyLabel",
				AutowrapMode = TextServer.AutowrapMode.WordSmart
			};
			_auditBodyLabel.AddThemeFontOverride("font", boldFont);
			_auditBodyLabel.AddThemeFontSizeOverride("font_size", 11);
			_auditBodyLabel.AddThemeColorOverride("font_color", new Color("E8DCF5"));
			auditVBox.AddChild(_auditBodyLabel);

			_auditWarningLabel = new Label
			{
				Name = "AuditWarningLabel",
				Visible = false,
				AutowrapMode = TextServer.AutowrapMode.WordSmart
			};
			_auditWarningLabel.AddThemeFontOverride("font", boldFont);
			_auditWarningLabel.AddThemeFontSizeOverride("font_size", 11);
			_auditWarningLabel.AddThemeColorOverride("font_color", new Color("FFB84D"));
			auditVBox.AddChild(_auditWarningLabel);

			_profVBox.AddChild(_auditDetailsPanel);
			if (_profilesListFrame != null)
				_profVBox.MoveChild(_auditDetailsPanel, _profilesListFrame.GetIndex() + 1);

			_createPolicyNoteLabel = new Label
			{
				Name = "CreatePolicyNoteLabel",
				Visible = false,
				AutowrapMode = TextServer.AutowrapMode.WordSmart
			};
			_createPolicyNoteLabel.AddThemeFontOverride("font", boldFont);
			_createPolicyNoteLabel.AddThemeFontSizeOverride("font_size", 12);
			_createPolicyNoteLabel.AddThemeColorOverride("font_color", new Color("C9B3E0"));
			_profVBox.AddChild(_createPolicyNoteLabel);
			if (_createRow != null)
				_profVBox.MoveChild(_createPolicyNoteLabel, _createRow.GetIndex() + 1);

			_adminClassroomRow = new HBoxContainer
			{
				Name = "AdminClassroomRow",
				Visible = false
			};
			_adminClassroomRow.AddThemeConstantOverride("separation", 8);
			_profVBox.AddChild(_adminClassroomRow);

			_lockCreationToggleButton = new Button
			{
				Name = "LockCreationToggleButton",
				CustomMinimumSize = new Vector2(0f, 30f),
				SizeFlagsHorizontal = SizeFlags.ExpandFill,
				TooltipText = "Impide a los estudiantes crear nuevos perfiles desde este dispositivo"
			};
			_lockCreationToggleButton.Pressed += OnToggleLockProfileCreation;
			_adminClassroomRow.AddChild(_lockCreationToggleButton);

			_singleModeToggleButton = new Button
			{
				Name = "SingleModeToggleButton",
				CustomMinimumSize = new Vector2(0f, 30f),
				SizeFlagsHorizontal = SizeFlags.ExpandFill,
				TooltipText = "Permite como máximo 1 perfil de estudiante por navegador (ideal para Blackboard)"
			};
			_singleModeToggleButton.Pressed += OnToggleSingleStudentMode;
			_adminClassroomRow.AddChild(_singleModeToggleButton);
		}
	}

	private T FindUiNode<T>(string name) where T : Node =>
		FindChild(name, true, false) as T;

	public override void _Process(double delta)
	{
		if (!Visible || (!_confirmStreakArmed && !_confirmLeaderboardArmed && string.IsNullOrEmpty(_pendingDeleteProfileId)))
			return;

		_confirmCountdown -= (float)delta;
		if (_confirmCountdown <= 0f)
		{
			bool wasDeleteArmed = !string.IsNullOrEmpty(_pendingDeleteProfileId);
			DisarmResetConfirmations();
			if (wasDeleteArmed)
				RefreshUi();
			SetFeedback("Confirmación cancelada por tiempo.", new Color("C9B3E0"));
		}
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

	public void OpenModal(bool showPlayButton = true, string playButtonText = "¡Jugar Modo Infinito!")
	{
		DisarmResetConfirmations();
		_inspectedProfileId = "";
		if (_modalFeedbackLabel != null)
		{
			_modalFeedbackLabel.Text = "";
			_modalFeedbackLabel.Visible = false;
		}

		if (_playEndlessModalButton != null)
		{
			_playEndlessModalButton.Visible = showPlayButton;
			_playEndlessModalButton.Text = playButtonText;
		}

		RefreshUi();
		Visible = true;
		_newPlayerNameInput?.Clear();
		AudioManager.PlaySfx("sfx_ui_hover", 0.02f, 2f);
	}

	public void CloseModal()
	{
		if (!Visible)
			return;

		DisarmResetConfirmations();
		_inspectedProfileId = "";
		Visible = false;
		AudioManager.PlaySfx("sfx_ui_back", 0.02f);
		ModalClosed?.Invoke();
	}

	public int GetLeaderboardCount() => SaveManager.Leaderboard.Count;

	public string GetLeaderboardSummary(int index)
	{
		IReadOnlyList<ArcadeRecordEntry> lb = SaveManager.Leaderboard;
		if (index < 0 || index >= lb.Count)
			return "";
		ArcadeRecordEntry e = lb[index];
		return $"#{index + 1} {e.PlayerName} x{e.Streak} Lv{e.MaxLevel}";
	}

	public string GetActivePlayerName() => SaveManager.ActiveProfile.Name;

	public int GetProfileCount() => SaveManager.Profiles.Count;

	private void OnSaveStateChanged()
	{
		if (!IsInstanceValid(this) || !Visible)
			return;

		RefreshUi();
	}

	public void RefreshUi()
	{
		PlayerProfileData active = SaveManager.ActiveProfile;
		bool isAdmin = GameManager.IsAdminMode;

		if (_modalCard != null)
			_modalCard.CustomMinimumSize = new Vector2(isAdmin ? 936f : 880f, isAdmin ? 590f : 536f);

		if (_modalSubtitleLabel != null)
		{
			_modalSubtitleLabel.Text = isAdmin
				? "Modo Profesor: audita (•••), cambia o elimina perfiles y administra la tabla Arcade"
				: "Consulta el Salón de la Fama o crea tu jugador para competir en la racha infinita";
		}

		if (_activePlayerLabel != null)
			_activePlayerLabel.Text = $"👤 {active.Name}";

		if (_activeStatsLabel != null)
			_activeStatsLabel.Text = $"Historia: Nivel {active.HighestStoryLevelUnlocked}/{GameManager.TotalStoryLevels}  •  Récord Infinito: x{active.BestEndlessStreak}";

		RebuildLeaderboardRows(active.Id);

		if (_profilesTitleLabel != null)
		{
			_profilesTitleLabel.Visible = isAdmin;
			_profilesTitleLabel.Text = "Gestionar perfiles del aula (Modo Profesor):";
		}
		if (_profilesListFrame != null)
			_profilesListFrame.Visible = isAdmin;
		if (_dangerResetRow != null)
			_dangerResetRow.Visible = isAdmin;
		if (_adminClassroomRow != null)
			_adminClassroomRow.Visible = isAdmin;

		if (isAdmin)
		{
			RebuildProfileChips(active.Id);
			RefreshAuditDetailsPanel();
			RefreshClassroomControls();
		}
		else
		{
			_inspectedProfileId = "";
			if (_auditDetailsPanel != null)
				_auditDetailsPanel.Visible = false;
		}

		bool auditVisible = isAdmin && _auditDetailsPanel?.Visible == true;
		_profVBox?.AddThemeConstantOverride("separation", isAdmin ? (auditVisible ? 5 : 7) : 10);
		if (_playEndlessModalButton != null)
			_playEndlessModalButton.CustomMinimumSize = new Vector2(0f, isAdmin ? 38f : 48f);
		if (_resetStreakButton != null)
			_resetStreakButton.CustomMinimumSize = new Vector2(0f, isAdmin ? 30f : 36f);
		if (_resetLeaderboardButton != null)
			_resetLeaderboardButton.CustomMinimumSize = new Vector2(0f, isAdmin ? 30f : 36f);
		if (_lockCreationToggleButton != null)
			_lockCreationToggleButton.CustomMinimumSize = new Vector2(0f, 30f);
		if (_singleModeToggleButton != null)
			_singleModeToggleButton.CustomMinimumSize = new Vector2(0f, 30f);
		if (_newPlayerNameInput != null)
			_newPlayerNameInput.CustomMinimumSize = new Vector2(0f, isAdmin ? 34f : 38f);
		if (_createPlayerButton != null)
			_createPlayerButton.CustomMinimumSize = new Vector2(104f, isAdmin ? 34f : 38f);
		if (_modalFeedbackLabel != null)
			_modalFeedbackLabel.Visible = !string.IsNullOrWhiteSpace(_modalFeedbackLabel.Text);

		string lockReason = "";
		bool canCreate = isAdmin || SaveManager.CanStudentCreateProfile(out lockReason);

		if (_createTitleLabel != null)
			_createTitleLabel.Visible = canCreate;
		if (_createRow != null)
			_createRow.Visible = canCreate;
		if (_createPolicyNoteLabel != null)
		{
			_createPolicyNoteLabel.Visible = !canCreate;
			_createPolicyNoteLabel.Text = canCreate ? "" : $"• {lockReason}";
		}
	}

	private void RefreshAuditDetailsPanel()
	{
		if (_auditDetailsPanel == null)
			return;

		PlayerProfileData inspected = null;
		if (!string.IsNullOrEmpty(_inspectedProfileId))
		{
			foreach (PlayerProfileData p in SaveManager.Profiles)
			{
				if (string.Equals(p.Id, _inspectedProfileId, StringComparison.OrdinalIgnoreCase))
				{
					inspected = p;
					break;
				}
			}
		}

		if (inspected == null)
		{
			_inspectedProfileId = "";
			_auditDetailsPanel.Visible = false;
			if (_profilesListFrame != null)
				_profilesListFrame.CustomMinimumSize = new Vector2(0f, 114f);
			return;
		}

		if (_profilesListFrame != null)
			_profilesListFrame.CustomMinimumSize = new Vector2(0f, 72f);

		string creator = string.IsNullOrWhiteSpace(inspected.CreatedByExternalId)
			? "Sesión local (sin SCORM)"
			: $"{inspected.CreatedByExternalName} [{inspected.CreatedByExternalId}]";
		string createdAt = inspected.CreatedAtUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
		string updatedAt = inspected.UpdatedAtUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm");

		_auditTitleLabel.Text = $"Ficha de Auditoría: {inspected.Name}";
		_auditBodyLabel.Text =
			$"ID: {inspected.Id}  •  Origen: {inspected.OriginSource}  •  Por: {creator}\n" +
			$"Creado: {createdAt}  •  Último uso: {updatedAt}\n" +
			$"Historia: Nv.{inspected.HighestStoryLevelUnlocked}/{GameManager.TotalStoryLevels} (Último: Nv.{inspected.LastPlayedStoryLevel})  •  Infinito: Récord x{inspected.BestEndlessStreak} (Nv.{inspected.BestEndlessLevel}, {inspected.TotalEndlessSolved} res.)";

		int dupCount = !string.IsNullOrWhiteSpace(inspected.CreatedByExternalId)
			? SaveManager.CountProfilesByExternalId(inspected.CreatedByExternalId)
			: 0;
		if (dupCount >= 2)
		{
			_auditWarningLabel.Visible = true;
			_auditWarningLabel.Text = $"Aviso: {dupCount} perfiles creados por este mismo estudiante externo.";
		}
		else
		{
			_auditWarningLabel.Visible = false;
		}

		_auditDetailsPanel.Visible = true;
	}

	private void RefreshClassroomControls()
	{
		if (_lockCreationToggleButton != null)
		{
			bool locked = SaveManager.LockProfileCreation;
			_lockCreationToggleButton.Text = locked ? "Bloquear nuevos: ON" : "Bloquear nuevos: OFF";
			ApplyArcadeActionButtonStyle(
				_lockCreationToggleButton,
				locked ? new Color("8F2C38") : new Color("28183D"),
				locked ? new Color("AB3847") : new Color("3A2457"),
				locked ? new Color("FF9AA4") : new Color("7D5BA6"),
				new Color("FFF6FA"),
				11);
		}

		if (_singleModeToggleButton != null)
		{
			bool single = SaveManager.SingleStudentProfileMode;
			_singleModeToggleButton.Text = single ? "1 perfil/nav: ON" : "1 perfil/nav: OFF";
			ApplyArcadeActionButtonStyle(
				_singleModeToggleButton,
				single ? new Color("287058") : new Color("28183D"),
				single ? new Color("348C6F") : new Color("3A2457"),
				single ? new Color("74DB9E") : new Color("7D5BA6"),
				new Color("F5FFF8"),
				11);
		}
	}

	private void RebuildLeaderboardRows(string activeProfileId)
	{
		if (_leaderboardRowsVBox == null)
			return;

		foreach (Node child in _leaderboardRowsVBox.GetChildren())
			child.QueueFree();

		IReadOnlyList<ArcadeRecordEntry> entries = SaveManager.Leaderboard;
		Font boldFont = WarmPasturePalette.GetUiBoldFont();

		if (entries.Count == 0)
		{
			PanelContainer emptyBox = new()
			{
				SizeFlagsVertical = SizeFlags.ExpandFill
			};
			emptyBox.AddThemeStyleboxOverride("panel", BuildFlatBox(new Color("211330"), new Color("5C3A78"), 1, 12, 12, 16));
			Label emptyLbl = new()
			{
				Text = "Aún no hay marcas en el Salón de la Fama.\n¡Completa niveles en Modo Infinito para coronarte en el #1!",
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				AutowrapMode = TextServer.AutowrapMode.WordSmart
			};
			emptyLbl.AddThemeFontOverride("font", boldFont);
			emptyLbl.AddThemeFontSizeOverride("font_size", 14);
			emptyLbl.AddThemeColorOverride("font_color", new Color("C9B3E0"));
			emptyBox.AddChild(emptyLbl);
			_leaderboardRowsVBox.AddChild(emptyBox);
			return;
		}

		int limit = Math.Min(MaxVisibleLeaderboardRows, entries.Count);
		for (int i = 0; i < limit; i++)
		{
			ArcadeRecordEntry entry = entries[i];
			bool isActive = string.Equals(entry.ProfileId, activeProfileId, StringComparison.OrdinalIgnoreCase);

			Color rowBg = i == 0
				? new Color("3A2518")
				: isActive
					? new Color("2E1C44")
					: new Color("221433");
			Color rowBorder = i == 0
				? new Color("F5C249")
				: isActive
					? new Color("E89B3C")
					: new Color("4D3168");

			PanelContainer rowPanel = new()
			{
				CustomMinimumSize = new Vector2(0, 35)
			};
			rowPanel.AddThemeStyleboxOverride("panel", BuildFlatBox(rowBg, rowBorder, isActive || i == 0 ? 2 : 1, 8, 10, 4));

			HBoxContainer rowHBox = new();
			rowHBox.AddThemeConstantOverride("separation", 8);

			Color rankColor = i switch
			{
				0 => new Color("FFE066"),
				1 => new Color("E2E8F5"),
				2 => new Color("E89E68"),
				_ => new Color("BFA9D9")
			};

			Label rankLbl = new()
			{
				Text = i == 0 ? "👑 #1" : $"#{i + 1}",
				CustomMinimumSize = new Vector2(54, 0),
				VerticalAlignment = VerticalAlignment.Center
			};
			rankLbl.AddThemeFontOverride("font", boldFont);
			rankLbl.AddThemeFontSizeOverride("font_size", 13);
			rankLbl.AddThemeColorOverride("font_color", rankColor);

			Label nameLbl = new()
			{
				Text = isActive ? $"{entry.PlayerName} (Tú)" : entry.PlayerName,
				SizeFlagsHorizontal = SizeFlags.ExpandFill,
				VerticalAlignment = VerticalAlignment.Center,
				ClipText = true
			};
			nameLbl.AddThemeFontOverride("font", boldFont);
			nameLbl.AddThemeFontSizeOverride("font_size", 14);
			nameLbl.AddThemeColorOverride("font_color", isActive ? new Color("FFF6C4") : new Color("F5EEFF"));

			Label streakLbl = new()
			{
				Text = $"RACHA x{entry.Streak}",
				CustomMinimumSize = new Vector2(96, 0),
				HorizontalAlignment = HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Center
			};
			streakLbl.AddThemeFontOverride("font", boldFont);
			streakLbl.AddThemeFontSizeOverride("font_size", 13);
			streakLbl.AddThemeColorOverride("font_color", i == 0 ? new Color("FFE066") : new Color("8CF09E"));

			Label levelLbl = new()
			{
				Text = $"Nv.{entry.MaxLevel}",
				CustomMinimumSize = new Vector2(52, 0),
				HorizontalAlignment = HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Center
			};
			levelLbl.AddThemeFontOverride("font", boldFont);
			levelLbl.AddThemeFontSizeOverride("font_size", 12);
			levelLbl.AddThemeColorOverride("font_color", new Color("C9B3E0"));

			rowHBox.AddChild(rankLbl);
			rowHBox.AddChild(nameLbl);
			rowHBox.AddChild(streakLbl);
			rowHBox.AddChild(levelLbl);
			rowPanel.AddChild(rowHBox);
			_leaderboardRowsVBox.AddChild(rowPanel);
		}
	}

	private void RebuildProfileChips(string activeProfileId)
	{
		if (_profilesListVBox == null)
			return;

		foreach (Node child in _profilesListVBox.GetChildren())
			child.QueueFree();

		Texture2D avatarIcon = WarmPasturePalette.GetUserAvatarIconTexture(36);
		Texture2D trashIcon = WarmPasturePalette.GetTrashIconTexture(48);
		bool canDelete = SaveManager.Profiles.Count > 1;

		foreach (PlayerProfileData prof in SaveManager.Profiles)
		{
			bool isActive = string.Equals(prof.Id, activeProfileId, StringComparison.OrdinalIgnoreCase);
			string profileId = prof.Id;
			string profileName = prof.Name;

			HBoxContainer rowHBox = new()
			{
				Name = $"ProfileRow_{prof.Id}",
				SizeFlagsHorizontal = SizeFlags.ExpandFill
			};
			rowHBox.AddThemeConstantOverride("separation", 6);

			Button rowBtn = new()
			{
				Name = $"ProfileChip_{prof.Id}",
				Text = isActive ? $"✓  {prof.Name}  (Activo)" : prof.Name,
				Icon = avatarIcon,
				CustomMinimumSize = new Vector2(0, 36),
				SizeFlagsHorizontal = SizeFlags.ExpandFill,
				Alignment = HorizontalAlignment.Left,
				ClipText = true
			};
			rowBtn.AddThemeConstantOverride("icon_max_width", 16);
			rowBtn.AddThemeConstantOverride("h_separation", 10);
			rowBtn.TextureFilter = TextureFilterEnum.LinearWithMipmapsAnisotropic;

			StyleBoxFlat normal = isActive
				? BuildFlatBox(new Color("B85D1F"), new Color("FFD466"), 2, 8, 12, 6)
				: BuildFlatBox(new Color("26163B"), new Color("5A3B7D"), 2, 8, 12, 6);
			StyleBoxFlat hover = (StyleBoxFlat)normal.Duplicate();
			hover.BgColor = isActive ? new Color("CF6D29") : new Color("372154");
			hover.BorderColor = isActive ? new Color("FFE28A") : new Color("865CB5");

			rowBtn.AddThemeStyleboxOverride("normal", normal);
			rowBtn.AddThemeStyleboxOverride("hover", hover);
			rowBtn.AddThemeStyleboxOverride("pressed", hover);
			rowBtn.AddThemeStyleboxOverride("focus", hover);
			rowBtn.AddThemeColorOverride("font_color", isActive ? new Color("FFFDF2") : new Color("E8DCF5"));
			rowBtn.AddThemeColorOverride("font_hover_color", Colors.White);
			rowBtn.AddThemeColorOverride("font_pressed_color", Colors.White);
			rowBtn.AddThemeColorOverride("icon_normal_color", isActive ? new Color("FFFDF2") : new Color("D6C4EB"));
			rowBtn.AddThemeColorOverride("icon_hover_color", Colors.White);
			rowBtn.AddThemeFontSizeOverride("font_size", 13);
			WarmPasturePalette.AttachButtonJuice(rowBtn, 1.0f, overrideFont: true, playDefaultClick: true, animateScale: false);

			rowBtn.Pressed += () => OnProfileChipSelected(profileId);
			rowHBox.AddChild(rowBtn);

			bool isInspected = string.Equals(_inspectedProfileId, profileId, StringComparison.OrdinalIgnoreCase);
			Button detailsBtn = new()
			{
				Name = $"ProfileDetailsBtn_{prof.Id}",
				Text = "•••",
				CustomMinimumSize = new Vector2(40, 36),
				TooltipText = $"Más detalles y auditoría de \"{profileName}\""
			};
			StyleBoxFlat detNorm = isInspected
				? BuildFlatBox(new Color("4E2D73"), new Color("F2B449"), 2, 8, 6, 6)
				: BuildFlatBox(new Color("281840"), new Color("6A4694"), 2, 8, 6, 6);
			StyleBoxFlat detHov = BuildFlatBox(new Color("5C3687"), new Color("FFD466"), 2, 8, 6, 6);
			detailsBtn.AddThemeStyleboxOverride("normal", detNorm);
			detailsBtn.AddThemeStyleboxOverride("hover", detHov);
			detailsBtn.AddThemeStyleboxOverride("pressed", detNorm);
			detailsBtn.AddThemeStyleboxOverride("focus", detHov);
			detailsBtn.AddThemeColorOverride("font_color", isInspected ? new Color("FFE066") : new Color("D6C4EB"));
			detailsBtn.AddThemeColorOverride("font_hover_color", Colors.White);
			detailsBtn.AddThemeFontSizeOverride("font_size", 13);
			WarmPasturePalette.AttachButtonJuice(detailsBtn, 1.0f, overrideFont: true, playDefaultClick: true, animateScale: false);
			detailsBtn.Pressed += () => OnInspectProfilePressed(profileId);
			rowHBox.AddChild(detailsBtn);

			bool isArmed = canDelete && string.Equals(_pendingDeleteProfileId, profileId, StringComparison.OrdinalIgnoreCase);
			Button delBtn = new()
			{
				Name = $"DeleteProfileBtn_{prof.Id}",
				Icon = trashIcon,
				IconAlignment = HorizontalAlignment.Center,
				CustomMinimumSize = new Vector2(36, 36),
				Disabled = !canDelete,
				TooltipText = !canDelete
					? "Debe quedar al menos un perfil activo."
					: isArmed
						? $"Pulsa de nuevo para eliminar a \"{profileName}\""
						: $"Eliminar perfil \"{profileName}\""
			};
			delBtn.AddThemeConstantOverride("icon_max_width", 16);
			delBtn.TextureFilter = TextureFilterEnum.LinearWithMipmapsAnisotropic;

			if (!canDelete)
			{
				StyleBoxFlat disStyle = BuildFlatBox(new Color("1A1026"), new Color("3A274D"), 2, 8, 6, 6);
				delBtn.AddThemeStyleboxOverride("disabled", disStyle);
				delBtn.AddThemeColorOverride("icon_disabled_color", new Color(0.65f, 0.56f, 0.74f, 0.34f));
			}
			else if (isArmed)
			{
				StyleBoxFlat armedNorm = BuildFlatBox(new Color("A82434"), new Color("FF9AA4"), 2, 8, 6, 6);
				StyleBoxFlat armedHov = BuildFlatBox(new Color("C93042"), new Color("FFC2C8"), 2, 8, 6, 6);
				delBtn.AddThemeStyleboxOverride("normal", armedNorm);
				delBtn.AddThemeStyleboxOverride("hover", armedHov);
				delBtn.AddThemeStyleboxOverride("pressed", armedNorm);
				delBtn.AddThemeStyleboxOverride("focus", armedHov);
				delBtn.AddThemeColorOverride("icon_normal_color", Colors.White);
				delBtn.AddThemeColorOverride("icon_hover_color", Colors.White);
				delBtn.AddThemeColorOverride("icon_pressed_color", Colors.White);
			}
			else
			{
				StyleBoxFlat idleNorm = BuildFlatBox(new Color("261538"), new Color("5A3B7D"), 2, 8, 6, 6);
				StyleBoxFlat idleHov = BuildFlatBox(new Color("4D1E38"), new Color("C95B7A"), 2, 8, 6, 6);
				delBtn.AddThemeStyleboxOverride("normal", idleNorm);
				delBtn.AddThemeStyleboxOverride("hover", idleHov);
				delBtn.AddThemeStyleboxOverride("pressed", idleHov);
				delBtn.AddThemeStyleboxOverride("focus", idleHov);
				delBtn.AddThemeColorOverride("icon_normal_color", new Color("D9AAC7"));
				delBtn.AddThemeColorOverride("icon_hover_color", new Color("FFF0F5"));
				delBtn.AddThemeColorOverride("icon_pressed_color", Colors.White);
			}

			WarmPasturePalette.AttachButtonJuice(delBtn, 1.0f, overrideFont: false, playDefaultClick: true, animateScale: false);
			delBtn.Pressed += () => OnDeleteProfilePressed(profileId, profileName);
			rowHBox.AddChild(delBtn);

			_profilesListVBox.AddChild(rowHBox);
		}
	}

	private void OnInspectProfilePressed(string profileId)
	{
		if (!GameManager.IsAdminMode)
			return;

		DisarmResetConfirmations();
		_inspectedProfileId = string.Equals(_inspectedProfileId, profileId, StringComparison.OrdinalIgnoreCase)
			? ""
			: profileId;
		RefreshUi();
	}

	private void OnToggleLockProfileCreation()
	{
		if (!GameManager.IsAdminMode)
			return;

		DisarmResetConfirmations();
		bool next = !SaveManager.LockProfileCreation;
		SaveManager.SetLockProfileCreation(next);
		RefreshUi();
		SetFeedback(
			next
				? "Creación de nuevos perfiles bloqueada para estudiantes."
				: "Estudiantes habilitados para crear su perfil.",
			new Color("FFE066"));
	}

	private void OnToggleSingleStudentMode()
	{
		if (!GameManager.IsAdminMode)
			return;

		DisarmResetConfirmations();
		bool next = !SaveManager.SingleStudentProfileMode;
		SaveManager.SetSingleStudentProfileMode(next);
		RefreshUi();
		SetFeedback(
			next
				? "Modo Individual activado: máximo 1 perfil por navegador."
				: "Modo Aula Compartida activado.",
			new Color("FFE066"));
	}

	private void OnDeleteProfilePressed(string profileId, string profileName)
	{
		if (!GameManager.IsAdminMode)
			return;

		if (!string.Equals(_pendingDeleteProfileId, profileId, StringComparison.OrdinalIgnoreCase))
		{
			DisarmResetConfirmations();
			_pendingDeleteProfileId = profileId;
			_confirmCountdown = ConfirmTimeoutSeconds;
			RefreshUi();
			SetFeedback($"Pulsa otra vez el ícono de eliminar para borrar a \"{profileName}\".", new Color("FFAD70"));
			return;
		}

		if (SaveManager.TryDeleteProfile(profileId, out string deletedName, out bool switchedActive, out string error))
		{
			if (switchedActive)
				GameManager.OnActiveProfileSwitched();
			if (string.Equals(_inspectedProfileId, profileId, StringComparison.OrdinalIgnoreCase))
				_inspectedProfileId = "";
			DisarmResetConfirmations();
			RefreshUi();
			SetFeedback($"Perfil \"{deletedName}\" eliminado.", new Color("FFE066"));
			ProfileChanged?.Invoke();
		}
		else
		{
			DisarmResetConfirmations();
			RefreshUi();
			SetFeedback(error, new Color("FF8C82"));
		}
	}

	private void OnProfileChipSelected(string profileId)
	{
		if (!GameManager.IsAdminMode)
			return;

		DisarmResetConfirmations();
		if (SaveManager.SelectProfile(profileId))
		{
			GameManager.OnActiveProfileSwitched();
			RefreshUi();
			SetFeedback($"Perfil activo cambiado a \"{SaveManager.ActiveProfile.Name}\".", new Color("8CF09E"));
			ProfileChanged?.Invoke();
		}
	}

	private void OnCreateProfilePressed()
	{
		DisarmResetConfirmations();
		string raw = _newPlayerNameInput?.Text ?? "";
		if (SaveManager.TryCreateProfile(raw, out PlayerProfileData created, out string error, isAdminOverride: GameManager.IsAdminMode))
		{
			GameManager.OnActiveProfileSwitched();
			_newPlayerNameInput?.Clear();
			RefreshUi();
			SetFeedback($"¡Bienvenido al Salón, {created.Name}!", new Color("FFE066"));
			ProfileChanged?.Invoke();
			return;
		}

		SetFeedback(error, new Color("FF8C82"));
	}

	private void OnPlayEndlessPressed()
	{
		DisarmResetConfirmations();
		Visible = false;
		AudioManager.PlaySfx("sfx_ui_click_1", 0.02f);
		PlayEndlessRequested?.Invoke();
	}

	private void OnResetStreakPressed()
	{
		if (!GameManager.IsAdminMode)
			return;

		if (!_confirmStreakArmed)
		{
			DisarmResetConfirmations();
			_confirmStreakArmed = true;
			_confirmCountdown = ConfirmTimeoutSeconds;
			ApplyDangerArmedStyle(_resetStreakButton, "¿Seguro? Pulsa de nuevo");
			SetFeedback($"Pulsa otra vez para reiniciar la racha de {SaveManager.ActiveProfile.Name}.", new Color("FFAD70"));
			return;
		}

		string playerName = SaveManager.ActiveProfile.Name;
		GameManager.ResetActiveEndlessStreak();
		DisarmResetConfirmations();
		RefreshUi();
		SetFeedback($"Racha y récord de \"{playerName}\" reiniciados.", new Color("FFE066"));
		ProfileChanged?.Invoke();
	}

	private void OnResetLeaderboardPressed()
	{
		if (!GameManager.IsAdminMode)
			return;

		if (!_confirmLeaderboardArmed)
		{
			DisarmResetConfirmations();
			_confirmLeaderboardArmed = true;
			_confirmCountdown = ConfirmTimeoutSeconds;
			ApplyDangerArmedStyle(_resetLeaderboardButton, "¿Seguro? Pulsa de nuevo");
			SetFeedback("Pulsa otra vez para limpiar el Salón de la Fama (los perfiles se conservan).", new Color("FFAD70"));
			return;
		}

		SaveManager.ResetLeaderboardOnly();
		GameManager.OnActiveProfileSwitched();
		DisarmResetConfirmations();
		RefreshUi();
		SetFeedback("Tabla del Salón de la Fama reiniciada.", new Color("FFE066"));
		ProfileChanged?.Invoke();
	}

	private void DisarmResetConfirmations()
	{
		_confirmStreakArmed = false;
		_confirmLeaderboardArmed = false;
		_pendingDeleteProfileId = "";
		_confirmCountdown = 0f;
		ApplyIdleDangerButtonStyle(_resetStreakButton, "Reiniciar racha");
		ApplyIdleDangerButtonStyle(_resetLeaderboardButton, "Reiniciar tabla");
	}

	private void SetFeedback(string message, Color color)
	{
		if (_modalFeedbackLabel == null)
			return;
		_modalFeedbackLabel.Text = message;
		_modalFeedbackLabel.Visible = !string.IsNullOrWhiteSpace(message);
		_modalFeedbackLabel.AddThemeColorOverride("font_color", color);
	}

	private void ApplyStaticThemeStyles()
	{
		if (FindUiNode<PanelContainer>("ModalCard") is PanelContainer card)
			card.AddThemeStyleboxOverride("panel", BuildFlatBox(new Color("180E24"), new Color("F2B449"), 4, 20, 0, 0, borderBottom: 6));
		if (FindUiNode<PanelContainer>("LeaderboardPanel") is PanelContainer lb)
			lb.AddThemeStyleboxOverride("panel", BuildFlatBox(new Color("130A1E"), new Color("6A408C"), 2, 14, 0, 0));
		if (FindUiNode<PanelContainer>("ProfilePanel") is PanelContainer pf)
			pf.AddThemeStyleboxOverride("panel", BuildFlatBox(new Color("130A1E"), new Color("6A408C"), 2, 14, 0, 0));
		if (FindUiNode<PanelContainer>("ActiveSummaryCard") is PanelContainer asc)
			asc.AddThemeStyleboxOverride("panel", BuildFlatBox(new Color("241538"), new Color("B87C32"), 2, 12, 12, 8));
		if (FindUiNode<PanelContainer>("ProfilesListFrame") is PanelContainer plf)
			plf.AddThemeStyleboxOverride("panel", BuildFlatBox(new Color("0E0717"), new Color("4A2D66"), 2, 10, 6, 6));

		if (_profilesScroll?.GetVScrollBar() is VScrollBar vScroll)
		{
			StyleBoxFlat track = new()
			{
				BgColor = new Color("140A22"),
				CornerRadiusTopLeft = 4,
				CornerRadiusTopRight = 4,
				CornerRadiusBottomLeft = 4,
				CornerRadiusBottomRight = 4,
				ContentMarginLeft = 3,
				ContentMarginRight = 3
			};
			StyleBoxFlat grabber = new()
			{
				BgColor = new Color("5D3A82"),
				CornerRadiusTopLeft = 4,
				CornerRadiusTopRight = 4,
				CornerRadiusBottomLeft = 4,
				CornerRadiusBottomRight = 4
			};
			StyleBoxFlat grabberHover = (StyleBoxFlat)grabber.Duplicate();
			grabberHover.BgColor = new Color("8557B5");

			vScroll.AddThemeStyleboxOverride("scroll", track);
			vScroll.AddThemeStyleboxOverride("grabber", grabber);
			vScroll.AddThemeStyleboxOverride("grabber_highlight", grabberHover);
			vScroll.AddThemeStyleboxOverride("grabber_pressed", grabberHover);
			vScroll.CustomMinimumSize = new Vector2(10, 0);
		}

		if (_closeModalButton != null)
		{
			ApplyArcadeActionButtonStyle(_closeModalButton, new Color("38214D"), new Color("4D2F69"), new Color("A875C4"), new Color("F5EEFF"), 14);
		}
		if (_createPlayerButton != null)
		{
			ApplyArcadeActionButtonStyle(_createPlayerButton, new Color("298256"), new Color("359E6A"), new Color("74DB9E"), new Color("F5FFF8"), 14);
		}
		if (_playEndlessModalButton != null)
		{
			ApplyArcadeActionButtonStyle(_playEndlessModalButton, new Color("D9682B"), new Color("F08238"), new Color("FFD166"), new Color("FFFDF2"), 17);
		}

		if (_newPlayerNameInput != null)
		{
			_newPlayerNameInput.AddThemeStyleboxOverride("normal", BuildFlatBox(new Color("10081A"), new Color("754B99"), 2, 10, 10, 6));
			_newPlayerNameInput.AddThemeStyleboxOverride("focus", BuildFlatBox(new Color("150B24"), new Color("F2B449"), 2, 10, 10, 6));
			_newPlayerNameInput.AddThemeColorOverride("font_color", new Color("FFF6E0"));
			_newPlayerNameInput.AddThemeColorOverride("font_placeholder_color", new Color("9682AD"));
			_newPlayerNameInput.AddThemeFontOverride("font", WarmPasturePalette.GetUiBoldFont());
			_newPlayerNameInput.AddThemeFontSizeOverride("font_size", 14);
		}

		DisarmResetConfirmations();
	}

	private static void ApplyIdleDangerButtonStyle(Button button, string text)
	{
		if (button == null)
			return;
		button.Text = text;
		ApplyArcadeActionButtonStyle(button, new Color("2D1836"), new Color("3E234A"), new Color("7D4978"), new Color("E8C8DB"), 12);
	}

	private static void ApplyDangerArmedStyle(Button button, string armedText)
	{
		if (button == null)
			return;
		button.Text = armedText;
		ApplyArcadeActionButtonStyle(button, new Color("A82434"), new Color("C93042"), new Color("FF9AA4"), new Color("FFF7F7"), 12);
	}

	private static void ApplyArcadeActionButtonStyle(Button button, Color bg, Color hover, Color border, Color textCol, int fontSize)
	{
		StyleBoxFlat normal = BuildFlatBox(bg, border, 3, 12, 10, 6, borderBottom: 4);
		StyleBoxFlat hov = BuildFlatBox(hover, border.Lightened(0.14f), 3, 12, 10, 6, borderBottom: 4);
		StyleBoxFlat press = BuildFlatBox(bg.Darkened(0.10f), border, 3, 12, 10, 6, borderBottom: 3);

		button.AddThemeStyleboxOverride("normal", normal);
		button.AddThemeStyleboxOverride("hover", hov);
		button.AddThemeStyleboxOverride("pressed", press);
		button.AddThemeStyleboxOverride("focus", hov);
		button.AddThemeColorOverride("font_color", textCol);
		button.AddThemeColorOverride("font_hover_color", Colors.White);
		button.AddThemeColorOverride("font_pressed_color", textCol);
		button.AddThemeFontSizeOverride("font_size", fontSize);
		WarmPasturePalette.AttachButtonJuice(button, 1.03f, overrideFont: true, playDefaultClick: true);
	}

	private static StyleBoxFlat BuildFlatBox(Color bg, Color border, int borderW, int radius, int padH, int padV, int borderBottom = -1)
	{
		return new StyleBoxFlat
		{
			BgColor = bg,
			BorderColor = border,
			BorderWidthLeft = borderW,
			BorderWidthTop = borderW,
			BorderWidthRight = borderW,
			BorderWidthBottom = borderBottom >= 0 ? borderBottom : borderW,
			CornerRadiusTopLeft = radius,
			CornerRadiusTopRight = radius,
			CornerRadiusBottomLeft = radius,
			CornerRadiusBottomRight = radius,
			ContentMarginLeft = padH,
			ContentMarginRight = padH,
			ContentMarginTop = padV,
			ContentMarginBottom = padV,
			ShadowColor = new Color(0.02f, 0.01f, 0.05f, 0.45f),
			ShadowSize = 8,
			ShadowOffset = new Vector2(0, 3)
		};
	}
}
