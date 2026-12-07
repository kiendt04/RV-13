using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// Chương 3 — Chinh phục nhà tù:
/// - Vòng lặp theo ngày 3 ca (Sáng / Chiều / Tối giới nghiêm), chống spam nghỉ qua ngày.
/// - Chỉ đường trực tiếp tới vật thể/cửa của mục tiêu đang chọn (Mục tiêu 1..4).
/// - Sơ đồ kiến trúc 7 khu vực dạng mini-map & bản đồ blueprint.
/// </summary>
public partial class Chapter3Prison : Node2D
{
	private const string Chapter4ScenePath = "res://scenes/chapter4/chapter4_outbreak.tscn";
	private const string MainMenuPath = "res://scenes/ui/main_menu.tscn";

	private record AreaMeta(string Id, string Title, string NodeName, Vector2 SpawnPos, Vector2 BlueprintPos);

	private static readonly Dictionary<string, AreaMeta> Areas = new()
	{
		["cell"] = new("cell", "1. Xà lim", "Rooms/AreaCell", new Vector2(320, 220), new Vector2(14, 12)),
		["canteen"] = new("canteen", "2. Khu ăn", "Rooms/AreaCanteen", new Vector2(320, 235), new Vector2(186, 12)),
		["yard"] = new("yard", "3. Sân tập", "Rooms/AreaYard", new Vector2(320, 240), new Vector2(358, 12)),
		["laundry"] = new("laundry", "4. Xưởng giặt", "Rooms/AreaLaundry", new Vector2(320, 240), new Vector2(358, 82)),
		["infirmary"] = new("infirmary", "5. Phòng y tế", "Rooms/AreaInfirmary", new Vector2(96, 200), new Vector2(186, 82)),
		["solitary"] = new("solitary", "6. Khu biệt giam", "Rooms/AreaSolitary", new Vector2(96, 200), new Vector2(14, 82)),
		["vents"] = new("vents", "7. Thông gió / Nóc", "Rooms/AreaVents", new Vector2(96, 200), new Vector2(186, 150))
	};

	private static readonly (string From, string To)[] BlueprintLinks =
	{
		("cell", "canteen"),
		("canteen", "yard"),
		("yard", "laundry"),
		("laundry", "infirmary"),
		("infirmary", "solitary"),
		("solitary", "vents")
	};

	private static readonly Dictionary<string, string> AreaBackgrounds = new()
	{
		["cell"] = "res://assets/backgrounds/bg_prison_cell.png",
		["canteen"] = "res://assets/backgrounds/bg_prison_canteen.png",
		["yard"] = "res://assets/backgrounds/bg_prison_yard.png",
		["laundry"] = "res://assets/backgrounds/bg_prison_laundry.png",
		["infirmary"] = "res://assets/backgrounds/bg_prison_infirmary.png",
		["solitary"] = "res://assets/backgrounds/bg_prison_solitary.png",
		["vents"] = "res://assets/backgrounds/bg_prison_vents.png"
	};

	private static readonly Dictionary<string, Color> AreaGlowColors = new()
	{
		["cell"] = new Color(0.85f, 0.78f, 0.58f),
		["canteen"] = new Color(1.0f, 0.86f, 0.62f),
		["yard"] = new Color(0.75f, 0.88f, 1.0f),
		["laundry"] = new Color(0.72f, 0.88f, 0.95f),
		["infirmary"] = new Color(0.62f, 0.92f, 1.0f),
		["solitary"] = new Color(0.95f, 0.45f, 0.42f),
		["vents"] = new Color(0.95f, 0.38f, 0.32f)
	};

	private PlayerController _player;
	private TextureRect _roomBg;
	private PointLight2D _roomGlow;
	private PrisonHud _hud;
	private PanelContainer _mapPanel;
	private Control _blueprintCanvas;
	private Node2D _waypointMarker;
	private string _currentAreaId = "cell";
	private bool _handlingDetection;
	private float _waypointBobTimer;

