using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// HUD Chương 3 (gọn gàng, không trùng lặp nút ở TopBar):
/// - TopBar: chỉ hiện Ngày/Ca/Khu vực + 4 chỉ số.
/// - Khung Nhiệm Vụ (QuestBox): khung riêng góc trên trái + nút [Đổi mục tiêu].
/// - Mini-map góc trên phải: bấm vào để mở Bản đồ 7 khu.
/// - Nút Kho đồ góc dưới phải cạnh nút Tương tác (tự báo vàng khi đủ đồ chế tạo).
/// </summary>
public partial class PrisonHud : CanvasLayer
{
	public event Action AreaMapRequested;
	public event Action<int> GoalSelected;
	public event Action ItemCrafted;

	private static readonly (string Id, string ShortLabel, Vector2 Pos)[] MiniMapNodes =
	{
		("cell", "1.Lim", new Vector2(6, 6)),
		("canteen", "2.Ăn", new Vector2(42, 6)),
		("yard", "3.Sân", new Vector2(78, 6)),
		("laundry", "4.Giặt", new Vector2(78, 26)),
		("infirmary", "5.Y tế", new Vector2(42, 26)),
		("solitary", "6.Biệt", new Vector2(6, 26)),
		("vents", "7.Nóc", new Vector2(42, 46))
	};

	private Label _timeAreaLabel;
	private Label _statsLabel;
	private Label _questTitle;
	private Label _questStep;
	private Button _btnGoals;
	private Button _btnBagBottom;
	private PanelContainer _miniMapPanel;
	private Control _miniMapCanvas;
	private PanelContainer _questBox;

	private PanelContainer _craftPanel;
	private GridContainer _inventoryGrid;
	private Label _emptyInvLabel;
	private Label _itemDetailLabel;
	private VBoxContainer _recipeList;
	private Label _craftStatusLabel;

	private PanelContainer _goalsPanel;
	private VBoxContainer _goalsList;

	private string _currentAreaId = "cell";
	private int _trackedGoal = 0;

	public bool IsPopupOpen => _craftPanel.Visible || _goalsPanel.Visible;

	public override void _Ready()
	{
		_timeAreaLabel = GetNode<Label>("TopBar/Margin/VBox/TimeAreaLabel");
		_statsLabel = GetNode<Label>("TopBar/Margin/VBox/StatsLabel");
		_questBox = GetNode<PanelContainer>("QuestBox");
		_questTitle = GetNode<Label>("QuestBox/Margin/VBox/HeaderRow/QuestTitle");
		_questStep = GetNode<Label>("QuestBox/Margin/VBox/QuestStep");
		_btnGoals = GetNode<Button>("QuestBox/Margin/VBox/HeaderRow/BtnGoals");
		_btnBagBottom = GetNode<Button>("BtnBagBottom");
		_miniMapPanel = GetNode<PanelContainer>("MiniMapPanel");
		_miniMapCanvas = GetNode<Control>("MiniMapPanel/MiniMapCanvas");

		_craftPanel = GetNode<PanelContainer>("CraftPanel");
		_inventoryGrid = GetNode<GridContainer>("CraftPanel/Margin/VBox/Columns/LeftInv/Scroll/InventoryGrid");
		_emptyInvLabel = GetNode<Label>("CraftPanel/Margin/VBox/Columns/LeftInv/EmptyInvLabel");
		_itemDetailLabel = GetNode<Label>("CraftPanel/Margin/VBox/Columns/LeftInv/ItemDetailLabel");
		_recipeList = GetNode<VBoxContainer>("CraftPanel/Margin/VBox/Columns/RightCraft/RecipeList");
		_craftStatusLabel = GetNode<Label>("CraftPanel/Margin/VBox/CraftStatusLabel");
		GetNode<Button>("CraftPanel/Margin/VBox/Footer/BtnCloseCraft").Pressed += ClosePopups;

		_goalsPanel = GetNode<PanelContainer>("GoalsPanel");
		_goalsList = GetNode<VBoxContainer>("GoalsPanel/Margin/VBox/GoalsList");
		GetNode<Button>("GoalsPanel/Margin/VBox/BtnCloseGoals").Pressed += ClosePopups;

		_btnBagBottom.Pressed += ToggleCraftPanel;
		_btnGoals.Pressed += ToggleGoalsPanel;
		GetNode<Button>("MiniMapPanel/BtnOpenMiniMap").Pressed += OpenMapFromHud;

		_craftPanel.Visible = false;
		_goalsPanel.Visible = false;
	}

