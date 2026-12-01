using System;
using System.Linq;
using System.Text.Json;

// Tests de la lógica que no usa Godot (RoomMath, RoomMineralTable, WorldSaveState...).
// Imprime PASS/FAIL y sale con código != 0 si algo falla, para que el CI lo detecte.
// Lo que usa Godot se prueba con GdUnit4 en Tests/Integration.

int total = 0;
int failures = 0;

void Check(string name, bool condition)
{
	total++;

	if (condition)
	{
		Console.WriteLine($"PASS  {name}");
	}
	else
	{
		failures++;
		Console.WriteLine($"FAIL  {name}");
	}
}

// --- RoomMath.IsPerimeterCell ---

Check("perimetro: esquina (0,0) de una sala 12x12 es pared", RoomMath.IsPerimeterCell(0, 0, 12, 12));
Check("perimetro: esquina opuesta (11,11) es pared", RoomMath.IsPerimeterCell(11, 11, 12, 12));
Check("perimetro: celda interior (5,5) NO es pared", !RoomMath.IsPerimeterCell(5, 5, 12, 12));
Check("perimetro: borde x=0 con z interior es pared", RoomMath.IsPerimeterCell(0, 5, 12, 12));
Check("perimetro: borde z=depth-1 con x interior es pared", RoomMath.IsPerimeterCell(5, 9, 10, 10));
Check("perimetro: celda interior cerca del borde (1,1) NO es pared", !RoomMath.IsPerimeterCell(1, 1, 12, 12));

// --- RoomMath.CenterOffset ---

Check("centro: offset(0, 12) es -6", RoomMath.CenterOffset(0, 12) == -6);
Check("centro: offset(11, 12) es 5", RoomMath.CenterOffset(11, 12) == 5);
Check("centro: el ancho total (max-min) es width-1", RoomMath.CenterOffset(11, 12) - RoomMath.CenterOffset(0, 12) == 11);

// --- Regresión: dos salas de 12x12 (celdas de 2 m) separadas 24 m quedan pegadas, sin hueco.
{
	const float cellSize = 2.0f;
	const int width = 12;

	int startFarWallCell = 0 + RoomMath.CenterOffset(width - 1, width);
	int roomNorthOriginCellZ = (int)(24.0f / cellSize);
	int northNearWallCell = roomNorthOriginCellZ + RoomMath.CenterOffset(0, width);

	Check(
		"regresion: la pared lejana de RoomStart y la cercana de RoomNorth son celdas consecutivas (adyacentes, sin hueco ni superposición)",
		northNearWallCell - startFarWallCell == 1
	);
}

// --- RoomMineralTable ---

Check("minerales: roll 0 es Stone", RoomMineralTable.Pick(0) == MineralType.Stone);
Check("minerales: roll 54 es Stone (último del rango)", RoomMineralTable.Pick(54) == MineralType.Stone);
Check("minerales: roll 55 es Coal (primero del rango)", RoomMineralTable.Pick(55) == MineralType.Coal);
Check("minerales: roll 92 es Iron", RoomMineralTable.Pick(92) == MineralType.Iron);
Check("minerales: roll 98 es Gold", RoomMineralTable.Pick(98) == MineralType.Gold);
Check("minerales: roll 99 es Bedrock (el más raro)", RoomMineralTable.Pick(99) == MineralType.Bedrock);

// --- WorldSaveState: minado ---

{
	var state = new WorldSaveState();

	Check("guardado: una celda nueva no está minada", !state.IsCellMined(0, 0, 1, 1, 1));

	state.MarkCellMined(0, 0, 1, 1, 1);

	Check("guardado: después de marcarla, la celda queda minada", state.IsCellMined(0, 0, 1, 1, 1));
	Check("guardado: una celda distinta en la misma sala sigue sin minar", !state.IsCellMined(0, 0, 1, 1, 2));
	Check("guardado: la misma celda en OTRA sala sigue sin minar", !state.IsCellMined(1, 0, 1, 1, 1));
}

// --- WorldSaveState: inventario ---

{
	var state = new WorldSaveState();

	Check("inventario: arranca en 0", state.GetMineralCount("Stone") == 0);

	int afterFirst = state.AddMineral("Stone");
	int afterSecond = state.AddMineral("Stone");

	Check("inventario: sumar de a uno acumula (1, luego 2)", afterFirst == 1 && afterSecond == 2);
	Check("inventario: el conteo final coincide con lo acumulado", state.GetMineralCount("Stone") == 2);
	Check("inventario: otro mineral no se mezcla con el primero", state.GetMineralCount("Coal") == 0);
}

