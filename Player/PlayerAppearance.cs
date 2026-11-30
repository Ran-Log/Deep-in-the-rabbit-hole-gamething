using System;
using Godot;

/// <summary>
/// Cómo se ve el jugador (colores y cara), elegido en el menú principal.
/// Se guarda en user://appearance.cfg, aparte de la partida: no se pierde con "Nueva partida".
/// </summary>
public static class PlayerAppearance
{
	private const string SavePath = "user://appearance.cfg";
	private const string Section = "appearance";

	public static readonly Color DefaultSkin = new Color(0.8f, 0.55f, 0.42f);
	public static readonly Color DefaultShirt = new Color(0.2f, 0.35f, 0.75f);
	public static readonly Color DefaultPants = new Color(0.25f, 0.2f, 0.15f);
	public const string DefaultFace = "face_default.png";

	public static Color Skin { get; private set; } = DefaultSkin;
	public static Color Shirt { get; private set; } = DefaultShirt;
	public static Color Pants { get; private set; } = DefaultPants;
	// Nombre del PNG en FaceLibrary.Folder.
	public static string Face { get; private set; } = DefaultFace;

	// Lo escuchan los PlayerModel para actualizarse (ej. la vista previa del menú).
	public static event Action Changed;

	static PlayerAppearance()
	{
		Load();
	}

	public static void SetSkin(Color color)
	{
		Skin = color;
		Changed?.Invoke();
	}

	public static void SetShirt(Color color)
	{
		Shirt = color;
		Changed?.Invoke();
	}

	public static void SetPants(Color color)
	{
		Pants = color;
		Changed?.Invoke();
	}

	public static void SetFace(string face)
	{
		Face = face;
		Changed?.Invoke();
	}

	public static void Save()
	{
		var config = new ConfigFile();
		config.SetValue(Section, "skin", Skin);
		config.SetValue(Section, "shirt", Shirt);
		config.SetValue(Section, "pants", Pants);
		config.SetValue(Section, "face", Face);

		Error error = config.Save(SavePath);

		if (error != Error.Ok)
		{
			GD.PushWarning($"PlayerAppearance: no se pudo guardar ({error}).");
		}
	}

	private static void Load()
	{
		var config = new ConfigFile();

		if (config.Load(SavePath) != Error.Ok)
		{
			return;
		}

		Skin = config.GetValue(Section, "skin", DefaultSkin).AsColor();
		Shirt = config.GetValue(Section, "shirt", DefaultShirt).AsColor();
		Pants = config.GetValue(Section, "pants", DefaultPants).AsColor();
		Face = config.GetValue(Section, "face", DefaultFace).AsString();
	}
}
