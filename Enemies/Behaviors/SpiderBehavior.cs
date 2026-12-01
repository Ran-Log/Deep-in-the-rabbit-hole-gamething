using Godot;

/// <summary>
/// Araña (GDD): deambula hasta ver al jugador cerca, y entonces lo persigue.
/// Árbol:  ¿jugador cerca? → sí: Chase (A*) / no: Wander
/// </summary>
public partial class SpiderBehavior : EnemyBehavior
{
	[ExportCategory("SpiderBehavior")]
	[ExportGroup("Detección")]
	[Export] public float AggroRange = 12.0f;

	[ExportGroup("Deambular")]
	// Cuánto puede girar por segundo al deambular (radianes).
	[Export] public float WanderTurnSpeed = 2.5f;
	// Deambulando va más lento que persiguiendo (0 a 1).
	[Export(PropertyHint.Range, "0,1,0.05")] public float WanderSpeedFactor = 0.4f;

	private readonly RandomNumberGenerator rng = new();
	private Vector3 wanderDirection;

	public override void _Ready()
	{
		rng.Randomize();
	}

	protected override DecisionTreeNode<Enemy> BuildTree()
	{
		var chase = new ActionNode<Enemy>(Chase);
		var wander = new ActionNode<Enemy>(Wander);

		return new ObjectDecision<Enemy>(enemy => IsWithin(enemy, enemy.Player, AggroRange)) { YesNode = chase, NoNode = wander };
	}

	protected override EnemyIntent Act(string action, Enemy enemy, float delta)
	{
		if (action == Chase)
		{
			return new EnemyIntent(enemy.Player, Navigate(enemy, enemy.Player.GlobalPosition, enemy.AttackRange * 0.8f, delta));
		}

		wanderDirection = Steering.Wander(wanderDirection, WanderTurnSpeed * delta, rng);
		return new EnemyIntent(null, wanderDirection * WanderSpeedFactor);
	}
}