// --- WorldSaveState: round-trip completo (estado -> DTO -> JSON -> DTO -> estado) ---

{
	var original = new WorldSaveState { Seed = 12345 };

	original.MarkCellMined(0, 0, 1, 2, 3);
	original.MarkCellMined(0, 0, -1, 0, -1);
	original.MarkCellMined(2, -3, 5, 5, 5);
	original.AddMineral("Stone", 4);
	original.AddMineral("Coal", 1);

	WorldSaveData dto = original.ToDto(playerX: 10.5f, playerY: 1.0f, playerZ: -20.25f);
	string json = JsonSerializer.Serialize(dto);
	WorldSaveData roundTrippedDto = JsonSerializer.Deserialize<WorldSaveData>(json);
	WorldSaveState restored = WorldSaveState.FromDto(roundTrippedDto);

	Check("guardado: el JSON de ida y vuelta conserva la semilla", roundTrippedDto.Seed == 12345);
	Check("guardado: el JSON de ida y vuelta conserva la posición del jugador", roundTrippedDto.PlayerX == 10.5f && roundTrippedDto.PlayerZ == -20.25f);
	Check("guardado: el estado restaurado recuerda las celdas minadas", restored.IsCellMined(0, 0, 1, 2, 3) && restored.IsCellMined(2, -3, 5, 5, 5));
	Check("guardado: el estado restaurado NO inventa celdas minadas que no estaban", !restored.IsCellMined(0, 0, 9, 9, 9));
	Check("guardado: el estado restaurado conserva el inventario", restored.GetMineralCount("Stone") == 4 && restored.GetMineralCount("Coal") == 1);
}

// --- WorldSaveState: mochila con capacidad ---

{
	var state = new WorldSaveState { Capacity = 5 };

	Check("mochila: agrega si cabe", state.TryAddItem("Stone", 3));
	Check("mochila: rechaza si NO cabe todo (todo o nada)", !state.TryAddItem("Coal", 3) && state.GetMineralCount("Coal") == 0);
	Check("mochila: el total cuenta todos los ítems", state.TotalItems == 3 && state.FreeSpace == 2);
	Check("mochila: quitar más de lo que hay falla y no cambia nada", !state.RemoveItem("Stone", 4) && state.GetMineralCount("Stone") == 3);
	Check("mochila: quitar todo borra la entrada", state.RemoveItem("Stone", 3) && !state.MineralCounts.ContainsKey("Stone"));
}

// --- WorldSaveState: cobrar un costo (todo o nada) ---
// Las recetas reales están en Data/Upgrades y se prueban en Tests/Integration/GameDataTest.

{
	var state = new WorldSaveState();
	state.AddMineral("Stone", 8);
	state.AddMineral("Coal", 3);

	var cost = new System.Collections.Generic.Dictionary<string, int> { ["Stone"] = 8, ["Coal"] = 4 };

	Check("costo: si falta algo no se cobra nada", !state.TrySpend(cost) && state.GetMineralCount("Stone") == 8);

	state.AddMineral("Coal", 1);

	Check("costo: con todo lo necesario se cobra completo", state.TrySpend(cost) && state.GetMineralCount("Stone") == 0 && state.GetMineralCount("Coal") == 0);
}

// --- Nivel 1 ---

{
	// Las salas fijas de cada nivel están en Data/Levels y se prueban en Tests/Integration/LevelDataTest.
	string hint = ExitHint.Towards(0, 0, 3, -1);
	Check("pista: desde el campamento a la salida (3,-1) apunta al este y al norte", hint.Contains("3 salas al este") && hint.Contains("1 salas al norte"));
	Check("pista: hacia el oeste y el sur", ExitHint.Towards(5, 5, 2, 7).Contains("oeste") && ExitHint.Towards(5, 5, 2, 7).Contains("sur"));
	Check("pista: estando en la salida dice 'aquí mismo'", ExitHint.Towards(3, -1, 3, -1).Contains("aquí mismo"));
}

// --- WorldSaveState: round-trip de los datos nuevos ---

{
	var original = new WorldSaveState { Capacity = 45, ToolLevel = 2 };
	original.MarkChestOpened(1, -1);
	original.AddDefense(2, 0, -3);

	string json = JsonSerializer.Serialize(original.ToDto(0, 0, 0));
	WorldSaveState restored = WorldSaveState.FromDto(JsonSerializer.Deserialize<WorldSaveData>(json));

	Check("guardado: conserva capacidad y nivel del pico", restored.Capacity == 45 && restored.ToolLevel == 2);
	Check("guardado: conserva cofres abiertos y defensas", restored.IsChestOpened(1, -1) && restored.PlacedDefenses.Contains((2, 0, -3)));

	WorldSaveState fromOldSave = WorldSaveState.FromDto(new WorldSaveData());
	Check("guardado: un save viejo (sin campos nuevos) arranca con mochila y pico por defecto", fromOldSave.Capacity == WorldSaveState.DefaultCapacity && fromOldSave.ToolLevel == 1);
}

