/// <summary>Qué se ve en la mano del jugador (spec 202e).</summary>
public enum HeldModel
{
	None,
	PickaxeBasic,
	PickaxeReinforced,
	PickaxeAdvanced,
	SwordIron,
	SwordGold,
	// Comida, agua o un material: un cubito con su ícono.
	ItemCube,
}

/// <summary>
/// Qué modelo va en la mano según lo que hay en la casilla seleccionada y los niveles del
/// equipo. Lógica pura: recibe los datos, no consulta nodos.
/// </summary>
public static class HeldItemRules
{
	public static HeldModel ModelFor(string itemInHand, ToolTier tool, WeaponTier weapon)
	{
		return itemInHand switch
		{
			null or "" => HeldModel.None,
			ItemCatalog.Pickaxe => PickaxeFor(tool),
			ItemCatalog.Sword => SwordFor(weapon),
			_ => HeldModel.ItemCube,
		};
	}

	private static HeldModel PickaxeFor(ToolTier tool)
	{
		return tool switch
		{
			ToolTier.Reinforced => HeldModel.PickaxeReinforced,
			ToolTier.Advanced => HeldModel.PickaxeAdvanced,
			_ => HeldModel.PickaxeBasic,
		};
	}

	// Sin espada forjada no hay nada que sostener: la mano queda vacía.
	private static HeldModel SwordFor(WeaponTier weapon)
	{
		return weapon switch
		{
			WeaponTier.Iron => HeldModel.SwordIron,
			WeaponTier.Gold => HeldModel.SwordGold,
			_ => HeldModel.None,
		};
	}
}
