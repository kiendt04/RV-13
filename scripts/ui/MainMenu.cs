using Godot;

/// <summary>
/// Điều khiển màn hình Main Menu của game "Mẫu Vật Số 13 (Phần 1)".
/// </summary>
public partial class MainMenu : Control
{
	private const string PrologueScenePath = "res://scenes/prologue/prologue_intro.tscn";
	private const string Phase1TestScenePath = "res://scenes/dev/phase1_test.tscn";

	private Button _btnPlay;
	private Button _btnContinue;
	private Button _btnQuit;
	private Label _statusLabel;

	public override void _Ready()
	{
		_btnPlay = GetNode<Button>("CenterContainer/VBoxContainer/BtnPlay");
		_btnContinue = GetNode<Button>("CenterContainer/VBoxContainer/BtnContinue");
		_btnQuit = GetNode<Button>("CenterContainer/VBoxContainer/BtnQuit");
		_statusLabel = GetNode<Label>("CenterContainer/VBoxContainer/StatusLabel");

		_btnPlay.Pressed += OnPlayPressed;
		_btnContinue.Pressed += OnContinuePressed;
		_btnQuit.Pressed += OnQuitPressed;

		_btnContinue.Disabled = SaveManager.Instance == null || !SaveManager.Instance.HasSaveFile();
		_btnPlay.GrabFocus();
		AudioManager.Instance?.PlayBgm("res://assets/audio/bgm_menu.wav", -10.0f);
	}

	private async void OnPlayPressed()
	{
		GameState.Instance?.ResetNewGame();

		if (ResourceLoader.Exists(PrologueScenePath))
		{
			await SceneTransition.Instance.FadeToSceneAsync(PrologueScenePath);
			return;
		}

		if (ResourceLoader.Exists(Phase1TestScenePath))
		{
			await SceneTransition.Instance.FadeToSceneAsync(Phase1TestScenePath);
			return;
		}

		_statusLabel.Text = "Chưa tìm thấy scene mở đầu.";
	}

	private async void OnContinuePressed()
	{
		if (SaveManager.Instance == null) return;

		SaveData data = SaveManager.Instance.ReadSaveData();
		if (data == null)
		{
			_statusLabel.Text = "Chưa tìm thấy dữ liệu lưu hợp lệ.";
			return;
		}

		if (await SaveManager.Instance.LoadAndContinueAsync()) return;

		// Trường hợp đã chơi xong Prologue (đã lưu ở mốc Chương 1) nhưng chưa dựng scene Chương 1 (Giai đoạn 3)
		SaveManager.Instance.RestoreState(data);
		string chapterName = data.CurrentChapter switch
		{
			0 => "Prologue",
			_ => $"Chương {data.CurrentChapter}"
		};

		_statusLabel.Text = $"Đã nạp file lưu tại {chapterName} (chưa dựng scene tiếp theo).";
		await InspectOverlay.Instance.ShowInspectAsync(
			"TIẾN ĐỘ ĐÃ LƯU",
			$"Trạng thái hiện tại trong save: {chapterName}.\n" +
			$"Đã lấy lại nhẫn: {(data.HasRing ? "Có" : "Chưa (đang bị thu/mất)")}\n" +
			$"Biết sự thật về Ngân: {(data.KnowsTruthAboutNgan ? "Có" : "Chưa")}\n\n" +
			$"Scene {chapterName} sẽ được dựng ở giai đoạn tiếp theo. Hiện tại bạn có thể bấm \"Chơi mới\" hoặc dùng file lưu giữa chừng qua Esc.",
			placeholderColor: new Color(0.28f, 0.58f, 0.78f)
		);
	}

	private void OnQuitPressed()
	{
		GetTree().Quit();
	}
}
