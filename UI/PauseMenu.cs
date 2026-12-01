using Godot;

/// <summary>
/// Menú de pausa (P): detiene el juego y ofrece continuar, guardar y volver al menú,
/// o guardar y salir. Sigue procesando con el juego pausado (ProcessMode Always).
/// Esc ya no pausa: cierra el juego (lo pide la Demo Final; lo maneja GameFlow). Con la pausa
/// abierta, Esc la cierra.
/// </summary>
public partial class PauseMenu : CanvasLayer
{
	[ExportCategory("PauseMenu")]
	[ExportGroup("Nodos de UI")]
	[Export] public Control Panel;
	[Export] public Button ResumeButton;
	[Export] public Button MenuButton;
	[Export] public Button QuitButton;

	public bool IsOpen => Panel != null && Panel.Visible;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;

		if (Panel == null || ResumeButton == null || MenuButton == null || QuitButton == null)
		{
			GD.PushError($"{Name}: faltan nodos por asignar.");
			return;
		}

		ResumeButton.Pressed += OnResumePressed;
		MenuButton.Pressed += OnMenuPressed;
		QuitButton.Pressed += OnQuitPressed;

		Panel.Visible = false;
	}

	public override void _ExitTree()
	{
		if (ResumeButton != null)
		{
			ResumeButton.Pressed -= OnResumePressed;
			MenuButton.Pressed -= OnMenuPressed;
			QuitButton.Pressed -= OnQuitPressed;
		}
	}

	// Solo lee el input (patrón de la clase 8: ProcessInput separado de UpdateState).
	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event.IsActionPressed("pause"))
		{
			TogglePause();
			GetViewport().SetInputAsHandled();
		}
		else if (IsOpen && @event.IsActionPressed("ui_cancel"))
		{
			// Esc con la pausa abierta la cierra; sin nada abierto, cierra el juego (GameFlow).
			SetOpen(false);
			GetViewport().SetInputAsHandled();
		}
	}

	// Qué pasa al presionar P.
	public void TogglePause()
	{
		if (IsOpen)
		{
			SetOpen(false);
		}
		else if (!GetTree().Paused)
		{
			// Si ya está pausado es por otra pantalla (ej. game over): no se abre encima.
			SetOpen(true);
		}
	}

	public void SetOpen(bool open)
	{
		Panel.Visible = open;
		GetTree().Paused = open;

		if (open)
		{
			UiState.Open(this);
			ResumeButton.GrabFocus();
		}
		else
		{
			UiState.Close(this);
		}
	}

	private void OnResumePressed()
	{
		SetOpen(false);
	}

	private void OnMenuPressed()
	{
		GameFlow.ReturnToMainMenu(GetTree());
	}

	private void OnQuitPressed()
	{
		GameFlow.SaveAndQuit(GetTree());
	}
}