	public override async void _Ready()
	{
		_player = GetNode<PlayerController>("Player");
		_player.SetCameraLimits(0, 0, 640, 360);
		_roomBg = GetNodeOrNull<TextureRect>("RoomBackground");
		_roomGlow = GetNodeOrNull<PointLight2D>("RoomGlow");

		_waypointMarker = GetNode<Node2D>("WaypointMarker");
		_hud = GetNode<PrisonHud>("PrisonHud");
		_hud.AreaMapRequested += OpenAreaMap;
		_hud.GoalSelected += _ => RefreshWaypoint();
		_hud.ItemCrafted += RefreshWaypoint;

		_mapPanel = GetNode<PanelContainer>("PrisonHud/AreaMapPanel");
		_blueprintCanvas = GetNode<Control>("PrisonHud/AreaMapPanel/Margin/VBox/BlueprintCanvas");
		GetNode<Button>("PrisonHud/AreaMapPanel/Margin/VBox/BtnCloseMap").Pressed += () => _mapPanel.Visible = false;
		_mapPanel.Visible = false;

		GameState.Instance.CurrentChapter = 3;
		GameState.Instance.UnlockArea("cell");
		GameState.Instance.UnlockArea("canteen");

		WireAllInteractables();
		WirePatrols();

		SwitchArea("cell");
		SaveManager.Instance?.SaveGame();
		AudioManager.Instance?.PlayBgm("res://assets/audio/bgm_prison.wav", -9.0f);

		if (!GameState.Instance.HasViewedClue("ch3_intro"))
		{
			GameState.Instance.MarkClueViewed("ch3_intro");
			await DialogueBox.Instance.ShowLinesAsync(new[]
			{
				new DialogueLine
				{
					Speaker = "CHƯƠNG 3 — CHINH PHỤC NHÀ TÙ",
					Text = "Mũi tên vàng [▼ MỤC TIÊU] trong phòng sẽ chỉ thẳng tới bước cần làm. Bạn có thể bấm vào [Mục tiêu] để chọn bất kỳ mục tiêu nào muốn làm trước."
				},
				new DialogueLine
				{
					Speaker = "LƯU Ý LỊCH NHÀ TÙ",
					Text = "Mỗi hoạt động chỉ làm được 1 lần/ngày. Ban ngày hãy đi rèn luyện và kiếm đồ; chỉ ngủ trên Giường khi tới Ca TỐI (hoặc khi đã hết việc trong ngày)."
				}
			});
		}
	}

	public override void _Process(double delta)
	{
		_player.CanMove = !_hud.IsPopupOpen && !_mapPanel.Visible && !_handlingDetection;

		if (_waypointMarker.Visible)
		{
			_waypointBobTimer += (float)delta;
			Label arrow = _waypointMarker.GetNode<Label>("Arrow");
			arrow.Position = new Vector2(-36, -36 + Mathf.Sin(_waypointBobTimer * 5.0f) * 3.0f);
		}
	}

	private void WireAllInteractables()
	{
		foreach (Node node in GetTree().GetNodesInGroup("ch3_interactable"))
		{
			if (node is Interactable interactable)
			{
				interactable.Interacted += OnInteractableTriggered;
			}
		}
	}

	private void WirePatrols()
	{
		foreach (Node node in GetTree().GetNodesInGroup("ch3_guard"))
		{
			if (node is GuardPatrol guard)
			{
				guard.PlayerDetected += () => OnGuardDetected(guard);
			}
		}
	}

	private void SwitchArea(string areaId)
	{
		_currentAreaId = areaId;
		foreach (KeyValuePair<string, AreaMeta> kv in Areas)
		{
			Node2D room = GetNode<Node2D>(kv.Value.NodeName);
			bool active = kv.Key == areaId;
			room.Visible = active;
			room.ProcessMode = active ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;

			if (room.GetNodeOrNull<ColorRect>("BgTint") is ColorRect tint)
			{
				tint.Visible = false;
			}

			foreach (Node child in room.GetChildren())
			{
				if (child is GuardPatrol guard) guard.ResetPatrol();
			}
		}

		if (_roomBg != null && AreaBackgrounds.TryGetValue(areaId, out string bgPath) && ResourceLoader.Exists(bgPath))
		{
			_roomBg.Texture = GD.Load<Texture2D>(bgPath);
		}
		if (_roomGlow != null && AreaGlowColors.TryGetValue(areaId, out Color glow))
		{
			_roomGlow.Color = glow;
		}

		AreaMeta meta = Areas[areaId];
		_player.Position = meta.SpawnPos;
		_hud.RefreshHud(areaId, meta.Title);
		RefreshWaypoint();
	}

