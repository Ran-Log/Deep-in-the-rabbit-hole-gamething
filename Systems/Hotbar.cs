using System.Collections.Generic;

/// <summary>
/// Las 6 casillas de la hotbar (spec 202b). Cada casilla guarda el id de un ítem
/// (ItemCatalog) o nada (null). Lógica pura: no sabe de Godot ni de la mochila.
/// </summary>
public sealed class Hotbar
{
	public const int Size = 6;

	// En el guardado (JSON) una casilla vacía va como "" en vez de null.
	private const string EmptySlot = "";

	private readonly string[] slots = new string[Size];

	/// <summary>Partida nueva: el pico en la casilla 0, seleccionada; el resto vacías.</summary>
	public Hotbar()
	{
		slots[0] = ItemCatalog.Pickaxe;
	}

	public int Selected { get; private set; }

	/// <summary>El id de la casilla seleccionada, o null si está vacía (mano vacía).</summary>
	public string SelectedId => slots[Selected];

	/// <summary>El id de la casilla <paramref name="slot"/>, o null si está vacía o no existe.</summary>
	public string Get(int slot)
	{
		return IsInRange(slot) ? slots[slot] : null;
	}

	/// <summary>Selecciona la casilla (aunque esté vacía). Fuera de rango no hace nada.</summary>
	public void Select(int slot)
	{
		if (IsInRange(slot))
		{
			Selected = slot;
		}
	}

	/// <summary>
	/// Pone <paramref name="itemId"/> en la casilla. Si ya estaba en otra, se mueve (nunca hay
	/// dos casillas con lo mismo). Lo que había en la casilla sale de la hotbar.
	/// Fuera de rango no hace nada.
	/// </summary>
	public void Assign(int slot, string itemId)
	{
		if (!IsInRange(slot))
		{
			return;
		}

		int previous = SlotOf(itemId);

		if (previous >= 0)
		{
			slots[previous] = null;
		}

		slots[slot] = itemId;
	}

	/// <summary>En qué casilla está <paramref name="itemId"/>, o -1 si no está.</summary>
	public int SlotOf(string itemId)
	{
		return itemId == null ? -1 : System.Array.IndexOf(slots, itemId);
	}

	/// <summary>
	/// Si lo de una casilla se puede usar ahora: el pico siempre; la espada si ya se forjó;
	/// lo demás si queda al menos 1 en la mochila. Una casilla vacía (null), no.
	/// </summary>
	public static bool IsUsable(string itemId, int countInBackpack, bool hasSword)
	{
		return itemId switch
		{
			null => false,
			ItemCatalog.Pickaxe => true,
			ItemCatalog.Sword => hasSword,
			_ => countInBackpack > 0,
		};
	}

	/// <summary>Para el guardado: siempre 6 entradas, "" en las casillas vacías.</summary>
	public List<string> ToList()
	{
		var list = new List<string>(Size);

		foreach (string id in slots)
		{
			list.Add(id ?? EmptySlot);
		}

		return list;
	}

	/// <summary>
	/// Desde el guardado. Si <paramref name="saved"/> es null o no trae 6 entradas (partida
	/// guardada antes de la hotbar), es una hotbar nueva. Una selección fuera de rango queda en 0.
	/// </summary>
	public static Hotbar FromList(List<string> saved, int selected)
	{
		var hotbar = new Hotbar();

		if (saved == null || saved.Count != Size)
		{
			return hotbar;
		}

		for (int i = 0; i < Size; i++)
		{
			hotbar.slots[i] = string.IsNullOrEmpty(saved[i]) ? null : saved[i];
		}

		hotbar.Select(selected);
		return hotbar;
	}

	private static bool IsInRange(int slot)
	{
		return slot >= 0 && slot < Size;
	}
}
