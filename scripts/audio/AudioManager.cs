using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// Gestor global de audio (Autoload) para efectos de sonido táctiles (pool O(1) sin cortes)
/// y música estacional multi-pista con crossfade suave entre escenas y estaciones.
/// </summary>
public partial class AudioManager : Node
{
	private const int SfxPoolSize = 16;
	private const float CrossfadeSeconds = 0.6f;
	private const float BgmTargetVolumeDb = -6.0f;
	private const float BgmMutedFloorDb = -42.0f;
	private const ulong HoverCooldownMsec = 22;

	private static AudioManager _instance;
	private static readonly Dictionary<string, AudioStream> SfxCache = new();
	private static readonly Dictionary<string, List<string>> BgmCatalogCache = new();
	private static readonly Dictionary<string, (int Last, int Prev)> LastRandomVariant = new();

	public static bool IsMuted { get; private set; }
	public static event Action<bool> MuteChanged;

	private readonly AudioStreamPlayer[] _sfxPool = new AudioStreamPlayer[SfxPoolSize];
	private int _sfxPoolCursor = 0;
	private AudioStreamPlayer _bgmA;
	private AudioStreamPlayer _bgmB;
	private bool _bgmUsingA = true;
	private Tween _bgmFadeTween;
	private string _activeBgmPath = "";
	public string ActiveBgmPath => _activeBgmPath;
	private string _activeBiomeId = "";
	private int _activeTrackIndex = 0;
	private ulong _lastHoverMsec = 0;

	public override void _EnterTree()
	{
		_instance = this;
		ApplyCleanWindowTitle();
		EnsurePlayersInitialized();
	}

	public override void _Ready()
	{
		base._Ready();
		Callable.From(ApplyCleanWindowTitle).CallDeferred();
		ReinforceCleanWindowTitleNextFrame();
	}

	private void ApplyCleanWindowTitle()
	{
		if (DisplayServer.GetName() == "headless")
			return;

		DisplayServer.WindowSetTitle("Tiles Garden");
	}

	private async void ReinforceCleanWindowTitleNextFrame()
	{
		if (DisplayServer.GetName() == "headless")
			return;

		SceneTree tree = GetTree();
		if (tree == null)
			return;

		await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
		if (IsInstanceValid(this))
			DisplayServer.WindowSetTitle("Tiles Garden");
	}

	private static AudioManager EnsureInstance()
	{
		if (_instance != null && IsInstanceValid(_instance))
			return _instance;

		if (Engine.GetMainLoop() is not SceneTree tree || tree.Root == null)
			return null;

		if (tree.Root.GetNodeOrNull<AudioManager>("AudioManager") is AudioManager existing)
		{
			_instance = existing;
			_instance.EnsurePlayersInitialized();
			return _instance;
		}

		AudioManager created = new AudioManager { Name = "AudioManager" };
		tree.Root.CallDeferred(Node.MethodName.AddChild, created);
		_instance = created;
		return _instance;
	}

	private void EnsurePlayersInitialized()
	{
		if (_sfxPool[0] != null && IsInstanceValid(_sfxPool[0]))
			return;

		for (int i = 0; i < SfxPoolSize; i++)
		{
			AudioStreamPlayer p = new AudioStreamPlayer
			{
				Name = $"SfxPlayer_{i}",
				Bus = "Master"
			};
			AddChild(p);
			_sfxPool[i] = p;
		}

		_bgmA = new AudioStreamPlayer
		{
			Name = "BgmPlayerA",
			Bus = "Master",
			VolumeDb = BgmMutedFloorDb
		};
		_bgmB = new AudioStreamPlayer
		{
			Name = "BgmPlayerB",
			Bus = "Master",
			VolumeDb = BgmMutedFloorDb
		};
		AddChild(_bgmA);
		AddChild(_bgmB);

		_bgmA.Finished += OnBgmTrackFinished;
		_bgmB.Finished += OnBgmTrackFinished;
	}

	public static void ToggleMute()
	{
		IsMuted = !IsMuted;
		int masterBus = AudioServer.GetBusIndex("Master");
		if (masterBus >= 0)
			AudioServer.SetBusMute(masterBus, IsMuted);

		MuteChanged?.Invoke(IsMuted);
		if (!IsMuted)
			PlaySfxDirect("sfx_audio_toggle", 0.015f, -1f);
	}

	public static void PlayHarmonicChain(
		string familyName,
		int steps,
		float resetWindowSeconds = 2.6f,
		float pitchJitter = 0.015f,
		float volumeOffsetDb = 0f)
	{
		if (IsMuted || string.IsNullOrEmpty(familyName) || steps <= 0)
			return;

		PlayRandomVariant(familyName, Math.Min(steps, 3), pitchJitter, volumeOffsetDb);
	}

