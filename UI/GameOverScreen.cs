using Godot;

/// <summary>
/// Fin de partida: pausa el juego y muestra por qué terminó. Derrota si el jugador
/// o el campamento llegan a 0 (GDD); victoria al salir por la grieta del último nivel.
/// "Reintentar" recarga la escena; "Nueva partida" además borra el progreso.
/// Al ganar vuelve solo a la pantalla de inicio (lo pide la Demo Final).
/// </summary>
public partial class GameOverScreen : CanvasLayer
{
	// GameFlow lo busca para no guardar una partida que ya terminó.
	public const string Group = "game_over";

	private const string VictoryText = "Después de tanto tiempo bajo tierra, vuelves a ver el cielo.\nGracias por jugar Deep in the Rabbit Hole.";

	[ExportCategory("GameOverScreen")]
	[ExportGroup("Referencias")]
	[Export] public HealthComponent PlayerHealth;
	[Export] public HealthComponent CampHealth;

	[ExportGroup("Nodos de UI")]
	[Export] public Control Panel;
	[Export] public Label TitleLabel;
	[Export] public Label SubtitleLabel;
	[Export] public Button RestartButton;
	[Export] public Button NewGameButton;
	[Export] public Button MenuButton;

	[ExportGroup("Victoria")]
	// Segundos hasta volver solo a la pantalla de inicio después de ganar.
	[Export] public float VictoryReturnSeconds = 10.0f;

	// Negativo = no hay cuenta regresiva.
	private float returnCountdown = -1.0f;

	public bool IsShown => Panel != null && Panel.Visible;

	public override void _EnterTree()
	{
		AddToGroup(Group);
	}

	public override void _Ready()
	{
		// Always: si no, con el juego pausado los botones no responderían.
		ProcessMode = ProcessModeEnum.Always;

		if (PlayerHealth == null)
		{
			GD.PushError($"{Name}: falta asignar PlayerHealth; el Game Over nunca se va a mostrar.");
		}
		else
		{
			PlayerHealth.Died += OnPlayerDied;
		}

		if (CampHealth != null)
		{
			CampHealth.Died += OnCampDestroyed;
		}

		if (GameEvents.Instance != null)
		{
			GameEvents.Instance.LevelCompleted += OnLevelCompleted;
		}

		if (RestartButton != null)
		{
			RestartButton.Pressed += OnRestartPressed;
		}

		if (NewGameButton != null)
		{
			NewGameButton.Pressed += OnNewGamePressed;
		}

		if (MenuButton != null)
		{
			MenuButton.Pressed += OnMenuPressed;
		}

		SetPanelVisible(false);
	}

	public override void _Process(double delta)
	{
		if (returnCountdown < 0.0f)
		{
			return;
		}

		returnCountdown -= (float)delta;

		if (returnCountdown <= 0.0f)
		{
			returnCountdown = -1.0f;
			GameFlow.ReturnToMainMenu(GetTree());
			return;
		}

		if (SubtitleLabel != null)
		{
			SubtitleLabel.Text = $"{VictoryText}\n\nVolviendo al inicio en {Mathf.CeilToInt(returnCountdown)} s…";
		}
	}

	public override void _ExitTree()
	{
		if (PlayerHealth != null)
		{
			PlayerHealth.Died -= OnPlayerDied;
		}

		if (CampHealth != null)
		{
			CampHealth.Died -= OnCampDestroyed;
		}

		if (GameEvents.Instance != null)
		{
			GameEvents.Instance.LevelCompleted -= OnLevelCompleted;
		}

		if (RestartButton != null)
		{
			RestartButton.Pressed -= OnRestartPressed;
		}

		if (NewGameButton != null)
		{
			NewGameButton.Pressed -= OnNewGamePressed;
		}

		if (MenuButton != null)
		{
			MenuButton.Pressed -= OnMenuPressed;
		}
	}

	private void OnPlayerDied()
	{
		ShowEnd("Moriste", "Las minas no perdonan. Puedes volver al último guardado (F5 o dormir en la cama).", canRetry: true);
	}

	private void OnCampDestroyed()
	{
		ShowEnd("Destruyeron tu campamento", "Sin refugio no hay cómo pasar la noche. Construye barricadas: piedra en la mano y clic dentro del campamento.", canRetry: true);
	}

	private void OnLevelCompleted()
	{
		// Se terminó el juego: la próxima partida empieza de cero (si no, "Continuar" volvería
		// a dejar al jugador junto a la salida ya usada).
		WorldState.Instance?.StartNewGame();

		ShowEnd("¡Escapaste de las minas!", VictoryText, canRetry: false);

		if (NewGameButton != null)
		{
			NewGameButton.Visible = false;
		}

		returnCountdown = VictoryReturnSeconds;
	}

	private void ShowEnd(string title, string subtitle, bool canRetry)
	{
		if (TitleLabel != null)
		{
			TitleLabel.Text = title;
		}

		if (SubtitleLabel != null)
		{
			SubtitleLabel.Text = subtitle;
		}

		if (RestartButton != null)
		{
			RestartButton.Visible = canRetry;
		}

		SetPanelVisible(true);
		GetTree().Paused = true;
		UiState.Open(this);
	}

	private void OnRestartPressed()
	{
		// Descarta lo que no se guardó (inventario, bloques minados...).
		WorldState.Instance?.RevertToLastSave();
		GetTree().Paused = false;
		GetTree().ReloadCurrentScene();
	}

	private void OnNewGamePressed()
	{
		WorldState.Instance?.StartNewGame();
		GetTree().Paused = false;
		GetTree().ReloadCurrentScene();
	}

	private void OnMenuPressed()
	{
		returnCountdown = -1.0f;
		GameFlow.ReturnToMainMenu(GetTree());
	}

	private void SetPanelVisible(bool visible)
	{
		if (Panel != null)
		{
			Panel.Visible = visible;
		}
	}
}
