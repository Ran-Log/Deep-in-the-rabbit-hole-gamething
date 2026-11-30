using Godot;

/// <summary>
/// Modelo animado de un enemigo que no es humanoide (hormiga, conejo, topo, araña).
/// Toca Idle / Walk / Attack según cómo se mueve el Enemy padre, destella en rojo al recibir
/// un golpe y pinta una cara en la superficie "Face" del modelo: una fija (FaceTexture) o la
/// siguiente de FaceLibrary, igual que los zombies.
/// El que gira es el Enemy (LookAt), así que este modelo no gira solo.
/// </summary>
public partial class CreatureModel : Node3D
{
	[ExportCategory("CreatureModel")]
	[ExportGroup("Cara")]
	[Export] public Shader FaceShader;
	// Si está activo, ignora FaceTexture y toma una cara de FaceLibrary.Folder.
	[Export] public bool UseFaceLibrary = false;
	[Export] public Texture2D FaceTexture;
	// Cuánto brilla la cara en la oscuridad (los ojos rojos de la araña y el topo).
	[Export] public float FaceGlow = 0.0f;

	[ExportGroup("Animación")]
	// Bajo esta velocidad se queda quieto.
	[Export] public float WalkThreshold = 0.2f;
	[Export] public float BlendTime = 0.12f;

	private static readonly Color FlashColor = new Color(1.0f, 0.2f, 0.2f);

	private Enemy enemy;
	private AnimationPlayer animations;
	private StandardMaterial3D flashMaterial;

	public override void _Ready()
	{
		enemy = GetParent() as Enemy;
		animations = FindChild("AnimationPlayer", true, false) as AnimationPlayer;

		if (enemy != null)
		{
			enemy.Attacked += OnAttacked;
			enemy.Hurt += OnHurt;
		}

		SetupMaterials();

		if (animations != null)
		{
			foreach (string name in new[] { "Idle", "Walk" })
			{
				if (animations.HasAnimation(name))
				{
					animations.GetAnimation(name).LoopMode = Animation.LoopModeEnum.Linear;
				}
			}

			animations.Play("Idle");
		}
	}

	public override void _ExitTree()
	{
		if (enemy != null)
		{
			enemy.Attacked -= OnAttacked;
			enemy.Hurt -= OnHurt;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (animations == null || enemy == null)
		{
			return;
		}

		// El golpe se deja terminar antes de volver a caminar.
		if (animations.CurrentAnimation == "Attack")
		{
			return;
		}

		Vector3 velocity = enemy.Velocity;
		float speed = new Vector2(velocity.X, velocity.Z).Length();
		string next = speed > WalkThreshold ? "Walk" : "Idle";

		if (animations.CurrentAnimation != next)
		{
			animations.Play(next, BlendTime);
		}
	}

	private void OnAttacked()
	{
		if (animations != null && animations.HasAnimation("Attack"))
		{
			animations.Play("Attack", 0.08);
		}
	}

	// Un material encima de todo el modelo (MaterialOverlay) que se pone rojo y se desvanece.
	private void OnHurt()
	{
		flashMaterial.AlbedoColor = FlashColor with { A = 0.6f };

		Tween tween = CreateTween();
		tween.TweenProperty(flashMaterial, "albedo_color", FlashColor with { A = 0.0f }, 0.2f);
	}

	private void SetupMaterials()
	{
		flashMaterial = new StandardMaterial3D
		{
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			AlbedoColor = FlashColor with { A = 0.0f },
		};

		Texture2D face = UseFaceLibrary ? FaceLibrary.Get(FaceLibrary.TakeNextFace()) : FaceTexture;

		foreach (Node node in FindChildren("*", "MeshInstance3D", true, false))
		{
			var mesh = (MeshInstance3D)node;
			mesh.MaterialOverlay = flashMaterial;

			for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
			{
				Material original = mesh.Mesh.SurfaceGetMaterial(i);

				if (original?.ResourceName != "Face")
				{
					continue;
				}

				// La piel bajo el dibujo es el color que traía la cara desde Blender.
				Color skin = original is BaseMaterial3D baseMaterial ? baseMaterial.AlbedoColor : Colors.White;

				var faceMaterial = new ShaderMaterial { Shader = FaceShader };
				faceMaterial.SetShaderParameter("skin_color", skin);
				faceMaterial.SetShaderParameter("face_texture", face);
				faceMaterial.SetShaderParameter("face_glow", FaceGlow);
				mesh.SetSurfaceOverrideMaterial(i, faceMaterial);
			}
		}
	}
}
