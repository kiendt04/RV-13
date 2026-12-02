using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// Cảnh 2 Prologue — Hồi tưởng 1: Phòng thí nghiệm NTK-2706 (tông màu ấm):
/// - Tutorial di chuyển (WASD) + tương tác (E / Space).
/// - Kiểm tra 3 manh mối: Lồng chuột bạch 7-12, Hồ sơ vật chủ 2207, Khay 13 mẫu.
/// - Thoại ngắn với Quân (chỉ thấy vai/lưng, không lộ phản diện) -> báo động cắt về hiện tại.
/// </summary>
public partial class PrologueLab : Node2D
{
	private const string VerdictScenePath = "res://scenes/prologue/prologue_verdict.tscn";

	private PlayerController _player;
	private Camera2D _playerCamera;
	private Label _hudLabel;
	private ColorRect _alarmFlash;
	private Node2D _quanNode;

	private readonly HashSet<string> _cluesChecked = new();
	private bool _sequenceEnding;

	public override void _Ready()
	{
		_player = GetNode<PlayerController>("Player");
		_playerCamera = _player.GetNode<Camera2D>("Camera2D");
		_player.SetCameraLimits(0, 0, 640, 360);

		_hudLabel = GetNode<Label>("HudLayer/InstructionLabel");
		_alarmFlash = GetNode<ColorRect>("HudLayer/AlarmFlash");
		_quanNode = GetNode<Node2D>("LabVisuals/QuanNPC");

		GetNode<Interactable>("SpotRats").Interacted += OnClueInteracted;
		GetNode<Interactable>("SpotAstronaut").Interacted += OnClueInteracted;
		GetNode<Interactable>("SpotTray").Interacted += OnClueInteracted;

		AudioManager.Instance?.PlayBgm("res://assets/audio/bgm_tension.wav", -10.0f);
		RefreshHud();
	}

	private async void OnClueInteracted(Interactable target)
	{
		if (_sequenceEnding) return;

		switch (target.InteractId)
		{
			case "rats":
				await InspectOverlay.Instance.ShowInspectAsync(
					"LỒNG CHUỘT BẠCH — ĐỐI TƯỢNG 7-12",
					"Nhật ký nghiên cứu:\n\n" +
					"\"Đối tượng số 7-12: ăn khỏe bất thường. Hành vi bầy đàn tăng.\n" +
					"Một cá thể bắt đầu... chia sẻ thức ăn theo thứ bậc.\n" +
					"(Gạch bỏ) Chắc mình nghĩ nhiều quá.\"",
					previewTexture: GD.Load<Texture2D>("res://assets/sprites/items/lab_rats.png"),
					placeholderColor: new Color(0.85f, 0.72f, 0.45f)
				);
				break;

			case "astronaut":
				await InspectOverlay.Instance.ShowInspectAsync(
					"HỒ SƠ VẬT CHỦ ĐẦU TIÊN (2207)",
					"\"Phi hành gia (chuyến thám hiểm 2207) — phơi nhiễm trực tiếp với NTK-2706.\n" +
					"Không có biểu hiện bệnh lý.\n" +
					"Chỉ ghi nhận: thèm ăn tăng, khẩu vị chuyển sang thịt bò gần sống.\n" +
					"Chưa ghi nhận lây nhiễm chéo.\"",
					previewTexture: GD.Load<Texture2D>("res://assets/sprites/items/lab_dossier.png"),
					placeholderColor: new Color(0.68f, 0.52f, 0.36f)
				);
				break;

			case "tray":
				// Camera zoom nhẹ và khựng 1 giây ở vị trí thứ 13 trên khay mẫu
				_player.CanMove = false;
				Tween zoomIn = CreateTween();
				zoomIn.TweenProperty(_playerCamera, "zoom", new Vector2(1.25f, 1.25f), 0.35f);
				await ToSignal(zoomIn, Tween.SignalName.Finished);
				await ToSignal(GetTree().CreateTimer(1.0f), SceneTreeTimer.SignalName.Timeout);

				await InspectOverlay.Instance.ShowInspectAsync(
					"KHAY LƯU MẪU NTK-2706 (13 VỊ TRÍ)",
					"Trên khay đếm được tất cả 13 vị trí đặt mẫu.\n\n" +
					"Ở vị trí cuối cùng (số 13), ống mẫu hiện vẫn đang nằm nguyên và phát sáng nhẹ...",
					previewTexture: GD.Load<Texture2D>("res://assets/sprites/items/lab_tray.png"),
					placeholderColor: new Color(0.28f, 0.85f, 0.88f)
				);

				Tween zoomOut = CreateTween();
				zoomOut.TweenProperty(_playerCamera, "zoom", Vector2.One, 0.25f);
				await ToSignal(zoomOut, Tween.SignalName.Finished);
				_player.CanMove = true;
				break;
		}

		_cluesChecked.Add(target.InteractId);
		GameState.Instance.MarkClueViewed($"lab_{target.InteractId}");
		RefreshHud();

		if (_cluesChecked.Count >= 3 && !_sequenceEnding)
		{
			await TriggerQuanDialogueAndAlarmAsync();
		}
	}

	private void RefreshHud()
	{
		_hudLabel.Text = $"HỒI TƯỞNG PHÒNG LAB | [WASD] Đi lại • [E] Kiểm tra 3 điểm ({_cluesChecked.Count}/3): Lồng chuột • Hồ sơ 2207 • Khay mẫu";
	}

	private async Task TriggerQuanDialogueAndAlarmAsync()
	{
		_sequenceEnding = true;
		_player.CanMove = false;
		_hudLabel.Text = "HỒI TƯỞNG PHÒNG LAB — Hoài niệm";

		// Quân tiến lại gần Long (giữ góc quay lưng/qua vai)
		Tween moveQuan = CreateTween();
		moveQuan.TweenProperty(_quanNode, "position", _player.Position + new Vector2(22, -4), 0.7f);
		await ToSignal(moveQuan, Tween.SignalName.Finished);

		await DialogueBox.Instance.ShowLinesAsync(new[]
		{
			new DialogueLine
			{
				Speaker = "QUÂN (Bạn thân — chỉ thấy vai & giọng nói)",
				Text = "Ba năm rồi, Long. Nó nằm im như đang... chờ mình hiểu nó."
			},
			new DialogueLine
			{
				Speaker = "LONG",
				Text = "Hay là nó chờ mình lơ là."
			},
			new DialogueLine
			{
				Speaker = "QUÂN",
				Text = "(Cười nhẹ) Cậu lúc nào cũng sợ nó. Còn tớ thì nghĩ — biết đâu nó là món quà thì sao?"
			},
			new DialogueLine
			{
				Speaker = "LONG",
				Text = "Chưa hiểu rõ nó là gì, thì đừng gọi nó là quà."
			}
		});

		// Còi báo động từ hiện tại cắt ngang hồi tưởng
		AudioManager.Instance?.PlaySfx("res://assets/audio/lab_alarm.wav", -2.0f);
		Tween flashTween = CreateTween();
		flashTween.TweenProperty(_alarmFlash, "modulate:a", 0.55f, 0.12f);
		flashTween.TweenProperty(_alarmFlash, "modulate:a", 0.0f, 0.18f);
		flashTween.TweenProperty(_alarmFlash, "modulate:a", 0.65f, 0.12f);
		await ToSignal(flashTween, Tween.SignalName.Finished);

		await SceneTransition.Instance.FadeToSceneAsync(VerdictScenePath, 0.45f);
	}
}
