using System;
using System.Collections.Generic;

/// <summary>
/// A* de la clase 12, paso a paso como en las diapositivas: TO_VISIT, VISITED, g, h y cameFrom.
/// f(n) = g(n) + h(n), con h = distancia euclidiana (nunca sobreestima: admisible).
/// </summary>
public static class AStar
{
	// El camino de start a goal (ambos incluidos), o vacío si no hay.
	public static List<GraphNode> FindPath(GridGraph graph, GraphNode start, GraphNode goal)
	{
		if (start == null || goal == null)
		{
			return new List<GraphNode>();
		}

		// TO_VISIT ordenado por f: sacar "el de menor f" es Dequeue.
		var toVisit = new PriorityQueue<GraphNode, float>();
		var visited = new HashSet<GraphNode>();

		start.GValue = 0.0f;
		start.HValue = Heuristic(start, goal);
		toVisit.Enqueue(start, start.F());

		while (toVisit.Count > 0)
		{
			GraphNode s = toVisit.Dequeue();

			// Un nodo puede quedar repetido en la cola si se mejoró su g: el viejo se ignora.
			if (visited.Contains(s))
			{
				continue;
			}

			if (s == goal)
			{
				return BuildPath(goal);
			}

			foreach ((GraphNode next, float stepCost) in graph.GetNeighbors(s))
			{
				if (visited.Contains(next))
				{
					continue;
				}

				float g = s.GValue + stepCost;

				if (next.GValue > g)
				{
					next.GValue = g;
					next.HValue = Heuristic(next, goal);
					next.CameFrom = s;
					toVisit.Enqueue(next, next.F());
				}
			}

			visited.Add(s);
		}

		return new List<GraphNode>();
	}

	public static float Heuristic(GraphNode node, GraphNode goal)
	{
		float dx = goal.X - node.X;
		float dz = goal.Z - node.Z;

		return MathF.Sqrt(dx * dx + dz * dz);
	}

	// buildPath(): desde la meta hacia atrás siguiendo cameFrom, insertando al principio.
	private static List<GraphNode> BuildPath(GraphNode goal)
	{
		var path = new List<GraphNode>();

		for (GraphNode current = goal; current != null; current = current.CameFrom)
		{
			path.Insert(0, current);
		}

		return path;
	}
}
