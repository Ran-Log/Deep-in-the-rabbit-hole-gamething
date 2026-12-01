using Godot;

/// <summary>
/// Movimiento del jugador. Minar, pelear, interactuar, construir y comer
/// viven en componentes hijos (Player/Components).
/// </summary>
public partial class Player : CharacterBody3D
{
	[ExportCategory("Player")]
	[ExportGroup("Referencias")]
	[Export] public CameraRig CameraRig;
	// Expuestos acá para que la cama, los cofres, etc. reciban solo el Player.
	[Export] public HealthComponent Health;
	[Export] public PlayerEquipment Equipment;
	[Export] public NeedComponent Hunger;
	[Export] public NeedComponent Thirst;
	[Export] public LampComponent Lamp;

	[ExportGroup("Movimiento")]
	[Export] public float Speed = 5.0f;
	[Export] public float RunMultiplier = 1.5f;
	// Alcanza para subir un bloque de 2 m (GDD 2.1.2): v² / (2g) ≈ 2.3 m.
	[Export] public float JumpVelocity = 9.6f;
	[Export] public float Gravity = 20.0f;

	[ExportGroup("Caída")]
	// Desde el punto más alto del salto. Saltar desde un bloque son ~4.3 m: no duele.
	[Export] public float SafeFallHeight = 5.0f;
	[Export] public float FallDamagePerMeter = 10.0f;

	[ExportGroup("Cheats")]
	[Export] public float FlySpeed = 14.0f;
	// Volando no se sale del mapa por arriba ni por abajo. El piso está en y = -1 y el techo
	// empieza en y = 5; el centro de la cápsula queda ~1,35 m sobre los pies (de pie, y = 0,34).
	[Export] public float FlyMinY = 0.34f;
	[Export] public float FlyMaxY = 3.4f;

	// Cheat F1: vuela y atraviesa bloques.
	public bool NoClip { get; set; }

	// Punto más alto desde que dejó el suelo, para medir la caída al aterrizar.
	private float highestAirY;
	private bool wasOnFloor = true;

	// Con hambre o sed en 0 no se puede correr.
	public bool CanRun => !(Hunger?.IsEmpty ?? false) && !(Thirst?.IsEmpty ?? false);

	public override void _Ready()
	{
		if (CameraRig == null)
		{
			GD.PushError($"{Name}: falta asignar CameraRig; el movimiento va a ignorar la cámara.");
		}

		// WorldState es autoload, así que ya cargó el save antes que esta escena.
		if (WorldState.Instance?.LoadedPlayerPosition is Vector3 savedPosition)
		{
			GlobalPosition = savedPosition;
		}
	}

	// F5 guarda la partida.
	public override void _Input(InputEvent @event)
	{
		if (@event.IsActionPressed("save"))
		{
			WorldState.Instance?.Save(GlobalPosition);
			GameEvents.PostMessage("Partida guardada");
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (NoClip)
		{
			Fly((float)delta);
			// Volando no se cuenta caída; al apagar F1 en el aire, se mide desde ahí.
			wasOnFloor = true;
			return;
		}

		Vector3 horizontal = ReadHorizontalVelocity();
		float vertical = ReadVerticalVelocity((float)delta);

		Velocity = new Vector3(horizontal.X, vertical, horizontal.Z);

		MoveAndSlide();
		TrackFall();
	}

	private void TrackFall()
	{
		bool onFloor = IsOnFloor();

		if (!onFloor)
		{
			highestAirY = wasOnFloor ? GlobalPosition.Y : Mathf.Max(highestAirY, GlobalPosition.Y);
		}
		else if (!wasOnFloor)
		{
			Land(highestAirY - GlobalPosition.Y);
		}

		wasOnFloor = onFloor;
	}

	// Público para probarlo sin tener que dejar caer al jugador de verdad.
	public void Land(float fallHeight)
	{
		int damage = FallDamage.For(fallHeight, SafeFallHeight, FallDamagePerMeter);

		if (damage <= 0 || Health == null)
		{
			return;
		}

		Health.TakeDamage(damage);
		GameEvents.PostMessage($"Te caíste desde {fallHeight:0} m (-{damage} vida)");
	}

	private Vector3 ReadHorizontalVelocity()
	{
		// Con un menú abierto no se camina: el GDD pide que revisar la mochila deje al jugador vulnerable.
		if (CameraRig == null || !UiState.PlayerHasControl)
		{
			return Vector3.Zero;
		}

		Vector2 inputDir = Input.GetVector(
			"move_left",
			"move_right",
			"move_up",
			"move_down"
		);

		Vector3 direction = (
			CameraRig.GetRightDirection() * inputDir.X +
			CameraRig.GetForwardDirection() * -inputDir.Y
		).Normalized();

		float currentSpeed = Input.IsActionPressed("run") && CanRun
			? Speed * RunMultiplier
			: Speed;

		return direction * currentSpeed;
	}

	// Vuelo (cheat F1): W/S hacia donde mira la cámara, Espacio sube, Ctrl baja, Shift más rápido.
	private void Fly(float delta)
	{
		Velocity = Vector3.Zero;
		ClampFlightHeight();

		if (CameraRig == null || !UiState.PlayerHasControl)
		{
			return;
		}

		Vector2 inputDir = Input.GetVector("move_left", "move_right", "move_up", "move_down");

		Vector3 direction =
			CameraRig.GetRightDirection() * inputDir.X +
			CameraRig.GetLookDirection() * -inputDir.Y;

		if (Input.IsActionPressed("jump"))
		{
			direction += Vector3.Up;
		}

		if (Input.IsKeyPressed(Key.Ctrl))
		{
			direction += Vector3.Down;
		}

		float speed = Input.IsActionPressed("run") ? FlySpeed * 2.5f : FlySpeed;

		GlobalPosition += direction.LimitLength(1.0f) * speed * delta;
		ClampFlightHeight();
	}

	// Público para probarlo sin simular teclas.
	public void ClampFlightHeight()
	{
		Vector3 position = GlobalPosition;
		position.Y = Mathf.Clamp(position.Y, FlyMinY, FlyMaxY);
		GlobalPosition = position;
	}

	private float ReadVerticalVelocity(float delta)
	{
		if (IsOnFloor())
		{
			if (Input.IsActionJustPressed("jump") && UiState.PlayerHasControl)
			{
				return JumpVelocity;
			}

			return Mathf.Max(0.0f, Velocity.Y);
		}

		return Velocity.Y - Gravity * delta;
	}
}