	public override void _Process(double delta)
	{
		bool hideFloatingUi = IsPopupOpen
			|| DialogueBox.Instance?.IsOpen == true
			|| InspectOverlay.Instance?.IsOpen == true
			|| PauseMenu.Instance?.IsPaused == true;

		_btnBagBottom.Visible = !hideFloatingUi;
		_miniMapPanel.Visible = !hideFloatingUi;
		_questBox.Visible = !hideFloatingUi;
	}

	public int GetActiveGoalNumber()
	{
		if (_trackedGoal is >= 1 and <= 4) return _trackedGoal;

		GameState gs = GameState.Instance;
		if (!gs.IsAreaUnlocked("yard") || !gs.IsAreaUnlocked("laundry")) return 1;
		if (!gs.HasItem("prison_map")) return 2;
		if (!gs.HasItem("vent_keycard") || !gs.HasItem("grapple")) return 3;
		return 4;
	}

	public PrisonQuestAdvisor.GoalAdvice GetCurrentAdvice()
		=> PrisonQuestAdvisor.GetAdvice(GameState.Instance, _currentAreaId, GetActiveGoalNumber());

	public void RefreshHud(string areaId, string areaTitle)
	{
		_currentAreaId = areaId;
		GameState gs = GameState.Instance;
		string shiftText = gs.CurrentShift switch
		{
			GameState.Shift.Morning => "SÁNG",
			GameState.Shift.Afternoon => "CHIỀU",
			_ => "TỐI (Giới nghiêm)"
		};

		_timeAreaLabel.Text = $"Ngày {gs.CurrentDay} • {shiftText} | {areaTitle}";
		_statsLabel.Text =
			$"Thể lực: {gs.Strength}   |   Mưu trí: {gs.Wits}   |   Ảnh hưởng: {gs.Influence}   |   Ngầm: {gs.StealthSkill}";

		PrisonQuestAdvisor.GoalAdvice advice = GetCurrentAdvice();
		_questTitle.Text = advice.GoalHeader;
		_questStep.Text = $"▶ {advice.StepText}";

		int totalItems = 0;
		foreach (int count in gs.Inventory.Values) totalItems += count;
		_btnBagBottom.Text = advice.HighlightBag ? $"Kho đồ (!)\nChế tạo ({totalItems})" : $"Kho đồ\n({totalItems})";
		_btnBagBottom.AddThemeColorOverride("font_color",
			advice.HighlightBag ? new Color(1.0f, 0.9f, 0.35f) : Colors.White);

		RedrawMiniMap();
	}

