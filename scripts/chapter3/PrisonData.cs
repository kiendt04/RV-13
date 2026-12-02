using Godot;
using System.Collections.Generic;

/// <summary>
/// Danh sách vật phẩm, màu biểu tượng & công thức chế tạo cho Chương 3.
/// </summary>
public static class PrisonData
{
	public record ItemMeta(string ShortName, Color BadgeColor);

	public record CraftingRecipe(
		string OutputId,
		string OutputName,
		string ShortEffect,
		Dictionary<string, int> Ingredients
	);

	public static readonly Dictionary<string, ItemMeta> Items = new()
	{
		["martial_arts_book"] = new("Sách luyện võ", new Color(0.78f, 0.36f, 0.28f)),
		["toothbrush"] = new("Bàn chải", new Color(0.45f, 0.78f, 0.92f)),
		["spoon"] = new("Thìa kim loại", new Color(0.75f, 0.8f, 0.86f)),
		["wire"] = new("Dây điện", new Color(0.92f, 0.52f, 0.28f)),
		["rag"] = new("Giẻ lau", new Color(0.72f, 0.7f, 0.62f)),
		["chemical"] = new("Hóa chất", new Color(0.35f, 0.88f, 0.62f)),
		["prison_map"] = new("Sơ đồ TT-01", new Color(0.28f, 0.72f, 0.95f)),
		["vent_keycard"] = new("Thẻ thông gió", new Color(0.96f, 0.8f, 0.28f)),
		["lockpick"] = new("Bộ mở khóa", new Color(0.55f, 0.85f, 0.98f)),
		["grapple"] = new("Móc leo", new Color(0.95f, 0.68f, 0.32f)),
		["smoke_bomb"] = new("Bình khói", new Color(0.68f, 0.52f, 0.92f))
	};

	public static readonly List<CraftingRecipe> Recipes = new()
	{
		new CraftingRecipe(
			"lockpick",
			"Bộ mở khóa",
			"Mở cửa Phòng y tế",
			new Dictionary<string, int> { ["toothbrush"] = 1, ["spoon"] = 1 }
		),
		new CraftingRecipe(
			"grapple",
			"Móc leo",
			"Leo lên Khu Thông gió",
			new Dictionary<string, int> { ["wire"] = 1, ["spoon"] = 1 }
		),
		new CraftingRecipe(
			"smoke_bomb",
			"Bình khói",
			"Thoát thân khi gặp lính",
			new Dictionary<string, int> { ["chemical"] = 1, ["rag"] = 1 }
		)
	};

	public static string GetItemName(string id)
		=> Items.TryGetValue(id, out ItemMeta meta) ? meta.ShortName : id;

	public static Color GetItemColor(string id)
		=> Items.TryGetValue(id, out ItemMeta meta) ? meta.BadgeColor : new Color(0.6f, 0.6f, 0.65f);
}
