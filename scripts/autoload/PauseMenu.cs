using Godot;

/// <summary>
/// Autoload Menu Tạm Dừng (mở bằng phím Esc ở bất kỳ scene chơi nào):
/// - Tiếp tục chơi
/// - Lưu tiến độ tại cảnh hiện tại
/// - Quay về Menu chính
/// - Thoát game
/// </summary>
public partial class PauseMenu : CanvasLayer
{
	public static PauseMenu Instance { get; private set; }

	private const string MainMenuPath = "res://scenes/ui/main_menu.tscn";

	private Button _btnPauseCorner;
	private ColorRect _dimmer;
	private PanelContainer _panel;
	private Button _btnResume;
	private Button _btnSave;
	private Button _btnMainMenu;
	private Button _btnQuit;
	private Label _statusLabel;

	public bool IsPaused { get; private set; }

	public override void _Ready()
	{
		Instance = this;
		ProcessMode = ProcessModeEnum.Always;

		_btnPauseCorner = GetNode<Button>("BtnPauseCorner");
		_dimmer = GetNode<ColorRect>("Dimmer");
		_panel = GetNode<PanelContainer>("CenterContainer/Panel");
		_btnResume = GetNode<Button>("CenterContainer/Panel/Margin/VBox/BtnResume");
		_btnSave = GetNode<Button>("CenterContainer/Panel/Margin/VBox/BtnSave");
		_btnMainMenu = GetNode<Button>("CenterContainer/Panel/Margin/VBox/BtnMainMenu");
		_btnQuit = GetNode<Button>("CenterContainer/Panel/Margin/VBox/BtnQuit");
		_statusLabel = GetNode<Label>("CenterContainer/Panel/Margin/VBox/StatusLabel");

		_btnPauseCorner.Pressed += () => SetPaused(true);
		_btnResume.Pressed += () => SetPaused(false);
		_btnSave.Pressed += OnSavePressed;
		_btnMainMenu.Pressed += OnMainMenuPressed;
		_btnQuit.Pressed += () => GetTree().Quit();

		SetPaused(false);
	}

	public override void _Process(double delta)
	{
		string currentPath = GetTree().CurrentScene?.SceneFilePath ?? string.Empty;
		bool showCorner = !IsPaused
			&& currentPath != MainMenuPath
			&& !string.IsNullOrEmpty(currentPath)
			&& InspectOverlay.Instance?.IsOpen != true;
		_btnPauseCorner.Visible = showCorner;
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!@event.IsActionPressed("pause")) return;

		if (!IsPaused)
		{
			if (InspectOverlay.Instance?.IsOpen == true) return;

			string currentPath = GetTree().CurrentScene?.SceneFilePath ?? string.Empty;
			if (currentPath == MainMenuPath) return;
		}

		GetViewport().SetInputAsHandled();
		SetPaused(!IsPaused);
	}

	public void SetPaused(bool paused)
	{
		IsPaused = paused;
		GetTree().Paused = paused;
		_dimmer.Visible = paused;
		_panel.Visible = paused;
		_statusLabel.Text = string.Empty;

		if (paused)
		{
			_btnResume.GrabFocus();
		}
	}

	private void OnSavePressed()
	{
		bool ok = SaveManager.Instance != null && SaveManager.Instance.SaveGame();
		_statusLabel.Text = ok
			? "Đã lưu tiến độ tại cảnh hiện tại!"
			: "Không thể lưu game lúc này.";
	}

	private async void OnMainMenuPressed()
	{
		SetPaused(false);
		DialogueBox.Instance?.ForceClose();
		await SceneTransition.Instance.FadeToSceneAsync(MainMenuPath, 0.35f);
	}
}
