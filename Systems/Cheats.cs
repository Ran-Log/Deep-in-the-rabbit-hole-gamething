/// <summary>
/// Qué cheats están activos (Demo Final). Es estático para que sigan activos al bajar de nivel,
/// que recarga la escena y crea un jugador nuevo. Los activa DebugTools con las teclas F1 a F9.
/// </summary>
public static class Cheats
{
	// F6: el jugador no recibe daño (ni de enemigos, ni de caídas, ni por hambre o sed).
	public static bool GodMode { get; set; }

	// F7: la salida se ve a través de las paredes y aparece en la brújula y el mapa.
	public static bool RevealExit { get; set; }
}
