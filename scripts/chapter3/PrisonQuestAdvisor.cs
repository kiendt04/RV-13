using System;

/// <summary>
/// Bộ cố vấn nhiệm vụ thống nhất cho Chương 3:
/// Đảm bảo chữ trong Khung Nhiệm Vụ, mũi tên chỉ đường trong phòng và nút Kho đồ luôn đồng bộ 100%,
/// đồng thời tự xử lý đúng luật Giới nghiêm Ca Tối và trường hợp đã đủ nguyên liệu chế tạo.
/// </summary>
public static class PrisonQuestAdvisor
{
	public record GoalAdvice(
		int GoalNumber,
		string GoalHeader,
		string StepText,
		string TargetInteractId,
		bool HighlightBag
	);

	public static GoalAdvice GetAdvice(GameState gs, string currentArea, int goalNumber)
	{
		return goalNumber switch
		{
			1 => AdviseGoal1(gs, currentArea),
			2 => AdviseGoal2(gs, currentArea),
			3 => AdviseGoal3(gs, currentArea),
			_ => AdviseGoal4(gs, currentArea)
		};
	}

	private static GoalAdvice AdviseGoal1(GameState gs, string area)
	{
		const string header = "MỤC TIÊU 1/4: Mở Sân tập & Xưởng giặt";

		if (gs.IsAreaUnlocked("yard") && gs.IsAreaUnlocked("laundry"))
		{
			return new(1, header, "✓ Đã hoàn thành! Bấm [Đổi] để chuyển sang Mục tiêu 2.", "", false);
		}

		if (gs.Influence < 1)
		{
			if (IsCurfewBlockingDaytime(gs, "canteen_gang"))
			{
				return AdviseSleepInCell(1, header, area, "Khu ăn đã đóng cửa giới nghiêm tối.");
			}
			return area == "canteen"
				? new(1, header, "Đi lại gần [Phe bạn tù] bấm [E] để giúp việc (+1 Ảnh hưởng, lấy Thìa).", "canteen_gang", false)
				: new(1, header, "Bấm [Mini-map] góc phải → sang [2. Khu ăn] giúp Phe bạn tù (+1 Ảnh hưởng).", "door_map", false);
		}

		if (!gs.IsAreaUnlocked("yard"))
		{
			return new(1, header, "Đã đủ Ảnh hưởng! Bấm [Mini-map] góc phải → chọn [3. Sân tập] để mở khóa.", "door_map", false);
		}

		if (gs.Strength < 2)
		{
			if (!gs.DailyActionsDone.Contains("yard_workout"))
			{
				if (IsCurfewBlockingDaytime(gs, "yard_workout"))
					return AdviseSleepInCell(1, header, area, "Sân tập đã đóng giới nghiêm tối.");
				return area == "yard"
					? new(1, header, $"Tập ở [Xà đơn & Tạ] (+1 Thể lực: {gs.Strength}/2).", "yard_workout", false)
					: new(1, header, $"Bấm [Mini-map] sang [3. Sân tập] tập Xà đơn (+1 Thể lực: {gs.Strength}/2).", "door_map", false);
			}

			if (!gs.DailyActionsDone.Contains("cell_train_book"))
			{
				if (IsCurfewBlockingDaytime(gs, "cell_train_book"))
					return AdviseSleepInCell(1, header, area, "Đã hết ca sinh hoạt ban ngày.");
				return area == "cell"
					? new(1, header, $"Tập theo [Sách luyện võ] (+1 Thể lực: {gs.Strength}/2).", "cell_train_book", false)
					: new(1, header, "Về [1. Xà lim] tập theo Sách luyện võ (+1 Thể lực).", "door_map", false);
			}

			return AdviseWaitOrSleep(1, header, gs, area, "Hôm nay đã tập hết chỗ rèn Thể lực.");
		}

		if (gs.Influence < 2)
		{
			if (!gs.DailyActionsDone.Contains("yard_social"))
			{
				if (IsCurfewBlockingDaytime(gs, "yard_social"))
					return AdviseSleepInCell(1, header, area, "Sân tập đã đóng giới nghiêm tối.");
				return area == "yard"
					? new(1, header, $"Nói chuyện [Nhóm tù sân tập] (+1 Ảnh hưởng: {gs.Influence}/2).", "yard_social", false)
					: new(1, header, "Bấm [Mini-map] sang [3. Sân tập] giao lưu nhóm tù (+1 Ảnh hưởng).", "door_map", false);
			}

			if (!gs.DailyActionsDone.Contains("canteen_gang"))
			{
				if (IsCurfewBlockingDaytime(gs, "canteen_gang"))
					return AdviseSleepInCell(1, header, area, "Khu ăn đã đóng giới nghiêm tối.");
				return area == "canteen"
					? new(1, header, $"Giúp [Phe bạn tù] ở Khu ăn (+1 Ảnh hưởng: {gs.Influence}/2).", "canteen_gang", false)
					: new(1, header, "Bấm [Mini-map] sang [2. Khu ăn] giúp Phe bạn tù (+1 Ảnh hưởng).", "door_map", false);
			}

			return AdviseWaitOrSleep(1, header, gs, area, "Hôm nay đã làm hết việc tăng Ảnh hưởng.");
		}

		return new(1, header, "Đã đủ Thể lực ≥ 2 & Ảnh hưởng ≥ 2! Bấm [Mini-map] → mở [4. Xưởng giặt].", "door_map", false);
	}

