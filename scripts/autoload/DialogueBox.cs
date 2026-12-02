using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// Autoload quản lý UI hộp thoại ở cạnh dưới màn hình:
/// - Hiệu ứng gõ chữ từng ký tự (typewriter).
/// - Hỗ trợ tối đa 3 lựa chọn trả lời.
/// - Khóa di chuyển người chơi khi hộp thoại đang mở (qua IsOpen).
/// </summary>
public partial class DialogueBox : CanvasLayer
{
	public static DialogueBox Instance { get; private set; }

	[Signal]
	public delegate void DialogueEventTriggeredEventHandler(string eventId);

	[Export] public float SecondsPerCharacter { get; set; } = 0.022f;

	public bool IsOpen { get; private set; }

	private Control _clickCatcher;
	private PanelContainer _panel;
	private PanelContainer _portraitFrame;
	private TextureRect _portraitRect;
	private Label _speakerLabel;
	private Label _textLabel;
	private Label _continueHint;
	private VBoxContainer _choicesContainer;

	private TaskCompletionSource<bool> _advanceTcs;
	private TaskCompletionSource<int> _choiceTcs;
	private bool _isTyping;
	private bool _forceClosed;
	private ulong _openedFrame;

	public override void _Ready()
	{
		Instance = this;
		_clickCatcher = GetNode<Control>("ClickCatcher");
		_panel = GetNode<PanelContainer>("DialoguePanel");
		_portraitFrame = GetNode<PanelContainer>("DialoguePanel/Margin/HBox/PortraitFrame");
		_portraitRect = GetNode<TextureRect>("DialoguePanel/Margin/HBox/PortraitFrame/PortraitRect");
		_speakerLabel = GetNode<Label>("DialoguePanel/Margin/HBox/VBox/SpeakerLabel");
		_textLabel = GetNode<Label>("DialoguePanel/Margin/HBox/VBox/TextLabel");
		_continueHint = GetNode<Label>("DialoguePanel/Margin/HBox/VBox/ContinueHint");
		_choicesContainer = GetNode<VBoxContainer>("ChoicesContainer");

		_clickCatcher.GuiInput += OnClickCatcherGuiInput;
		_panel.GuiInput += OnClickCatcherGuiInput;
		HideBox();
	}

	private void OnClickCatcherGuiInput(InputEvent @event)
	{
		if (!IsOpen || _choiceTcs != null) return;
		if (Engine.GetProcessFrames() <= _openedFrame) return;

		if (@event is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
		{
			GetViewport().SetInputAsHandled();
			TryAdvanceOrFinishTyping();
		}
	}

	private void TryAdvanceOrFinishTyping()
	{
		if (_isTyping)
		{
			_isTyping = false;
			return;
		}
		_advanceTcs?.TrySetResult(true);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!IsOpen) return;
		if (Engine.GetProcessFrames() <= _openedFrame) return;

		// Nếu đang chờ người chơi bấm nút lựa chọn thì không tự bỏ qua bằng phím interact
		if (_choiceTcs != null) return;

		bool advancePressed = @event.IsActionPressed("interact")
			|| (@event is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left);

		if (!advancePressed) return;

		GetViewport().SetInputAsHandled();
		TryAdvanceOrFinishTyping();
	}

	/// <summary>
	/// Mở hội thoại từ file JSON (res://data/dialogues/...).
	/// Trả về ChoiceId người chơi đã chọn (hoặc -1 nếu không có lựa chọn).
	/// </summary>
	public Task<int> ShowSequenceAsync(string jsonPath)
	{
		DialogueSequence seq = DialogueLoader.LoadSequence(jsonPath);
		return ShowLinesAsync(seq.Lines);
	}

	/// <summary>
	/// Hiển thị lần lượt danh sách các dòng thoại; trả về ChoiceId cuối cùng được chọn (-1 nếu không có).
	/// </summary>
	public async Task<int> ShowLinesAsync(IEnumerable<DialogueLine> lines)
	{
		IsOpen = true;
		_forceClosed = false;
		_openedFrame = Engine.GetProcessFrames();
		_clickCatcher.Visible = true;
		_panel.Visible = true;

		int lastChoiceId = -1;

		try
		{
			foreach (DialogueLine line in lines)
			{
				if (_forceClosed) break;
				lastChoiceId = await PlaySingleLineAsync(line, lastChoiceId);
			}
		}
		finally
		{
			HideBox();
		}

		return lastChoiceId;
	}

	/// <summary>
	/// Tiện ích hiển thị nhanh 1 câu độc thoại hoặc thoại đơn giản.
	/// </summary>
	public Task ShowSingleAsync(string speaker, string text)
		=> ShowLinesAsync(new[] { new DialogueLine { Speaker = speaker, Text = text } });

	/// <summary>
	/// Đóng khẩn cấp hộp thoại (khi người chơi chọn Về Menu chính từ PauseMenu).
	/// </summary>
	public void ForceClose()
	{
		_forceClosed = true;
		_isTyping = false;
		_advanceTcs?.TrySetResult(false);
		_choiceTcs?.TrySetResult(0);
		HideBox();
	}