	private void RefreshWaypoint()
	{
		string targetInteractId = _hud.GetCurrentAdvice().TargetInteractId;
		if (string.IsNullOrEmpty(targetInteractId))
		{
			_waypointMarker.Visible = false;
			return;
		}

		Node2D currentRoom = GetNode<Node2D>(Areas[_currentAreaId].NodeName);
		foreach (Node child in currentRoom.GetChildren())
		{
			if (child is Interactable interactable && interactable.InteractId == targetInteractId)
			{
				_waypointMarker.Position = interactable.Position;
				_waypointMarker.Visible = true;
				return;
			}
		}

		_waypointMarker.Visible = false;
	}

	private void OpenAreaMap()
	{
		foreach (Node child in _blueprintCanvas.GetChildren())
		{
			child.QueueFree();
		}

		// Vẽ đường nối giữa 7 khu theo kiến trúc Trấn Thiên
		foreach ((string fromId, string toId) in BlueprintLinks)
		{
			Vector2 p1 = Areas[fromId].BlueprintPos + new Vector2(72, 24);
			Vector2 p2 = Areas[toId].BlueprintPos + new Vector2(72, 24);
			Line2D link = new()
			{
				Points = new[] { p1, p2 },
				Width = 3.0f,
				DefaultColor = GameState.Instance.IsAreaUnlocked(toId)
					? new Color(0.35f, 0.78f, 0.56f, 0.85f)
					: new Color(0.28f, 0.34f, 0.42f, 0.65f)
			};
			_blueprintCanvas.AddChild(link);
		}

		// Vẽ 7 phòng tương tác trực tiếp trên sơ đồ
		foreach (string areaId in new[] { "cell", "canteen", "yard", "laundry", "infirmary", "solitary", "vents" })
		{
			AreaMeta meta = Areas[areaId];
			bool unlocked = CheckAndTryUnlockArea(areaId, silent: true);
			bool isCurrent = areaId == _currentAreaId;

			string statusText = isCurrent
				? "● Đang ở đây"
				: unlocked
					? "✓ Bấm đi tới"
					: $"🔒 {GetShortMissingRequirement(areaId)}";

			Button btn = new()
			{
				Position = meta.BlueprintPos,
				Size = new Vector2(144, 48),
				Text = $"{meta.Title}\n{statusText}",
				Disabled = isCurrent,
				FocusMode = Control.FocusModeEnum.None
			};
			btn.AddThemeFontSizeOverride("font_size", 8);

			StyleBoxFlat boxStyle = new()
			{
				BgColor = isCurrent
					? new Color(0.45f, 0.36f, 0.12f)
					: unlocked
						? new Color(0.12f, 0.28f, 0.22f)
						: new Color(0.14f, 0.16f, 0.2f),
				BorderWidthBottom = 2,
				BorderWidthTop = 2,
				BorderWidthLeft = 2,
				BorderWidthRight = 2,
				BorderColor = isCurrent
					? new Color(0.98f, 0.85f, 0.32f)
					: unlocked
						? new Color(0.38f, 0.82f, 0.58f)
						: new Color(0.35f, 0.4f, 0.48f),
				CornerRadiusTopLeft = 4,
				CornerRadiusTopRight = 4,
				CornerRadiusBottomLeft = 4,
				CornerRadiusBottomRight = 4
			};
			btn.AddThemeStyleboxOverride("normal", boxStyle);
			btn.AddThemeStyleboxOverride("disabled", boxStyle);

			string capturedId = areaId;
			btn.Pressed += async () =>
			{
				_mapPanel.Visible = false;
				if (CheckAndTryUnlockArea(capturedId, silent: false))
				{
					SwitchArea(capturedId);
				}
				else
				{
					await ShowUnlockRequirementAsync(capturedId);
				}
			};
			_blueprintCanvas.AddChild(btn);
		}

		_mapPanel.Visible = true;
	}

