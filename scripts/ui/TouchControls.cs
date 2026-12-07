using Godot;

/// <summary>
/// Bộ nút điều khiển ảo trên màn hình (kiểu Mobile — dùng được bằng cả chuột click và cảm ứng):
/// - Bên trái: 4 nút di chuyển (Lên / Xuống / Trái / Phải).
/// - Bên phải: Nút Tương tác [E] (khi khám phá) hoặc 2 nút Né [Shift] & Đánh [J] (khi chiến đấu).
/// Tự ẩn khi đang mở Hộp thoại, Soi hồ sơ hoặc Menu tạm dừng.
/// </summary>
public partial class TouchControls : CanvasLayer
{
	[Export] public bool ShowCombatButtons { get; set; } = false;

	private Control _root;
	private Control _exploreGroup;
	private Control _combatGroup;

	private static readonly string[] HeldActions =
		{ "move_up", "move_down", "move_left", "move_right", "interact", "dodge", "attack" };

	public override void _Ready()
	{
		_root = GetNode<Control>("Root");
		_exploreGroup = GetNode<Control>("Root/ExploreGroup");
		_combatGroup = GetNode<Control>("Root/CombatGroup");

		_exploreGroup.Visible = !ShowCombatButtons;
		_combatGroup.Visible = ShowCombatButtons;

		BindHoldButton("Root/DPad/BtnUp", "move_up");
		BindHoldButton("Root/DPad/BtnDown", "move_down");
		BindHoldButton("Root/DPad/BtnLeft", "move_left");
		BindHoldButton("Root/DPad/BtnRight", "move_right");

		BindHoldButton("Root/ExploreGroup/BtnInteract", "interact");
		BindHoldButton("Root/CombatGroup/BtnDodge", "dodge");
		BindHoldButton("Root/CombatGroup/BtnAttack", "attack");
	}

	public override void _ExitTree()
	{
		ReleaseAllActions();
	}

	public override void _Process(double delta)
	{
		bool uiBlocking = DialogueBox.Instance?.IsOpen == true
			|| InspectOverlay.Instance?.IsOpen == true
			|| PauseMenu.Instance?.IsPaused == true;

		if (_root.Visible == uiBlocking)
		{
			_root.Visible = !uiBlocking;
			if (uiBlocking)
			{
				ReleaseAllActions();
			}
		}
	}

	private void BindHoldButton(string nodePath, string actionName)
	{
		Button btn = GetNode<Button>(nodePath);
		btn.FocusMode = Control.FocusModeEnum.None;
		btn.ButtonDown += () => Input.ActionPress(actionName);
		btn.ButtonUp += () => Input.ActionRelease(actionName);
		btn.MouseExited += () =>
		{
			if (Input.IsActionPressed(actionName))
			{
				Input.ActionRelease(actionName);
			}
		};
	}

	private static void ReleaseAllActions()
	{
		foreach (string action in HeldActions)
		{
			if (InputMap.HasAction(action) && Input.IsActionPressed(action))
			{
				Input.ActionRelease(action);
			}
		}
	}
}