// --- Salas visitadas y antorchas ---

{
	var state = new WorldSaveState();

	Check("salas: una sala nueva no está visitada", !state.IsRoomVisited(1, 0));
	Check("salas: la primera visita devuelve true (sala descubierta)", state.MarkRoomVisited(1, 0));
	Check("salas: la segunda visita devuelve false (ya se conocía)", !state.MarkRoomVisited(1, 0));

	state.AddTorch(3, 0, -2);

	WorldSaveState restored = WorldSaveState.FromDto(JsonSerializer.Deserialize<WorldSaveData>(JsonSerializer.Serialize(state.ToDto(0, 0, 0))));

	Check("guardado: conserva salas visitadas y antorchas", restored.IsRoomVisited(1, 0) && restored.PlacedTorches.Contains((3, 0, -2)));
}

// --- Vida y día (bug 0.6) ---

{
	var state = new WorldSaveState { Day = 3 };
	state.SetHealth("player", 40);
	state.SetHealth("camp", 70);

	WorldSaveState restored = WorldSaveState.FromDto(JsonSerializer.Deserialize<WorldSaveData>(JsonSerializer.Serialize(state.ToDto(0, 0, 0))));

	Check("guardado: conserva el día", restored.Day == 3);
	Check("guardado: conserva la vida del jugador y del campamento",
		restored.TryGetHealth("player", out int player) && player == 40
		&& restored.TryGetHealth("camp", out int camp) && camp == 70);

	WorldSaveState fromOldSave = WorldSaveState.FromDto(new WorldSaveData());
	Check("guardado: un save viejo (sin día ni vida) arranca en el día 1 y sin vidas guardadas",
		fromOldSave.Day == 1 && !fromOldSave.TryGetHealth("player", out _));
}

// --- Niveles (feature 1.1) ---

{
	var state = new WorldSaveState { Capacity = 45, ToolLevel = 2, Day = 4 };
	state.AddMineral("Iron", 5);
	state.MarkCellMined(1, 0, 2, 0, 2);
	state.MarkChestOpened(1, 0);
	state.AddDefense(1, 0, 1);
	state.AddTorch(2, 0, 2);
	state.MarkRoomVisited(1, 0);
	state.SetHealth("camp", 30);

	Check("nivel: una partida nueva empieza en el nivel 1", new WorldSaveState().CurrentLevel == 1);

	state.StartNextLevel();

	Check("nivel: pasar de nivel suma 1", state.CurrentLevel == 2);
	Check("nivel: se conservan inventario, pico, mochila y día",
		state.GetMineralCount("Iron") == 5 && state.ToolLevel == 2 && state.Capacity == 45 && state.Day == 4);
	Check("nivel: el mundo es nuevo (sin bloques minados, cofres, defensas, antorchas ni salas visitadas)",
		!state.IsCellMined(1, 0, 2, 0, 2) && !state.IsChestOpened(1, 0)
		&& !state.PlacedDefenses.Any() && !state.PlacedTorches.Any() && !state.IsRoomVisited(1, 0));
	Check("nivel: el campamento nuevo empieza con la vida llena", !state.TryGetHealth("camp", out _));

	WorldSaveState restored = WorldSaveState.FromDto(JsonSerializer.Deserialize<WorldSaveData>(JsonSerializer.Serialize(state.ToDto(0, 0, 0))));
	Check("nivel: el nivel actual se guarda", restored.CurrentLevel == 2);
	Check("nivel: un save viejo carga en el nivel 1", WorldSaveState.FromDto(new WorldSaveData()).CurrentLevel == 1);
}

// --- Nidos de hormigas (feature 1.2) ---

{
	var state = new WorldSaveState();

	Check("nido: uno nuevo no está destruido", !state.IsNestDestroyed(2, 1));

	state.MarkNestDestroyed(2, 1);

	WorldSaveState restored = WorldSaveState.FromDto(JsonSerializer.Deserialize<WorldSaveData>(JsonSerializer.Serialize(state.ToDto(0, 0, 0))));
	Check("nido: destruido se guarda", restored.IsNestDestroyed(2, 1) && !restored.IsNestDestroyed(0, 0));

	restored.StartNextLevel();
	Check("nido: en el nivel siguiente los nidos son nuevos", !restored.IsNestDestroyed(2, 1));
}

