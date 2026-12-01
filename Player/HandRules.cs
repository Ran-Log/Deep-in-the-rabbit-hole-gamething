/// <summary>
/// Qué hace el clic según lo que el jugador tiene en la mano (spec 202c, GDD 2.1.7: "usa su
/// herramienta o arma equipada"). Lógica pura: recibe el ítem y los daños, no consulta nodos.
/// </summary>
public static class HandRules
{
	/// <summary>Solo el pico rompe bloques.</summary>
	public static bool CanMine(string itemInHand)
	{
		return itemInHand == ItemCatalog.Pickaxe;
	}

	/// <summary>Si el clic golpea. La comida y el agua no se blanden: se consumen (EatComponent).</summary>
	public static bool IsSwung(string itemInHand)
	{
		return !ItemCatalog.IsConsumable(itemInHand);
	}

	/// <summary>
	/// El daño de un golpe a un enemigo. La espada sin forjar (<paramref name="weaponDamage"/> = 0),
	/// un material o la mano vacía pegan como puño.
	/// </summary>
	public static int CombatDamage(string itemInHand, int pickaxeDamage, int weaponDamage, int fistDamage)
	{
		return itemInHand switch
		{
			ItemCatalog.Pickaxe => pickaxeDamage,
			ItemCatalog.Sword when weaponDamage > 0 => weaponDamage,
			_ => fistDamage,
		};
	}
}
