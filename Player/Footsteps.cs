/// <summary>
/// Cuántos pasos se dan al recorrer una distancia (spec 203): un paso cada <c>stepLength</c> metros.
/// Lógica pura. Como cuenta metros y no segundos, correr da más pasos por segundo sin otra regla.
/// </summary>
public static class Footsteps
{
	/// <summary>
	/// Suma <paramref name="distance"/> a lo que venía acumulado y devuelve cuántos pasos se
	/// completaron. <paramref name="carried"/> queda con lo que sobra para el próximo paso.
	/// </summary>
	public static int Advance(ref float carried, float distance, float stepLength)
	{
		if (stepLength <= 0.0f || distance <= 0.0f)
		{
			return 0;
		}

		carried += distance;
		int steps = (int)(carried / stepLength);
		carried -= steps * stepLength;

		return steps;
	}
}
