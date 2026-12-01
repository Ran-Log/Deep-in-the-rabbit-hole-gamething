using System.Collections.Generic;
using Godot;

/// <summary>
/// Cómo se muestra un ítem en la UI (mochila y hotbar): su ícono y su nombre. Sin archivos en
/// disco: los minerales usan la textura de su bloque (MineralTextureFactory); el pico, la espada
/// y la trampa se dibujan en pixel art desde un patrón de texto (el pico y la espada, con el color de su nivel).
/// </summary>
public static class ItemDisplay
{
	private const int IconSize = 16;

	// Cada carácter es un píxel: H = cabeza o filo, S = mango, G = guarda y pomo, '.' = vacío.
	private static readonly string[] PickaxePattern =
	{
		"................",
		"..HHHHHHHHHHHH..",
		".HHHHHHHHHHHHHH.",
		".HH....SS....HH.",
		".H.....SS.....H.",
		".......SS.......",
		".......SS.......",
		".......SS.......",
		".......SS.......",
		".......SS.......",
		".......SS.......",
		".......SS.......",
		".......SS.......",
		".......SS.......",
		"................",
		"................",
	};

	private static readonly string[] SwordPattern =
	{
		"................",
		".......HH.......",
		"......HHHH......",
		"......HHHH......",
		"......HHHH......",
		"......HHHH......",
		"......HHHH......",
		"......HHHH......",
		"......HHHH......",
		"......HHHH......",
		"...GGGGGGGGGG...",
		"...GGGGGGGGGG...",
		".......SS.......",
		".......SS.......",
		"......GGGG......",
		"................",
	};

	// Pinchos (H) sobre una base (G) de madera (S).
	private static readonly string[] TrapPattern =
	{
		"................",
		"................",
		"................",
		"................",
		"..H...H..H...H..",
		"..H...H..H...H..",
		".HHH.HHHHHH.HHH.",
		".HHH.HHHHHH.HHH.",
		"GGGGGGGGGGGGGGGG",
		"GGGGGGGGGGGGGGGG",
		"SSSSSSSSSSSSSSSS",
		"SSSSSSSSSSSSSSSS",
		"................",
		"................",
		"................",
		"................",
	};

	private static readonly Color SpikeColor = new Color(0.75f, 0.75f, 0.78f);
	private static readonly Color HandleColor = new Color(0.45f, 0.3f, 0.16f);
	private static readonly Color GuardColor = new Color(0.25f, 0.22f, 0.2f);
	private static readonly Color FoodColor = new Color(0.85f, 0.55f, 0.25f);
	private static readonly Color WaterColor = new Color(0.25f, 0.5f, 0.85f);

	// El color de la cabeza del pico sale del material de su mejora (Data/Upgrades: piedra, hierro).
	private static readonly Dictionary<ToolTier, Color> PickaxeHeads = new()
	{
		{ ToolTier.Basic, new Color(0.5f, 0.42f, 0.34f) },
		{ ToolTier.Reinforced, new Color(0.6f, 0.6f, 0.6f) },
		{ ToolTier.Advanced, new Color(0.82f, 0.84f, 0.9f) },
	};

	private static readonly Dictionary<WeaponTier, Color> SwordBlades = new()
	{
		{ WeaponTier.Iron, new Color(0.82f, 0.84f, 0.9f) },
		{ WeaponTier.Gold, new Color(0.95f, 0.78f, 0.25f) },
	};

	private static readonly Dictionary<string, Texture2D> iconCache = new();

	/// <summary>
	/// El ícono de <paramref name="itemId"/>. El pico y la espada se dibujan según su nivel
	/// actual. null si es una casilla vacía.
	/// </summary>
	public static Texture2D Icon(string itemId, ToolTier tool, WeaponTier weapon)
	{
		if (itemId == null)
		{
			return null;
		}

		if (System.Enum.TryParse(itemId, out MineralType mineral))
		{
			return MineralTextureFactory.GetBlockIcon(mineral);
		}

		return itemId switch
		{
			ItemCatalog.Pickaxe => Cached($"pickaxe_{tool}", () => FromPattern(PickaxePattern, PickaxeHeads.GetValueOrDefault(tool, PickaxeHeads[ToolTier.Basic]))),
			// Sin espada forjada se dibuja la de hierro (la casilla sale en gris igual).
			ItemCatalog.Sword => Cached($"sword_{weapon}", () => FromPattern(SwordPattern, SwordBlades.GetValueOrDefault(weapon, SwordBlades[WeaponTier.Iron]))),
			ItemCatalog.Water => Cached("water", () => Flat(WaterColor)),
			ItemCatalog.Trap => Cached("trap", () => FromPattern(TrapPattern, SpikeColor)),
			_ => Cached("food", () => Flat(FoodColor)),
		};
	}

	/// <summary>El nombre para mostrar; el pico y la espada incluyen su nivel ("Pico reforzado").</summary>
	public static string Name(string itemId, ToolTier tool, WeaponTier weapon)
	{
		return itemId switch
		{
			null => "Mano vacía",
			ItemCatalog.Pickaxe => ItemCatalog.ToolName(tool),
			ItemCatalog.Sword => GameData.Weapon(weapon)?.DisplayName ?? "Espada (sin forjar)",
			_ => ItemCatalog.DisplayName(itemId),
		};
	}

	private static Texture2D Cached(string key, System.Func<Texture2D> create)
	{
		if (!iconCache.TryGetValue(key, out Texture2D texture))
		{
			texture = create();
			iconCache[key] = texture;
		}

		return texture;
	}

	private static Texture2D FromPattern(string[] pattern, Color headColor)
	{
		Image image = Image.CreateEmpty(IconSize, IconSize, false, Image.Format.Rgba8);

		for (int y = 0; y < IconSize; y++)
		{
			for (int x = 0; x < IconSize; x++)
			{
				Color color = pattern[y][x] switch
				{
					'H' => headColor,
					'S' => HandleColor,
					'G' => GuardColor,
					_ => Colors.Transparent,
				};

				image.SetPixel(x, y, color);
			}
		}

		return ImageTexture.CreateFromImage(image);
	}

	private static Texture2D Flat(Color color)
	{
		Image image = Image.CreateEmpty(IconSize, IconSize, false, Image.Format.Rgba8);
		image.Fill(color);
		return ImageTexture.CreateFromImage(image);
	}
}
