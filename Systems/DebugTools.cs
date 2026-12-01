using Godot;

/// <summary>
/// Cheats de la Demo Final (Entrega 6: "teclas para avanzar niveles y obtener recursos"). Funcionan
/// también en el ejecutable. F4 (datos en pantalla) lo maneja Hud.
///   F1 volar (sin salir del mapa)   F2 día/noche        F3 materiales y comida
///   F6 vida infinita                F7 ver la salida    F8 pasar de nivel     F9 todo al máximo
/// </summary>
public partial class DebugTools : Node
{
	[ExportCategory("DebugTools")]
	[ExportGroup("Referencias")]
	[Export] public Player Player;

	[ExportGroup("Ver la salida (F7)")]
	[Export] public Color BeaconColor = new Color(0.35f, 1.0f, 0.45f, 0.55f);
	[Export] public float BeaconHeight = 10.0f;

	private MeshInstance3D exitBeacon;
	private Label3D exitLabel;

	public override void _Ready()
	{
		// Al bajar de nivel la escena se recarga: se vuelven a aplicar los cheats que estaban activos.
		ApplyGodMode();
		UpdateExitBeacon();
	}

	public override void _Process(double delta)
	{
		// Con vida infinita tampoco da hambre ni sed.
		if (Cheats.GodMode && Player != null)
		{
			RefillNeed(Player.Hunger);
			RefillNeed(Player.Thirst);
		}

		if (exitLabel != null && exitBeacon.Visible && Player != null)
		{
			float distance = Player.GlobalPosition.DistanceTo(exitBeacon.GlobalPosition with { Y = Player.GlobalPosition.Y });
			exitLabel.Text = $"SALIDA · {distance:0} m";
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event.IsActionPressed("debug_fly"))
		{
			ToggleFly();
		}
		else if (@event.IsActionPressed("debug_night"))
		{
			(GetTree().GetFirstNodeInGroup(DayNightCycle.Group) as DayNightCycle)?.TogglePhaseDebug();
		}
		else if (@event.IsActionPressed("debug_items"))
		{
			GiveItems();
		}
		else if (@event.IsActionPressed("cheat_god"))
		{
			Cheats.GodMode = !Cheats.GodMode;
			ApplyGodMode();
			GameEvents.PostMessage(Cheats.GodMode ? "[CHEAT] Vida infinita ON (F6 para salir)" : "[CHEAT] Vida infinita OFF");
		}
		else if (@event.IsActionPressed("cheat_reveal_exit"))
		{
			Cheats.RevealExit = !Cheats.RevealExit;
			UpdateExitBeacon();
			GameEvents.PostMessage(Cheats.RevealExit
				? "[CHEAT] Salida visible: sigue la columna verde (también en la brújula y el mapa)"
				: "[CHEAT] Salida oculta");
		}
		else if (@event.IsActionPressed("cheat_next_level"))
		{
			GameEvents.PostMessage("[CHEAT] Siguiente nivel");
			GameFlow.GoDeeper(GetTree());
		}
		else if (@event.IsActionPressed("cheat_max_upgrades"))
		{
			int upgrades = MaxOutUpgrades(Player?.Equipment);
			GameEvents.PostMessage(upgrades > 0
				? $"[CHEAT] Pico, espada, antorchas y campamento al máximo (+{upgrades} mejoras)"
				: "[CHEAT] Ya está todo al máximo");
		}
	}

	// Sube gratis todas las mejoras (pico, arma, antorchas, campamento) hasta el máximo.
	// Devuelve cuántas mejoras aplicó. Usa las mismas filas que la estación de mejoras.
	public static int MaxOutUpgrades(PlayerEquipment equipment)
	{
		if (equipment == null)
		{
			return 0;
		}

		int applied = 0;
		bool upgraded = true;

		// Cada vuelta sube un nivel por línea; termina cuando ninguna puede subir más
		// (con tope, por si una mejora dijera que aplicó sin cambiar el nivel).
		for (int round = 0; upgraded && round < 10; round++)
		{
			upgraded = false;

			foreach (UpgradeOption option in UpgradeTable.Options(equipment))
			{
				if (!option.IsCraft && !option.IsMax && option.Apply(equipment))
				{
					applied++;
					upgraded = true;
				}
			}
		}

		return applied;
	}