	public static void PlayRandomVariant(
		string familyName,
		int variants,
		float pitchJitter = 0.008f,
		float volumeOffsetDb = 0f)
	{
		if (IsMuted || string.IsNullOrEmpty(familyName) || variants <= 0)
			return;

		int chosen = 1;
		if (variants > 1)
		{
			(int Last, int Prev) history = LastRandomVariant.TryGetValue(familyName, out var prevHistory)
				? prevHistory
				: (-1, -1);

			int ex1 = (history.Last >= 1 && history.Last <= variants) ? history.Last : -1;
			int ex2 = (variants >= 3 && history.Prev >= 1 && history.Prev <= variants && history.Prev != ex1) ? history.Prev : -1;
			int excludedCount = (ex1 > 0 ? 1 : 0) + (ex2 > 0 ? 1 : 0);
			int available = variants - excludedCount;

			if (available <= 0)
			{
				chosen = (int)(GD.Randi() % (uint)variants) + 1;
			}
			else
			{
				int slot = (int)(GD.Randi() % (uint)available) + 1;
				if (ex1 > 0 && ex2 > 0)
				{
					int lo = Math.Min(ex1, ex2);
					int hi = Math.Max(ex1, ex2);
					if (slot >= lo) slot++;
					if (slot >= hi) slot++;
				}
				else if (ex1 > 0 && slot >= ex1)
				{
					slot++;
				}
				chosen = slot;
			}

			LastRandomVariant[familyName] = (chosen, history.Last);
		}

		string clipName = $"{familyName}_{chosen}";
		if (LoadSfxCached(clipName) == null)
			clipName = familyName;

		PlaySfxDirect(clipName, pitchJitter, volumeOffsetDb);
	}

	public static void PlaySfx(string sfxName, float pitchJitter = 0.04f, float volumeOffsetDb = 0f)
	{
		if (IsMuted || string.IsNullOrEmpty(sfxName))
			return;

		if (sfxName == "sfx_ui_hover")
		{
			AudioManager mgr = EnsureInstance();
			if (mgr == null)
				return;

			ulong now = Time.GetTicksMsec();
			if (now - mgr._lastHoverMsec < HoverCooldownMsec)
				return;
			mgr._lastHoverMsec = now;

			PlaySfxDirect("sfx_ui_hover", 0.02f, volumeOffsetDb);
			return;
		}

		if (sfxName == "sfx_ui_click")
		{
			PlayRandomVariant("sfx_ui_click", 4, 0.008f, volumeOffsetDb);
			return;
		}

		PlaySfxDirect(sfxName, pitchJitter, volumeOffsetDb);
	}

	private static void PlaySfxDirect(string sfxName, float pitchJitter = 0.04f, float volumeOffsetDb = 0f)
	{
		if (IsMuted || string.IsNullOrEmpty(sfxName))
			return;

		AudioManager mgr = EnsureInstance();
		if (mgr == null || !mgr.IsInsideTree())
			return;

		mgr.EnsurePlayersInitialized();

		AudioStream stream = LoadSfxCached(sfxName);
		if (stream == null)
			return;

		AudioStreamPlayer player = mgr._sfxPool[mgr._sfxPoolCursor];
		mgr._sfxPoolCursor = (mgr._sfxPoolCursor + 1) % SfxPoolSize;

		player.Stop();
		player.Stream = stream;
		player.PitchScale = pitchJitter > 0.0001f
			? 1.0f + (float)GD.RandRange(-pitchJitter, pitchJitter)
			: 1.0f;
		player.VolumeDb = volumeOffsetDb;
		player.Play();
	}

	public static void PlayBiomeBgm(string biomeId, int levelNumber = 1)
	{
		AudioManager mgr = EnsureInstance();
		if (mgr == null)
			return;

		if (!mgr.IsInsideTree())
		{
			mgr.CallDeferred(MethodName.PlayBiomeBgmDeferred, biomeId, levelNumber);
			return;
		}

		mgr.StartBiomeBgmInternal(biomeId, levelNumber);
	}

	public static void PlayMenuBgm() => PlayBiomeBgm("main_menu", 1);

	public static void StopBgm(float fadeOutSeconds = 0.35f)
	{
		if (_instance == null || !IsInstanceValid(_instance))
			return;

		_instance.FadeOutActiveBgm(fadeOutSeconds);
	}

	private void PlayBiomeBgmDeferred(string biomeId, int levelNumber)
	{
		if (IsInsideTree())
			StartBiomeBgmInternal(biomeId, levelNumber);
	}

	private void StartBiomeBgmInternal(string biomeId, int levelNumber)
	{
		EnsurePlayersInitialized();
		string key = string.IsNullOrEmpty(biomeId) ? "spring" : biomeId;
		List<string> candidates = DiscoverBgmTracks(key);

		if (candidates.Count == 0)
		{
			_activeBiomeId = key;
			FadeOutActiveBgm(0.35f);
			return;
		}

		int trackIndex = (Math.Max(1, levelNumber) - 1) % candidates.Count;
		string chosenPath = candidates[trackIndex];
		_activeBiomeId = key;
		_activeTrackIndex = trackIndex;

		if (_activeBgmPath == chosenPath && GetActiveBgmPlayer().Playing)
			return;

		CrossfadeToTrack(chosenPath);
	}

