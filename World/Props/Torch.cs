using Godot;

/// <summary>
/// Antorcha que se enciende y apaga con E (GDD 2.1.9: "encender antorchas").
/// De noche es la diferencia entre ver a los zombies venir o no.
/// </summary>
public partial class Torch : Interactable
{
	// El jugador la encendió o la apagó con E (lo escucha el audio).
	[Signal]
	public delegate void LitChangedEventHandler(bool lit);

	[ExportCategory("Torch")]
	[ExportGroup("Referencias")]
	[Export] public OmniLight3D Light;
	[Export] public Node3D Flame;

	[ExportGroup("Estado inicial")]
	[Export] public bool StartLit = false;

	// El gas busca antorchas encendidas en este grupo.
	public const string Group = "torches";

	private bool lit;

	public bool IsLit => lit;

	public override void _Ready()
	{
		AddToGroup(Group);
		SetLit(StartLit);
		ApplyLightLevel(WorldState.Instance?.LightLevel ?? 1);

		if (WorldState.Instance != null)
		{
			WorldState.Instance.LightChanged += ApplyLightLevel;
		}
	}

	public override void _ExitTree()
	{
		if (WorldState.Instance != null)
		{
			WorldState.Instance.LightChanged -= ApplyLightLevel;
		}
	}

	// Mejorar las antorchas en la estación las hace alumbrar más lejos (todas, también las del campamento).
	private void ApplyLightLevel(int level)
	{
		LightDefinition light = GameData.Light(level);

		if (Light != null && light != null)
		{
			Light.OmniRange = light.TorchRange;
		}
	}

	public override string GetPrompt(Player player)
	{
		return lit ? "Apagar antorcha" : "Encender antorcha";
	}

	public override void Interact(Player player)
	{
		SetLit(!lit);
		EmitSignal(SignalName.LitChanged, lit);
	}

	private void SetLit(bool value)
	{
		lit = value;

		if (Light != null)
		{
			Light.Visible = lit;
		}

		if (Flame != null)
		{
			Flame.Visible = lit;
		}
	}
}
