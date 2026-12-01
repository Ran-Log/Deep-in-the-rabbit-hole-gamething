using Godot;

/// <summary>
/// Hormiga gigante (GDD): sale de un nido, deambula cerca de él y persigue al jugador si se acerca.
/// Árbol:  ¿jugador cerca? → sí: Chase (A*)
///                         → no: ¿distancia al nido entre 0 y LeashRadius? → sí: Wander / no: ReturnHome (A*)
/// </summary>
public partial class AntBehavior : EnemyBehavior
{
	public const string ReturnHome = "ReturnHome";

	[ExportCategory("AntBehavior")]
	[ExportGroup("Detección")]
	[Export] public float AggroRange = 8.0f;

	[ExportGroup("Nido")]
	// Si se aleja más que esto del nido, vuelve.
	[Export] public float LeashRadius = 7.0f;
	[Export] public float WanderTurnSpeed = 2.0f;
	[Export(PropertyHint.Range, "0,1,0.05")] public float WanderSpeedFactor = 0.5f;

	private readonly RandomNumberGenerator rng = new();
	private Vector3 wanderDirection;
	private bool hasHome;
	private Vector3 home;

	// Lo pone el nido al crearla.
	public Vector3 Home
	{
		get => home;
		set
		{
			home = value;
			hasHome = true;
		}
	}

	public override void _Ready()
	{
		rng.Randomize();
	}

	protected override void UpdateKnowledge(Enemy enemy, float delta)
	{
		// Sin nido (ej. apareció suelta): su casa es donde nació.
		if (!hasHome)
		{
			Home = enemy.GlobalPosition;
		}
	}

	protected override DecisionTreeNode<Enemy> BuildTree()
	{
		var chase = new ActionNode<Enemy>(Chase);
		var wander = new ActionNode<Enemy>(Wander);
		var returnHome = new ActionNode<Enemy>(ReturnHome);

		// DoubleDecision de la clase: ¿el valor está dentro del rango?
		var nearHome = new DoubleDecision<Enemy>(enemy => enemy.GlobalPosition.DistanceTo(home), 0.0, LeashRadius)
		{
			YesNode = wander,
			NoNode = returnHome,
		};

		return new ObjectDecision<Enemy>(enemy => IsWithin(enemy, enemy.Player, AggroRange)) { YesNode = chase, NoNode = nearHome };
	}

	protected override EnemyIntent Act(string action, Enemy enemy, float delta)
	{
		switch (action)
		{
			case Chase:
				return new EnemyIntent(enemy.Player, Navigate(enemy, enemy.Player.GlobalPosition, enemy.AttackRange * 0.8f, delta));

			case ReturnHome:
				return new EnemyIntent(null, Navigate(enemy, home, 0.0f, delta));

			default:
				wanderDirection = Steering.Wander(wanderDirection, WanderTurnSpeed * delta, rng);
				return new EnemyIntent(null, wanderDirection * WanderSpeedFactor);
		}
	}
}