// --- Gas explosivo (feature 1.7) ---

{
	var state = new WorldSaveState();
	state.MarkGasExploded(3, -2);

	WorldSaveState restored = WorldSaveState.FromDto(JsonSerializer.Deserialize<WorldSaveData>(JsonSerializer.Serialize(state.ToDto(0, 0, 0))));
	Check("gas: el que explotó se guarda", restored.IsGasExploded(3, -2) && !restored.IsGasExploded(0, 0));

	restored.StartNextLevel();
	Check("gas: en el nivel siguiente vuelve a haber gas", !restored.IsGasExploded(3, -2));
}

// --- Daño por caída (feature 1.8) ---

Check("caida: saltar desde un bloque (4.3 m) no hace daño", FallDamage.For(4.3f, 5.0f, 10.0f) == 0);
Check("caida: justo en el límite no hace daño", FallDamage.For(5.0f, 5.0f, 10.0f) == 0);
Check("caida: 8 m son 3 m de más, 30 de daño", FallDamage.For(8.0f, 5.0f, 10.0f) == 30);
Check("caida: redondea (6.26 m da 13)", FallDamage.For(6.26f, 5.0f, 10.0f) == 13);

// --- Mejoras de equipo y armadura (feature 1.10) ---

Check("armadura: sin armadura entra todo el daño", CombatRules.DamageAfterArmor(4, 0) == 4);
Check("armadura: resta su valor", CombatRules.DamageAfterArmor(4, 2) == 2);
Check("armadura: siempre entra al menos 1", CombatRules.DamageAfterArmor(2, 5) == 1);
Check("armadura: el golpe se resiste si no la supera", CombatRules.IsResisted(2, 2) && !CombatRules.IsResisted(3, 2));

{
	var state = new WorldSaveState { WeaponLevel = 2, LightLevel = 2 };
	WorldSaveState restored = WorldSaveState.FromDto(JsonSerializer.Deserialize<WorldSaveData>(JsonSerializer.Serialize(state.ToDto(0, 0, 0))));
	Check("guardado: conserva el arma y el nivel de antorchas", restored.WeaponLevel == 2 && restored.LightLevel == 2);

	WorldSaveState fromOldSave = WorldSaveState.FromDto(new WorldSaveData());
	Check("guardado: un save viejo arranca sin arma y con antorchas comunes", fromOldSave.WeaponLevel == 0 && fromOldSave.LightLevel == 1);
}

// --- Campamento: nivel y trampas (feature 1.9) ---

{
	var state = new WorldSaveState { CampLevel = 2 };
	state.SetTrap(1, 0, -2, 7);

	WorldSaveState restored = WorldSaveState.FromDto(JsonSerializer.Deserialize<WorldSaveData>(JsonSerializer.Serialize(state.ToDto(0, 0, 0))));
	Check("campamento: se guarda el nivel y los usos de cada trampa",
		restored.CampLevel == 2 && restored.HasTrap(1, 0, -2) && restored.PlacedTraps[(1, 0, -2)] == 7);

	restored.StartNextLevel();
	Check("campamento: al bajar se conserva la mejora y las trampas no", restored.CampLevel == 2 && !restored.HasTrap(1, 0, -2));

	Check("campamento: un save viejo arranca en el nivel 1", WorldSaveState.FromDto(new WorldSaveData()).CampLevel == 1);
}

// --- Mapa con fog of war (feature 1.11) ---

{
	var map = new MapMemory();

	Check("mapa: una celda nueva cambia el mapa", map.Reveal(3, -2, MapCell.Wall));
	Check("mapa: verla igual otra vez no cambia nada", !map.Reveal(3, -2, MapCell.Wall));
	Check("mapa: una pared minada pasa a ser piso", map.Reveal(3, -2, MapCell.Floor) && map.Get(3, -2) == MapCell.Floor);
	Check("mapa: lo no visto es desconocido", map.Get(0, 0) == MapCell.Unknown);

	var radius = MapMemory.CellsInRadius(10, 10, 2).ToList();
	Check("mapa: el círculo de radio 2 tiene 13 celdas e incluye el centro", radius.Count == 13 && radius.Contains((10, 10)));
	Check("mapa: el círculo no incluye las esquinas", !radius.Contains((12, 12)));

	var state = new WorldSaveState();
	state.Map.Reveal(1, 1, MapCell.Floor);
	state.Map.Reveal(-4, 7, MapCell.Wall);

	WorldSaveState restored = WorldSaveState.FromDto(JsonSerializer.Deserialize<WorldSaveData>(JsonSerializer.Serialize(state.ToDto(0, 0, 0))));
	Check("mapa: se guarda con la partida", restored.Map.Count == 2 && restored.Map.Get(-4, 7) == MapCell.Wall);

	restored.StartNextLevel();
	Check("mapa: en el nivel siguiente empieza en blanco", restored.Map.Count == 0);
}

