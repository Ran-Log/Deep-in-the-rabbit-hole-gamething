using System.Collections.Generic;
using Godot;

/// <summary>
/// Conejo rabioso (GDD): van en grupo, persiguen al jugador y huyen unos segundos al recibir daño.
/// Si golpean a uno, los cercanos también huyen (pánico de grupo). Como la "Coward Rat" de Axy.
/// Árbol:  ¿asustado? → sí: Flee
///                    → no: ¿jugador cerca? → sí: Chase (A* + Separation) / no: Idle (+ Separation)
/// </summary>
public partial class RabbitBehavior : EnemyBehavior
{
	public const string Group = "rabbits";

	[ExportCategory("RabbitBehavior")]
	[ExportGroup("Detección")]
	[Export] public float AggroRange = 14.0f;

	[ExportGroup("Huida")]
	[Export] public float FleeSeconds = 2.5f;
	// Si golpean a un conejo, los que estén a esta distancia también huyen. 0 = solo el golpeado.
	[Export] public float PanicRadius = 6.0f;

	[ExportGroup("Grupo")]
	// Distancia a la que empieza a alejarse de los otros conejos.
	[Export] public float SeparationRadius = 1.6f;
	[Export] public float SeparationWeight = 1.2f;

	private float fleeLeft;

	public bool IsFleeing => fleeLeft > 0.0f;

	public override void _Ready()
	{
		GetParent().AddToGroup(Group);
	}

	protected override void UpdateKnowledge(Enemy enemy, float delta)
	{
		fleeLeft = Mathf.Max(0.0f, fleeLeft - delta);
	}

	protected override DecisionTreeNode<Enemy> BuildTree()
	{
		var flee = new ActionNode<Enemy>(Flee);
		var chase = new ActionNode<Enemy>(Chase);
		var idle = new ActionNode<Enemy>(Idle);

		var playerNear = new ObjectDecision<Enemy>(enemy => IsWithin(enemy, enemy.Player, AggroRange)) { YesNode = chase, NoNode = idle };

		return new ObjectDecision<Enemy>(_ => IsFleeing) { YesNode = flee, NoNode = playerNear };
	}

	protected override EnemyIntent Act(string action, Enemy enemy, float delta)
	{
		if (action == Flee)
		{
			// Huyendo no ataca.
			Vector3 away = enemy.Player != null ? Steering.Flee(enemy.GlobalPosition, enemy.Player.GlobalPosition) : Vector3.Zero;
			return new EnemyIntent(null, away);
		}

		Vector3 seek = action == Chase
			? Navigate(enemy, enemy.Player.GlobalPosition, enemy.AttackRange * 0.8f, delta)
			: Vector3.Zero;

		Vector3 separation = Steering.Separation(enemy.GlobalPosition, OtherRabbits(enemy), SeparationRadius);

		// Combinar comportamientos con pesos (clase 12).
		Vector3 direction = (seek + separation * SeparationWeight).LimitLength(1.0f);

		return new EnemyIntent(action == Chase ? enemy.Player : null, direction);
	}

	public override void OnHit(Enemy enemy, Vector3 fromPosition)
	{
		Scare();

		// Pánico de grupo: avisa a los conejos cercanos.
		foreach (Node node in GetTree().GetNodesInGroup(Group))
		{
			if (node != enemy
				&& node is Enemy other
				&& other.Behavior is RabbitBehavior otherRabbit
				&& other.GlobalPosition.DistanceTo(enemy.GlobalPosition) < PanicRadius)
			{
				otherRabbit.Scare();
			}
		}
	}

	public void Scare()
	{
		fleeLeft = FleeSeconds;
	}

	private IEnumerable<Vector3> OtherRabbits(Enemy self)
	{
		foreach (Node node in GetTree().GetNodesInGroup(Group))
		{
			if (node != self && node is Node3D other)
			{
				yield return other.GlobalPosition;
			}
		}
	}
}
