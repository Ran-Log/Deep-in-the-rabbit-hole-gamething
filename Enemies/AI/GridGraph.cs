using System;
using System.Collections.Generic;

/// <summary>
/// Un vértice del grafo de A* (clase 12): una celda (x, z) de la grilla con sus valores de búsqueda.
/// </summary>
public sealed class GraphNode
{
	public GraphNode(int x, int z, float cost)
	{
		X = x;
		Z = z;
		Cost = cost;
	}

	public int X { get; }
	public int Z { get; }

	// Cuánto cuesta entrar a la celda: 1 = piso libre; más = hay un bloque que romper.
	public float Cost { get; }

	// g(n): costo del mejor camino encontrado desde el inicio. Empieza en infinito.
	public float GValue { get; set; } = float.PositiveInfinity;

	// h(n): lo que se estima que falta hasta la meta.
	public float HValue { get; set; }

	public GraphNode CameFrom { get; set; }

	public float F()
	{
		return GValue + HValue;
	}
}

/// <summary>
/// Grafo sobre una grilla que ya existe ("Existing Grid", clase 12): cada celda pasable es un
/// vértice conectado con sus 8 vecinas. Los vértices se crean al pedirlos, así solo se arma la
/// parte que la búsqueda recorre. Guarda los valores de UNA búsqueda: se usa uno nuevo cada vez.
/// </summary>
public sealed class GridGraph
{
	public const float Blocked = float.PositiveInfinity;

	private static readonly float Diagonal = MathF.Sqrt(2.0f);

	private static readonly (int Dx, int Dz)[] Directions =
	{
		(1, 0), (-1, 0), (0, 1), (0, -1),
		(1, 1), (1, -1), (-1, 1), (-1, -1),
	};

	private readonly int minX;
	private readonly int minZ;
	private readonly int maxX;
	private readonly int maxZ;
	private readonly Func<int, int, float> cellCost;

	// Una celda bloqueada se guarda como null para no volver a preguntar.
	private readonly Dictionary<(int, int), GraphNode> nodes = new();

	// cellCost(x, z): 1 si es piso libre, más si hay que romper algo, Blocked si no se puede pasar.
	public GridGraph(int minX, int minZ, int maxX, int maxZ, Func<int, int, float> cellCost)
	{
		this.minX = minX;
		this.minZ = minZ;
		this.maxX = maxX;
		this.maxZ = maxZ;
		this.cellCost = cellCost;
	}

	// El vértice de la celda, o null si está fuera de la ventana de búsqueda o no se puede pasar.
	public GraphNode GetNode(int x, int z)
	{
		if (x < minX || x > maxX || z < minZ || z > maxZ)
		{
			return null;
		}

		if (nodes.TryGetValue((x, z), out GraphNode node))
		{
			return node;
		}

		float cost = cellCost(x, z);
		node = float.IsPositiveInfinity(cost) ? null : new GraphNode(x, z, cost);
		nodes[(x, z)] = node;

		return node;
	}

	// Las vecinas pasables y cuánto cuesta ir a cada una (1 recto, √2 en diagonal, por el costo de la celda).
	public IEnumerable<(GraphNode Node, float StepCost)> GetNeighbors(GraphNode node)
	{
		foreach ((int dx, int dz) in Directions)
		{
			GraphNode next = GetNode(node.X + dx, node.Z + dz);

			if (next == null)
			{
				continue;
			}

			bool diagonal = dx != 0 && dz != 0;

			// En diagonal solo si los dos costados están libres: si no, se engancha en la esquina.
			if (diagonal && !(IsOpenFloor(node.X + dx, node.Z) && IsOpenFloor(node.X, node.Z + dz)))
			{
				continue;
			}

			yield return (next, (diagonal ? Diagonal : 1.0f) * next.Cost);
		}
	}

	private bool IsOpenFloor(int x, int z)
	{
		GraphNode node = GetNode(x, z);
		return node != null && node.Cost <= 1.0f;
	}
}
