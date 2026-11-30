using System;
using Godot;

/// <summary>
/// Pantalla "Personaje" del menú principal: colores de piel, polera y pantalón, y la cara
/// (los PNG de FaceLibrary.Folder). Los cambios se ven en vivo en la vista previa 3D y se
/// guardan al apretar Listo (o Esc).
/// </summary>
public partial class CharacterCustomizer : Control
{
	[ExportCategory("CharacterCustomizer")]
	[ExportGroup("Nodos de UI")]
	[Export] public ColorPickerButton SkinPicker;
	[Export] public ColorPickerButton ShirtPicker;
	[Export] public ColorPickerButton PantsPicker;
	[Export] public Button PreviousFaceButton;
	[Export] public Button NextFaceButton;
	[Export] public Label FaceLabel;
	[Export] public Button RandomButton;
	[Export] public Button DoneButton;
	[Export] public Node3D PreviewPivot;

	[ExportGroup("Vista previa")]
	// Radianes por segundo.
	[Export] public float SpinSpeed = 0.6f;

	public event Action Closed;

	private static readonly Color[] SkinTones =
	{
		new Color(0.96f, 0.8f, 0.69f),
		new Color(0.8f, 0.55f, 0.42f),
		new Color(0.62f, 0.42f, 0.3f),
		new Color(0.42f, 0.28f, 0.2f),
		new Color(0.28f, 0.18f, 0.13f),
	};

	private bool ready;

	public override void _Ready()
	{
		if (
			SkinPicker == null || ShirtPicker == null || PantsPicker == null ||
			PreviousFaceButton == null || NextFaceButton == null || FaceLabel == null ||
			RandomButton == null || DoneButton == null
		)
		{
			GD.PushError($"{Name}: faltan nodos por asignar.");
			return;
		}

		SkinPicker.ColorChanged += PlayerAppearance.SetSkin;
		ShirtPicker.ColorChanged += PlayerAppearance.SetShirt;
		PantsPicker.ColorChanged += PlayerAppearance.SetPants;
		PreviousFaceButton.Pressed += OnPreviousFacePressed;
		NextFaceButton.Pressed += OnNextFacePressed;
		RandomButton.Pressed += OnRandomPressed;
		DoneButton.Pressed += OnDonePressed;

		ready = true;
		RefreshControls();
	}

	public override void _ExitTree()
	{
		if (!ready)
		{
			return;
		}

		SkinPicker.ColorChanged -= PlayerAppearance.SetSkin;
		ShirtPicker.ColorChanged -= PlayerAppearance.SetShirt;
		PantsPicker.ColorChanged -= PlayerAppearance.SetPants;
		PreviousFaceButton.Pressed -= OnPreviousFacePressed;
		NextFaceButton.Pressed -= OnNextFacePressed;
		RandomButton.Pressed -= OnRandomPressed;
		DoneButton.Pressed -= OnDonePressed;
	}

	public override void _Process(double delta)
	{
		if (Visible && PreviewPivot != null)
		{
			PreviewPivot.RotateY(SpinSpeed * (float)delta);
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (Visible && @event.IsActionPressed("ui_cancel"))
		{
			GetViewport().SetInputAsHandled();
			OnDonePressed();
		}
	}

	public void Open()
	{
		RefreshControls();
		Show();
		DoneButton?.GrabFocus();
	}

	private void OnPreviousFacePressed() => ChangeFace(-1);

	private void OnNextFacePressed() => ChangeFace(1);

	private void ChangeFace(int step)
	{
		int current = FaceLibrary.IndexOf(PlayerAppearance.Face);
		int next = current < 0 ? 0 : current + step;

		PlayerAppearance.SetFace(FaceLibrary.NameAt(next));
		RefreshFaceLabel();
	}

	private void OnRandomPressed()
	{
		PlayerAppearance.SetSkin(SkinTones[(int)(GD.Randi() % (uint)SkinTones.Length)]);
		PlayerAppearance.SetShirt(Color.FromHsv(GD.Randf(), 0.55f, 0.75f));
		PlayerAppearance.SetPants(Color.FromHsv(GD.Randf(), 0.35f, 0.4f));

		if (FaceLibrary.Count > 0)
		{
			PlayerAppearance.SetFace(FaceLibrary.NameAt((int)(GD.Randi() % (uint)FaceLibrary.Count)));
		}

		RefreshControls();
	}

	private void OnDonePressed()
	{
		PlayerAppearance.Save();
		Hide();
		Closed?.Invoke();
	}

	private void RefreshControls()
	{
		if (!ready)
		{
			return;
		}

		SkinPicker.Color = PlayerAppearance.Skin;
		ShirtPicker.Color = PlayerAppearance.Shirt;
		PantsPicker.Color = PlayerAppearance.Pants;
		RefreshFaceLabel();
	}

	private void RefreshFaceLabel()
	{
		int count = FaceLibrary.Count;

		if (count == 0)
		{
			FaceLabel.Text = "(sin caras)";
			return;
		}

		int index = Mathf.Max(0, FaceLibrary.IndexOf(PlayerAppearance.Face));
		FaceLabel.Text = $"{FaceLibrary.DisplayName(FaceLibrary.NameAt(index))}  {index + 1}/{count}";
	}
}
