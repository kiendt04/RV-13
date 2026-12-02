using Godot;
using System.Threading.Tasks;

/// <summary>
/// Cảnh 3 Prologue — Phán quyết:
/// Montage biên niên (xe lăn -> tòa án -> báo hologram) -> cao trào Ngân hét ở hành lang -> cận cảnh chiếc nhẫn.
/// </summary>
public partial class PrologueVerdict : Control
{
	private const string ArrivalScenePath = "res://scenes/prologue/prologue_arrival.tscn";

	private Control _panelCorridor;
	private Control _panelCourt;
	private Control _panelNews;
	private Control _panelNgan;
	private Control _panelRing;

	public override async void _Ready()
	{
		_panelCorridor = GetNode<Control>("SlideCorridor");
		_panelCourt = GetNode<Control>("SlideCourt");
		_panelNews = GetNode<Control>("SlideNews");
		_panelNgan = GetNode<Control>("SlideNgan");
		_panelRing = GetNode<Control>("SlideRing");

		AudioManager.Instance?.PlayBgm("res://assets/audio/bgm_tension.wav", -10.0f);
		await PlayVerdictSequenceAsync();
	}

	private async Task PlayVerdictSequenceAsync()
	{
		ShowOnly(_panelCorridor);
		await DialogueBox.Instance.ShowSingleAsync(
			"THẨM PHÁN (Thuyết minh)",
			"\"Bị cáo Đỗ Hoàng Long... phạm tội cố ý phá hoại bản mẫu nghiên cứu NTK-2706,\""
		);
		if (!IsInsideTree()) return;

		ShowOnly(_panelCourt);
		await DialogueBox.Instance.ShowSingleAsync(
			"THẨM PHÁN (Thuyết minh)",
			"\"...gây phát tán, làm tử vong nhiều cán bộ nghiên cứu...\""
		);
		if (!IsInsideTree()) return;

		ShowOnly(_panelNews);
		await DialogueBox.Instance.ShowSingleAsync(
			"THẨM PHÁN (Thuyết minh)",
			"\"Tòa tuyên án: CHUNG THÂN.\""
		);
		if (!IsInsideTree()) return;

		// Cao trào cảm xúc: Ngân ở cuối hành lang bệnh viện
		ShowOnly(_panelNgan);
		await ToSignal(GetTree().CreateTimer(0.6f), SceneTreeTimer.SignalName.Timeout);
		if (!IsInsideTree()) return;

		await DialogueBox.Instance.ShowSingleAsync(
			"NGÂN",
			"Long! Em tin anh! Không phải anh làm! Em sẽ tìm ra bằng chứng, anh nghe không—"
		);
		if (!IsInsideTree()) return;

		// Cửa xe áp giải đóng sập cắt ngang câu nói
		AudioManager.Instance?.PlaySfx("res://assets/audio/door_slam.wav", 0.0f);
		ShowOnly(_panelRing);
		await ToSignal(GetTree().CreateTimer(0.9f), SceneTreeTimer.SignalName.Timeout);
		if (!IsInsideTree()) return;

		await DialogueBox.Instance.ShowSingleAsync(
			"LONG (Trong xe áp giải)",
			"(Chiếc nhẫn đính hôn trên tay Long, mặt trong khắc một cái tên.)"
		);

		await SceneTransition.Instance.FadeToSceneAsync(ArrivalScenePath, 0.5f);
	}

	private void ShowOnly(Control activePanel)
	{
		foreach (Control panel in new[] { _panelCorridor, _panelCourt, _panelNews, _panelNgan, _panelRing })
		{
			panel.Visible = panel == activePanel;
		}
	}
}
