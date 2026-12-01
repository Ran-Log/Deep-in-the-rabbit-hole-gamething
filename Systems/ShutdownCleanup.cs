using System;
using Godot;

/// <summary>
/// Autoload que evita un crash al cerrar el juego. Las colecciones de Godot en C#
/// (Godot.Collections.Array) que nadie liberó las libera el recolector de .NET cuando quiere.
/// Si lo hace después de que Godot se apagó, el juego se cae al salir (0xC0000005).
/// Acá se fuerza esa limpieza mientras Godot todavía está vivo.
/// Va PRIMERO en la lista de autoloads: Godot los cierra en orden inverso, así este corre
/// último, después de la escena y de los demás autoloads.
/// </summary>
public partial class ShutdownCleanup : Node
{
	public override void _ExitTree()
	{
		GC.Collect();
		GC.WaitForPendingFinalizers();
	}
}
