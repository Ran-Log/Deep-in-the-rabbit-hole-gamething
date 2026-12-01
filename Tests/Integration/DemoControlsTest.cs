namespace Tests.Integration;

using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

// Spec 208: controles de la Demo Final (Esc, Backspace, P, H) y cheats con teclas.
[TestSuite]
[RequireGodotRuntime]
public class DemoControlsTest
{
	[TestCase]
	public void CadaAccionTieneSuTecla()
	{
		AssertThat(KeyOf("quit_game")).IsEqual(Key.Escape);
		AssertThat(KeyOf("back_to_menu")).IsEqual(Key.Backspace);
		AssertThat(KeyOf("pause")).IsEqual(Key.P);
		AssertThat(KeyOf("toggle_help")).IsEqual(Key.H);

		AssertThat(KeyOf("debug_fly")).IsEqual(Key.F1);
		AssertThat(KeyOf("debug_night")).IsEqual(Key.F2);
		AssertThat(KeyOf("debug_items")).IsEqual(Key.F3);
		AssertThat(KeyOf("debug_overlay")).IsEqual(Key.F4);
		AssertThat(KeyOf("save")).IsEqual(Key.F5);
		AssertThat(KeyOf("cheat_god")).IsEqual(Key.F6);
		AssertThat(KeyOf("cheat_reveal_exit")).IsEqual(Key.F7);
		AssertThat(KeyOf("cheat_next_level")).IsEqual(Key.F8);
		AssertThat(KeyOf("cheat_max_upgrades")).IsEqual(Key.F9);
	}

	[TestCase]
	public void ConVidaInfinitaElDanoNoBajaLaVida()
	{
		var health = new HealthComponent { MaxHealth = 100 };
		health._Ready();

		health.Invulnerable = true;
		health.TakeDamage(500);

		AssertThat(health.Current).IsEqual(100);
		AssertThat(health.IsDead).IsFalse();

		health.Invulnerable = false;
		health.TakeDamage(30);

		AssertThat(health.Current).IsEqual(70);

		health.Free();
	}

	[TestCase]
	public async Task VolandoNoSeSaleDelMapaNiPorArribaNiPorAbajo()
	{
		ISceneRunner runner = ISceneRunner.Load("res://Player/player.tscn", autoFree: true);
		await runner.AwaitIdleFrame();

		var player = (Player)runner.Scene();
		player.NoClip = true;

		player.GlobalPosition = new Vector3(0, 50, 0);
		player.ClampFlightHeight();
		AssertThat(player.GlobalPosition.Y).IsEqual(player.FlyMaxY);

		player.GlobalPosition = new Vector3(0, -30, 0);
		player.ClampFlightHeight();
		AssertThat(player.GlobalPosition.Y).IsEqual(player.FlyMinY);

		player.NoClip = false;
	}

	[TestCase]
	public void TodoAlMaximoSubeCadaLineaHastaElFinal()
	{
		WorldState world = WorldState.Instance;
		ToolTier tool = world.Tool;
		WeaponTier weapon = world.Weapon;
		int light = world.LightLevel;
		int camp = world.CampLevel;
		var equipment = new PlayerEquipment();

		try
		{
			AssertThat(DebugTools.MaxOutUpgrades(equipment)).IsGreater(0);

			AssertThat(world.Tool).IsEqual(ToolTier.Advanced);
			AssertThat(world.Weapon).IsEqual(WeaponTier.Gold);
			AssertThat(GameData.Light(world.LightLevel + 1)).IsNull();
			AssertThat(GameData.Camp(world.CampLevel + 1)).IsNull();

			// Ya está todo arriba: una segunda vez no hace nada.
			AssertThat(DebugTools.MaxOutUpgrades(equipment)).IsEqual(0);
		}
		finally
		{
			// Los demás tests esperan el equipo con que estaba.
			world.Tool = tool;
			world.Weapon = weapon;
			world.LightLevel = light;
			world.CampLevel = camp;
			equipment.Free();
		}
	}

	[TestCase]
	public void LaSalidaQuedaEnElCentroDeSuSala()
	{
		var level = new LevelDefinition();
		level.FixedRooms.Add(new RoomDesign { Coord = new Vector2I(2, -1), HasExit = true });

		// Salas de 12 celdas de 2 m (24 m), corrida una celda hacia el centro interior.
		AssertThat(level.ExitWorldPosition(2.0f)).IsEqual(new Vector3(47.0f, 0.0f, -25.0f));
	}

	[TestCase]
	public async Task AlGanarOfreceVolverAlInicioYNoReintentar()
	{
		ulong seed = WorldState.Instance.Seed;
		ISceneRunner runner = ISceneRunner.Load("res://UI/GameOverScreen.tscn", autoFree: true);
		await runner.AwaitIdleFrame();

		var screen = (GameOverScreen)runner.Scene();
		SceneTree tree = screen.GetTree();

		// Que no vuelva solo al menú durante el test (cambiaría la escena del runner).
		screen.VictoryReturnSeconds = 999.0f;

		try
		{
			GameEvents.CompleteLevel();

			AssertThat(screen.IsShown).IsTrue();
			AssertThat(screen.MenuButton.Visible).IsTrue();
			AssertThat(screen.RestartButton.Visible).IsFalse();
			AssertThat(screen.NewGameButton.Visible).IsFalse();
			AssertThat(screen.TitleLabel.Text).Contains("Escapaste");
		}
		finally
		{
			tree.Paused = false;
			UiState.Close(screen);

			// La victoria borra la partida: los tests siguen con la misma semilla.
			WorldState.Instance.StartNewGame(seed);
		}
	}

	private static Key KeyOf(string action)
	{
		foreach (InputEvent inputEvent in InputMap.ActionGetEvents(action))
		{
			if (inputEvent is InputEventKey key)
			{
				return key.PhysicalKeycode != Key.None ? key.PhysicalKeycode : key.Keycode;
			}
		}

		return Key.None;
	}
}
