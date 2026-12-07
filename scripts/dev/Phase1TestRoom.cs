using Godot;

/// <summary>
/// Phòng thử nghiệm tạm cho Giai đoạn 1 (Bước 6–12):
/// Cho phép test trực tiếp di chuyển Player, DialogueBox (3 lựa chọn), InspectOverlay, và SaveManager.
/// </summary>
public partial class Phase1TestRoom : Node2D
{
	private const string MainMenuPath = "res://scenes/ui/main_menu.tscn";

	public override void _Ready()
	{
		GetNode<PlayerController>("Player").SetCameraLimits(0, 0, 640, 360);
		GetNode<Interactable>("TalkPoint").Interacted += OnTalkInteracted;
		GetNode<Interactable>("InspectPoint").Interacted += OnInspectInteracted;
		GetNode<Interactable>("SavePoint").Interacted += OnSaveInteracted;
	}

	public override async void _UnhandledInput(InputEvent @event)
	{
		if (DialogueBox.Instance?.IsOpen == true || InspectOverlay.Instance?.IsOpen == true) return;

		if (@event.IsActionPressed("pause"))
		{
			GetViewport().SetInputAsHandled();
			await SceneTransition.Instance.FadeToSceneAsync(MainMenuPath);
		}
	}

	private async void OnTalkInteracted(Interactable _)
	{
		int choice = await DialogueBox.Instance.ShowSequenceAsync("res://data/dialogues/phase1_test.json");
		if (choice > 0)
		{
			GameState.Instance.PrologueChoice = choice;
		}
	}

	private async void OnInspectInteracted(Interactable _)
	{
		GameState.Instance.MarkClueViewed("test_rat_log");
		await InspectOverlay.Instance.ShowInspectAsync(
			"NHẬT KÝ THỬ NGHIỆM — ĐỐI TƯỢNG 7-12 (TEST)",
			"Đối tượng số 7-12: ăn khỏe bất thường. Hành vi bầy đàn tăng.\n" +
			"Một cá thể bắt đầu... chia sẻ thức ăn theo thứ bậc.\n" +
			"(Gạch bỏ) Chắc mình nghĩ nhiều quá.\n\n" +
			"[Đây là màn hình InspectOverlay kiểm tra chức năng soi hồ sơ.]",
			placeholderColor: new Color(0.25f, 0.58f, 0.85f)
		);
	}

	private async void OnSaveInteracted(Interactable _)
	{
		bool ok = SaveManager.Instance.SaveGame();
		string msg = ok
			? "Đã lưu trạng thái game xuống user://save.json! Bạn có thể nhấn [Esc] về Menu và thử nút Tiếp tục (Continue)."
			: "Lưu game thất bại.";
		await DialogueBox.Instance.ShowSingleAsync("HỆ THỐNG LƯU", msg);
	}
}