	private static GoalAdvice AdviseGoal2(GameState gs, string area)
	{
		const string header = "MỤC TIÊU 2/4: Lấy Sơ đồ ở Phòng y tế";

		if (gs.HasItem("prison_map"))
		{
			return new(2, header, "✓ Đã có Sơ đồ nhà tù! Bấm [Đổi] để sang Mục tiêu 3.", "", false);
		}

		if (!gs.IsAreaUnlocked("laundry"))
		{
			return new(2, header, "Cần mở [4. Xưởng giặt] (Mục tiêu 1) trước.", "door_map", false);
		}

		if (!gs.IsAreaUnlocked("infirmary"))
		{
			if (gs.HasItem("lockpick") || gs.StealthSkill >= 2)
			{
				return new(2, header, "Đã đủ điều kiện! Bấm [Mini-map] → mở khóa [5. Phòng y tế].", "door_map", false);
			}

			if (gs.HasItem("toothbrush") && gs.HasItem("spoon"))
			{
				return new(2, header, "Đã đủ Bàn chải + Thìa! Bấm nút [Kho đồ] góc dưới để chế [Bộ mở khóa].", "", true);
			}

			if (!gs.HasItem("toothbrush"))
			{
				if (!gs.DailyActionsDone.Contains("cell_loot_craft"))
				{
					return area == "cell"
						? new(2, header, "Kiểm tra [Tìm đồ & Luyện ngầm] ở giữa Xà lim để lấy Bàn chải.", "cell_loot_craft", false)
						: new(2, header, "Bấm [Mini-map] về [1. Xà lim] tìm Bàn chải ở khe tường.", "door_map", false);
				}
				return AdviseWaitOrSleep(2, header, gs, area, "Hôm nay đã tìm đồ ở Xà lim rồi.");
			}

			// Đã có Bàn chải, còn thiếu Thìa
			if (!gs.DailyActionsDone.Contains("canteen_gang"))
			{
				if (IsCurfewBlockingDaytime(gs, "canteen_gang"))
					return AdviseSleepInCell(2, header, area, "Khu ăn đã đóng giới nghiêm tối.");
				return area == "canteen"
					? new(2, header, "Giúp [Phe bạn tù] ở Khu ăn để lấy 1 Thìa kim loại.", "canteen_gang", false)
					: new(2, header, "Bấm [Mini-map] sang [2. Khu ăn] gặp Phe bạn tù lấy Thìa kim loại.", "door_map", false);
			}
			return AdviseWaitOrSleep(2, header, gs, area, "Hôm nay đã giúp Khu ăn rồi.");
		}

		// Phòng y tế đã mở (khu Stealth đi được cả ngày lẫn đêm)
		return area == "infirmary"
			? new(2, header, "Né Lính gác! Nấp sau tủ rồi lại gần [Sơ đồ nhà tù] bấm [E].", "infirmary_map", false)
			: new(2, header, "Bấm [Mini-map] vào [5. Phòng y tế] (né lính gác!) lấy Sơ đồ.", "door_map", false);
	}

