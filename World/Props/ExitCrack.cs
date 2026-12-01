using Godot;

/// <summary>
/// La salida del nivel (beat chart del GDD: "encontrar el acceso al siguiente nivel").
/// En los niveles 1 y 2 baja al siguiente; en el último, es la salida de la mina (victoria).
/// </summary>
public partial class ExitCrack : Interactable
{
	// Se bajó al siguiente nivel (en el último nivel suena la victoria, no esto).
	[Signal]
	public delegate void UsedEventHandler();

	public override string GetPrompt(Player player)
	{
		return GameData.CurrentLevel?.ExitPrompt ?? "Bajar por la grieta";
	}

	public override void Interact(Player player)
	{
		LevelDefinition level = GameData.CurrentLevel;

		if (level == null || level.IsFinal || WorldState.Instance == null)
		{
			GameEvents.CompleteLevel();
			return;
		}

		// Antes de recargar la escena: el AudioManager es un autoload, así que el sonido sigue.
		EmitSignal(SignalName.Used);
		WorldState.Instance.AdvanceLevel();
		GetTree().ReloadCurrentScene();
	}
}
