using Godot;

/// <summary>
/// Zombie (GDD): persigue al jugador si está cerca; si no, va al campamento "aunque él no esté ahí".
/// Árbol:  ¿jugador cerca? → sí: Chase
///                         → no: ¿hay campamento? → sí: AttackCamp / no: Idle
/// Navega con A*: como rompe bloques, rodea las paredes si es corto y las rompe si no.
/// </summary>
public partial class ZombieBehavior : EnemyBehavior
{
	public const string AttackCamp = "AttackCamp";

	[ExportCategory("ZombieBehavior")]
	[ExportGroup("Detección")]
	[Export] public float AggroRange = 9.0f;

	protected override DecisionTreeNode<Enemy> BuildTree()
	{
		var chase = new ActionNode<Enemy>(Chase);
		var attackCamp = new ActionNode<Enemy>(AttackCamp);
		var idle = new ActionNode<Enemy>(Idle);

		var campExists = new ObjectDecision<Enemy>(enemy => enemy.CampCore != null) { YesNode = attackCamp, NoNode = idle };

		return new ObjectDecision<Enemy>(enemy => IsWithin(enemy, enemy.Player, AggroRange)) { YesNode = chase, NoNode = campExists };
	}

	protected override EnemyIntent Act(string action, Enemy enemy, float delta)
	{
		switch (action)
		{
			case Chase:
				return new EnemyIntent(enemy.Player, Navigate(enemy, enemy.Player.GlobalPosition, enemy.AttackRange * 0.8f, delta));

			case AttackCamp:
				return new EnemyIntent(enemy.CampCore, Navigate(enemy, enemy.CampCore.GlobalPosition, enemy.CampAttackRange * 0.8f, delta));

			default:
				return EnemyIntent.None;
		}
	}
}