	private static GoalAdvice AdviseGoal3(GameState gs, string area)
	{
		const string header = "MỤC TIÊU 3/4: Thẻ thông gió & Móc leo";

		if (gs.HasItem("vent_keycard") && gs.HasItem("grapple"))
		{
			return new(3, header, "✓ Đã đủ Thẻ từ & Móc leo! Bấm [Đổi] sang Mục tiêu 4.", "", false);
		}

		if (!gs.HasItem("prison_map"))
		{
			return new(3, header, "Cần lấy [Sơ đồ nhà tù] ở Phòng y tế (Mục tiêu 2) trước.", "door_map", false);
		}

		if (!gs.HasItem("vent_keycard"))
		{
			if (gs.Strength < 3)
			{
				if (!gs.DailyActionsDone.Contains("yard_workout"))
				{
					if (IsCurfewBlockingDaytime(gs, "yard_workout"))
						return AdviseSleepInCell(3, header, area, "Sân tập đã đóng giới nghiêm tối.");
					return area == "yard"
						? new(3, header, $"Tập [Xà đơn & Tạ] để đủ Thể lực ({gs.Strength}/3).", "yard_workout", false)
						: new(3, header, $"Bấm [Mini-map] sang [3. Sân tập] rèn Thể lực ({gs.Strength}/3).", "door_map", false);
				}
				return AdviseWaitOrSleep(3, header, gs, area, "Hôm nay đã tập Sân tập rồi.");
			}

			if (gs.Wits < 3)
			{
				if (!gs.DailyActionsDone.Contains("infirmary_chems"))
				{
					return area == "infirmary"
						? new(3, header, $"Né lính gác, kiểm tra [Tủ hóa chất] (+1 Mưu trí: {gs.Wits}/3).", "infirmary_chems", false)
						: new(3, header, $"Bấm [Mini-map] vào [5. Phòng y tế] lấy Hóa chất (+1 Mưu trí: {gs.Wits}/3).", "door_map", false);
				}
				return AdviseWaitOrSleep(3, header, gs, area, "Hôm nay đã lấy Hóa chất ở Phòng y tế rồi.");
			}

			if (!gs.IsAreaUnlocked("solitary"))
			{
				return new(3, header, "Đã đủ điều kiện! Bấm [Mini-map] → mở khóa [6. Khu biệt giam].", "door_map", false);
			}

			return area == "solitary"
				? new(3, header, "Né Cai ngục, lại gần [Thẻ từ thông gió] bấm [E] để lấy!", "solitary_keycard", false)
				: new(3, header, "Bấm [Mini-map] vào [6. Khu biệt giam] lấy Thẻ từ thông gió.", "door_map", false);
		}

		// Đã có Thẻ từ, cần chế Móc leo (1 Dây điện + 1 Thìa kim loại)
		if (gs.HasItem("wire") && gs.HasItem("spoon"))
		{
			return new(3, header, "Đã đủ Dây điện + Thìa! Bấm nút [Kho đồ] góc dưới để chế [Móc leo].", "", true);
		}

		if (!gs.HasItem("wire"))
		{
			if (!gs.DailyActionsDone.Contains("cell_loot_craft"))
			{
				return area == "cell"
					? new(3, header, "Kiểm tra [Tìm đồ & Luyện ngầm] ở Xà lim để lấy Dây điện.", "cell_loot_craft", false)
					: new(3, header, "Về [1. Xà lim] tìm Dây điện ở khe tường.", "door_map", false);
			}
			return AdviseWaitOrSleep(3, header, gs, area, "Hôm nay đã tìm Dây điện ở Xà lim rồi.");
		}

		// Thiếu Thìa kim loại
		if (!gs.DailyActionsDone.Contains("canteen_gang"))
		{
			if (IsCurfewBlockingDaytime(gs, "canteen_gang"))
				return AdviseSleepInCell(3, header, area, "Khu ăn đã đóng giới nghiêm tối.");
			return area == "canteen"
				? new(3, header, "Giúp [Phe bạn tù] ở Khu ăn để lấy 1 Thìa kim loại.", "canteen_gang", false)
				: new(3, header, "Bấm [Mini-map] sang [2. Khu ăn] giúp Phe bạn tù lấy Thìa.", "door_map", false);
		}

		return AdviseWaitOrSleep(3, header, gs, area, "Hôm nay đã làm hết việc kiếm Thìa.");
	}

