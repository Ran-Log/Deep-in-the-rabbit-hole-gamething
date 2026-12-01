using Godot;

/// <summary>
/// Autoload de audio, como Observer (clase 11, Axy 8): escucha las señales del juego
/// (minar, golpes, daño, cofres, noche...) y reproduce el sonido. Ningún script del juego
/// conoce al AudioManager. Engancha a cada nodo cuando entra al árbol (SceneTree.NodeAdded),
/// así también funciona con lo que aparece después (enemigos, cofres, botones).
/// </summary>
public partial class AudioManager : Node
{
	public static AudioManager Instance { get; private set; }

	private const string SfxBus = "SFX";
	private const string MusicBus = "Music";
	private const int SfxVoices = 10;

	[ExportCategory("AudioManager")]
	[ExportGroup("Minado")]
	[Export] public AudioStream MineHit;
	[Export] public AudioStream BlockBreak;
	[Export] public AudioStream Pickup;
	[Export] public AudioStream HitRejected;

	[ExportGroup("Combate")]
	[Export] public AudioStream EnemyHit;
	[Export] public AudioStream EnemyDeath;
	[Export] public AudioStream PlayerHurt;
	[Export] public AudioStream PlayerDeath;

	[ExportGroup("Mundo")]
	[Export] public AudioStream ChestOpen;
	[Export] public AudioStream NoteOpen;
	[Export] public AudioStream Eat;
	[Export] public AudioStream Upgrade;
	[Export] public AudioStream Build;
	[Export] public AudioStream NightFalls;
	[Export] public AudioStream Explosion;
	// Un poco más grave que el original, para que suene a mina y no a ciencia ficción.
	[Export] public float ExplosionPitch = 0.8f;
	[Export] public AudioStream Victory;

	[ExportGroup("Interacciones")]
	[Export] public AudioStream BedRest;
	[Export] public AudioStream TorchToggle;
	// La grieta usa BlockBreak más grave (un golpe sordo al caer).
	[Export] public float DescendPitch = 0.6f;
	[Export] public AudioStream ItemDrop;

	[ExportGroup("Jugador")]
	[Export] public AudioStream Footstep;
	// Los pasos van bajo: se oyen todo el tiempo y no deben tapar lo demás.
	[Export] public float FootstepVolumeDb = -14.0f;

	[ExportGroup("Interfaz")]
	[Export] public AudioStream UiClick;
	[Export] public AudioStream UiHover;
	[Export] public AudioStream BackpackOpen;
	[Export] public AudioStream StationOpen;
	[Export] public AudioStream PageFlip;
	[Export] public AudioStream BookClose;

	[ExportGroup("Ambiente")]
	[Export] public AudioStream DayAmbience;
	[Export] public AudioStream NightAmbience;
	[Export] public float AmbienceFadeSeconds = 3.0f;

	[ExportGroup("Música")]
	// CC0 (ver Assets/Audio/music/CREDITS.txt). Suena encima del ambiente, más bajo.
	[Export] public AudioStream MenuMusic;
	[Export] public AudioStream DayMusic;
	[Export] public AudioStream NightMusic;
	[Export] public float MusicVolumeDb = -8.0f;
	[Export] public float MusicFadeSeconds = 2.5f;

	public enum MusicTrack
	{
		None,
		Menu,
		Day,
		Night,
	}

	private const float SilentDb = -40.0f;

	private readonly AudioStreamPlayer[] voices = new AudioStreamPlayer[SfxVoices];
	private int nextVoice;
	private AudioStreamPlayer dayPlayer;
	private AudioStreamPlayer nightPlayer;
	private readonly System.Collections.Generic.Dictionary<MusicTrack, AudioStreamPlayer> musicPlayers = new();
	private int lastPlayerHealth = -1;

	// Qué tema está sonando (para los tests).
	public MusicTrack CurrentMusic { get; private set; } = MusicTrack.None;

	// El último sonido que se pidió (para los tests).
	public AudioStream LastPlayed { get; private set; }

	public override void _EnterTree()
	{
		Instance = this;
	}

	public override void _ExitTree()
	{
		if (Instance == this)
		{
			Instance = null;
		}

		// Son eventos estáticos: si no se desconectan, siguen apuntando a este nodo ya liberado.
		UiState.ScreenOpened -= OnScreenOpened;
		UiState.ScreenClosed -= OnScreenClosed;
	}

