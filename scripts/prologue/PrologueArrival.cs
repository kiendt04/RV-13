using Godot;
using System.Threading.Tasks;

/// <summary>
/// Cảnh 4 Prologue — Đến Trấn Thiên (TT-01):
/// Xe áp giải -> Quy trình nhập trại thu giữ chiếc nhẫn -> Gặp Đại trong buồng giam -> Kết Prologue.
/// </summary>
public partial class PrologueArrival : Control
{
	private const string MainMenuScenePath = "res://scenes/ui/main_menu.tscn";
	private const string Chapter1ScenePath = "res://scenes/chapter1/chapter1_abyss.tscn";

	private Control _slideVan;
	private Control _slideGate;
	private Control _slideCell;

	public override async void _Ready()
	{
		_slideVan = GetNode<Control>("SlideVan");
		_slideGate = GetNode<Control>("SlideGate");
		_slideCell = GetNode<Control>("SlideCell");

		AudioManager.Instance?.PlayBgm("res://assets/audio/bgm_prison.wav", -9.0f);
		await PlayArrivalSequenceAsync();
	}

	private async Task PlayArrivalSequenceAsync()
	{
		// 1. Trên xe áp giải hướng tới Trấn Thiên
		ShowOnly(_slideVan);
		await DialogueBox.Instance.ShowLinesAsync(new[]
		{
			new DialogueLine
			{
				Speaker = "PHẠM NHÂN GIÀ (NPC nền)",
				Text = "Trấn Thiên đấy. TT-01. Người ta gọi nó là Nghĩa địa sống."
			},
			new DialogueLine
			{
				Speaker = "PHẠM NHÂN GIÀ (NPC nền)",
				Text = "Từ ngày nó được dựng lên năm 2082, ai bước vào đây... là lịch sử quên luôn. Không thư, không thăm, không ngày ra."
			}
		});
		if (!IsInsideTree()) return;

		// 2. Cổng Trấn Thiên — thu giữ đồ cá nhân & chiếc nhẫn
		ShowOnly(_slideGate);
		await ToSignal(GetTree().CreateTimer(0.5f), SceneTreeTimer.SignalName.Timeout);
		if (!IsInsideTree()) return;

		GameState.Instance.HasRing = false;
		await InspectOverlay.Instance.ShowInspectAsync(
			"BIÊN BẢN TIẾP NHẬN — NHÀ TÙ TRẤN THIÊN (TT-01)",
			"Quét sinh trắc hoàn tất. Cấp phát đồng phục tù & gán số tù.\n\n" +
			"Tài sản cá nhân bị thu giữ:\n" +
			"• 01 chiếc nhẫn đính hôn kim loại (khắc tên mặt trong) — Đã niêm phong vào kho tài sản.",
			previewTexture: GD.Load<Texture2D>("res://assets/sprites/items/ring.png"),
			placeholderColor: new Color(0.95f, 0.84f, 0.38f)
		);
		if (!IsInsideTree()) return;

		// 3. Vào phòng giam — gặp Đại
		ShowOnly(_slideCell);
		await ToSignal(GetTree().CreateTimer(0.5f), SceneTreeTimer.SignalName.Timeout);
		if (!IsInsideTree()) return;

		await DialogueBox.Instance.ShowSingleAsync(
			"ĐẠI (Bạn cùng phòng)",
			"Lại một thằng sắp chết ở đây."
		);
		if (!IsInsideTree()) return;

		AudioManager.Instance?.PlaySfx("res://assets/audio/door_slam.wav", 0.0f);

		// Chuyển sang Chương 1 & lưu trạng thái
		GameState.Instance.CurrentChapter = 1;
		string nextScene = ResourceLoader.Exists(Chapter1ScenePath) ? Chapter1ScenePath : MainMenuScenePath;
		SaveManager.Instance?.SaveGame(nextScene);

		await SceneTransition.Instance.ShowTitleCardAsync(
			"CHƯƠNG 1 — BA THÁNG Ở ĐÁY VỰC",
			holdSeconds: 2.2f
		);
		if (!IsInsideTree()) return;

		if (ResourceLoader.Exists(Chapter1ScenePath))
		{
			await SceneTransition.Instance.FadeToSceneAsync(Chapter1ScenePath, 0.5f);
		}
		else
		{
			await DialogueBox.Instance.ShowSingleAsync(
				"HẾT PROLOGUE",
				"Bạn đã hoàn thành toàn bộ Prologue \"Tỉnh dậy trong xiềng\"! Giai đoạn 3 sẽ tiếp tục dựng Chương 1 & Chương 2."
			);
			await SceneTransition.Instance.FadeToSceneAsync(MainMenuScenePath, 0.5f);
		}
	}

	private void ShowOnly(Control activePanel)
	{
		foreach (Control panel in new[] { _slideVan, _slideGate, _slideCell })
		{
			panel.Visible = panel == activePanel;
		}
	}
}