	private static GoalAdvice AdviseGoal4(GameState gs, string area)
	{
		const string header = "MỤC TIÊU 4/4: Tiến vào Thông gió / Nóc";

		if (!gs.HasItem("vent_keycard") || !gs.HasItem("grapple"))
		{
			return new(4, header, "Cần hoàn thành Mục tiêu 3 (có Thẻ từ + Móc leo) trước.", "door_map", false);
		}

		if (gs.Strength < 4)
		{
			if (!gs.DailyActionsDone.Contains("yard_workout"))
			{
				if (IsCurfewBlockingDaytime(gs, "yard_workout"))
					return AdviseSleepInCell(4, header, area, "Sân tập đã đóng giới nghiêm tối.");
				return area == "yard"
					? new(4, header, $"Tập [Xà đơn & Tạ] để đủ Thể lực ({gs.Strength}/4).", "yard_workout", false)
					: new(4, header, $"Bấm [Mini-map] sang [3. Sân tập] rèn Thể lực ({gs.Strength}/4).", "door_map", false);
			}
			if (!gs.DailyActionsDone.Contains("laundry_work"))
			{
				if (IsCurfewBlockingDaytime(gs, "laundry_work"))
					return AdviseSleepInCell(4, header, area, "Xưởng giặt đã đóng giới nghiêm tối.");
				return area == "laundry"
					? new(4, header, $"Lao động [Máy giặt] để tăng Thể lực ({gs.Strength}/4).", "laundry_work", false)
					: new(4, header, $"Bấm [Mini-map] sang [4. Xưởng giặt] tăng Thể lực ({gs.Strength}/4).", "door_map", false);
			}
			return AdviseWaitOrSleep(4, header, gs, area, "Hôm nay đã tập hết chỗ tăng Thể lực.");
		}

		if (gs.StealthSkill < 3)
		{
			if (!gs.DailyActionsDone.Contains("laundry_stash"))
			{
				if (IsCurfewBlockingDaytime(gs, "laundry_stash"))
					return AdviseSleepInCell(4, header, area, "Xưởng giặt đã đóng giới nghiêm tối.");
				return area == "laundry"
					? new(4, header, $"Kiểm tra [Hòm giấu đồ] ở Xưởng giặt (+1 Ngầm: {gs.StealthSkill}/3).", "laundry_stash", false)
					: new(4, header, $"Bấm [Mini-map] sang [4. Xưởng giặt] luyện Hòm giấu đồ (Ngầm {gs.StealthSkill}/3).", "door_map", false);
			}
			return AdviseWaitOrSleep(4, header, gs, area, "Hôm nay đã luyện Hòm giấu đồ ở Xưởng giặt rồi.");
		}

		if (!gs.IsAreaUnlocked("vents"))
		{
			return new(4, header, "Đã đủ mọi điều kiện! Bấm [Mini-map] → mở khóa [7. Thông gió / Nóc].", "door_map", false);
		}

		return area == "vents"
			? new(4, header, "Né Drone tuần tra, chạm [Lối lên nóc TT-01] bấm [E] để vượt ngục!", "vents_escape_point", false)
			: new(4, header, "Bấm [Mini-map] tiến vào [7. Thông gió / Nóc] cùng Ông Bảo!", "door_map", false);
	}

	private static bool IsCurfewBlockingDaytime(GameState gs, string actionId)
	{
		if (gs.CurrentShift != GameState.Shift.Evening) return false;
		return actionId is "cell_train_book" or "canteen_gang" or "yard_workout" or "yard_social" or "laundry_work" or "laundry_stash";
	}

	private static GoalAdvice AdviseSleepInCell(int goal, string header, string area, string reason)
	{
		return area == "cell"
			? new(goal, header, $"{reason} Hãy tới [Giường] bấm [E] ngủ qua đêm sang Ca Sáng.", "cell_rest", false)
			: new(goal, header, $"{reason} Bấm [Mini-map] về [1. Xà lim] ngủ trên Giường sang ngày mới.", "door_map", false);
	}

	private static GoalAdvice AdviseWaitOrSleep(int goal, string header, GameState gs, string area, string reason)
	{
		if (gs.CurrentShift == GameState.Shift.Evening)
		{
			return AdviseSleepInCell(goal, header, area, reason);
		}
		return new(goal, header, $"{reason} Hãy làm việc ở khu khác để qua ca tới tối (hoặc về Giường nếu hết việc).", area == "cell" ? "cell_rest" : "door_map", false);
	}
}