// --- Diario de la sesión (feature 1.11) ---

{
	var journal = new Journal();
	JournalGoal gold = journal.AddGoal(GoalKind.Collect, "Gold", 5);

	journal.Record(GoalKind.Collect, "Stone", 3);
	Check("diario: recolectar otra cosa no avanza el objetivo", gold.Progress == 0);

	journal.Record(GoalKind.Collect, "Gold", 4);
	var justDone = journal.Record(GoalKind.Collect, "Gold");
	Check("diario: al llegar a la meta se cumple y avisa una vez", gold.IsDone && justDone.Count == 1 && justDone[0] == gold);
	Check("diario: pasarse de la meta no vuelve a avisar", journal.Record(GoalKind.Collect, "Gold").Count == 0);
	Check("diario: pasarse de la meta queda en verde (excedido)", gold.IsExceeded);

	journal.SetTarget(gold, 10);
	Check("diario: subir la meta descuenta lo hecho (6 de 10, faltan 4)", gold.Progress == 6 && gold.Remaining == 4 && !gold.IsDone);

	JournalGoal same = journal.AddGoal(GoalKind.Collect, "Gold", 8);
	Check("diario: el mismo objetivo no se duplica, cambia la meta", same == gold && journal.Goals.Count == 1 && gold.Target == 8);

	Check("diario: el resumen cuenta todo lo de la sesión", journal.SessionTotal(GoalKind.Collect, "Stone") == 3 && journal.SessionTotal(GoalKind.Collect, "Gold") == 6);
	Check("diario: la meta mínima es 1", journal.AddGoal(GoalKind.Explore, "Salas", 0).Target == 1);
	Check("diario: se puede quitar un objetivo", journal.RemoveGoal(gold) && journal.Goals.Count == 1);
}

// --- Techo de las salas (feature 1.5) ---

{
	// Sala de 24 x 24 m (de -13 a 11), agujero de 6 x 6 m en el medio (de -4 a 2).
	var full = (-13f, -13f, 11f, 11f);
	var hole = (-4f, -4f, 2f, 2f);

	var withoutHole = RoomMath.CeilingPieces(full, hole, hasHole: false);
	Check("techo: sin tragaluz es una sola pieza que cubre todo", withoutHole.Count == 1 && withoutHole[0] == full);

	var withHole = RoomMath.CeilingPieces(full, hole, hasHole: true);
	float Area((float MinX, float MinZ, float MaxX, float MaxZ) r) => (r.MaxX - r.MinX) * (r.MaxZ - r.MinZ);
	float piecesArea = withHole.Sum(Area);

	Check("techo: con tragaluz son 4 piezas", withHole.Count == 4);
	Check("techo: las piezas suman el total menos el agujero", Math.Abs(piecesArea - (Area(full) - Area(hole))) < 0.001f);
	Check("techo: ninguna pieza tapa el centro del agujero",
		withHole.All(r => !(r.MinX < -1f && -1f < r.MaxX && r.MinZ < -1f && -1f < r.MaxZ)));
}

// --- Hotbar (spec 202b) ---

{
	var hotbar = new Hotbar();

	Check("hotbar: partida nueva con el pico en la casilla 1", hotbar.Get(0) == ItemCatalog.Pickaxe);
	Check("hotbar: partida nueva con la casilla 1 seleccionada", hotbar.Selected == 0 && hotbar.SelectedId == ItemCatalog.Pickaxe);
	Check("hotbar: partida nueva con las otras 5 vacías", Enumerable.Range(1, 5).All(i => hotbar.Get(i) == null));
}

{
	var hotbar = new Hotbar();
	hotbar.Select(3);

	Check("hotbar: se puede seleccionar una casilla vacía", hotbar.Selected == 3);
	Check("hotbar: con una casilla vacía la mano está vacía", hotbar.SelectedId == null);

	hotbar.Select(-1);
	hotbar.Select(Hotbar.Size);
	Check("hotbar: seleccionar fuera de rango no cambia nada", hotbar.Selected == 3);
}

