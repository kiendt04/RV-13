using Godot;
using System.Threading.Tasks;

/// <summary>
/// Chương 4 (Bước 33) — Đêm bùng phát (Biến cố):
/// Kế hoạch vượt ngục bị đảo lộn khi đại dịch nổ ra đồng bộ trên 10 nước lớn trong 1 đêm.
/// </summary>
public partial class Chapter4Outbreak : Control
{
	private const string EscapeScenePath = "res://scenes/chapter4/chapter4_escape.tscn";

	private ColorRect _alarmTint;
	private float _timer;

	public override async void _Ready()
	{
		_alarmTint = GetNode<ColorRect>("AlarmTint");
		GameState.Instance.CurrentChapter = 4;
		SaveManager.Instance?.SaveGame();
		AudioManager.Instance?.PlayBgm("res://assets/audio/bgm_apocalypse.wav", -9.0f);

		await PlayOutbreakSequenceAsync();
	}

	public override void _Process(double delta)
	{
		_timer += (float)delta;
		float a = 0.08f + 0.14f * Mathf.Abs(Mathf.Sin(_timer * 4.0f));
		_alarmTint.Color = new Color(0.92f, 0.12f, 0.12f, a);
	}

	private async Task PlayOutbreakSequenceAsync()
	{
		AudioManager.Instance?.PlaySfx("res://assets/audio/lab_alarm.wav", -2.0f);
		await ToSignal(GetTree().CreateTimer(0.7f), SceneTreeTimer.SignalName.Timeout);
		if (!IsInsideTree()) return;

		await DialogueBox.Instance.ShowLinesAsync(new[]
		{
			new DialogueLine
			{
				Speaker = "LONG",
				Text = "Đèn dự phòng bật rồi! Cổng khu an ninh phía dưới cũng đang tự mở loạn xạ!"
			},
			new DialogueLine
			{
				Speaker = "ÔNG BẢO",
				Text = "Không phải báo động vượt ngục đâu — nhìn màn hình tin tức khẩn cấp ở phòng trực kìa!"
			}
		});
		if (!IsInsideTree()) return;

		await InspectOverlay.Instance.ShowInspectAsync(
			"BẢN TIN KHẨN TOÀN CẦU — ĐÊM BÙNG PHÁT",
			"CẢNH BÁO CẤP ĐỘ THẢM HỌA:\n\n" +
			"• Chỉ trong đêm nay, một loại virus chưa rõ nguồn gốc đã đồng loạt bùng phát tại 10 quốc gia lớn.\n" +
			"• Mỗi nước ghi nhận trung bình 5–10 ổ dịch nổ ra CÙNG MỘT LÚC.\n" +
			"• Nạn nhân mất kiểm soát hành vi, tấn công người xung quanh.\n\n" +
			"(Long sững người: sự đồng bộ này không thể nào là tự nhiên...)",
			placeholderColor: new Color(0.88f, 0.22f, 0.22f)
		);
		if (!IsInsideTree()) return;

		await DialogueBox.Instance.ShowLinesAsync(new[]
		{
			new DialogueLine
			{
				Speaker = "ÔNG BẢO",
				Text = "Ngoài kia đang loạn rồi. Kế hoạch leo nóc bỏ đi — ta đục thẳng qua hành lang cổng chính ngay lúc cai ngục đang bỏ chạy!"
			},
			new DialogueLine
			{
				Speaker = "LONG",
				Text = "Đi thôi! Nhưng cẩn thận... tiếng gào dưới hành lang nghe không giống tiếng người bình thường."
			}
		});
		if (!IsInsideTree()) return;

		await SceneTransition.Instance.FadeToSceneAsync(EscapeScenePath, 0.45f);
	}
}