	private void ToggleFly()
	{
		if (Player == null)
		{
			return;
		}

		Player.NoClip = !Player.NoClip;
		GameEvents.PostMessage(Player.NoClip
			? "[CHEAT] Vuelo ON: Espacio sube, Ctrl baja, Shift rápido (F1 para salir)"
			: "[CHEAT] Vuelo OFF");
	}

	private void ApplyGodMode()
	{
		HealthComponent health = Player?.Health;

		if (health == null)
		{
			return;
		}

		health.Invulnerable = Cheats.GodMode;

		if (Cheats.GodMode)
		{
			health.FullHeal();
		}
	}

	private static void RefillNeed(NeedComponent need)
	{
		if (need != null && !need.IsFull)
		{
			need.Restore(need.MaxValue);
		}
	}

	// Una columna que se ve a través de las paredes (sin prueba de profundidad) sobre la grieta.
	private void UpdateExitBeacon()
	{
		LevelDefinition level = GameData.CurrentLevel;
		bool show = Cheats.RevealExit && level != null && level.ExitCoord() != Vector2I.Zero;

		if (!show)
		{
			if (exitBeacon != null)
			{
				exitBeacon.Visible = false;
			}

			return;
		}

		exitBeacon ??= CreateBeacon();

		float cellSize = BlockGrid.Instance?.CellSize ?? 2.0f;
		exitBeacon.GlobalPosition = level.ExitWorldPosition(cellSize) + Vector3.Up * (BeaconHeight * 0.5f - 1.0f);
		exitBeacon.Visible = true;
	}

	private MeshInstance3D CreateBeacon()
	{
		var material = new StandardMaterial3D
		{
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			AlbedoColor = BeaconColor,
			NoDepthTest = true,
			RenderPriority = 10,
		};

		var beacon = new MeshInstance3D
		{
			Name = "ExitBeacon",
			// TopLevel: se ubica en coordenadas del mundo, no relativo al jugador.
			TopLevel = true,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
			Mesh = new CylinderMesh { TopRadius = 0.9f, BottomRadius = 0.9f, Height = BeaconHeight },
			MaterialOverride = material,
		};

		// Cartel con la distancia: siempre del mismo tamaño en pantalla y por encima de todo.
		exitLabel = new Label3D
		{
			Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
			FixedSize = true,
			NoDepthTest = true,
			PixelSize = 0.0035f,
			FontSize = 32,
			OutlineSize = 8,
			Modulate = new Color(BeaconColor, 1.0f),
			RenderPriority = 11,
			OutlineRenderPriority = 10,
			Position = Vector3.Up * (BeaconHeight * 0.5f - 2.0f),
		};

		beacon.AddChild(exitLabel);
		AddChild(beacon);
		return beacon;
	}

	private static void GiveItems()
	{
		WorldState world = WorldState.Instance;

		if (world == null)
		{
			return;
		}

		// Agranda la mochila si hace falta, para que el atajo siempre funcione.
		const int total = 33;

		if (world.Capacity - world.TotalItems < total)
		{
			world.IncreaseCapacity(total);
		}

		world.TryAddItem(ItemCatalog.IdOf(MineralType.Stone), 10);
		world.TryAddItem(ItemCatalog.IdOf(MineralType.Coal), 10);
		world.TryAddItem(ItemCatalog.IdOf(MineralType.Iron), 10);
		world.TryAddItem(ItemCatalog.Food, 3);
		world.TryAddItem(ItemCatalog.Water, 3);
		world.TryAddItem(ItemCatalog.Trap, 2);

		GameEvents.PostMessage("[CHEAT] +10 Piedra, +10 Carbón, +10 Hierro, +3 Comida, +3 Agua, +2 Trampas");
	}
}
