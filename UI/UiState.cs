using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Pantallas abiertas (mochila, estación, diario, pausa, game over). El jugador solo tiene el
/// control si no hay ninguna: así, cerrar una no le devuelve el control si queda otra abierta.
/// Avisa cuando una pantalla se abre o se cierra (el AudioManager le pone sonido).
/// </summary>
public static class UiState
{
	private static readonly HashSet<Node> openScreens = new();

	// Solo si de verdad cambió (abrir algo ya abierto no avisa dos veces).
	public static event Action<Node> ScreenOpened;
	public static event Action<Node> ScreenClosed;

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
		bool opened = openScreens.Add(screen);
		Input.MouseMode = Input.MouseModeEnum.Visible;

		if (opened)
		{
			ScreenOpened?.Invoke(screen);
		}
	}

	public static void Close(Node screen)
	{
		bool closed = openScreens.Remove(screen);

		if (PlayerHasControl)
		{
			Input.MouseMode = Input.MouseModeEnum.Captured;
		}

		if (closed)
		{
			ScreenClosed?.Invoke(screen);
		}
	}
}
