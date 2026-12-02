using Godot;
using System.Threading.Tasks;

/// <summary>
/// Chương 1 — Ba tháng ở đáy vực:
/// Long bị đày đọa, sỉ nhục suốt 3 tháng -> nhận tin dữ Ngân qua đời -> tuyệt vọng tự sát bất thành.
/// </summary>
public partial class Chapter1Abyss : Control
{
	private const string Chapter2ScenePath = "res://scenes/chapter2/chapter2_infirmary.tscn";

	private Control _slideMonth1;
	private Control _slideMonth2;
	private Control _slideMonth3;
	private Control _slideDespair;
	private Label _timeLabel;

	public override async void _Ready()
	{
		_slideMonth1 = GetNode<Control>("SlideMonth1");
		_slideMonth2 = GetNode<Control>("SlideMonth2");
		_slideMonth3 = GetNode<Control>("SlideMonth3");
		_slideDespair = GetNode<Control>("SlideDespair");
		_timeLabel = GetNode<Label>("HudLayer/TimeLabel");

		GameState.Instance.CurrentChapter = 1;
		SaveManager.Instance?.SaveGame();
		AudioManager.Instance?.PlayBgm("res://assets/audio/bgm_prison.wav", -9.0f);

		await PlayChapter1SequenceAsync();
	}

	private async Task PlayChapter1SequenceAsync()
	{
		// Tháng 1: Bị Đại và tay sai bắt nạt
		ShowOnly(_slideMonth1);
		_timeLabel.Text = "CHƯƠNG 1 | THÁNG THỨ 1 TRONG TRẤN THIÊN";
		await DialogueBox.Instance.ShowLinesAsync(new[]
		{
			new DialogueLine
			{
				Speaker = "ĐẠI",
				Text = "Ở cái nghĩa địa này, án chung thân nghĩa là rác rưởi. Đừng có nhìn tao bằng cái ánh mắt đó."
			},
			new DialogueLine
			{
				Speaker = "LONG (Nội tâm)",
				Text = "Không có ngày ra. Chờ đợi cũng vô nghĩa... nhưng nếu chết dần ở đây thì sao?"
			}
		});
		if (!IsInsideTree()) return;

		// Tháng 2: Suy sụp tinh thần
		ShowOnly(_slideMonth2);
		_timeLabel.Text = "CHƯƠNG 1 | THÁNG THỨ 2 — BỊ GIÀY VÒ & SỈ NHỤC";
		await ToSignal(GetTree().CreateTimer(0.6f), SceneTreeTimer.SignalName.Timeout);
		if (!IsInsideTree()) return;

		await DialogueBox.Instance.ShowSingleAsync(
			"LONG (Nội tâm)",
			"Ba tháng trôi qua trong đòn roi và nhục mạ. Dũng khí còn lại... dần cạn kiệt. Chỉ còn một thứ duy nhất giữ mình đứng vững: Ngân đang tìm bằng chứng ngoài kia."
		);
		if (!IsInsideTree()) return;

		// Tháng 3: Tin dữ về Ngân
		ShowOnly(_slideMonth3);
		_timeLabel.Text = "CHƯƠNG 1 | THÁNG THỨ 3 — TIN DỮ";
		await ToSignal(GetTree().CreateTimer(0.5f), SceneTreeTimer.SignalName.Timeout);
		if (!IsInsideTree()) return;

		await DialogueBox.Instance.ShowSingleAsync(
			"QUẢN NGỤC",
			"Số tù 2706. Có thông báo từ bên ngoài gửi vào cho mày."
		);
		if (!IsInsideTree()) return;

		await InspectOverlay.Instance.ShowInspectAsync(
			"GIẤY BÁO TỬ — TRẠI GIAM TRẤN THIÊN",
			"Thông báo gửi phạm nhân Đỗ Hoàng Long:\n\n" +
			"Người thân đăng ký: NGÂN (27 tuổi, Bác sĩ di truyền học)\n" +
			"Đã qua đời trong một vụ tai nạn giao thông khi đang thu thập tài liệu bên ngoài.\n\n" +
			"(Mọi người đều kết luận đây là tai nạn ngoài ý muốn.)",
			placeholderColor: new Color(0.58f, 0.22f, 0.22f)
		);
		if (!IsInsideTree()) return;

		// Tuyệt vọng & tự sát bất thành
		ShowOnly(_slideDespair);
		_timeLabel.Text = "CHƯƠNG 1 | ĐÁY VỰC";
		await DialogueBox.Instance.ShowLinesAsync(new[]
		{
			new DialogueLine
			{
				Speaker = "LONG",
				Text = "Ngân... Không... Không thể nào..."
			},
			new DialogueLine
			{
				Speaker = "LONG (Nội tâm)",
				Text = "Mất hết rồi. Không còn ai nữa. Sống ở đây... còn ý nghĩa gì?"
			}
		});
		if (!IsInsideTree()) return;

		AudioManager.Instance?.PlaySfx("res://assets/audio/monitor_beep.wav", -6.0f);

		await SceneTransition.Instance.ShowTitleCardAsync(
			"CHƯƠNG 2 — PHÒNG BỆNH, TUYẾT RƠI VÀ CHIẾC NHẪN",
			holdSeconds: 2.0f
		);
		if (!IsInsideTree()) return;

		await SceneTransition.Instance.FadeToSceneAsync(Chapter2ScenePath, 0.5f);
	}

	private void ShowOnly(Control active)
	{
		foreach (Control slide in new[] { _slideMonth1, _slideMonth2, _slideMonth3, _slideDespair })
		{
			slide.Visible = slide == active;
		}
	}
}
