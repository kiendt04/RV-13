using Godot;
using System.Threading.Tasks;

/// <summary>
/// Cảnh 0 Prologue — Màn hình đen:
/// Chuỗi âm thanh dạo đầu dẫn vào "HÀ NỘI — NĂM 2210".
/// </summary>
public partial class PrologueIntro : Control
{
	private const string HospitalScenePath = "res://scenes/prologue/prologue_hospital.tscn";

	private Label _subtitleLabel;
	private Label _titleLabel;

	public override async void _Ready()
	{
		_subtitleLabel = GetNode<Label>("SubtitleLabel");
		_titleLabel = GetNode<Label>("CenterContainer/TitleLabel");
		_subtitleLabel.Text = string.Empty;
		_titleLabel.Text = string.Empty;

		GameState.Instance.CurrentChapter = 0;
		await PlayIntroSequenceAsync();
	}

	private async Task PlayIntroSequenceAsync()
	{
		await DelayAsync(0.6f);
		if (!IsInsideTree()) return;

		// 1. Tiếng máy theo dõi sinh tồn
		_subtitleLabel.Text = "[Tiếng máy theo dõi sinh tồn: tít... tít... tít...]";
		for (int i = 0; i < 3; i++)
		{
			AudioManager.Instance?.PlaySfx("res://assets/audio/monitor_beep.wav", -4.0f);
			await DelayAsync(0.85f);
			if (!IsInsideTree()) return;
		}

		// 2. Tiếng còi báo động phòng thí nghiệm xa dần + tiếng la hét nhiễu qua lớp nước
		AudioManager.Instance?.PlaySfx("res://assets/audio/lab_alarm.wav", -3.0f);
		AudioManager.Instance?.PlaySfx("res://assets/audio/water_scream_muffle.wav", -4.0f);
		_subtitleLabel.Text = "[Tiếng còi báo động phòng thí nghiệm xa dần, chồng lên tiếng la hét bị nhiễu như qua lớp nước...]";
		await DelayAsync(2.3f);
		if (!IsInsideTree()) return;

		// 3. Giọng nam bí ẩn (ẩn danh) bị cắt ngang
		AudioManager.Instance?.PlaySfx("res://assets/audio/voice_muffle_cut.wav", -1.0f);
		_subtitleLabel.Text = "Giọng nam mơ hồ: \"Long... đừng—\"";
		await DelayAsync(1.8f);
		if (!IsInsideTree()) return;

		// 4. Im lặng rồi tiếng còng tay kim loại
		_subtitleLabel.Text = string.Empty;
		await DelayAsync(0.7f);
		if (!IsInsideTree()) return;

		AudioManager.Instance?.PlaySfx("res://assets/audio/handcuff_clack.wav", 0.0f);
		_subtitleLabel.Text = "*Cạch* — [Tiếng còng tay kim loại]";
		await DelayAsync(1.4f);
		if (!IsInsideTree()) return;

		_subtitleLabel.Text = string.Empty;
		await DelayAsync(0.4f);
		if (!IsInsideTree()) return;

		// 5. Gõ từng chữ: HÀ NỘI — NĂM 2210
		const string cityText = "HÀ NỘI — NĂM 2210";
		foreach (char c in cityText)
		{
			if (!IsInsideTree()) return;
			_titleLabel.Text += c;
			if (!char.IsWhiteSpace(c))
			{
				AudioManager.Instance?.PlaySfx("res://assets/audio/ui_blip.wav", -12.0f);
			}
			await DelayAsync(0.06f);
		}

		await DelayAsync(1.8f);
		if (!IsInsideTree()) return;

		await SceneTransition.Instance.FadeToSceneAsync(HospitalScenePath, 0.5f);
	}

	private async Task DelayAsync(float seconds)
	{
		await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
	}
}