{
	var hotbar = new Hotbar();
	hotbar.Assign(2, ItemCatalog.Food);

	Check("hotbar: asignar pone el ítem en esa casilla", hotbar.Get(2) == ItemCatalog.Food);
	Check("hotbar: SlotOf encuentra el ítem asignado", hotbar.SlotOf(ItemCatalog.Food) == 2);
	Check("hotbar: SlotOf de algo que no está es -1", hotbar.SlotOf(ItemCatalog.Water) == -1);

	hotbar.Assign(4, ItemCatalog.Food);
	Check("hotbar: reasignar mueve el ítem a la casilla nueva", hotbar.Get(4) == ItemCatalog.Food);
	Check("hotbar: reasignar no deja una copia en la casilla vieja", hotbar.Get(2) == null);

	hotbar.Assign(0, "Stone");
	Check("hotbar: asignar sobre una casilla ocupada la reemplaza", hotbar.Get(0) == "Stone");
	Check("hotbar: lo reemplazado sale de la hotbar", hotbar.SlotOf(ItemCatalog.Pickaxe) == -1);

	hotbar.Assign(Hotbar.Size, ItemCatalog.Water);
	Check("hotbar: asignar fuera de rango no hace nada", hotbar.SlotOf(ItemCatalog.Water) == -1);
}

{
	Check("hotbar: el pico siempre se puede usar", Hotbar.IsUsable(ItemCatalog.Pickaxe, 0, hasSword: false));
	Check("hotbar: la espada solo si ya se forjó", Hotbar.IsUsable(ItemCatalog.Sword, 0, hasSword: true) && !Hotbar.IsUsable(ItemCatalog.Sword, 0, hasSword: false));
	Check("hotbar: la comida solo si queda en la mochila", Hotbar.IsUsable(ItemCatalog.Food, 1, false) && !Hotbar.IsUsable(ItemCatalog.Food, 0, false));
	Check("hotbar: una casilla vacía no se puede usar", !Hotbar.IsUsable(null, 5, true));
}

{
	var hotbar = new Hotbar();
	hotbar.Assign(1, ItemCatalog.Sword);
	hotbar.Assign(5, "Coal");
	hotbar.Select(5);

	var list = hotbar.ToList();
	Check("hotbar: ToList tiene siempre 6 entradas", list.Count == Hotbar.Size);
	Check("hotbar: ToList usa \"\" para las vacías", list.Count == Hotbar.Size && list[2] == "" && list[0] == ItemCatalog.Pickaxe);

	var restored = Hotbar.FromList(list, hotbar.Selected);
	Check("hotbar: ida y vuelta conserva las casillas", restored.Get(1) == ItemCatalog.Sword && restored.Get(5) == "Coal" && restored.Get(2) == null);
	Check("hotbar: ida y vuelta conserva la seleccionada", restored.Selected == 5);

	Check("hotbar: guardado viejo (sin hotbar) carga una nueva", Hotbar.FromList(null, 0).Get(0) == ItemCatalog.Pickaxe);
	Check("hotbar: selección guardada fuera de rango queda en 0", Hotbar.FromList(list, 9).Selected == 0);
}

{
	var state = new WorldSaveState();
	state.Hotbar.Assign(2, ItemCatalog.Water);
	state.Hotbar.Select(2);

	string json = JsonSerializer.Serialize(state.ToDto(0, 0, 0));
	WorldSaveState restored = WorldSaveState.FromDto(JsonSerializer.Deserialize<WorldSaveData>(json));

	Check("hotbar: el guardado en JSON conserva la hotbar", restored.Hotbar.Get(2) == ItemCatalog.Water && restored.Hotbar.Selected == 2);

	restored.StartNextLevel();
	Check("hotbar: bajar de nivel conserva la hotbar", restored.Hotbar.Get(2) == ItemCatalog.Water);
}

// --- Lo que hace el clic según lo que hay en la mano (spec 202c) ---

{
	Check("mano: solo se mina con el pico", HandRules.CanMine(ItemCatalog.Pickaxe));
	Check("mano: con la espada, piedra o la mano vacía no se mina",
		!HandRules.CanMine(ItemCatalog.Sword) && !HandRules.CanMine("Stone") && !HandRules.CanMine(null));

	Check("mano: la comida y el agua no se blanden (se consumen)",
		!HandRules.IsSwung(ItemCatalog.Food) && !HandRules.IsSwung(ItemCatalog.Water));
	Check("mano: el pico, la espada, un material y la mano vacía sí golpean",
		HandRules.IsSwung(ItemCatalog.Pickaxe) && HandRules.IsSwung(ItemCatalog.Sword) && HandRules.IsSwung("Stone") && HandRules.IsSwung(null));

	const int pickaxe = 3, sword = 6, fist = 1;
	Check("mano: con el pico pega lo del pico", HandRules.CombatDamage(ItemCatalog.Pickaxe, pickaxe, sword, fist) == pickaxe);
	Check("mano: con la espada pega lo de la espada", HandRules.CombatDamage(ItemCatalog.Sword, pickaxe, sword, fist) == sword);
	Check("mano: la espada sin forjar pega como puño", HandRules.CombatDamage(ItemCatalog.Sword, pickaxe, 0, fist) == fist);
	Check("mano: con un material o la mano vacía pega como puño",
		HandRules.CombatDamage("Stone", pickaxe, sword, fist) == fist && HandRules.CombatDamage(null, pickaxe, sword, fist) == fist);
}