	private async Task<int> PlaySingleLineAsync(DialogueLine line, int currentChoiceId)
	{
		if (_forceClosed) return currentChoiceId;

		if (!string.IsNullOrEmpty(line.EventId))
		{
			EmitSignal(SignalName.DialogueEventTriggered, line.EventId);
		}

		ClearChoices();
		_continueHint.Visible = false;
		_speakerLabel.Text = string.IsNullOrEmpty(line.Speaker) ? "..." : line.Speaker;
		_speakerLabel.Visible = !string.IsNullOrEmpty(line.Speaker);
		UpdatePortrait(line);

		await TypeTextAsync(line.Text ?? string.Empty);
		if (_forceClosed) return currentChoiceId;

		if (line.Choices != null && line.Choices.Count > 0)
		{
			DialogueChoice chosen = await WaitForChoiceAsync(line.Choices);
			if (_forceClosed) return currentChoiceId;
			if (chosen.FollowUpLines != null && chosen.FollowUpLines.Count > 0)
			{
				foreach (DialogueLine followUp in chosen.FollowUpLines)
				{
					if (_forceClosed) return currentChoiceId;
					await PlaySingleLineAsync(followUp, chosen.ChoiceId);
				}
			}
			return chosen.ChoiceId;
		}

		_continueHint.Visible = true;
		_advanceTcs = new TaskCompletionSource<bool>();
		await _advanceTcs.Task;
		_advanceTcs = null;
		return currentChoiceId;
	}

	private async Task TypeTextAsync(string fullText)
	{
		_textLabel.Text = fullText;
		_textLabel.VisibleCharacters = 0;
		_isTyping = true;

		int total = fullText.Length;
		for (int i = 1; i <= total; i++)
		{
			if (!_isTyping) break;
			_textLabel.VisibleCharacters = i;
			if (i % 3 == 1 && !char.IsWhiteSpace(fullText[i - 1]))
			{
				AudioManager.Instance?.PlaySfx("res://assets/audio/ui_blip.wav", -10.0f);
			}
			await ToSignal(GetTree().CreateTimer(SecondsPerCharacter), SceneTreeTimer.SignalName.Timeout);
		}

		_textLabel.VisibleCharacters = -1;
		_isTyping = false;
	}

	private async Task<DialogueChoice> WaitForChoiceAsync(List<DialogueChoice> choices)
	{
		_choicesContainer.Visible = true;
		_choiceTcs = new TaskCompletionSource<int>();

		for (int i = 0; i < choices.Count; i++)
		{
			int index = i;
			Button btn = new()
			{
				Text = $"{i + 1}. {choices[i].Text}",
				Alignment = HorizontalAlignment.Left
			};
			btn.AddThemeFontSizeOverride("font_size", 11);
			btn.Pressed += () => _choiceTcs?.TrySetResult(index);
			_choicesContainer.AddChild(btn);

			if (i == 0) btn.GrabFocus();
		}

		int selectedIndex = await _choiceTcs.Task;
		_choiceTcs = null;
		ClearChoices();
		return choices[selectedIndex];
	}

	private void ClearChoices()
	{
		_choicesContainer.Visible = false;
		foreach (Node child in _choicesContainer.GetChildren())
		{
			child.QueueFree();
		}
	}

	private void UpdatePortrait(DialogueLine line)
	{
		if (_portraitFrame == null || _portraitRect == null) return;

		string portraitKey = ResolvePortraitKey(line);
		if (string.IsNullOrEmpty(portraitKey))
		{
			_portraitFrame.Visible = false;
			_portraitRect.Texture = null;
			return;
		}

		string path = $"res://assets/sprites/portraits/{portraitKey}.png";
		if (ResourceLoader.Exists(path))
		{
			_portraitRect.Texture = GD.Load<Texture2D>(path);
			_portraitFrame.Visible = true;
		}
		else
		{
			_portraitFrame.Visible = false;
			_portraitRect.Texture = null;
		}
	}

	private static string ResolvePortraitKey(DialogueLine line)
	{
		if (!string.IsNullOrEmpty(line.PortraitId))
		{
			// Giữ bí mật khuôn mặt Quân theo Story Bible
			if (line.PortraitId.Contains("quan", System.StringComparison.OrdinalIgnoreCase)) return string.Empty;
			return line.PortraitId.ToLowerInvariant();
		}

		string speaker = (line.Speaker ?? string.Empty).ToUpperInvariant();
		if (string.IsNullOrEmpty(speaker)) return string.Empty;
		if (speaker.Contains("QUÂN")) return string.Empty;
		if (speaker.Contains("LONG")) return "long";
		if (speaker.Contains("BẢO")) return "bao";
		if (speaker.Contains("ĐẠI")) return "dai";
		if (speaker.Contains("ĐIỀU TRA")) return "investigator";
		if (speaker.Contains("BÁC SĨ")) return "doctor";
		if (speaker.Contains("NGÂN")) return "ngan";
		return string.Empty;
	}

	private void HideBox()
	{
		IsOpen = false;
		_isTyping = false;
		_advanceTcs = null;
		_choiceTcs = null;
		_clickCatcher.Visible = false;
		_panel.Visible = false;
		ClearChoices();
	}
}
