using Godot;

/// <summary>
/// El componente de IA de un enemigo, con las capas de la clase 12:
/// 1. Decision Making: un árbol de decisión (clase 13) elige la acción.
/// 2. Path Finding: A* sobre la grilla (PathFollower) cuando hay que navegar.
/// 3. Velocity Computation: Seek, Flee, Wander... (Steering).
/// El movimiento con física lo hace Enemy. Cada tipo de enemigo arma su árbol y sus acciones.
/// </summary>
public abstract partial class EnemyBehavior : Node
{
	// Nombres de las hojas del árbol que comparten varios enemigos.
	public const string Idle = "Idle";
	public const string Chase = "Chase";
	public const string Flee = "Flee";
	public const string Wander = "Wander";

	[ExportCategory("EnemyBehavior")]
	[ExportGroup("Path Finding")]
	// Cada cuántos segundos se recalcula el camino con A*.
	[Export] public float RepathInterval = 0.5f;
	// Para los que rompen bloques: cuánto pesa atravesar uno frente a caminar una celda.
	[Export] public float BlockCellCost = 6.0f;

	private DecisionTreeNode<Enemy> root;

	protected PathFollower Path { get; } = new();

	// La última acción elegida (para tests y el overlay de debug).
	public string CurrentAction { get; private set; } = Idle;

	// Cuántos pasos del camino de A* le quedan (0 = va directo o no navega).
	public int PathStepsLeft => Path.StepsLeft;

	public System.Collections.Generic.IReadOnlyList<Vector3> PathWaypoints => Path.Waypoints;

	// Lo llama Enemy en cada frame de física.
	public EnemyIntent Think(Enemy enemy, float delta)
	{
		UpdateKnowledge(enemy, delta);

		string action = DecideAction(enemy);
		Path.RepathInterval = RepathInterval;
		Path.BlockCellCost = BlockCellCost;

		return Act(action, enemy, delta);
	}

	// Recorre el árbol (Root.Decide de la clase 13) sin moverse.
	public string DecideAction(Enemy enemy)
	{
		// Se arma una sola vez, como InitializeTree en la clase.
		root ??= BuildTree();
		CurrentAction = root.Decide(enemy).Name;

		return CurrentAction;
	}

	// Reacción al recibir un golpe (ej. el conejo huye).
	public virtual void OnHit(Enemy enemy, Vector3 fromPosition)
	{
	}

	protected abstract DecisionTreeNode<Enemy> BuildTree();

	// Ejecuta la acción elegida: el switch sobre el nombre de la hoja (clase 13).
	protected abstract EnemyIntent Act(string action, Enemy enemy, float delta);

	// "Internal knowledge" (clase 13): timers y memoria propia, antes de decidir.
	protected virtual void UpdateKnowledge(Enemy enemy, float delta)
	{
	}

	// Ir a una meta lejana: A* da el siguiente paso y Seek/Arrival la velocidad.
	protected Vector3 Navigate(Enemy enemy, Vector3 goal, float stopDistance, float delta)
	{
		return Path.DirectionTo(enemy, goal, stopDistance, delta);
	}

	protected static bool IsWithin(Enemy enemy, Node3D other, float range)
	{
		return other != null && enemy.HorizontalDistanceTo(other) < range;
	}
}