// --- Qué se ve en la mano (spec 202e) ---

{
	Check("en la mano: el pico se ve con el modelo de su nivel",
		HeldItemRules.ModelFor(ItemCatalog.Pickaxe, ToolTier.Basic, WeaponTier.None) == HeldModel.PickaxeBasic
		&& HeldItemRules.ModelFor(ItemCatalog.Pickaxe, ToolTier.Reinforced, WeaponTier.None) == HeldModel.PickaxeReinforced
		&& HeldItemRules.ModelFor(ItemCatalog.Pickaxe, ToolTier.Advanced, WeaponTier.None) == HeldModel.PickaxeAdvanced);
	Check("en la mano: la espada se ve con el modelo de su nivel",
		HeldItemRules.ModelFor(ItemCatalog.Sword, ToolTier.Basic, WeaponTier.Iron) == HeldModel.SwordIron
		&& HeldItemRules.ModelFor(ItemCatalog.Sword, ToolTier.Basic, WeaponTier.Gold) == HeldModel.SwordGold);
	Check("en la mano: la espada sin forjar no se ve", HeldItemRules.ModelFor(ItemCatalog.Sword, ToolTier.Basic, WeaponTier.None) == HeldModel.None);
	Check("en la mano: comida, agua y materiales son un cubito",
		HeldItemRules.ModelFor(ItemCatalog.Food, ToolTier.Basic, WeaponTier.None) == HeldModel.ItemCube
		&& HeldItemRules.ModelFor("Stone", ToolTier.Basic, WeaponTier.None) == HeldModel.ItemCube);
	Check("en la mano: la casilla vacía no muestra nada",
		HeldItemRules.ModelFor(null, ToolTier.Basic, WeaponTier.Gold) == HeldModel.None
		&& HeldItemRules.ModelFor("", ToolTier.Basic, WeaponTier.Gold) == HeldModel.None);
}

// --- Pasos (spec 203) ---

{
	float carried = 0.0f;
	Check("pasos: menos de un paso no suena", Footsteps.Advance(ref carried, 1.0f, 1.7f) == 0 && Math.Abs(carried - 1.0f) < 0.001f);
	Check("pasos: al completar el paso suena uno y guarda el resto",
		Footsteps.Advance(ref carried, 1.0f, 1.7f) == 1 && Math.Abs(carried - 0.3f) < 0.001f);

	float running = 0.0f;
	Check("pasos: una distancia larga da varios pasos", Footsteps.Advance(ref running, 5.2f, 1.7f) == 3 && Math.Abs(running - 0.1f) < 0.001f);

	float still = 0.5f;
	Check("pasos: quieto no suma nada", Footsteps.Advance(ref still, 0.0f, 1.7f) == 0 && Math.Abs(still - 0.5f) < 0.001f);
}

// --- IA: A* sobre la grilla (spec 207, clase 12) ---

