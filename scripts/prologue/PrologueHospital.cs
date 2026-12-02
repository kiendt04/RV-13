using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// Cảnh 1 Prologue — Phòng bệnh công nghệ cao năm 2210:
/// - Thẩm vấn ban đầu (3 lựa chọn thoại) kèm máy chiếu hồ sơ 3D và video camera an ninh giả lập.
/// - Gameplay quan sát hạn chế trên giường: 4 điểm tương tác (Còng tay, Hologram, Cửa sổ, Bàn đầu giường).
/// - Chuyển lóe trắng sang Cảnh 2 (Hồi tưởng Phòng thí nghiệm).
/// </summary>
public partial class PrologueHospital : Node2D
{
	private const string LabScenePath = "res://scenes/prologue/prologue_lab.tscn";

	private Label _hudInstruction;
	private Button _btnContinue;
	private Label _hologramAlert;
	private ColorRect _flyingCar1;
	private ColorRect _flyingCar2;

	// Máy chiếu Hồ sơ 3D & Camera an ninh CCTV
	private PanelContainer _projectorPanel;
	private Control _profile3DView;
	private Control _cctvView;
	private ColorRect _cctvRedTint;
	private Control _cctvLong;
	private Label _cctvRecLabel;
	private ColorRect _cctvLostBanner;
	private ColorRect _projectorLight;

	private readonly Dictionary<string, Label> _spotBadges = new();
	private readonly HashSet<string> _inspectedSpots = new();
	private bool _inspectionActive;
	private bool _cctvActive;
	private bool _cctvLost;
	private float _pulseTimer;

	public override async void _Ready()
	{
		_hudInstruction = GetNode<Label>("HudLayer/InstructionLabel");
		_btnContinue = GetNode<Button>("HudLayer/BtnContinue");
		_hologramAlert = GetNode<Label>("RoomVisuals/HologramMonitor/AlertText");
		_flyingCar1 = GetNode<ColorRect>("RoomVisuals/Window/FlyingCar1");
		_flyingCar2 = GetNode<ColorRect>("RoomVisuals/Window/FlyingCar2");

		_projectorPanel = GetNode<PanelContainer>("HudLayer/ProjectorPanel");
		_profile3DView = GetNode<Control>("HudLayer/ProjectorPanel/Margin/Profile3DView");
		_cctvView = GetNode<Control>("HudLayer/ProjectorPanel/Margin/CctvView");
		_cctvRedTint = GetNode<ColorRect>("HudLayer/ProjectorPanel/Margin/CctvView/RedAlarmTint");
		_cctvLong = GetNode<Control>("HudLayer/ProjectorPanel/Margin/CctvView/CctvLong");
		_cctvRecLabel = GetNode<Label>("HudLayer/ProjectorPanel/Margin/CctvView/RecLabel");
		_cctvLostBanner = GetNode<ColorRect>("HudLayer/ProjectorPanel/Margin/CctvView/LostBanner");
		_projectorLight = GetNode<ColorRect>("RoomVisuals/MiniProjector/Beam");

		_projectorPanel.Visible = false;
		_projectorLight.Visible = false;
		_btnContinue.Visible = false;
		_btnContinue.Pressed += OnContinuePressed;

		foreach (string spotName in new[] { "SpotHandcuff", "SpotHologram", "SpotWindow", "SpotPhoto" })
		{
			Interactable spot = GetNode<Interactable>(spotName);
			spot.Interacted += OnHotspotClicked;
			Label badge = spot.GetNode<Label>("Badge");
			badge.Visible = false;
			_spotBadges[spot.InteractId] = badge;
		}

		if (DialogueBox.Instance != null)
		{
			DialogueBox.Instance.DialogueEventTriggered += OnDialogueEvent;
		}

		AudioManager.Instance?.PlayBgm("res://assets/audio/bgm_tension.wav", -10.0f);
		await StartHospitalSequenceAsync();
	}

