using Godot;

/// <summary>
/// Pasos del jugador (spec 203): mide cuánto avanza sobre el suelo y avisa cada paso. El sonido
/// lo pone el AudioManager (Observer). Cuenta metros, no segundos: al correr suenan más seguidos.
/// </summary>
public partial class FootstepComponent : Node
{
	[Signal]
	public delegate void SteppedEventHandler();

	[ExportCategory("FootstepComponent")]
	[ExportGroup("Referencias")]
	[Export] public CharacterBody3D Body;

	[ExportGroup("Pasos")]
	// Metros por paso (el jugador camina a 5 m/s: unos 3 pasos por segundo).
	[Export] public float StepLength = 1.7f;
	// Bajo esta velocidad (m/s) se considera quieto: no suma (evita pasos al rozar una pared).
	[Export] public float MinSpeed = 0.5f;

	private float carried;

	public override void _Ready()
	{
		if (Body == null)
		{
			GD.PushError($"{Name}: falta asignar Body.");
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (Body == null || !Body.IsOnFloor())
		{
			return;
		}

		float speed = new Vector2(Body.Velocity.X, Body.Velocity.Z).Length();

		if (speed < MinSpeed)
		{
			return;
		}

		int steps = Footsteps.Advance(ref carried, speed * (float)delta, StepLength);

		// En un frame muy largo pueden completarse varios pasos: suena uno solo.
		if (steps > 0)
		{
			EmitSignal(SignalName.Stepped);
		}
	}
}
