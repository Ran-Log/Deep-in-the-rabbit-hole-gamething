using System.Collections.Generic;
using Godot;

/// <summary>
/// Las caras dibujadas para los modelos: todos los PNG de la carpeta Folder, ordenados por nombre.
/// Para agregar una cara basta con dejar el PNG ahí (cuadrado, fondo transparente).
/// </summary>
public static class FaceLibrary
{
	public const string Folder = "res://Assets/PlayerModel/Faces";

	private static string[] names;
	private static readonly Dictionary<string, Texture2D> loaded = new();
	private static int nextFace;

	public static string[] Names => names ??= FindFaces();

	public static int Count => Names.Length;

	public static string NameAt(int index)
	{
		return Count == 0 ? "" : Names[Wrap(index)];
	}

	// -1 si no está (ej. se borró el PNG que el jugador tenía elegido).
	public static int IndexOf(string name)
	{
		return System.Array.IndexOf(Names, name);
	}

	public static Texture2D Get(string name)
	{
		return Get(Mathf.Max(0, IndexOf(name)));
	}

	public static Texture2D Get(int index)
	{
		if (Count == 0)
		{
			return null;
		}

		string name = NameAt(index);

		if (!loaded.TryGetValue(name, out Texture2D texture))
		{
			texture = GD.Load<Texture2D>($"{Folder}/{name}");
			loaded[name] = texture;
		}

		return texture;
	}

	// Cada enemigo nuevo con cara (zombies, hormigas, conejos) toma la siguiente, así van rotando.
	public static int TakeNextFace()
	{
		return nextFace++;
	}

	// "face_happy.png" -> "Happy"
	public static string DisplayName(string name)
	{
		return name.GetBaseName().TrimPrefix("face_").Capitalize();
	}

	private static int Wrap(int index)
	{
		return ((index % Count) + Count) % Count;
	}

	private static string[] FindFaces()
	{
		var found = new SortedSet<string>();
		using DirAccess dir = DirAccess.Open(Folder);

		if (dir == null)
		{
			GD.PushWarning($"FaceLibrary: no se encontró la carpeta {Folder}.");
			return System.Array.Empty<string>();
		}

		foreach (string file in dir.GetFiles())
		{
			// En el juego exportado los PNG aparecen como "cara.png.import".
			string name = file.TrimSuffix(".import").TrimSuffix(".remap");

			if (name.GetExtension().ToLower() == "png")
			{
				found.Add(name);
			}
		}

		return new List<string>(found).ToArray();
	}
}
