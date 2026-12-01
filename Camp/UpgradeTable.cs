using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Mejoras de la estación (GDD 2.1.4: picos, armas y antorchas), la trampa que se fabrica ahí
/// y los costos de construir. Los datos salen de Data/Upgrades, Data/Weapons y Data/Lights.
/// </summary>
public static class UpgradeTable
{
	// Nombres de las líneas de mejora (filas del menú; el diario los usa como "qué mejorar").
	public const string PickaxeLine = "Pico";
	public const string WeaponLine = "Arma";
	public const string LightLine = "Antorchas";
	public const string CampLine = "Campamento";

	public static readonly string[] Lines = { PickaxeLine, WeaponLine, LightLine, CampLine };

	// No es una mejora (no sube de nivel): fila de fabricar, fuera de Lines.
	public const string TrapLine = "Trampa de pinchos";

	public const int DefenseStoneCost = 2;

	public const int TorchCoalCost = 1;

	// Trampa de pinchos: el hierro hace que no sea gratis llenar el campamento de trampas.
	public static readonly IReadOnlyDictionary<string, int> TrapCost = new Dictionary<string, int>
	{
		[ItemCatalog.IdOf(MineralType.Iron)] = 2,
		[ItemCatalog.IdOf(MineralType.Stone)] = 2,
	};

	private static readonly Dictionary<string, int> NoCost = new();

	// Siguiente nivel del pico y su costo (ítem → cantidad). false si ya está al máximo.
	public static bool TryGetNext(ToolTier current, out ToolTier next, out IReadOnlyDictionary<string, int> cost)
	{
		// Sin pico se mejora igual que desde el básico.
		UpgradeRecipe recipe = GameData.UpgradeFrom(current == ToolTier.None ? ToolTier.Basic : current);

		if (recipe == null)
		{
			next = current;
			cost = NoCost;
			return false;
		}

		next = recipe.To;
		cost = recipe.CostByItemId();
		return true;
	}

	// Las filas del menú, en orden: pico, arma, antorchas, campamento y la trampa.
	public static List<UpgradeOption> Options(PlayerEquipment equipment)
	{
		return new List<UpgradeOption>
		{
			PickaxeOption(equipment.Tool),
			WeaponOption(equipment.Weapon),
			LightOption(equipment.LightLevel),
			CampOption(WorldState.Instance?.CampLevel ?? 1),
			TrapOption(WorldState.Instance?.GetItemCount(ItemCatalog.Trap) ?? 0),
		};
	}

	// Gasta los minerales y aplica la mejora. El mensaje dice qué pasó.
	public static bool TryBuy(UpgradeOption option, PlayerEquipment equipment, out string message)
	{
		if (option.IsMax)
		{
			message = $"{option.Current} ya está al máximo";
			return false;
		}

		if (WorldState.Instance == null || !WorldState.Instance.TrySpend(option.Cost))
		{
			message = $"Te faltan materiales: {FormatMissing(option.Cost)}";
			return false;
		}

		option.Apply(equipment);
		message = option.IsCraft ? $"Fabricaste: {option.Title}" : $"¡Mejoraste a {option.Next}!";
		return true;
	}

	public static string FormatCost(IReadOnlyDictionary<string, int> cost)
	{
		return string.Join(", ", cost.Select(entry => $"{entry.Value} {ItemCatalog.DisplayName(entry.Key)}"));
	}

	public static string FormatMissing(IReadOnlyDictionary<string, int> cost)
	{
		var missing = cost
			.Select(entry => (entry.Key, Missing: entry.Value - (WorldState.Instance?.GetItemCount(entry.Key) ?? 0)))
			.Where(entry => entry.Missing > 0)
			.Select(entry => $"{entry.Missing} {ItemCatalog.DisplayName(entry.Key)}");

		return string.Join(", ", missing);
	}

	private static UpgradeOption PickaxeOption(ToolTier current)
	{
		string currentName = ItemCatalog.ToolName(current);

		if (!TryGetNext(current, out ToolTier next, out var cost))
		{
			return new UpgradeOption(PickaxeLine, currentName, "", NoCost, _ => false);
		}

		return new UpgradeOption(PickaxeLine, currentName, ItemCatalog.ToolName(next), cost, equipment => equipment.UpgradeTo(next));
	}

	private static UpgradeOption WeaponOption(WeaponTier current)
	{
		string currentName = GameData.Weapon(current)?.DisplayName ?? "Sin arma";
		WeaponDefinition next = GameData.NextWeapon(current);

		if (next == null)
		{
			return new UpgradeOption(WeaponLine, currentName, "", NoCost, _ => false);
		}

		return new UpgradeOption(WeaponLine, currentName, next.DisplayName, next.CostByItemId(), equipment => equipment.UpgradeWeaponTo(next.Tier));
	}

	private static UpgradeOption LightOption(int currentLevel)
	{
		string currentName = GameData.Light(currentLevel)?.DisplayName ?? "Antorchas";
		LightDefinition next = GameData.Light(currentLevel + 1);

		if (next == null)
		{
			return new UpgradeOption(LightLine, currentName, "", NoCost, _ => false);
		}

		return new UpgradeOption(LightLine, currentName, next.DisplayName, next.CostByItemId(), equipment => equipment.UpgradeLightTo(next.Level));
	}

	// Se fabrica las veces que se quiera: gasta TrapCost y entra 1 trampa a la mochila.
	// Cabe siempre, porque se gastan más ítems de los que entran.
	private static UpgradeOption TrapOption(int owned)
	{
		return new UpgradeOption(TrapLine, $"Tienes {owned}", "+1 trampa", TrapCost,
			_ => WorldState.Instance?.TryAddItem(ItemCatalog.Trap) == true, isCraft: true);
	}

	// El campamento no es equipo del jugador: el nivel se guarda directo en WorldState.
	private static UpgradeOption CampOption(int currentLevel)
	{
		CampDefinition current = GameData.Camp(currentLevel);
		CampDefinition next = GameData.Camp(currentLevel + 1);
		string currentName = current != null ? $"{current.DisplayName} ({current.MaxHealth} vida)" : "Campamento";

		if (next == null)
		{
			return new UpgradeOption(CampLine, currentName, "", NoCost, _ => false);
		}

		string nextName = $"{next.DisplayName} ({next.MaxHealth} vida)";

		return new UpgradeOption(CampLine, currentName, nextName, next.CostByItemId(), _ =>
		{
			if (WorldState.Instance == null)
			{
				return false;
			}

			WorldState.Instance.CampLevel = next.Level;
			return true;
		});
	}
}