	public override void _ExitTree()
	{
		if (DialogueBox.Instance != null)
		{
			DialogueBox.Instance.DialogueEventTriggered -= OnDialogueEvent;
		}
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_pulseTimer += dt;

		// Nhấp nháy chữ cảnh báo đỏ trên màn hình hologram
		float alpha = 0.55f + 0.45f * Mathf.Sin(_pulseTimer * 4.5f);
		_hologramAlert.Modulate = new Color(1.0f, 0.25f, 0.25f, alpha);

		// Xe bay ngoài cửa sổ Hà Nội 2210
		_flyingCar1.Position = new Vector2(WrapX(_flyingCar1.Position.X + 24f * dt, -14, 212), _flyingCar1.Position.Y);
		_flyingCar2.Position = new Vector2(WrapX(_flyingCar2.Position.X - 18f * dt, -14, 212), _flyingCar2.Position.Y);

		// Hoạt ảnh giả lập camera an ninh CCTV
		if (_cctvActive)
		{
			float recAlpha = Mathf.Sin(_pulseTimer * 6.0f) > 0 ? 1.0f : 0.25f;
			_cctvRecLabel.Modulate = new Color(1.0f, 0.3f, 0.3f, recAlpha);
			_cctvRedTint.Color = new Color(0.85f, 0.1f, 0.1f, 0.12f + 0.14f * Mathf.Abs(Mathf.Sin(_pulseTimer * 3.0f)));

			if (!_cctvLost)
			{
				// Hình ảnh Long mặc blouse loạng choạng tiến về khay mẫu bên phải trong phòng Lab
				float staggerX = 28f + (_pulseTimer * 22f) % 156f;
				float wobbleY = 56f + Mathf.Sin(_pulseTimer * 9.0f) * 2.5f;
				_cctvLong.Position = new Vector2(staggerX, wobbleY);
			}
		}
	}

	private static float WrapX(float x, float min, float max)
	{
		if (x > max) return min;
		if (x < min) return max;
		return x;
	}

	private async Task StartHospitalSequenceAsync()
	{
		_hudInstruction.Text = "CẢNH 1 — PHÒNG BỆNH 2210";
		AudioManager.Instance?.PlaySfx("res://assets/audio/monitor_beep.wav", -5.0f);
		await ToSignal(GetTree().CreateTimer(0.6f), SceneTreeTimer.SignalName.Timeout);
		if (!IsInsideTree()) return;

		int choice = await DialogueBox.Instance.ShowSequenceAsync("res://data/dialogues/prologue_scene1.json");
		if (!IsInsideTree()) return;

		if (choice > 0)
		{
			GameState.Instance.PrologueChoice = choice;
		}

		HideProjector();
		_inspectionActive = true;
		RefreshInspectionHud();
	}

	private void OnDialogueEvent(string eventId)
	{
		switch (eventId)
		{
			case "show_profile_3d":
				_projectorPanel.Visible = true;
				_projectorLight.Visible = true;
				_profile3DView.Visible = true;
				_cctvView.Visible = false;
				_cctvActive = false;
				break;

			case "show_cctv":
				_projectorPanel.Visible = true;
				_projectorLight.Visible = true;
				_profile3DView.Visible = false;
				_cctvView.Visible = true;
				_cctvActive = true;
				_cctvLost = false;
				_cctvLostBanner.Visible = false;
				_cctvRecLabel.Text = "● REC 02:14:00 — LAB NTK-2706";
				break;

			case "show_cctv_lost":
				_cctvLost = true;
				_cctvLostBanner.Visible = true;
				_cctvRecLabel.Text = "● REC 02:14:47 — [MẤT TÍN HIỆU]";
				AudioManager.Instance?.PlaySfx("res://assets/audio/lab_alarm.wav", -9.0f);
				break;

			case "hide_projector":
				HideProjector();
				break;
		}
	}

