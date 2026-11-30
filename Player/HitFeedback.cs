using Godot;

/// <summary>
/// Lo que siente el jugador cuando un enemigo lo golpea: un tinte rojo en la pantalla que se
/// desvanece y un temblor corto de cámara. Escucha GameEvents.PlayerHit (lo emite Enemy).
/// El temblor usa HOffset/VOffset de la cámara, así no pelea con CameraRig, que mueve Position.
/// </summary>
public partial class HitFeedback : CanvasLayer
{
	[ExportCategory("HitFeedback")]
	[ExportGroup("Referencias")]
	[Export] public Camera3D Camera;
	[Export] public ColorRect Tint;

	[ExportGroup("Tinte")]
	[Export(PropertyHint.Range, "0,1,0.05")] public float TintAlpha = 0.35f;
	[Export] public float TintDuration = 0.35f;

	[ExportGroup("Temblor")]
	// Metros que se corre la cámara como máximo.
	[Export] public float ShakeStrength = 0.08f;
	[Export] public float ShakeDuration = 0.25f;

	private float shakeLeft;
	private Tween tintTween;

	public override void _Ready()
	{
		if (GameEvents.Instance != null)
		{
			GameEvents.Instance.PlayerHit += OnPlayerHit;
		}
	}

	public override void _ExitTree()
	{
		if (GameEvents.Instance != null)
		{
			GameEvents.Instance.PlayerHit -= OnPlayerHit;
		}
	}

	public override void _Process(double delta)
	{
		if (Camera == null || shakeLeft <= 0.0f)
		{
			return;
		}

		shakeLeft = Mathf.Max(0.0f, shakeLeft - (float)delta);

		// Se va calmando hasta quedar en cero.
		float strength = ShakeStrength * (shakeLeft / ShakeDuration);
		Camera.HOffset = (float)GD.RandRange(-1.0, 1.0) * strength;
		Camera.VOffset = (float)GD.RandRange(-1.0, 1.0) * strength;
	}

	// Público para probarlo sin un enemigo.
	public void Play()
	{
		shakeLeft = ShakeDuration;

		if (Tint == null)
		{
			return;
		}

		tintTween?.Kill();
		Tint.Color = Tint.Color with { A = TintAlpha };

		tintTween = CreateTween();
		tintTween.TweenProperty(Tint, "color:a", 0.0f, TintDuration);
	}

	private void OnPlayerHit(int damage)
	{
		Play();
	}
}