	public override void _Ready()
	{
		// Sigue sonando con el juego en pausa (los clics del menú de pausa).
		ProcessMode = ProcessModeEnum.Always;

		CreateVoices();
		CreateAmbiencePlayers();
		CreateMusicPlayers();

		GetTree().NodeAdded += OnNodeAdded;

		if (GameEvents.Instance != null)
		{
			GameEvents.Instance.NoteOpened += _ => Play(NoteOpen);
			// Al ganar se apaga la música para que se escuche la fanfarria.
			GameEvents.Instance.LevelCompleted += () => { PlayMusic(MusicTrack.None); Play(Victory); };
		}

		if (SessionJournal.Instance != null)
		{
			SessionJournal.Instance.GoalCompleted += _ => Play(Upgrade, -4.0f);
		}

		// Solo mejoras reales (pico, arma, antorchas, campamento): no suena al cargar ni en partida nueva.
		if (WorldState.Instance != null)
		{
			WorldState.Instance.Upgraded += (_, _) => Play(Upgrade);
		}

		UiState.ScreenOpened += OnScreenOpened;
		UiState.ScreenClosed += OnScreenClosed;

		SetNight(false);
	}

	public void Play(AudioStream stream, float volumeDb = 0.0f, float pitch = 1.0f)
	{
		if (stream == null)
		{
			return;
		}

		LastPlayed = stream;

		AudioStreamPlayer voice = voices[nextVoice];
		nextVoice = (nextVoice + 1) % voices.Length;

		voice.Stream = stream;
		voice.VolumeDb = volumeDb;
		voice.PitchScale = pitch;
		voice.Play();
	}

	// Cada tipo de nodo avisa cosas distintas; acá se decide qué sonido corresponde a cada aviso.
	private void OnNodeAdded(Node node)
	{
		switch (node)
		{
			case MiningComponent mining:
				mining.BlockHit += _ => Play(MineHit);
				mining.HitRejected += _ => Play(HitRejected);
				mining.BlockDestroyed += _ => { Play(BlockBreak); Play(Pickup, -8.0f); };
				break;

			case CombatComponent combat:
				combat.EnemyHit += _ => Play(EnemyHit);
				combat.HitResisted += _ => Play(HitRejected);
				break;

			case Enemy enemy when enemy.Health != null:
				enemy.Health.Died += () => Play(EnemyDeath);
				break;

			case HealthComponent health when health.SaveId == WorldSaveState.PlayerHealthId:
				// Después de su _Ready (puede venir de una partida guardada).
				Callable.From(() => lastPlayerHealth = health.Current).CallDeferred();
				health.HealthChanged += OnPlayerHealthChanged;
				health.Died += () => Play(PlayerDeath);
				break;

			case Chest chest:
				chest.Opened += () => Play(ChestOpen);
				break;

			case EatComponent eat:
				eat.Ate += () => Play(Eat);
				eat.Drank += () => Play(Eat);
				break;

			case GasZone gas:
				gas.Exploded += () => Play(Explosion, 4.0f, ExplosionPitch);
				break;

			case CampCore core:
				core.Repaired += () => Play(Build);
				break;

			case SpikeTrap trap:
				trap.Triggered += () => Play(EnemyHit, -6.0f);
				trap.Broken += () => Play(BlockBreak);
				break;

			case WaterBarrel barrel:
				barrel.Drank += () => Play(Eat);
				break;

			case Bed bed:
				bed.Rested += () => Play(BedRest);
				break;

			case Torch torch:
				torch.LitChanged += _ => Play(TorchToggle);
				break;

			case ExitCrack crack:
				crack.Used += () => Play(BlockBreak, 0.0f, DescendPitch);
				break;

			case FootstepComponent steps:
				steps.Stepped += () => Play(Footstep, FootstepVolumeDb);
				break;

			case WorldMap map:
				map.FullMapToggled += _ => Play(PageFlip, -4.0f);
				break;

			case InventoryScreen inventory:
				inventory.ItemDropped += _ => Play(ItemDrop);
				break;

			case UpgradeMenu menu:
				menu.Crafted += _ => Play(Build);
				break;

			case BuildComponent build:
				build.StructureBuilt += _ => Play(Build);
				break;

			case LampComponent lamp:
				lamp.Toggled += _ => Play(UiClick, -6.0f);
				break;

			case HotbarComponent hotbar:
				hotbar.SlotSelected += _ => Play(UiClick, -10.0f);
				break;

			case DayNightCycle dayNight:
				dayNight.NightStarted += _ => { Play(NightFalls); SetNight(true); PlayMusic(MusicTrack.Night); };
				dayNight.DayStarted += _ => { SetNight(false); PlayMusic(MusicTrack.Day); };
				SetNight(false);
				PlayMusic(MusicTrack.Day);
				break;

			case MainMenu:
				PlayMusic(MusicTrack.Menu);
				break;

			case BaseButton button:
				button.Pressed += () => Play(UiClick, -4.0f);
				// Hover: un clic suave, solo si el botón se puede usar.
				button.MouseEntered += () =>
				{
					if (!button.Disabled)
					{
						Play(UiHover, -12.0f);
					}
				};
				break;
		}
	}

