using System.Collections.Generic;
using Godot;

/// <summary>
/// Pantallas abiertas (mochila, estación, diario, pausa, game over). El jugador solo tiene el
/// control si no hay ninguna: así, cerrar una no le devuelve el control si queda otra abierta.
/// </summary>
public static class UiState
{
	private static readonly HashSet<Node> openScreens = new();

	public static bool PlayerHasControl => OpenCount == 0;

	public static int OpenCount
	{
		get
		{
			// Al cambiar de escena las pantallas se liberan sin cerrarse.
			openScreens.RemoveWhere(screen => !GodotObject.IsInstanceValid(screen) || !screen.IsInsideTree());
			return openScreens.Count;
		}
	}

	public static void Open(Node screen)
	{
		openScreens.Add(screen);
		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	public static void Close(Node screen)
	{
		openScreens.Remove(screen);

		if (PlayerHasControl)
		{
			Input.MouseMode = Input.MouseModeEnum.Captured;
		}
	}
}
