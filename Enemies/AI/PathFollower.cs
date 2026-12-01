using System.Collections.Generic;
using Godot;

/// <summary>
/// Path Finding de un enemigo (clase 12). Cada RepathInterval segundos arma un grafo sobre la grilla
/// de bloques, alrededor del enemigo y su meta, y busca el camino con A*. En cada frame entrega la
/// dirección al siguiente paso (Seek) y, en el último tramo, a la meta frenando (Arrival).
/// </summary>
public sealed class PathFollower
{
	// Las paredes van desde la capa y = 0: es la de los pies de los enemigos.
	private const int FeetLayer = 0;

	// Si la meta se movió más que esto (en celdas), se recalcula sin esperar al timer.
	private const int GoalMovedCells = 2;

	private readonly List<Vector3> waypoints = new();
	private int nextWaypoint;
	private float repathTimer;
	private Vector3I lastGoalCell;

	// A* es caro: no se recalcula en cada frame (clase 12).
	public float RepathInterval { get; set; } = 0.5f;

	// Para quien rompe bloques: cuánto "cuesta" atravesar uno (1 = una celda libre).
	public float BlockCellCost { get; set; } = 6.0f;

	// Celdas extra alrededor del enemigo y la meta, para poder rodear obstáculos.
	public int SearchPadding { get; set; } = 6;

	// Más lejos que esto (en celdas) no se busca camino: Seek directo.
	public int MaxSearchDistance { get; set; } = 40;

	// Los pasos que faltan (centros de celda), para los tests y el debug.
	public IReadOnlyList<Vector3> Waypoints => waypoints;

	public bool HasPath => nextWaypoint < waypoints.Count;

	public int StepsLeft => waypoints.Count - nextWaypoint;

	public Vector3 DirectionTo(Enemy enemy, Vector3 goal, float stopDistance, float delta)
	{
		BlockGrid grid = BlockGrid.Instance;

		if (grid == null)
		{
			return Steering.Seek(enemy.GlobalPosition, goal, stopDistance);
		}

		Vector3I goalCell = grid.WorldToGrid(goal);
		repathTimer -= delta;

		if (repathTimer <= 0.0f || CellDistance(goalCell, lastGoalCell) > GoalMovedCells)
		{
			repathTimer = RepathInterval;
			lastGoalCell = goalCell;
			Repath(enemy, grid, goal);
		}

		Vector3 position = enemy.GlobalPosition;

		// Llegó a este paso: sigue con el próximo.
		while (HasPath && FlatDistance(position, waypoints[nextWaypoint]) < grid.CellSize * 0.4f)
		{
			nextWaypoint++;
		}

		if (HasPath)
		{
			return Steering.Seek(position, waypoints[nextWaypoint]);
		}

		// Último tramo, o no hubo camino: directo a la meta, frenando al llegar.
		return Steering.Arrival(position, goal, grid.CellSize, stopDistance);
	}

	// Olvida el camino (ej. si cambió la meta por completo).
	public void Clear()
	{
		waypoints.Clear();
		nextWaypoint = 0;
		repathTimer = 0.0f;
	}

	private void Repath(Enemy enemy, BlockGrid grid, Vector3 goal)
	{
		waypoints.Clear();
		nextWaypoint = 0;

		Vector3I from = grid.WorldToGrid(enemy.GlobalPosition);
		Vector3I to = grid.WorldToGrid(goal);

		if ((from.X == to.X && from.Z == to.Z)
			|| Mathf.Abs(to.X - from.X) > MaxSearchDistance
			|| Mathf.Abs(to.Z - from.Z) > MaxSearchDistance)
		{
			return;
		}

		WorldStreamer streamer = enemy.Streamer;
		bool canBreak = enemy.CanBreakBlocks;

		// 1. Construir el grafo: cada celda con su costo.
		float CellCost(int x, int z)
		{
			// El enemigo y su meta ya están ahí: esas celdas siempre se pueden pisar.
			if ((x == from.X && z == from.Z) || (x == to.X && z == to.Z))
			{
				return 1.0f;
			}

			// Una sala descargada no tiene piso (ni paredes: parecería libre).
			if (streamer != null && !streamer.HasFloorAt(x, z))
			{
				return GridGraph.Blocked;
			}

			if (grid.IsOccupied(new Vector3I(x, FeetLayer, z)))
			{
				return canBreak ? BlockCellCost : GridGraph.Blocked;
			}

			return 1.0f;
		}

		var graph = new GridGraph(
			Mathf.Min(from.X, to.X) - SearchPadding,
			Mathf.Min(from.Z, to.Z) - SearchPadding,
			Mathf.Max(from.X, to.X) + SearchPadding,
			Mathf.Max(from.Z, to.Z) + SearchPadding,
			CellCost);

		// 2. Buscar el camino.
		List<GraphNode> path = AStar.FindPath(graph, graph.GetNode(from.X, from.Z), graph.GetNode(to.X, to.Z));

		// Sin el primero (ya está ahí) ni el último (ese tramo va directo a la meta).
		for (int i = 1; i < path.Count - 1; i++)
		{
			Vector3 center = grid.GridToWorld(new Vector3I(path[i].X, FeetLayer, path[i].Z));
			waypoints.Add(new Vector3(center.X, enemy.GlobalPosition.Y, center.Z));
		}
	}

	private static int CellDistance(Vector3I a, Vector3I b)
	{
		return Mathf.Max(Mathf.Abs(a.X - b.X), Mathf.Abs(a.Z - b.Z));
	}

	private static float FlatDistance(Vector3 a, Vector3 b)
	{
		return new Vector2(a.X - b.X, a.Z - b.Z).Length();
	}
}