	private void RedrawMiniMap()
	{
		foreach (Node child in _miniMapCanvas.GetChildren()) child.QueueFree();

		GameState gs = GameState.Instance;
		foreach ((string id, string label, Vector2 pos) in MiniMapNodes)
		{
			bool isCurrent = id == _currentAreaId;
			bool unlocked = gs.IsAreaUnlocked(id);

			Color bgColor = isCurrent
				? new Color(0.95f, 0.78f, 0.25f)
				: unlocked
					? new Color(0.24f, 0.62f, 0.45f)
					: new Color(0.22f, 0.25f, 0.3f);

			ColorRect roomRect = new()
			{
				Position = pos,
				Size = new Vector2(32, 16),
				Color = bgColor,
				MouseFilter = Control.MouseFilterEnum.Ignore
			};

			Label lbl = new()
			{
				Position = Vector2.Zero,
				Size = new Vector2(32, 16),
				Text = label,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			lbl.AddThemeFontSizeOverride("font_size", 7);
			lbl.AddThemeColorOverride("font_color", isCurrent ? new Color(0.08f, 0.08f, 0.1f) : Colors.White);

			roomRect.AddChild(lbl);
			_miniMapCanvas.AddChild(roomRect);
		}
	}

	private void OpenMapFromHud()
	{
		ClosePopups();
		AreaMapRequested?.Invoke();
	}

	public void ClosePopups()
	{
		_craftPanel.Visible = false;
		_goalsPanel.Visible = false;
	}

	private void ToggleCraftPanel()
	{
		bool open = !_craftPanel.Visible;
		_goalsPanel.Visible = false;
		_craftPanel.Visible = open;
		_craftStatusLabel.Text = string.Empty;
		if (open) RefreshCraftPanel();
	}

	private void ToggleGoalsPanel()
	{
		bool open = !_goalsPanel.Visible;
		_craftPanel.Visible = false;
		_goalsPanel.Visible = open;
		if (open) RefreshGoalsPanel();
	}

	private void RefreshCraftPanel()
	{
		GameState gs = GameState.Instance;
		_itemDetailLabel.Text = "Bấm vào món đồ để xem công dụng.";

		foreach (Node child in _inventoryGrid.GetChildren()) child.QueueFree();
		int itemCount = 0;

		foreach (KeyValuePair<string, int> kv in gs.Inventory)
		{
			if (kv.Value <= 0) continue;
			itemCount++;
			_inventoryGrid.AddChild(CreateItemTile(kv.Key, kv.Value));
		}

		_emptyInvLabel.Visible = itemCount == 0;
		_inventoryGrid.Visible = itemCount > 0;

		foreach (Node child in _recipeList.GetChildren()) child.QueueFree();

		foreach (PrisonData.CraftingRecipe recipe in PrisonData.Recipes)
		{
			_recipeList.AddChild(CreateRecipeRow(recipe, gs));
		}
	}

	private Button CreateItemTile(string itemId, int amount)
	{
		Button tile = new()
		{
			CustomMinimumSize = new Vector2(92, 42),
			FocusMode = Control.FocusModeEnum.None
		};

		VBoxContainer vbox = new()
		{
			AnchorRight = 1,
			AnchorBottom = 1,
			OffsetLeft = 4,
			OffsetRight = -4,
			OffsetTop = 4,
			OffsetBottom = -4,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Alignment = BoxContainer.AlignmentMode.Center
		};

		HBoxContainer top = new()
		{
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Alignment = BoxContainer.AlignmentMode.Center
		};
		top.AddThemeConstantOverride("separation", 4);

		string texPath = $"res://assets/sprites/items/{itemId}.png";
		Control iconControl;
		if (ResourceLoader.Exists(texPath))
		{
			iconControl = new TextureRect
			{
				Texture = GD.Load<Texture2D>(texPath),
				CustomMinimumSize = new Vector2(20, 20),
				SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
		}
		else
		{
			iconControl = new ColorRect
			{
				CustomMinimumSize = new Vector2(14, 14),
				SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
				Color = PrisonData.GetItemColor(itemId),
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
		}

		Label countLbl = new()
		{
			Text = $"x{amount}",
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		countLbl.AddThemeFontSizeOverride("font_size", 10);
		countLbl.AddThemeColorOverride("font_color", new Color(0.98f, 0.88f, 0.45f));

		Label nameLbl = new()
		{
			Text = PrisonData.GetItemName(itemId),
			HorizontalAlignment = HorizontalAlignment.Center,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		nameLbl.AddThemeFontSizeOverride("font_size", 8);

		top.AddChild(iconControl);
		top.AddChild(countLbl);
		vbox.AddChild(top);
		vbox.AddChild(nameLbl);
		tile.AddChild(vbox);

		string capturedId = itemId;
		tile.Pressed += () =>
		{
			_itemDetailLabel.Text = $"{PrisonData.GetItemName(capturedId)} (đang có {amount}): vật phẩm thu thập trong tù.";
		};

		return tile;
	}

	private Control CreateRecipeRow(PrisonData.CraftingRecipe recipe, GameState gs)
	{
		StyleBoxFlat rowStyle = new()
		{
			BgColor = new Color(0.09f, 0.12f, 0.16f),
			BorderWidthBottom = 1,
			BorderWidthTop = 1,
			BorderWidthLeft = 1,
			BorderWidthRight = 1,
			BorderColor = new Color(0.25f, 0.34f, 0.44f),
			CornerRadiusTopLeft = 3,
			CornerRadiusTopRight = 3,
			CornerRadiusBottomLeft = 3,
			CornerRadiusBottomRight = 3
		};

		PanelContainer card = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		card.AddThemeStyleboxOverride("panel", rowStyle);

		MarginContainer margin = new();
		margin.AddThemeConstantOverride("margin_left", 8);
		margin.AddThemeConstantOverride("margin_right", 8);
		margin.AddThemeConstantOverride("margin_top", 5);
		margin.AddThemeConstantOverride("margin_bottom", 5);

		HBoxContainer outer = new();
		outer.AddThemeConstantOverride("separation", 6);

		VBoxContainer left = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		left.AddThemeConstantOverride("separation", 2);

		Label title = new()
		{
			Text = $"{recipe.OutputName} ({recipe.ShortEffect})"
		};
		title.AddThemeFontSizeOverride("font_size", 9);
		title.AddThemeColorOverride("font_color", new Color(0.95f, 0.92f, 0.72f));
		left.AddChild(title);

		HBoxContainer ingredientsBox = new();
		ingredientsBox.AddThemeConstantOverride("separation", 8);

		bool canCraft = true;
		foreach (KeyValuePair<string, int> ing in recipe.Ingredients)
		{
			int owned = gs.Inventory.TryGetValue(ing.Key, out int val) ? val : 0;
			bool enough = owned >= ing.Value;
			if (!enough) canCraft = false;

			Label ingLabel = new()
			{
				Text = $"{PrisonData.GetItemName(ing.Key)} {owned}/{ing.Value}"
			};
			ingLabel.AddThemeFontSizeOverride("font_size", 8);
			ingLabel.AddThemeColorOverride("font_color", enough ? new Color(0.45f, 0.95f, 0.55f) : new Color(0.96f, 0.42f, 0.42f));
			ingredientsBox.AddChild(ingLabel);
		}
		left.AddChild(ingredientsBox);

		Button btn = new()
		{
			Text = canCraft ? "Chế tạo" : "Thiếu",
			Disabled = !canCraft,
			CustomMinimumSize = new Vector2(56, 26),
			SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
			FocusMode = Control.FocusModeEnum.None
		};
		btn.AddThemeFontSizeOverride("font_size", 9);
		PrisonData.CraftingRecipe captured = recipe;
		btn.Pressed += () => CraftRecipe(captured);

		outer.AddChild(left);
		outer.AddChild(btn);
		margin.AddChild(outer);
		card.AddChild(margin);
		return card;
	}

	private void CraftRecipe(PrisonData.CraftingRecipe recipe)
	{
		GameState gs = GameState.Instance;
		foreach (KeyValuePair<string, int> ing in recipe.Ingredients)
		{
			if (!gs.HasItem(ing.Key, ing.Value)) return;
		}

		foreach (KeyValuePair<string, int> ing in recipe.Ingredients)
		{
			gs.Inventory[ing.Key] -= ing.Value;
			if (gs.Inventory[ing.Key] <= 0) gs.Inventory.Remove(ing.Key);
		}

		gs.AddItem(recipe.OutputId, 1);
		AudioManager.Instance?.PlaySfx("res://assets/audio/handcuff_clack.wav", -4.0f);
		_craftStatusLabel.Text = $"✓ Đã chế tạo: {recipe.OutputName}!";
		RefreshHud(_currentAreaId, GetAreaTitle(_currentAreaId));
		RefreshCraftPanel();
		ItemCrafted?.Invoke();
	}

	private static string GetAreaTitle(string id) => id switch
	{
		"cell" => "1. Xà lim",
		"canteen" => "2. Khu ăn",
		"yard" => "3. Sân tập",
		"laundry" => "4. Xưởng giặt",
		"infirmary" => "5. Phòng y tế",
		"solitary" => "6. Khu biệt giam",
		"vents" => "7. Thông gió / Nóc",
		_ => id
	};

	private void RefreshGoalsPanel()
	{
		GameState gs = GameState.Instance;
		foreach (Node child in _goalsList.GetChildren()) child.QueueFree();

		bool step1 = gs.IsAreaUnlocked("yard") && gs.IsAreaUnlocked("laundry");
		bool step2 = gs.HasItem("prison_map");
		bool step3 = gs.HasItem("vent_keycard") && gs.HasItem("grapple");
		bool step4 = gs.IsAreaUnlocked("vents");

		AddGoalButton(1, "1. Mở Sân tập & Xưởng giặt", $"Ảnh hưởng {gs.Influence}/2 • Thể lực {gs.Strength}/2", step1);
		AddGoalButton(2, "2. Lấy Sơ đồ nhà tù (Phòng y tế)", "Cần Bộ mở khóa hoặc Ngầm ≥ 2", step2);
		AddGoalButton(3, "3. Lấy Thẻ thông gió & Chế Móc leo", $"Thẻ: {(gs.HasItem("vent_keycard") ? "Có" : "Chưa")} • Móc: {(gs.HasItem("grapple") ? "Có" : "Chưa")}", step3);
		AddGoalButton(4, "4. Tiến vào Hệ thống thông gió / Nóc", $"Thể lực {gs.Strength}/4 • Ngầm {gs.StealthSkill}/3", step4);
	}

	private void AddGoalButton(int goalIndex, string title, string detail, bool done)
	{
		bool isActive = GetActiveGoalNumber() == goalIndex;
		string badge = done ? "✓ XONG" : isActive ? "▶ ĐANG CHỈ ĐƯỜNG" : "Bấm chỉ đường";

		Button btn = new()
		{
			Text = $"[{badge}] {title}\n      {detail}",
			Alignment = HorizontalAlignment.Left,
			CustomMinimumSize = new Vector2(0, 38),
			FocusMode = Control.FocusModeEnum.None
		};
		btn.AddThemeFontSizeOverride("font_size", 9);
		btn.AddThemeColorOverride("font_color", done
			? new Color(0.55f, 0.95f, 0.62f)
			: isActive
				? new Color(0.98f, 0.88f, 0.42f)
				: Colors.White);

		int captured = goalIndex;
		btn.Pressed += () =>
		{
			_trackedGoal = captured;
			ClosePopups();
			RefreshHud(_currentAreaId, GetAreaTitle(_currentAreaId));
			GoalSelected?.Invoke(captured);
		};
		_goalsList.AddChild(btn);
	}
}
