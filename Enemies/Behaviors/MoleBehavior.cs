using Godot;

/// <summary>
/// Topo (GDD): cava túneles hacia el jugador.
/// Árbol:  ¿huele al jugador? → sí: Dig / no: Idle
/// No usa A*: rompe cualquier bloque rápido (BlockDamage alto en Mole.tscn), así que para él
/// todo el grafo sería pasable y el mejor camino es la línea recta (Seek).
/// </summary>
public partial class MoleBehavior : EnemyBehavior
{
	public const string Dig = "Dig";

	[ExportCategory("MoleBehavior")]
	[ExportGroup("Detección")]
	// Lo "huele" desde lejos, a través de las paredes.
	[Export] public float DetectRange = 40.0f;

	protected override DecisionTreeNode<Enemy> BuildTree()
	{
		var dig = new ActionNode<Enemy>(Dig);
		var idle = new ActionNode<Enemy>(Idle);

		return new ObjectDecision<Enemy>(enemy => IsWithin(enemy, enemy.Player, DetectRange)) { YesNode = dig, NoNode = idle };
	}

	protected override EnemyIntent Act(string action, Enemy enemy, float delta)
	{
		if (action != Dig)
		{
			return EnemyIntent.None;
		}

		return new EnemyIntent(enemy.Player, Steering.Seek(enemy.GlobalPosition, enemy.Player.GlobalPosition, enemy.AttackRange * 0.8f));
	}
}