	private bool CheckAndTryUnlockArea(string areaId, bool silent)
	{
		GameState gs = GameState.Instance;
		if (gs.IsAreaUnlocked(areaId)) return true;

		bool canUnlock = areaId switch
		{
			"cell" or "canteen" => true,
			"yard" => gs.Influence >= 1,
			"laundry" => gs.IsAreaUnlocked("yard") && gs.Strength >= 2 && gs.Influence >= 2,
			"infirmary" => gs.IsAreaUnlocked("laundry") && (gs.StealthSkill >= 2 || gs.HasItem("lockpick")),
			"solitary" => gs.IsAreaUnlocked("infirmary") && gs.Strength >= 3 && gs.Wits >= 3 && gs.HasItem("prison_map"),
			"vents" => gs.IsAreaUnlocked("solitary") && gs.Strength >= 4 && gs.StealthSkill >= 3 && gs.HasItem("vent_keycard") && gs.HasItem("grapple"),
			_ => false
		};

		if (canUnlock && !silent)
		{
			gs.UnlockArea(areaId);
		}
		return canUnlock;
	}

	private static string GetShortMissingRequirement(string areaId)
	{
		GameState gs = GameState.Instance;
		return areaId switch
		{
			"yard" => $"Ảnh hưởng {gs.Influence}/1",
			"laundry" => $"Thể {gs.Strength}/2, Ảnh {gs.Influence}/2",
			"infirmary" => !gs.IsAreaUnlocked("laundry")
				? "Mở Xưởng giặt trước"
				: "Bộ mở khóa / Ngầm 2",
			"solitary" => !gs.IsAreaUnlocked("infirmary")
				? "Mở Phòng y tế trước"
				: $"Thể {gs.Strength}/3, Mưu {gs.Wits}/3, Sơ đồ",
			"vents" => !gs.IsAreaUnlocked("solitary")
				? "Mở Biệt giam trước"
				: $"Thể {gs.Strength}/4, Ngầm {gs.StealthSkill}/3, Móc+Thẻ",
			_ => "Khóa"
		};
	}

	private async Task ShowUnlockRequirementAsync(string areaId)
	{
		string req = areaId switch
		{
			"yard" => "Cần: Ảnh hưởng ≥ 1 (hãy sang 2. Khu ăn giúp phe bạn tù).",
			"laundry" => "Cần: Đã mở Sân tập, Thể lực ≥ 2 và Ảnh hưởng ≥ 2.",
			"infirmary" => "Cần: Đã mở Xưởng giặt, và có [Bộ mở khóa] (chế từ Bàn chải + Thìa) hoặc Kỹ năng ngầm ≥ 2.",
			"solitary" => "Cần: Đã mở Phòng y tế, Thể lực ≥ 3, Mưu trí ≥ 3 và có [Sơ đồ nhà tù].",
			"vents" => "Cần: Đã mở Khu biệt giam, Thể lực ≥ 4, Kỹ năng ngầm ≥ 3, có [Thẻ từ thông gió] và [Móc leo].",
			_ => "Chưa đủ điều kiện."
		};
		await DialogueBox.Instance.ShowSingleAsync("KHU VỰC ĐANG KHÓA", req);
	}