	private void OnBgmTrackFinished()
	{
		if (string.IsNullOrEmpty(_activeBiomeId))
			return;

		List<string> candidates = DiscoverBgmTracks(_activeBiomeId);
		if (candidates.Count == 0)
			return;

		_activeTrackIndex = (_activeTrackIndex + 1) % candidates.Count;
		string nextPath = candidates[_activeTrackIndex];
		if (candidates.Count == 1)
		{
			AudioStreamPlayer active = GetActiveBgmPlayer();
			if (active.Stream != null)
				active.Play();
			return;
		}

		CrossfadeToTrack(nextPath);
	}

	private AudioStreamPlayer GetActiveBgmPlayer() => _bgmUsingA ? _bgmA : _bgmB;
	private AudioStreamPlayer GetInactiveBgmPlayer() => _bgmUsingA ? _bgmB : _bgmA;

	private void CrossfadeToTrack(string resPath)
	{
		AudioStream stream = LoadAudioStreamResilient(resPath);
		if (stream == null)
			return;

		// Habilitar loop nativo sample-accurate en pistas WAV únicas (compatible con PCM y QOA comprimido)
		if (stream is AudioStreamWav wav && DiscoverBgmTracks(_activeBiomeId).Count <= 1)
		{
			int frameCount = wav.Format is AudioStreamWav.FormatEnum.Format8Bits or AudioStreamWav.FormatEnum.Format16Bits
				? wav.Data.Length / Math.Max(1, (wav.Format == AudioStreamWav.FormatEnum.Format16Bits ? 2 : 1) * (wav.Stereo ? 2 : 1))
				: (int)Math.Round(wav.GetLength() * wav.MixRate);
			if (frameCount > 0)
			{
				wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
				wav.LoopBegin = 0;
				wav.LoopEnd = frameCount;
			}
		}

		AudioStreamPlayer outgoing = GetActiveBgmPlayer();
		AudioStreamPlayer incoming = GetInactiveBgmPlayer();
		_bgmUsingA = !_bgmUsingA;
		_activeBgmPath = resPath;

		incoming.Stop();
		incoming.Stream = stream;
		incoming.VolumeDb = -28.0f;
		incoming.Play();

		_bgmFadeTween?.Kill();
		_bgmFadeTween = CreateTween().SetParallel();
		_bgmFadeTween.TweenProperty(incoming, "volume_db", BgmTargetVolumeDb, CrossfadeSeconds)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);

		if (outgoing.Playing)
		{
			_bgmFadeTween.TweenProperty(outgoing, "volume_db", BgmMutedFloorDb, CrossfadeSeconds)
				.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
			_bgmFadeTween.Chain().TweenCallback(Callable.From(outgoing.Stop));
		}
	}

	private void FadeOutActiveBgm(float duration)
	{
		AudioStreamPlayer active = GetActiveBgmPlayer();
		_activeBgmPath = "";
		if (active == null || !active.Playing)
			return;

		_bgmFadeTween?.Kill();
		_bgmFadeTween = CreateTween();
		_bgmFadeTween.TweenProperty(active, "volume_db", BgmMutedFloorDb, MathF.Max(0.05f, duration));
		_bgmFadeTween.TweenCallback(Callable.From(active.Stop));
	}

	private static List<string> DiscoverBgmTracks(string biomeId)
	{
		if (BgmCatalogCache.TryGetValue(biomeId, out List<string> cached))
			return cached;

		List<string> found = new();
		string[] suffixes = { "", "_1", "_2", "_3" };
		string[] exts = { ".ogg", ".mp3", ".wav" };

		foreach (string suffix in suffixes)
		{
			foreach (string ext in exts)
			{
				string resPath = $"res://assets/audio/bgm/bgm_{biomeId}{suffix}{ext}";
				if (ResourceLoader.Exists(resPath) || System.IO.File.Exists(ProjectSettings.GlobalizePath(resPath)))
				{
					found.Add(resPath);
				}
			}
		}

		BgmCatalogCache[biomeId] = found;
		return found;
	}

	private static AudioStream LoadSfxCached(string sfxName)
	{
		if (SfxCache.TryGetValue(sfxName, out AudioStream cached) && cached != null)
			return cached;

		string resPath = $"res://assets/audio/sfx/{sfxName}.wav";
		AudioStream loaded = LoadAudioStreamResilient(resPath);
		if (loaded != null)
			SfxCache[sfxName] = loaded;
		return loaded;
	}

	private static AudioStream LoadAudioStreamResilient(string resPath)
	{
		if (string.IsNullOrEmpty(resPath))
			return null;

		if (ResourceLoader.Exists(resPath))
		{
			AudioStream res = GD.Load<AudioStream>(resPath);
			if (res != null)
				return res;
		}

		string globalPath = ProjectSettings.GlobalizePath(resPath);
		if (!System.IO.File.Exists(globalPath))
			return null;

		if (resPath.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
			return AudioStreamWav.LoadFromFile(globalPath);
		if (resPath.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
			return AudioStreamOggVorbis.LoadFromFile(globalPath);
		if (resPath.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
			return AudioStreamMP3.LoadFromFile(globalPath);

		return null;
	}
}
