using Godot;

/// <summary>
/// Una barra del HUD con nombre y valor (vida, hambre, sed, campamento; spec 205). Se pone del
/// color de alerta cuando queda poco y destella un instante cuando baja, para que se note el daño.
/// </summary>
public partial class StatBar : HBoxContainer
{
	[ExportCategory("StatBar")]
	[ExportGroup("Nodos de UI")]
	[Export] public Label NameLabel;
	[Export] public ProgressBar Bar;
	[Export] public Label ValueLabel;

	[ExportGroup("Aspecto")]
	[Export] public string Title = "Vida";
	[Export] public Color FillColor = new Color(0.8f, 0.25f, 0.22f);
	[Export] public Color LowColor = new Color(1.0f, 0.35f, 0.3f);
	// Bajo esta fracción (0 a 1) la barra y el número se ponen del color de alerta.
	[Export(PropertyHint.Range, "0,1,0.05")] public float LowFraction = 0.25f;
	[Export] public float FlashSeconds = 0.25f;

	private StyleBoxFlat fill;
	private int shown = -1;
	private Tween flashTween;

	public bool IsLow { get; private set; }

	public override void _Ready()
	{
		if (NameLabel == null || Bar == null || ValueLabel == null)
		{
			GD.PushError($"{Name}: faltan nodos por asignar.");
			return;
		}

		NameLabel.Text = Title;

		// Cada barra tiene su propio relleno (el del Theme es el mismo objeto para todas).
		fill = (StyleBoxFlat)Bar.GetThemeStylebox("fill").Duplicate();
		Bar.AddThemeStyleboxOverride("fill", fill);
		ApplyColor();
	}

	public void SetValue(int current, int max)
	{
		if (Bar == null)
		{
			return;
		}

		Bar.MaxValue = Mathf.Max(1, max);
		Bar.Value = current;
		ValueLabel.Text = $"{current}/{max}";

		IsLow = current <= max * LowFraction;
		ApplyColor();

		if (shown >= 0 && current < shown)
		{
			Flash();
		}

		shown = current;
	}

	private void ApplyColor()
	{
		if (fill == null)
		{
			return;
		}

		fill.BgColor = IsLow ? LowColor : FillColor;
		ValueLabel.Modulate = IsLow ? LowColor : Colors.White;
	}

	private void Flash()
	{
		flashTween?.Kill();
		Bar.Modulate = new Color(1.8f, 1.8f, 1.8f);
		flashTween = CreateTween();
		flashTween.TweenProperty(Bar, "modulate", Colors.White, FlashSeconds);
	}
}
