using Godot;

/// <summary>
/// Raycast desde el centro de la pantalla (donde está el crosshair). Lo usan
/// minar, pelear, interactuar y construir, para apuntar a lo mismo que ve el jugador.
/// </summary>
public static class CrosshairRay
{
	// Se reutiliza en cada rayo (todo corre en el hilo principal): crear uno nuevo por rayo
	// deja basura que el recolector de .NET libera tarde (ver ShutdownCleanup).
	private static readonly Godot.Collections.Array<Rid> exclude = new();

	public readonly struct Hit
	{
		public readonly GodotObject Collider;
		public readonly Vector3 Position;
		public readonly Vector3 Normal;

		public Hit(GodotObject collider, Vector3 position, Vector3 normal)
		{
			Collider = collider;
			Position = position;
			Normal = normal;
		}
	}

	/// <summary>
	/// Devuelve false si no hay nada dentro de <paramref name="range"/> metros, medidos desde el jugador.
	/// Se suma lo que la cámara está detrás de él: así el alcance es el mismo en primera o tercera
	/// persona y con cualquier zoom.
	/// </summary>
	public static bool Cast(Camera3D camera, float range, uint collisionMask, CollisionObject3D excluded, out Hit hit)
	{
		hit = default;

		if (camera == null || !camera.IsInsideTree())
		{
			return false;
		}

		Vector2 screenCenter = camera.GetViewport().GetVisibleRect().Size * 0.5f;

		// La cámara es hija del CameraRig (centrado en el jugador): su Position es cuánto se alejó.
		float cameraBehind = camera.Position.Length();

		Vector3 from = camera.ProjectRayOrigin(screenCenter);
		Vector3 to = from + camera.ProjectRayNormal(screenCenter) * (range + cameraBehind);

		// "using": la consulta y el resultado se liberan al salir, sin esperar al recolector.
		using var query = PhysicsRayQueryParameters3D.Create(from, to);
		query.CollisionMask = collisionMask;

		if (excluded != null)
		{
			exclude.Clear();
			exclude.Add(excluded.GetRid());
			query.Exclude = exclude;
		}

		using Godot.Collections.Dictionary result = camera.GetWorld3D().DirectSpaceState.IntersectRay(query);

		if (result.Count == 0)
		{
			return false;
		}

		hit = new Hit(
			result["collider"].As<GodotObject>(),
			result["position"].AsVector3(),
			result["normal"].AsVector3()
		);

		return true;
	}
}
