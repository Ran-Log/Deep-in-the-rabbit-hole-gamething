using Godot;

/// <summary>
/// Lo que pide la IA en este frame (el "Action Request" de la clase 13): hacia dónde moverse
/// y a quién atacar si queda al alcance. Enemy lo ejecuta con la física.
/// </summary>
public readonly struct EnemyIntent
{
	public static readonly EnemyIntent None = new(null, Vector3.Zero);

	public EnemyIntent(Node3D attackTarget, Vector3 direction)
	{
		AttackTarget = attackTarget;
		Direction = direction;
	}

	// A quién atacar si queda al alcance, o null.
	public Node3D AttackTarget { get; }

	// Horizontal, de largo 0 a 1 (Enemy la multiplica por su Speed).
	public Vector3 Direction { get; }
}