	// Cada pantalla suena distinto al abrirse (UiState avisa; ver spec 203).
	private void OnScreenOpened(Node screen)
	{
		switch (screen)
		{
			case InventoryScreen:
				Play(BackpackOpen);
				break;
			case UpgradeMenu:
				Play(StationOpen);
				break;
			case JournalScreen:
				Play(PageFlip);
				break;
			case PauseMenu:
				Play(UiClick, -4.0f);
				break;
		}
	}

	private void OnScreenClosed(Node screen)
	{
		switch (screen)
		{
			case InventoryScreen:
				Play(BackpackOpen, -4.0f);
				break;
			case JournalScreen:
				Play(BookClose, -4.0f);
				break;
		}
	}

	// Solo suena cuando la vida baja (no al curarse).
	private void OnPlayerHealthChanged(int current, int max)
	{
		if (lastPlayerHealth >= 0 && current < lastPlayerHealth && current > 0)
		{
			Play(PlayerHurt);
		}

		lastPlayerHealth = current;
	}

	// Cambia el ambiente de día a noche con un fundido (Tween).
	private void SetNight(bool night)
	{
		AudioStreamPlayer fadeIn = night ? nightPlayer : dayPlayer;
		AudioStreamPlayer fadeOut = night ? dayPlayer : nightPlayer;

		if (fadeIn.Stream == null)
		{
			return;
		}

		if (!fadeIn.Playing)
		{
			fadeIn.VolumeDb = -40.0f;
			fadeIn.Play();
		}

		Tween tween = CreateTween().SetParallel();
		tween.TweenProperty(fadeIn, "volume_db", 0.0f, AmbienceFadeSeconds);
		tween.TweenProperty(fadeOut, "volume_db", -40.0f, AmbienceFadeSeconds);
	}

	// Cambia de tema con un fundido cruzado: el nuevo sube mientras los demás bajan y se detienen.
	public void PlayMusic(MusicTrack track)
	{
		if (track == CurrentMusic)
		{
			return;
		}

		CurrentMusic = track;
		Tween tween = CreateTween().SetParallel();
		bool fading = false;

		foreach (var (playerTrack, player) in musicPlayers)
		{
			if (playerTrack == track && player.Stream != null)
			{
				fading = true;

				if (!player.Playing)
				{
					player.VolumeDb = SilentDb;
					player.Play();
				}

				tween.TweenProperty(player, "volume_db", MusicVolumeDb, MusicFadeSeconds);
			}
			else if (player.Playing)
			{
				fading = true;
				tween.TweenProperty(player, "volume_db", SilentDb, MusicFadeSeconds);
				// Se detiene al terminar de bajar, salvo que mientras tanto lo hayan vuelto a pedir.
				tween.TweenCallback(Callable.From(() =>
				{
					if (CurrentMusic != playerTrack)
					{
						player.Stop();
					}
				})).SetDelay(MusicFadeSeconds);
			}
		}

		// Un Tween sin nada que animar da error: se descarta.
		if (!fading)
		{
			tween.Kill();
		}
	}

	private void CreateMusicPlayers()
	{
		musicPlayers[MusicTrack.Menu] = new AudioStreamPlayer { Bus = MusicBus, Stream = Looping(MenuMusic) };
		musicPlayers[MusicTrack.Day] = new AudioStreamPlayer { Bus = MusicBus, Stream = Looping(DayMusic) };
		musicPlayers[MusicTrack.Night] = new AudioStreamPlayer { Bus = MusicBus, Stream = Looping(NightMusic) };

		foreach (AudioStreamPlayer player in musicPlayers.Values)
		{
			AddChild(player);
		}
	}

	private void CreateVoices()
	{
		for (int i = 0; i < voices.Length; i++)
		{
			voices[i] = new AudioStreamPlayer { Bus = SfxBus };
			AddChild(voices[i]);
		}
	}

	private void CreateAmbiencePlayers()
	{
		dayPlayer = new AudioStreamPlayer { Bus = MusicBus, Stream = Looping(DayAmbience) };
		nightPlayer = new AudioStreamPlayer { Bus = MusicBus, Stream = Looping(NightAmbience), VolumeDb = -40.0f };
		AddChild(dayPlayer);
		AddChild(nightPlayer);
	}

	private static AudioStream Looping(AudioStream stream)
	{
		if (stream is AudioStreamOggVorbis ogg)
		{
			ogg.Loop = true;
		}

		return stream;
	}
}
