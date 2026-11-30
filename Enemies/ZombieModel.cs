using Godot;

/// <summary>
/// El modelo de los zombies: el mismo cuerpo que el jugador, con piel verde, ropa al azar y
/// una cara de FaceLibrary (cada zombie toma la siguiente de la carpeta, así van rotando).
/// El que gira es el Enemy (LookAt), así que este modelo no gira solo.
/// </summary>
public partial class ZombieModel : CharacterModel
{
	[ExportGroup("Zombie")]
	[Export] public Color Skin = new Color(0.45f, 0.6f, 0.38f);
	[Export] public Color[] ShirtColors =
	{
		new Color(0.45f, 0.4f, 0.35f),
		new Color(0.3f, 0.35f, 0.5f),
		new Color(0.5f, 0.3f, 0.28f),
		new Color(0.35f, 0.42f, 0.3f),
	};
	[Export] public Color[] PantsColors =
	{
		new Color(0.22f, 0.25f, 0.35f),
		new Color(0.3f, 0.25f, 0.2f),
		new Color(0.2f, 0.2f, 0.2f),
	};
	// Si es mayor que 0, la cara pasa a la siguiente cada tantos segundos.
	[Export] public float FaceSwapInterval = 0.0f;
	// Bajo esta velocidad se queda quieto (Speed del zombie = 2.6).
	[Export] public float WalkThreshold = 0.2f;

	private Enemy enemy;
	private int faceIndex;
	private float swapTimer;

	public override void _ExitTree()
	{
		if (enemy != null)
		{
			enemy.Attacked -= OnAttacked;
			enemy.Hurt -= FlashHit;
		}
	}

	public override void _Process(double delta)
	{
		if (FaceSwapInterval <= 0.0f)
		{
			return;
		}

		swapTimer += (float)delta;

		if (swapTimer >= FaceSwapInterval)
		{
			swapTimer = 0.0f;
			faceIndex++;
			SetFace(FaceLibrary.Get(faceIndex));
		}
	}

	protected override void OnModelReady()
	{
		enemy = Body as Enemy;

		if (enemy != null)
		{
			enemy.Attacked += OnAttacked;
			enemy.Hurt += FlashHit;
		}

		faceIndex = FaceLibrary.TakeNextZombieFace();
		SetLook(Skin, PickRandom(ShirtColors), PickRandom(PantsColors), FaceLibrary.Get(faceIndex));
	}

	protected override string PickAnimation(float speed, float verticalSpeed, bool onFloor)
	{
		// El golpe se deja terminar antes de volver a caminar.
		if (Animations?.CurrentAnimation == "ZombieAttack")
		{
			return "ZombieAttack";
		}

		return speed > WalkThreshold ? "ZombieWalk" : "ZombieIdle";
	}

	private void OnAttacked()
	{
		Animations?.Play("ZombieAttack", 0.1);
	}
}
