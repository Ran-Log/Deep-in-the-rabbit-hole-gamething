using Godot;

/// <summary>
/// Cuerpo humanoide hecho en Blender (Assets/PlayerModel/player_model.glb), compartido por el
/// jugador y los zombies. Cada parte es una superficie con su material de Blender (Skin, Shirt,
/// Pants, Face): acá se cambian por materiales propios de esta instancia para poder pintarlos,
/// y la cara es un PNG de FaceLibrary encima de la piel.
/// Las subclases deciden los colores y qué animación toca.
/// </summary>
public partial class CharacterModel : Node3D
{
	[ExportCategory("CharacterModel")]
	[ExportGroup("Apariencia")]
	[Export] public Shader FaceShader;
	// Cuánto brilla el dibujo de la cara en la oscuridad (0 = nada).
	[Export] public float FaceGlow = 0.0f;

	[ExportGroup("Animación")]
	// El modelo gira solo hacia donde se mueve su CharacterBody3D (su frente es +Z).
	[Export] public bool FaceMovement = true;
	[Export] public float TurnSpeed = 12.0f;
	[Export] public float BlendTime = 0.15f;

	[ExportGroup("Render")]
	[Export(PropertyHint.Range, "1,20,1")] public int RenderLayer = 1;

	// Las demás animaciones se repiten en loop.
	private static readonly string[] OneShotAnimations = { "Jump", "ZombieAttack", "Swing" };

	private static readonly Color FlashColor = new Color(1.0f, 0.25f, 0.25f);

	public Color SkinColor { get; private set; } = Colors.White;
	public Color ShirtColor { get; private set; } = Colors.White;
	public Color PantsColor { get; private set; } = Colors.White;
	public Texture2D Face { get; private set; }

	// null si el modelo no está sobre un cuerpo (ej. la vista previa del menú).
	protected CharacterBody3D Body { get; private set; }
	protected AnimationPlayer Animations { get; private set; }

	private StandardMaterial3D skinMaterial;
	private StandardMaterial3D shirtMaterial;
	private StandardMaterial3D pantsMaterial;
	private ShaderMaterial faceMaterial;
	private float flash;

	public override void _Ready()
	{
		Body = GetParent() as CharacterBody3D;
		Animations = FindChild("AnimationPlayer", true, false) as AnimationPlayer;

		SetupMaterials();
		SetupLoops();
		OnModelReady();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (Body == null)
		{
			PlayAnimation(PickAnimation(0.0f, 0.0f, true));
			return;
		}

		Vector3 velocity = Body.Velocity;
		float speed = new Vector2(velocity.X, velocity.Z).Length();

		if (FaceMovement && speed > 0.1f)
		{
			float targetYaw = Mathf.Atan2(velocity.X, velocity.Z);
			float t = 1.0f - Mathf.Exp(-TurnSpeed * (float)delta);
			Rotation = new Vector3(0.0f, Mathf.LerpAngle(Rotation.Y, targetYaw, t), 0.0f);
		}

		PlayAnimation(PickAnimation(speed, velocity.Y, Body.IsOnFloor()));
	}

	public void SetLook(Color skin, Color shirt, Color pants, Texture2D face)
	{
		SkinColor = skin;
		ShirtColor = shirt;
		PantsColor = pants;
		Face = face;
		ApplyLook();
	}

	public void SetFace(Texture2D face)
	{
		Face = face;
		ApplyLook();
	}

	// Destello rojo al recibir un golpe.
	public void FlashHit()
	{
		CreateTween().TweenMethod(Callable.From<float>(SetFlash), 1.0f, 0.0f, 0.2f);
	}

	// Para las subclases: acá ponen sus colores y cara iniciales.
	protected virtual void OnModelReady()
	{
	}

	// Por defecto, las animaciones del jugador.
	protected virtual string PickAnimation(float speed, float verticalSpeed, bool onFloor)
	{
		if (!onFloor)
		{
			return verticalSpeed > 0.0f ? "Jump" : "Fall";
		}

		return speed > 0.1f ? "Walk" : "Idle";
	}

	// Virtual: el jugador la cambia por su AnimationTree (para golpear sin frenar las piernas).
	protected virtual void PlayAnimation(string name)
	{
		if (Animations == null || Animations.CurrentAnimation == name || !Animations.HasAnimation(name))
		{
			return;
		}

		Animations.Play(name, BlendTime);
	}

	protected static Color PickRandom(Color[] options)
	{
		return options.Length == 0 ? Colors.White : options[(int)(GD.Randi() % (uint)options.Length)];
	}

	private void SetFlash(float amount)
	{
		flash = amount;
		ApplyLook();
	}

	private void ApplyLook()
	{
		if (skinMaterial == null)
		{
			return;
		}

		Color skin = SkinColor.Lerp(FlashColor, flash);

		skinMaterial.AlbedoColor = skin;
		shirtMaterial.AlbedoColor = ShirtColor.Lerp(FlashColor, flash);
		pantsMaterial.AlbedoColor = PantsColor.Lerp(FlashColor, flash);

		faceMaterial.SetShaderParameter("skin_color", skin);
		faceMaterial.SetShaderParameter("face_texture", Face);
		faceMaterial.SetShaderParameter("face_glow", FaceGlow);
	}

	private void SetupMaterials()
	{
		skinMaterial = new StandardMaterial3D { Roughness = 0.9f };
		shirtMaterial = new StandardMaterial3D { Roughness = 0.9f };
		pantsMaterial = new StandardMaterial3D { Roughness = 0.9f };
		faceMaterial = new ShaderMaterial { Shader = FaceShader };

		foreach (Node node in FindChildren("*", "MeshInstance3D", true, false))
		{
			var mesh = (MeshInstance3D)node;
			mesh.Layers = 1u << (RenderLayer - 1);

			for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
			{
				string name = mesh.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? "";

				Material material = name switch
				{
					"Skin" => skinMaterial,
					"Shirt" => shirtMaterial,
					"Pants" => pantsMaterial,
					"Face" => faceMaterial,
					_ => null,
				};

				if (material != null)
				{
					mesh.SetSurfaceOverrideMaterial(i, material);
				}
			}
		}

		ApplyLook();
	}

	private void SetupLoops()
	{
		if (Animations == null)
		{
			return;
		}

		foreach (string name in Animations.GetAnimationList())
		{
			bool oneShot = System.Array.IndexOf(OneShotAnimations, name) >= 0;
			Animations.GetAnimation(name).LoopMode = oneShot ? Animation.LoopModeEnum.None : Animation.LoopModeEnum.Linear;
		}
	}
}
