using Godot;

/// <summary>
/// El modelo del jugador: usa los colores y la cara elegidos en el menú (PlayerAppearance)
/// y se actualiza al tiro si cambian (la vista previa del menú usa esta misma escena).
/// Anima con un AnimationTree (spec 202e): las piernas siguen caminando mientras el brazo
/// derecho golpea, porque el golpe es un OneShot filtrado al brazo y al pecho.
/// </summary>
public partial class PlayerModel : CharacterModel
{
	// Nombres dentro del AnimationTree (player_model.tscn).
	private const string LocomotionRequest = "parameters/Locomotion/transition_request";
	private const string SwingRequest = "parameters/Swing/request";

	[ExportGroup("Jugador")]
	// Sobre esta velocidad se usa "Run" (caminar = 5, correr = 7.5).
	[Export] public float RunThreshold = 6.0f;

	[ExportGroup("Animación del jugador")]
	[Export] public AnimationTree Tree;
	// Hijo del BoneAttachment3D de la mano derecha: acá va lo que el jugador tiene en la mano.
	[Export] public Node3D HandGrip;

	private string locomotion = "";

	public override void _ExitTree()
	{
		PlayerAppearance.Changed -= ApplyAppearance;
	}

	/// <summary>El golpe del brazo derecho ("Swing"), encima de lo que estén haciendo las piernas.</summary>
	public void PlaySwing()
	{
		Tree?.Set(SwingRequest, (int)AnimationNodeOneShot.OneShotRequest.Fire);
	}

	protected override void OnModelReady()
	{
		ApplyAppearance();
		PlayerAppearance.Changed += ApplyAppearance;
	}

	protected override string PickAnimation(float speed, float verticalSpeed, bool onFloor)
	{
		if (onFloor && speed > RunThreshold)
		{
			return "Run";
		}

		return base.PickAnimation(speed, verticalSpeed, onFloor);
	}

	// Idle, Walk, Run, Jump o Fall: un cambio de estado en el Transition del árbol.
	protected override void PlayAnimation(string name)
	{
		if (Tree == null)
		{
			base.PlayAnimation(name);
			return;
		}

		if (name == locomotion)
		{
			return;
		}

		locomotion = name;
		Tree.Set(LocomotionRequest, name);
	}

	private void ApplyAppearance()
	{
		SetLook(
			PlayerAppearance.Skin,
			PlayerAppearance.Shirt,
			PlayerAppearance.Pants,
			FaceLibrary.Get(PlayerAppearance.Face)
		);
	}
}