	private bool HasAnyDaytimeActionRemaining()
	{
		GameState gs = GameState.Instance;
		if (!gs.DailyActionsDone.Contains("cell_train_book") && gs.Strength < 2) return true;
		if (!gs.DailyActionsDone.Contains("cell_loot_craft") && (gs.StealthSkill < 2 || !gs.HasItem("toothbrush", 2) || !gs.HasItem("wire", 2))) return true;
		if (!gs.DailyActionsDone.Contains("canteen_gang") && (gs.Influence < 2 || !gs.HasItem("spoon", 2))) return true;
		if (CheckAndTryUnlockArea("yard", true) && (!gs.DailyActionsDone.Contains("yard_workout") && gs.Strength < 4 || !gs.DailyActionsDone.Contains("yard_social") && gs.Influence < 3)) return true;
		if (CheckAndTryUnlockArea("laundry", true) && (!gs.DailyActionsDone.Contains("laundry_work") || !gs.DailyActionsDone.Contains("laundry_stash") && gs.StealthSkill < 3)) return true;
		return false;
	}

	private async void OnInteractableTriggered(Interactable target)
	{
		GameState gs = GameState.Instance;
		string id = target.InteractId;

		if (id == "door_map")
		{
			OpenAreaMap();
			return;
		}

		if (id == "canteen_bao")
		{
			await DialogueBox.Instance.ShowLinesAsync(new[]
			{
				new DialogueLine
				{
					Speaker = "ÔNG BẢO",
					Text = "Mỗi ngày cậu chỉ làm được 1 việc mỗi chỗ. Hãy mở dần Sân tập, Xưởng giặt rồi Phòng y tế."
				},
				new DialogueLine
				{
					Speaker = "ÔNG BẢO",
					Text = "Nếu quên bước tiếp theo, cứ nhìn dòng hướng dẫn vàng ở trên hoặc bấm vào [Mục tiêu] để chỉ đường!"
				}
			});
			return;
		}

		if (id == "vents_escape_point")
		{
			await TriggerChapter4OutbreakAsync();
			return;
		}

		// Luật giới nghiêm ban đêm (Ca TỐI)
		bool allowedAtNight = id == "cell_rest" || id == "cell_loot_craft"
			|| _currentAreaId is "infirmary" or "solitary" or "vents";
		if (gs.CurrentShift == GameState.Shift.Evening && !allowedAtNight)
		{
			await DialogueBox.Instance.ShowSingleAsync(
				"GIỚI NGHIÊM BAN ĐÊM",
				"Đang là Ca TỐI — khu sinh hoạt đã đóng! Hãy về [1. Xà lim] ngủ trên Giường để sang ngày mới (hoặc lẻn vào khu Stealth)."
			);
			return;
		}

		// Chống spam nghỉ ngơi trên Giường vào ban ngày
		if (id == "cell_rest")
		{
			if (gs.CurrentShift != GameState.Shift.Evening && HasAnyDaytimeActionRemaining())
			{
				await DialogueBox.Instance.ShowSingleAsync(
					"CHƯA TỚI GIỜ NGỦ",
					"Đang là ban ngày và vẫn còn hoạt động hữu ích trong các khu đã mở! Hãy rèn luyện hoặc kiếm đồ trước khi nghỉ qua đêm."
				);
				return;
			}

			await AdvanceShiftWithNoticeAsync("NGHỈ NGƠI", "Long nằm nghỉ trên giường.");
			_hud.RefreshHud(_currentAreaId, Areas[_currentAreaId].Title);
			RefreshWaypoint();
			return;
		}

		// Kiểm tra mỗi hoạt động chỉ làm tối đa 1 lần trong ngày
		bool isStealthObjective = id == "infirmary_map" || id == "solitary_keycard";
		if (!isStealthObjective && gs.DailyActionsDone.Contains(id))
		{
			await DialogueBox.Instance.ShowSingleAsync(
				"ĐÃ LÀM TRONG HÔM NAY",
				"Bạn đã thực hiện hoạt động này trong hôm nay rồi. Hãy làm việc khác hoặc đợi tới Ca Tối để nghỉ qua ngày!"
			);
			return;
		}

		switch (id)
		{
			case "cell_train_book":
				if (gs.Strength >= 2)
				{
					await DialogueBox.Instance.ShowSingleAsync(
						"ĐÃ ĐẠT GIỚI HẠN KHU VỰC",
						"Sách cơ bản ở xà lim chỉ giúp rèn tới Thể lực 2. Hãy mở [3. Sân tập] để tập nặng hơn!"
					);
					return;
				}
				gs.DailyActionsDone.Add(id);
				gs.Strength += 1;
				await AdvanceShiftWithNoticeAsync("TẬP THEO SÁCH VÕ", "Long luyện theo sách của Ông Bảo. (+1 Thể lực)");
				break;

			case "cell_loot_craft":
				if (gs.StealthSkill >= 2 && gs.HasItem("toothbrush", 2) && gs.HasItem("wire", 2))
				{
					await DialogueBox.Instance.ShowSingleAsync(
						"KHÔNG CÒN GÌ THÊM Ở ĐÂY",
						"Đã vét hết đồ trong khe tường Xà lim (Kỹ năng ngầm đạt ngưỡng khu vực)."
					);
					return;
				}
				gs.DailyActionsDone.Add(id);
				if (gs.StealthSkill < 2) gs.StealthSkill += 1;
				if (!gs.HasItem("toothbrush", 2)) gs.AddItem("toothbrush", 1);
				if (!gs.HasItem("wire", 2)) gs.AddItem("wire", 1);
				await AdvanceShiftWithNoticeAsync("TÌM ĐỒ & LUYỆN NGẦM", "Nhặt được Bàn chải + Dây điện và tập cạy khóa.");
				break;

			case "canteen_gang":
				if (gs.Influence >= 2 && gs.HasItem("spoon", 2))
				{
					await DialogueBox.Instance.ShowSingleAsync(
						"ĐÃ ĐẠT GIỚI HẠN KHU ĂN",
						"Phe bạn tù ở Khu ăn đã tin tưởng bạn rồi. Hãy sang [3. Sân tập] để tăng tiếp Ảnh hưởng!"
					);
					return;
				}
				gs.DailyActionsDone.Add(id);
				if (gs.Influence < 2) gs.Influence += 1;
				if (!gs.HasItem("spoon", 2)) gs.AddItem("spoon", 1);
				await AdvanceShiftWithNoticeAsync("GIÚP PHE BẠN TÙ", "Giúp chia khẩu phần ở Khu ăn và giấu được 1 Thìa kim loại. (+1 Ảnh hưởng)");
				break;

			case "yard_workout":
				if (gs.Strength >= 4)
				{
					await DialogueBox.Instance.ShowSingleAsync("ĐẠT NGƯỠNG TẬP LUYỆN", "Thể lực đã đạt mức 4 — đủ sức vượt ngục!");
					return;
				}
				gs.DailyActionsDone.Add(id);
				gs.Strength += 1;
				await AdvanceShiftWithNoticeAsync("SÂN TẬP", "Tập xà đơn và vác tạ bê tông. (+1 Thể lực)");
				break;

			case "yard_social":
				if (gs.Influence >= 3)
				{
					await DialogueBox.Instance.ShowSingleAsync("ĐẠT NGƯỠNG ẢNH HƯỞNG", "Uy tín với các phe tù nhân đã đủ cao (3).");
					return;
				}
				gs.DailyActionsDone.Add(id);
				gs.Influence += 1;
				await AdvanceShiftWithNoticeAsync("GIAO LƯU SÂN TẬP", "Mở rộng quan hệ với nhóm tù sân tập. (+1 Ảnh hưởng)");
				break;

			case "laundry_work":
				if (gs.Strength >= 4 && gs.HasItem("rag", 2) && gs.HasItem("wire", 2))
				{
					await DialogueBox.Instance.ShowSingleAsync("XƯỞNG GIẶT", "Không còn nguyên liệu mới ở ca lao động này.");
					return;
				}
				gs.DailyActionsDone.Add(id);
				if (gs.Strength < 4) gs.Strength += 1;
				if (!gs.HasItem("rag", 2)) gs.AddItem("rag", 1);
				if (!gs.HasItem("wire", 2)) gs.AddItem("wire", 1);
				await AdvanceShiftWithNoticeAsync("LAO ĐỘNG XƯỞNG GIẶT", "Vác đồ ướt và giấu thêm Giẻ lau + Dây điện.");
				break;

			case "laundry_stash":
				if (gs.StealthSkill >= 3)
				{
					await DialogueBox.Instance.ShowSingleAsync("HÒM GIẤU ĐỒ", "Kỹ năng ngầm đã đạt mức 3 — đủ cho kế hoạch vượt ngục!");
					return;
				}
				gs.DailyActionsDone.Add(id);
				gs.StealthSkill += 1;
				await AdvanceShiftWithNoticeAsync("HÒM GIẤU ĐỒ XƯỞNG GIẶT", "Giấu gọn dụng cụ vượt ngục sau máy giặt. (+1 Kỹ năng ngầm)");
				break;

			case "infirmary_chems":
				gs.DailyActionsDone.Add(id);
				if (!gs.HasItem("chemical", 2)) gs.AddItem("chemical", 1);
				if (gs.Wits < 3) gs.Wits += 1;
				await AdvanceShiftWithNoticeAsync("TỦ THUỐC Y TẾ", "Lấy trộm được lọ Hóa chất (dùng chế Bình khói). (+1 Mưu trí)");
				break;

			case "infirmary_map":
				if (!gs.HasItem("prison_map"))
				{
					gs.AddItem("prison_map", 1);
					gs.Wits += 2;
					await InspectOverlay.Instance.ShowInspectAsync(
						"SƠ ĐỒ NHÀ TÙ TRẤN THIÊN (TT-01)",
						"Long sao chép được sơ đồ Khu biệt giam và hệ thống thông gió dẫn lên nóc.\n\n(+2 Mưu trí — Đã có Sơ đồ nhà tù!)",
						previewTexture: GD.Load<Texture2D>("res://assets/sprites/items/prison_map.png"),
						placeholderColor: new Color(0.28f, 0.72f, 0.85f)
					);
					await AdvanceShiftWithNoticeAsync("ĐÃ LẤY SƠ ĐỒ", "Rút khỏi phòng hồ sơ trước khi đổi ca.");
				}
				else
				{
					await DialogueBox.Instance.ShowSingleAsync("BÀN HỒ SƠ", "Bạn đã có Sơ đồ nhà tù rồi. Hãy tiến tới [6. Khu biệt giam]!");
				}
				break;

			case "solitary_keycard":
				if (!gs.HasItem("vent_keycard"))
				{
					gs.AddItem("vent_keycard", 1);
					if (gs.StealthSkill < 3) gs.StealthSkill += 1;
					await InspectOverlay.Instance.ShowInspectAsync(
						"THẺ TỪ HỆ THỐNG THÔNG GIÓ",
						"Lấy trộm thành công Thẻ từ bảo trì tại Khu biệt giam!\n\n(Chỉ cần chế thêm [Móc leo] và đủ Thể lực 4, Ngầm 3 để lên [7. Thông gió]!)",
						previewTexture: GD.Load<Texture2D>("res://assets/sprites/items/vent_keycard.png"),
						placeholderColor: new Color(0.95f, 0.78f, 0.28f)
					);
					await AdvanceShiftWithNoticeAsync("ĐÃ LẤY THẺ TỪ", "Giấu thẻ từ vào áo và rút lui.");
				}
				else
				{
					await DialogueBox.Instance.ShowSingleAsync("TỦ AN NINH", "Bạn đã lấy Thẻ từ thông gió rồi!");
				}
				break;
		}

		if (IsInsideTree())
		{
			_hud.RefreshHud(_currentAreaId, Areas[_currentAreaId].Title);
			RefreshWaypoint();
		}
	}

