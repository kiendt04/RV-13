using Godot;
using System.Collections.Generic;

/// <summary>
/// Autoload Singleton lưu toàn bộ trạng thái xuyên suốt game "Mẫu Vật Số 13 (Phần 1)".
/// Giữ dữ liệu khi chuyển giữa các scene (Prologue -> Chương 1..4).
/// </summary>
public partial class GameState : Node
{
	public static GameState Instance { get; private set; }

	public enum Shift
	{
		Morning = 0,   // Ca sáng
		Afternoon = 1, // Ca chiều
		Evening = 2    // Ca tối
	}

	// Tiến trình chương & thời gian (Chương 3)
	public int CurrentChapter { get; set; } = 0; // 0 = Prologue, 1..4 = Chương 1..4
	public int CurrentDay { get; set; } = 1;
	public Shift CurrentShift { get; set; } = Shift.Morning;

	// 4 chỉ số cốt lõi (mở khóa từ cuối Chương 2 -> dùng chính ở Chương 3)
	public int Strength { get; set; } = 1;     // Thể lực
	public int Wits { get; set; } = 1;         // Mưu trí
	public int Influence { get; set; } = 0;    // Ảnh hưởng
	public int StealthSkill { get; set; } = 0; // Kỹ năng ngầm

	// Cờ cốt truyện & manh mối
	public bool HasRing { get; set; } = true;
	public bool KnowsTruthAboutNgan { get; set; } = false;
	public bool LearnedCombatTip { get; set; } = false;
	public int PrologueChoice { get; set; } = 0;

	public HashSet<string> UnlockedAreas { get; } = new() { "cell" };
	public HashSet<string> CluesViewed { get; } = new();
	public HashSet<string> DailyActionsDone { get; } = new();
	public Dictionary<string, int> Inventory { get; } = new();

	public override void _Ready()
	{
		Instance = this;
		EnsureInputActions();
	}

	/// <summary>
	/// Đặt lại toàn bộ trạng thái khi người chơi bấm Play (bắt đầu ván mới từ Prologue).
	/// </summary>
	public void ResetNewGame()
	{
		CurrentChapter = 0;
		CurrentDay = 1;
		CurrentShift = Shift.Morning;

		Strength = 1;
		Wits = 1;
		Influence = 0;
		StealthSkill = 0;

		HasRing = true;
		KnowsTruthAboutNgan = false;
		LearnedCombatTip = false;
		PrologueChoice = 0;

		UnlockedAreas.Clear();
		UnlockedAreas.Add("cell");
		CluesViewed.Clear();
		DailyActionsDone.Clear();
		Inventory.Clear();
	}

	public void UnlockArea(string areaId) => UnlockedAreas.Add(areaId);
	public bool IsAreaUnlocked(string areaId) => UnlockedAreas.Contains(areaId);

	public void MarkClueViewed(string clueId) => CluesViewed.Add(clueId);
	public bool HasViewedClue(string clueId) => CluesViewed.Contains(clueId);

	public void AddItem(string itemId, int amount = 1)
	{
		if (amount <= 0) return;
		Inventory[itemId] = Inventory.TryGetValue(itemId, out int current) ? current + amount : amount;
	}

	public bool HasItem(string itemId, int required = 1)
		=> Inventory.TryGetValue(itemId, out int current) && current >= required;

	/// <summary>
	/// Đảm bảo các Input Action chuẩn của game luôn tồn tại kể cả khi chưa chỉnh trong Editor.
	/// </summary>
	private static void EnsureInputActions()
	{
		RegisterKeyAction("move_up", Key.W, Key.Up);
		RegisterKeyAction("move_down", Key.S, Key.Down);
		RegisterKeyAction("move_left", Key.A, Key.Left);
		RegisterKeyAction("move_right", Key.D, Key.Right);
		RegisterKeyAction("interact", Key.E, Key.Space);
		RegisterKeyAction("dodge", Key.Shift);
		RegisterKeyAction("pause", Key.Escape);

		if (!InputMap.HasAction("attack"))
		{
			InputMap.AddAction("attack");
			InputMap.ActionAddEvent("attack", new InputEventKey { Device = -1, PhysicalKeycode = Key.J });
			InputMap.ActionAddEvent("attack", new InputEventMouseButton { Device = -1, ButtonIndex = MouseButton.Left });
		}
	}

	private static void RegisterKeyAction(string actionName, params Key[] keys)
	{
		if (InputMap.HasAction(actionName)) return;
		InputMap.AddAction(actionName);
		foreach (Key key in keys)
		{
			InputMap.ActionAddEvent(actionName, new InputEventKey { Device = -1, PhysicalKeycode = key });
		}
	}
}
