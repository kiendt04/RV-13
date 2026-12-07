using Godot;
using System.Threading.Tasks;

/// <summary>
/// Chương 4 (Bước 34) — Thoát khỏi Trấn Thiên giữa hỗn loạn:
/// - Kiểm tra nạn nhân nhiễm bệnh -> nhận ra triệu chứng giống zombie và giống y hệt NTK-2706.
/// - Né các nạn nhân nhiễm bệnh tuần tra qua vách chắn để tới cổng ngoài cùng Ông Bảo.
/// </summary>
public partial class Chapter4Escape : Node2D
{
	private const string EndingScenePath = "res://scenes/chapter4/ending_part1.tscn";

	private PlayerController _player;
	private Label _hudLabel;
	private Label _hpLabel;
	private ColorRect _alarmTint;
	private Node2D _waypoint;

	private bool _inspectedInfected;
	private int _hp = 3;
	private float _hitCooldown;
	private float _timer;

	public override async void _Ready()
	{
		_player = GetNode<PlayerController>("Player");
		_player.MoveSpeed = 112.0f;
		_player.SetCameraLimits(0, 0, 1100, 360);

		_hudLabel = GetNode<Label>("HudLayer/TopPanel/Margin/VBox/ObjectiveLabel");
		_hpLabel = GetNode<Label>("HudLayer/TopPanel/Margin/VBox/HpLabel");
		_alarmTint = GetNode<ColorRect>("HudLayer/AlarmTint");
		_waypoint = GetNode<Node2D>("WaypointMarker");

		GetNode<Interactable>("SpotInfected").Interacted += OnInfectedInspected;
		GetNode<Interactable>("SpotExitGate").Interacted += OnExitGateReached;

		foreach (Node node in GetTree().GetNodesInGroup("ch4_infected"))
		{
			if (node is GuardPatrol infected)
			{
				infected.PlayerDetected += () => OnTouchedInfected(infected);
			}
		}

		UpdateHud();
		AudioManager.Instance?.PlayBgm("res://assets/audio/bgm_apocalypse.wav", -9.0f);
		await DialogueBox.Instance.ShowSingleAsync(
			"ÔNG BẢO",
			"Cổng chính ở cuối hành lang bên phải! Nhưng có mấy người bị nhiễm bệnh đang chặn đường — hãy kiểm tra xem họ bị làm sao rồi né qua tới cổng!"
		);
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_timer += dt;
		if (_hitCooldown > 0f) _hitCooldown -= dt;

		float a = 0.05f + 0.09f * Mathf.Abs(Mathf.Sin(_timer * 4.5f));
		_alarmTint.Color = new Color(0.92f, 0.12f, 0.12f, a);

		if (_waypoint.Visible)
		{
			Label arrow = _waypoint.GetNode<Label>("Arrow");
			arrow.Position = new Vector2(-40, -38 + Mathf.Sin(_timer * 5.0f) * 3.0f);
		}
	}

	private async void OnInfectedInspected(Interactable target)
	{
		if (_inspectedInfected) return;
		_inspectedInfected = true;

		await InspectOverlay.Instance.ShowInspectAsync(
			"NẠN NHÂN NHIỄM BỆNH — TRẤN THIÊN",
			"Biểu hiện: Mắt trắng đục, mất lý trí, gầm gừ lao vào cắn xé người sống giống hệt zombie...\n\n" +
			"Long sững người quan sát kỹ vùng mạch máu sẫm màu trên cổ nạn nhân:\n" +
			"Triệu chứng này GIỐNG Y HỆT loại virus NTK-2706 trong phòng thí nghiệm nơi anh từng làm việc!",
			placeholderColor: new Color(0.75f, 0.24f, 0.28f)
		);
		if (!IsInsideTree()) return;

		await DialogueBox.Instance.ShowLinesAsync(new[]
		{
			new DialogueLine
			{
				Speaker = "LONG (Bàng hoàng)",
				Text = "Không thể nào... Điều tra viên nói toàn bộ các mẫu đã bị tiêu hủy rồi mà! Triệu chứng này... giống y hệt NTK-2706 ở phòng thí nghiệm!"
			},
			new DialogueLine
			{
				Speaker = "ÔNG BẢO (Hét từ phía cổng)",
				Text = "Đừng đứng thẫn thờ nữa! Chạy qua chỗ các vách chắn, né bọn chúng ra tới cổng ngay!"
			}
		});
		if (!IsInsideTree()) return;

		UpdateHud();
	}

	private async void OnTouchedInfected(GuardPatrol infected)
	{
		if (_hitCooldown > 0f) return;
		_hitCooldown = 1.4f;
		infected.ResetPatrol();

		_hp = Mathf.Max(0, _hp - 1);
		AudioManager.Instance?.PlaySfx("res://assets/audio/punch_hit.wav", -1.0f);
		UpdateHud();

		if (_hp <= 0)
		{
			_player.CanMove = false;
			await DialogueBox.Instance.ShowSingleAsync(
				"BỊ BAO VÂY!",
				"Long bị thương nặng giữa hành lang! Hãy tận dụng các bàn/cột chắn tầm nhìn để chạy tới cổng thoát."
			);
			if (!IsInsideTree()) return;
			_hp = 3;
			_player.Position = _inspectedInfected ? new Vector2(310, 220) : new Vector2(96, 220);
			_player.CanMove = true;
			UpdateHud();
		}
		else
		{
			await DialogueBox.Instance.ShowSingleAsync(
				"CẨN THẬN!",
				$"Bị kẻ nhiễm bệnh lao trúng! (-1 Máu, còn {_hp}/3). Hãy nấp sau bàn/cột!"
			);
		}
	}

	private async void OnExitGateReached(Interactable target)
	{
		if (!_inspectedInfected)
		{
			await DialogueBox.Instance.ShowSingleAsync(
				"LONG",
				"Khoan đã! Trước khi ra ngoài, mình phải kiểm tra [Nạn nhân nhiễm bệnh] ở đầu hành lang xem đây có phải thứ từ phòng thí nghiệm không!"
			);
			return;
		}

		_player.CanMove = false;
		AudioManager.Instance?.PlaySfx("res://assets/audio/door_slam.wav", -1.0f);
		await DialogueBox.Instance.ShowSingleAsync(
			"ÔNG BẢO",
			"Ra được rồi! Đóng cửa ngăn bọn chúng lại!"
		);
		if (!IsInsideTree()) return;

		await SceneTransition.Instance.FadeToSceneAsync(EndingScenePath, 0.55f);
	}

	private void UpdateHud()
	{
		string hearts = new string('♥', _hp) + new string('♡', 3 - _hp);
		_hpLabel.Text = $"Sức khỏe: {hearts} ({_hp}/3)";

		if (!_inspectedInfected)
		{
			_hudLabel.Text = "▶ Bước 1: Kiểm tra [Nạn nhân nhiễm bệnh] ở đầu hành lang.";
			_waypoint.Position = GetNode<Node2D>("SpotInfected").Position;
			_waypoint.Visible = true;
		}
		else
		{
			_hudLabel.Text = "▶ Bước 2: Né kẻ nhiễm bệnh qua vách chắn, chạy tới [Cổng thoát TT-01] bên phải!";
			_waypoint.Position = GetNode<Node2D>("SpotExitGate").Position;
			_waypoint.Visible = true;
		}
	}
}