	private void HideProjector()
	{
		_projectorPanel.Visible = false;
		_projectorLight.Visible = false;
		_cctvActive = false;
	}

	private async void OnHotspotClicked(Interactable target)
	{
		if (!_inspectionActive) return;

		switch (target.InteractId)
		{
			case "handcuff":
				AudioManager.Instance?.PlaySfx("res://assets/audio/handcuff_clack.wav", -4.0f);
				await DialogueBox.Instance.ShowSingleAsync("LONG (Độc thoại)", "Còng thật. Không phải mơ.");
				break;

			case "hologram":
				await InspectOverlay.Instance.ShowInspectAsync(
					"MÀN HÌNH HOLOGRAM SINH TỒN",
					"ĐỐI TƯỢNG GIÁM SÁT ĐẶC BIỆT\n\n" +
					"Họ tên: Đỗ Hoàng Long (30 tuổi)\n" +
					"Tội danh dự kiến: Cố ý phá hoại tài sản nghiên cứu đặc biệt — gây hậu quả đặc biệt nghiêm trọng.",
					previewTexture: GD.Load<Texture2D>("res://assets/sprites/portraits/long.png"),
					placeholderColor: new Color(0.85f, 0.25f, 0.28f)
				);
				break;

			case "window":
				await InspectOverlay.Instance.ShowInspectAsync(
					"CỬA SỔ — HÀ NỘI NĂM 2210",
					"Bên ngoài là những tòa tháp cao chọc trời, các phương tiện bay lướt qua nền trời xám.\n\n" +
					"LONG: \"Ngoài kia vẫn là ngày bình thường. Chỉ có đời mình là hết.\"",
					placeholderColor: new Color(0.35f, 0.45f, 0.56f)
				);
				break;

			case "photo":
				await InspectOverlay.Instance.ShowInspectAsync(
					"BÀN ĐẦU GIƯỜNG — KHUNG ẢNH NHỎ",
					"Một khung ảnh nhỏ chụp Long và một cô gái trẻ mỉm cười rạng rỡ trong chuyến đi chơi.\n\n" +
					"(Tay Long khẽ run khi chạm vào khung ảnh.)",
					placeholderColor: new Color(0.9f, 0.72f, 0.42f)
				);
				break;
		}

		if (!IsInsideTree()) return;

		_inspectedSpots.Add(target.InteractId);
		GameState.Instance.MarkClueViewed($"scene1_{target.InteractId}");
		RefreshInspectionHud();
	}

	private void RefreshInspectionHud()
	{
		foreach (KeyValuePair<string, Label> kv in _spotBadges)
		{
			kv.Value.Visible = _inspectionActive;
			bool done = _inspectedSpots.Contains(kv.Key);
			kv.Value.Text = done ? "✓ Đã xem" : "? Bấm xem";
			kv.Value.AddThemeColorOverride("font_color", done ? new Color(0.45f, 0.95f, 0.55f) : new Color(1.0f, 0.92f, 0.38f));
		}

		int count = _inspectedSpots.Count;
		_hudInstruction.Text = $"Click vào 4 điểm có dấu [?] để quan sát ({count}/4) • [Esc] Tạm dừng / Lưu";
		if (count >= 4)
		{
			_btnContinue.Visible = true;
			_hudInstruction.Text = "Đã quan sát đủ 4 điểm (4/4). Bấm nút bên phải để tiếp tục thẩm vấn.";
		}
	}

	private async void OnContinuePressed()
	{
		_btnContinue.Disabled = true;
		_inspectionActive = false;

		await DialogueBox.Instance.ShowSingleAsync(
			"ĐIỀU TRA VIÊN",
			"Anh và nhóm của anh nghiên cứu cái gì trong đó suốt 3 năm?"
		);
		if (!IsInsideTree()) return;

		await SceneTransition.Instance.FadeToSceneAsync(LabScenePath, 0.45f, Colors.White);
	}
}
