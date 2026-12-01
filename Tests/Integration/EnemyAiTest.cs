namespace Tests.Integration;

using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

// Spec 207: cada enemigo decide con su árbol (clase 13) y navega con A* (clase 12).
[TestSuite]
[RequireGodotRuntime]
public class EnemyAiTest
{
	// Lejos de todo lo demás de los tests, para que la grilla esté vacía.
	private static readonly Vector3 Origin = new(1000.0f, 0.0f, 1000.0f);

	[TestCase]
	public async Task ElZombieVaAlCampamentoSiElJugadorEstaLejos()
	{
		var (enemy, _, _) = await Spawn("res://Enemies/Zombie.tscn", playerOffset: new Vector3(40, 0, 0), withCamp: true);

		AssertThat(enemy.Behavior.DecideAction(enemy)).IsEqual(ZombieBehavior.AttackCamp);
	}

	[TestCase]
	public async Task ElZombiePersigueAlJugadorSiEstaCerca()
	{
		var (enemy, _, _) = await Spawn("res://Enemies/Zombie.tscn", playerOffset: new Vector3(4, 0, 0), withCamp: true);

		AssertThat(enemy.Behavior.DecideAction(enemy)).IsEqual(EnemyBehavior.Chase);
	}

	[TestCase]
	public async Task SinJugadorNiCampamentoElZombieSeQuedaQuieto()
	{
		var (enemy, _, _) = await Spawn("res://Enemies/Zombie.tscn", playerOffset: null, withCamp: false);

		AssertThat(enemy.Behavior.DecideAction(enemy)).IsEqual(EnemyBehavior.Idle);
	}

	[TestCase]
	public async Task ElConejoGolpeadoHuyeAunqueElJugadorEsteCerca()
	{
		var (enemy, _, _) = await Spawn("res://Enemies/Rabbit.tscn", playerOffset: new Vector3(3, 0, 0), withCamp: false);

		AssertThat(enemy.Behavior.DecideAction(enemy)).IsEqual(EnemyBehavior.Chase);

		enemy.TakeHit(1, enemy.GlobalPosition + Vector3.Forward);

		AssertThat(enemy.Behavior.DecideAction(enemy)).IsEqual(EnemyBehavior.Flee);
	}

	[TestCase]
	public async Task LaHormigaVuelveAlNidoSiSeAlejaDemasiado()
	{
		var (enemy, _, _) = await Spawn("res://Enemies/Ant.tscn", playerOffset: null, withCamp: false);
		var ant = (AntBehavior)enemy.Behavior;

		ant.Home = enemy.GlobalPosition;
		AssertThat(ant.DecideAction(enemy)).IsEqual(EnemyBehavior.Wander);

		ant.Home = enemy.GlobalPosition + new Vector3(ant.LeashRadius + 5.0f, 0, 0);
		AssertThat(ant.DecideAction(enemy)).IsEqual(AntBehavior.ReturnHome);
	}

	[TestCase]
	public async Task LaAranaRodeaUnaParedConAStar()
	{
		BlockGrid grid = BlockGrid.Instance;
		Vector3I spiderCell = grid.WorldToGrid(Origin);

		// Una pared de 5 bloques entre la araña y el jugador (la araña no rompe bloques).
		var wall = new System.Collections.Generic.List<(Vector3I Cell, DestructibleBlock Block)>();

		for (int dz = -2; dz <= 2; dz++)
		{
			var cell = new Vector3I(spiderCell.X + 2, 0, spiderCell.Z + dz);
			var block = new DestructibleBlock();
			grid.RegisterBlock(cell, block);
			wall.Add((cell, block));
		}

		try
		{
			var (enemy, player, _) = await Spawn("res://Enemies/Spider.tscn", playerOffset: new Vector3(8, 0, 0), withCamp: false);

			enemy.Behavior.Think(enemy, 1.0f);

			AssertThat(enemy.Behavior.CurrentAction).IsEqual(EnemyBehavior.Chase);
			AssertThat(enemy.Behavior.PathStepsLeft).IsGreater(0);

			foreach (Vector3 step in enemy.Behavior.PathWaypoints)
			{
				Vector3I stepCell = grid.WorldToGrid(step);
				AssertThat(grid.IsOccupied(new Vector3I(stepCell.X, 0, stepCell.Z)))
					.OverrideFailureMessage($"El camino pasa por la pared en {stepCell}")
					.IsFalse();
			}

			// La pared va de dz = -2 a 2: para rodearla tiene que pasar por |dz| >= 3.
			bool goesAround = false;

			foreach (Vector3 step in enemy.Behavior.PathWaypoints)
			{
				goesAround |= Mathf.Abs(grid.WorldToGrid(step).Z - spiderCell.Z) >= 3;
			}

			AssertThat(goesAround).OverrideFailureMessage("El camino no rodea la pared").IsTrue();
			AssertThat(player).IsNotNull();
		}
		finally
		{
			foreach (var (cell, block) in wall)
			{
				grid.RemoveBlock(cell, block);
				block.Free();
			}
		}
	}

	// Un enemigo en Origin, con un "jugador" y un "campamento" falsos (solo los grupos que busca).
	private static async Task<(Enemy Enemy, Node3D Player, Node3D Camp)> Spawn(string scenePath, Vector3? playerOffset, bool withCamp)
	{
		var root = new Node3D();
		Node3D player = null;
		Node3D camp = null;

		if (playerOffset != null)
		{
			player = new Node3D { Position = Origin + playerOffset.Value };
			player.AddToGroup(Enemy.PlayerGroup);
			root.AddChild(player);
		}

		if (withCamp)
		{
			camp = new Node3D { Position = Origin + new Vector3(-30, 0, 0) };
			camp.AddToGroup(Enemy.CampCoreGroup);
			root.AddChild(camp);
		}

		var enemy = GD.Load<PackedScene>(scenePath).Instantiate<Enemy>();
		enemy.Position = Origin;
		root.AddChild(enemy);

		ISceneRunner runner = ISceneRunner.Load(root, autoFree: true);
		await runner.AwaitIdleFrame();

		return (enemy, player, camp);
	}
}
