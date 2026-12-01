using Godot;

/// <summary>
/// Una casilla de la hotbar: número, ícono y cantidad. La seleccionada tiene el borde resaltado;
/// la que no se puede usar (se acabó la comida, la espada sin forjar) sale en gris.
/// </summary>
public partial class HotbarSlot : PanelContainer
{
	[ExportCategory("HotbarSlot")]
	[ExportGroup("Nodos de UI")]
	[Export] public TextureRect Icon;
	[Export] public Label NumberLabel;
	[Export] public Label CountLabel;

	[ExportGroup("Estilo")]
	[Export] public StyleBox NormalStyle;
	[Export] public StyleBox SelectedStyle;
	[Export] public Color UnusableTint = new Color(1.0f, 1.0f, 1.0f, 0.3f);

	public bool IsSelected { get; private set; }

	public override void _Ready()
	{
		if (Icon == null || NumberLabel == null || CountLabel == null || NormalStyle == null || SelectedStyle == null)
		{
			GD.PushError($"{Name}: faltan nodos o estilos por asignar.");
		}
	}

	/// <param name="countText">"" para el equipo y las casillas vacías.</param>
	public void Display(int number, Texture2D icon, string countText, bool usable, bool selected)
	{
		IsSelected = selected;
		NumberLabel.Text = number.ToString();
		Icon.Texture = icon;
		Icon.Modulate = usable ? Colors.White : UnusableTint;
		CountLabel.Text = countText;
		AddThemeStyleboxOverride("panel", selected ? SelectedStyle : NormalStyle);
	}
}
