using Godot;

/// <summary>
/// Autoload con el flujo entre pantallas que pide la Demo Final (Entrega 6):
/// Esc guarda y cierra el juego, y Backspace guarda y vuelve a la pantalla de inicio.
/// Además, el único lugar que sabe guardar, volver al inicio, salir y bajar de nivel
/// (lo usan la pausa, el game over, la grieta y los cheats).
/// </summary>
public partial class GameFlow : Node
{
	public const string MainMenuScene = "res://UI/MainMenu.tscn";

	public override void _Ready()
	{
		// Always: Esc y Backspace tienen que funcionar también con el juego pausado (pausa, game over).
		ProcessMode = ProcessModeEnum.Always;
	}

	// _UnhandledInput: Godot reparte la entrada desde los últimos nodos del árbol hacia el primero,
	// y los autoloads van primero. Así, con una pantalla abierta (estación, diario, mochila, pausa)
	// Esc la cierra a ella; sin ninguna, llega acá y cierra el juego. Lo mismo con Backspace
	// mientras se escribe: el campo de texto lo usa y no llega acá.
	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event.IsActionPressed("quit_game"))
		{
			GetViewport().SetInputAsHandled();
			SaveAndQuit(GetTree());
		}
		else if (@event.IsActionPressed("back_to_menu") && IsInGame(GetTree()))
		{
			GetViewport().SetInputAsHandled();
			ReturnToMainMenu(GetTree());
		}
	}

	// Hay partida en curso si existe el jugador (en el menú principal no hay).
	public static bool IsInGame(SceneTree tree)
	{
		return tree.GetFirstNodeInGroup(Enemy.PlayerGroup) is Player;
	}

	// Guarda dónde está el jugador. No guarda si murió o terminó la partida: al cargar
	// volvería a morir (o a aparecer en la salida ya usada).
	public static void SaveGame(SceneTree tree)
	{
		if (tree.GetFirstNodeInGroup(Enemy.PlayerGroup) is not Player player)
		{
			return;
		}

		bool ended = (player.Health?.IsDead ?? false)
			|| tree.GetFirstNodeInGroup(GameOverScreen.Group) is GameOverScreen { IsShown: true };

		if (!ended)
		{
			WorldState.Instance?.Save(player.GlobalPosition);
		}
	}

	public static void ReturnToMainMenu(SceneTree tree)
	{
		SaveGame(tree);
		tree.Paused = false;
		tree.ChangeSceneToFile(MainMenuScene);
	}

	public static void SaveAndQuit(SceneTree tree)
	{
		SaveGame(tree);
		tree.Quit();
	}

	// Baja al siguiente nivel; en el último, termina el juego (victoria). Devuelve true si bajó.
	public static bool GoDeeper(SceneTree tree)
	{
		LevelDefinition level = GameData.CurrentLevel;

		if (level == null || level.IsFinal || WorldState.Instance == null)
		{
			GameEvents.CompleteLevel();
			return false;
		}

		WorldState.Instance.AdvanceLevel();
		tree.ReloadCurrentScene();
		return true;
	}
}
