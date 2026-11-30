using Godot;

/// <summary>
/// Menú principal: la primera escena del juego. Continuar (si hay partida guardada),
/// Nueva partida, Personaje (CharacterCustomizer) o Salir.
/// </summary>
public partial class MainMenu : Control
{
	[ExportCategory("MainMenu")]
	[ExportGroup("Nodos de UI")]
	[Export] public Button ContinueButton;
	[Export] public Button NewGameButton;
	[Export] public Button CustomizeButton;
	[Export] public Button QuitButton;
	[Export] public CharacterCustomizer Customizer;

	[ExportGroup("Escenas")]
	[Export(PropertyHint.File, "*.tscn")] public string GameScene = "res://main.tscn";

	public override void _Ready()
	{
		if (ContinueButton == null || NewGameButton == null || QuitButton == null)
		{
			GD.PushError($"{Name}: faltan botones por asignar.");
			return;
		}

		// Si se llega desde el juego, puede venir con el árbol pausado y el mouse capturado.
		GetTree().Paused = false;
		Input.MouseMode = Input.MouseModeEnum.Visible;

		ContinueButton.Disabled = !(WorldState.Instance?.HasSaveFile ?? false);

		ContinueButton.Pressed += OnContinuePressed;
		NewGameButton.Pressed += OnNewGamePressed;
		QuitButton.Pressed += OnQuitPressed;

		if (CustomizeButton != null && Customizer != null)
		{
			CustomizeButton.Pressed += OnCustomizePressed;
			Customizer.Closed += OnCustomizerClosed;
		}

		// Para poder usarlo también con el teclado.
		(ContinueButton.Disabled ? NewGameButton : ContinueButton).GrabFocus();
	}

	public override void _ExitTree()
	{
		if (ContinueButton != null)
		{
			ContinueButton.Pressed -= OnContinuePressed;
			NewGameButton.Pressed -= OnNewGamePressed;
			QuitButton.Pressed -= OnQuitPressed;
		}

		if (CustomizeButton != null && Customizer != null)
		{
			CustomizeButton.Pressed -= OnCustomizePressed;
			Customizer.Closed -= OnCustomizerClosed;
		}
	}

	private void OnContinuePressed()
	{
		// WorldState ya cargó la partida guardada al iniciar (es autoload).
		GetTree().ChangeSceneToFile(GameScene);
	}

	private void OnNewGamePressed()
	{
		WorldState.Instance?.StartNewGame();
		GetTree().ChangeSceneToFile(GameScene);
	}

	private void OnCustomizePressed()
	{
		Customizer.Open();
	}

	private void OnCustomizerClosed()
	{
		CustomizeButton.GrabFocus();
	}

	private void OnQuitPressed()
	{
		GetTree().Quit();
	}
}