	private async void OnGuardDetected(GuardPatrol guard)
	{
		if (_handlingDetection) return;
		_handlingDetection = true;

		GameState gs = GameState.Instance;
		if (gs.HasItem("smoke_bomb"))
		{
			gs.Inventory["smoke_bomb"] -= 1;
			if (gs.Inventory["smoke_bomb"] <= 0) gs.Inventory.Remove("smoke_bomb");

			AudioManager.Instance?.PlaySfx("res://assets/audio/dodge_whoosh.wav", -2.0f);
			await DialogueBox.Instance.ShowSingleAsync(
				"BÌNH KHÓI NGỤY TRANG",
				"Lính gác vừa quay lại! Long tung Bình khói thoát ngược về Xà lim an toàn (đã dùng 1 Bình khói)."
			);
			if (IsInsideTree())
			{
				SwitchArea("cell");
				_handlingDetection = false;
			}
			return;
		}

		AudioManager.Instance?.PlaySfx("res://assets/audio/lab_alarm.wav", -3.0f);
		await AdvanceShiftWithNoticeAsync(
			"BỊ PHÁT HIỆN TUẦN TRA!",
			"Lọt vào vùng sáng lính gác! Long bị áp giải về Xà lim và mất 1 ca. (Nấp sau tủ hoặc chế Bình khói để tránh bị bắt)."
		);
		if (IsInsideTree())
		{
			SwitchArea("cell");
			_handlingDetection = false;
		}
	}

