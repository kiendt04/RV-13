using Godot;
using System.Threading.Tasks;

/// <summary>
/// Chương 2 — Phòng bệnh nhà tù & Tuyết rơi:
/// Long tỉnh dậy tay bị xích, phát hiện mất nhẫn đính hôn -> gặp Ông Bảo -> biết sự thật về cái chết của Ngân.
/// </summary>
public partial class Chapter2Infirmary : Node2D
{
	private const string CombatTutorialPath = "res://scenes/chapter2/chapter2_combat_tutorial.tscn";

	private Node2D _baoNode;

	public override async void _Ready()
	{
		_baoNode = GetNode<Node2D>("RoomVisuals/BaoNPC");
		_baoNode.Visible = false;

		GameState.Instance.CurrentChapter = 2;
		SaveManager.Instance?.SaveGame();
		AudioManager.Instance?.PlayBgm("res://assets/audio/bgm_prison.wav", -9.0f);

		if (DialogueBox.Instance != null)
		{
			DialogueBox.Instance.DialogueEventTriggered += OnDialogueEvent;
		}

		await PlayInfirmarySequenceAsync();
	}

	public override void _ExitTree()
	{
		if (DialogueBox.Instance != null)
		{
			DialogueBox.Instance.DialogueEventTriggered -= OnDialogueEvent;
		}
	}

	private void OnDialogueEvent(string eventId)
	{
		if (eventId == "reveal_ngan_truth")
		{
			GameState.Instance.KnowsTruthAboutNgan = true;
		}
	}

	private async Task PlayInfirmarySequenceAsync()
	{
		await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);
		if (!IsInsideTree()) return;

		await DialogueBox.Instance.ShowLinesAsync(new[]
		{
			new DialogueLine
			{
				Speaker = "LONG",
				Text = "(Phòng bệnh nhà tù... Ngoài cửa sổ tuyết bắt đầu rơi. Không có ai ở đây.)"
			},
			new DialogueLine
			{
				Speaker = "LONG",
				Text = "Khoan đã... Ngón tay mình... Chiếc nhẫn đính hôn đâu rồi?!"
			}
		});
		if (!IsInsideTree()) return;

		// Long định lao ra nhưng tay bị xích
		AudioManager.Instance?.PlaySfx("res://assets/audio/handcuff_clack.wav", -2.0f);
		await DialogueBox.Instance.ShowSingleAsync(
			"LONG",
			"*Cạch!* — Khốn kiếp, tay bị xích vào thành giường rồi!"
		);
		if (!IsInsideTree()) return;

		// Ông Bảo xuất hiện (áo dài tay che hình xăm, tóc bạc, sẹo lông mày trái)
		_baoNode.Visible = true;
		_baoNode.Position = new Vector2(110, 198);
		Tween enterTween = CreateTween();
		enterTween.TweenProperty(_baoNode, "position", new Vector2(186, 198), 0.7f);
		await ToSignal(enterTween, Tween.SignalName.Finished);
		if (!IsInsideTree()) return;

		await DialogueBox.Instance.ShowSequenceAsync("res://data/dialogues/chapter2_bao.json");
		if (!IsInsideTree()) return;

		await SceneTransition.Instance.FadeToSceneAsync(CombatTutorialPath, 0.45f);
	}
}