{
	// Fila = z, columna = x. '.' piso, '#' pared que no se rompe, 'B' bloque que sí (cuesta blockCost).
	GridGraph GraphFrom(string[] map, float blockCost = 6.0f)
	{
		return new GridGraph(0, 0, map[0].Length - 1, map.Length - 1, (x, z) => map[z][x] switch
		{
			'#' => GridGraph.Blocked,
			'B' => blockCost,
			_ => 1.0f,
		});
	}

	System.Collections.Generic.List<GraphNode> PathIn(string[] map, (int X, int Z) from, (int X, int Z) to)
	{
		GridGraph graph = GraphFrom(map);
		return AStar.FindPath(graph, graph.GetNode(from.X, from.Z), graph.GetNode(to.X, to.Z));
	}

	bool IsContinuous(System.Collections.Generic.List<GraphNode> path)
	{
		for (int i = 1; i < path.Count; i++)
		{
			if (Math.Abs(path[i].X - path[i - 1].X) > 1 || Math.Abs(path[i].Z - path[i - 1].Z) > 1)
			{
				return false;
			}
		}

		return true;
	}

	bool Contains(System.Collections.Generic.List<GraphNode> path, int x, int z)
	{
		return path.Exists(node => node.X == x && node.Z == z);
	}

	var straight = PathIn(new[] { "....." }, (0, 0), (4, 0));
	Check("A*: en un pasillo recto el camino son las 5 celdas en orden",
		straight.Count == 5 && straight[0].X == 0 && straight[4].X == 4 && IsContinuous(straight));

	var diagonal = PathIn(new[] { "...", "...", "..." }, (0, 0), (2, 2));
	Check("A*: en campo abierto va en diagonal (3 celdas, no 5)", diagonal.Count == 3);

	string[] wall =
	{
		".....",
		"..#..",
		"..#..",
		"..#..",
		".....",
	};
	var around = PathIn(wall, (0, 2), (4, 2));
	Check("A*: rodea la pared y llega", around.Count > 0 && around[^1].X == 4 && around[^1].Z == 2 && IsContinuous(around));
	Check("A*: el camino no pisa la pared", !Contains(around, 2, 1) && !Contains(around, 2, 2) && !Contains(around, 2, 3));

	Check("A*: no corta esquinas (diagonal con los dos costados tapados)",
		PathIn(new[] { ".#", "#." }, (0, 0), (1, 1)).Count == 0);

	string[] closed =
	{
		".....",
		".###.",
		".#.#.",
		".###.",
		".....",
	};
	Check("A*: si la meta está encerrada no hay camino", PathIn(closed, (0, 0), (2, 2)).Count == 0);

	string[] shortDetour =
	{
		".....",
		"..B..",
		".....",
	};
	Check("A*: si rodear es corto, rodea el bloque en vez de romperlo", !Contains(PathIn(shortDetour, (0, 1), (4, 1)), 2, 1));

	string[] longDetour =
	{
		".B.",
		".B.",
		".B.",
		".B.",
		".B.",
		".B.",
		"...",
	};
	Check("A*: si rodear es muy largo, pasa rompiendo el bloque", Contains(PathIn(longDetour, (0, 0), (2, 0)), 1, 0));

	Check("A*: la heurística es la distancia euclidiana (3-4-5)",
		Math.Abs(AStar.Heuristic(new GraphNode(0, 0, 1), new GraphNode(3, 4, 1)) - 5.0f) < 0.001f);

	Check("A*: el inicio queda con g = 0 y la meta con el costo del camino",
		straight[0].GValue == 0.0f && Math.Abs(straight[4].GValue - 4.0f) < 0.001f);
}

// --- IA: árbol de decisión (spec 207, clase 13) ---

{
	// El ejemplo de la clase: perseguir si Pac-Man es visible, o si está cerca Y quedan menos de 15 pellets.
	var chase = new ActionNode<(bool Visible, bool Near, int Pellets)>("Chase");
	var roam = new ActionNode<(bool Visible, bool Near, int Pellets)>("Roam");

	var pellets = new DoubleDecision<(bool Visible, bool Near, int Pellets)>(s => s.Pellets, double.MinValue, 14) { YesNode = chase, NoNode = roam };
	var near = new ObjectDecision<(bool Visible, bool Near, int Pellets)>(s => s.Near) { YesNode = pellets, NoNode = roam };
	var root = new ObjectDecision<(bool Visible, bool Near, int Pellets)>(s => s.Visible) { YesNode = chase, NoNode = near };

	Check("árbol: el recorrido de la diapositiva (no visible, cerca, 5 pellets) da Chase", root.Decide((false, true, 5)).Name == "Chase");
	Check("árbol: visible da Chase aunque esté lejos", root.Decide((true, false, 99)).Name == "Chase");
	Check("árbol: cerca pero con muchos pellets da Roam", root.Decide((false, true, 20)).Name == "Roam");
	Check("árbol: ni visible ni cerca da Roam", root.Decide((false, false, 1)).Name == "Roam");
	Check("árbol: una hoja se devuelve a sí misma", chase.Decide((false, false, 0)) == chase);
}

// --- RoomMath.RoomOfCell (spec 207: el grafo sabe dónde hay piso) ---

Check("sala de la celda: -6 y 5 son de la sala 0", RoomMath.RoomOfCell(-6, 12) == 0 && RoomMath.RoomOfCell(5, 12) == 0);
Check("sala de la celda: 6 ya es la sala 1 y 18 la 2", RoomMath.RoomOfCell(6, 12) == 1 && RoomMath.RoomOfCell(18, 12) == 2);
Check("sala de la celda: -7 es la sala -1 y -18 también", RoomMath.RoomOfCell(-7, 12) == -1 && RoomMath.RoomOfCell(-18, 12) == -1);

Console.WriteLine();
Console.WriteLine($"{total - failures}/{total} tests OK");

return failures == 0 ? 0 : 1;