	private async Task AdvanceShiftWithNoticeAsync(string title, string message)
	{
		GameState gs = GameState.Instance;
		bool rolledToNewDay = false;
		int finishedDay = gs.CurrentDay;

		if (gs.CurrentShift == GameState.Shift.Morning)
		{
			gs.CurrentShift = GameState.Shift.Afternoon;
		}
		else if (gs.CurrentShift == GameState.Shift.Afternoon)
		{
			gs.CurrentShift = GameState.Shift.Evening;
		}
		else
		{
			gs.CurrentShift = GameState.Shift.Morning;
			gs.CurrentDay += 1;
			gs.DailyActionsDone.Clear();
			rolledToNewDay = true;
			SaveManager.Instance?.SaveGame();
		}

		string fullMsg = rolledToNewDay
			? $"{message}\n\n🌙 Hết Ngày {finishedDay} — Đã tự động lưu tiến độ! Bắt đầu Ngày {gs.CurrentDay} (Ca SÁNG), các hoạt động đã được làm mới."
			: message;

		await DialogueBox.Instance.ShowSingleAsync(title, fullMsg);
	}

	private async Task TriggerChapter4OutbreakAsync()
	{
		await DialogueBox.Instance.ShowLinesAsync(new[]
		{
			new DialogueLine
			{
				Speaker = "ÔNG BẢO",
				Text = "Tốt! Chúng ta đã vào được hệ thống thông gió — kế hoạch vượt ngục đi được nửa chặng đường rồi!"
			},
			new DialogueLine
			{
				Speaker = "LONG",
				Text = "Khoan đã... Ông có nghe thấy tiếng còi báo động toàn khu không? Có chuyện gì đó rất lớn đang xảy ra..."
			}
		});
		if (!IsInsideTree()) return;

		AudioManager.Instance?.PlaySfx("res://assets/audio/lab_alarm.wav", -1.0f);
		GameState.Instance.CurrentChapter = 4;
		string nextScene = ResourceLoader.Exists(Chapter4ScenePath) ? Chapter4ScenePath : MainMenuPath;
		SaveManager.Instance?.SaveGame(nextScene);

		await SceneTransition.Instance.ShowTitleCardAsync(
			"CHƯƠNG 4 — ĐÊM BÙNG PHÁT",
			holdSeconds: 2.2f
		);
		if (!IsInsideTree()) return;

		if (ResourceLoader.Exists(Chapter4ScenePath))
		{
			await SceneTransition.Instance.FadeToSceneAsync(Chapter4ScenePath, 0.5f);
		}
		else
		{
			await DialogueBox.Instance.ShowSingleAsync(
				"HOÀN THÀNH CHƯƠNG 3",
				"Bạn đã hoàn thành toàn bộ Giai đoạn 4 (vượt qua 7 khu vực nhà tù tới Hệ thống thông gió)! Giai đoạn 5 sẽ dựng Chương 4 — Đêm bùng phát & Kết Phần 1."
			);
			await SceneTransition.Instance.FadeToSceneAsync(MainMenuPath, 0.5f);
		}
	}
}
