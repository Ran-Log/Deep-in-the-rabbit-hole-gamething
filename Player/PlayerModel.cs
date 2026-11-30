using Godot;

/// <summary>
/// El modelo del jugador: usa los colores y la cara elegidos en el menú (PlayerAppearance)
/// y se actualiza al tiro si cambian (la vista previa del menú usa esta misma escena).
/// </summary>
public partial class PlayerModel : CharacterModel
{
	[ExportGroup("Jugador")]
	// Sobre esta velocidad se usa "Run" (caminar = 5, correr = 7.5).
	[Export] public float RunThreshold = 6.0f;

	public override void _ExitTree()
	{
		PlayerAppearance.Changed -= ApplyAppearance;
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
