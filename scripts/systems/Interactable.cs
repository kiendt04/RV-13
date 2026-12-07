using Godot;

/// <summary>
/// Thành phần dùng chung cho mọi điểm tương tác trong game:
/// - Chế độ Proximity: Player đi lại gần và bấm [E / Space] (Lab, Nhà tù).
/// - Chế độ ClickableHotspot: Click chuột trực tiếp vào vật thể (Cảnh 1 trên giường bệnh).
/// </summary>
public partial class Interactable : Area2D
{
	[Signal]
	public delegate void InteractedEventHandler(Interactable target);

	[Export] public string InteractId { get; set; } = string.Empty;
	[Export] public string PromptText { get; set; } = "[E] Kiểm tra";
	[Export] public bool ClickableHotspot { get; set; } = false;
	[Export] public bool OneShot { get; set; } = false;

	public bool IsConsumed { get; private set; }

	private CanvasItem _highlightVisual;

	public override void _Ready()
	{
		InputPickable = ClickableHotspot;
		_highlightVisual = GetNodeOrNull<CanvasItem>("Highlight");
		if (_highlightVisual != null)
		{
			_highlightVisual.Visible = false;
		}

		if (ClickableHotspot)
		{
			MouseEntered += () => SetHighlighted(true);
			MouseExited += () => SetHighlighted(false);
		}
	}

	public override void _InputEvent(Viewport viewport, InputEvent @event, int shapeIdx)
	{
		if (!ClickableHotspot || IsConsumed) return;
		if (DialogueBox.Instance?.IsOpen == true || InspectOverlay.Instance?.IsOpen == true) return;

		if (@event is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
		{
			TriggerInteraction();
		}
	}

	public void SetHighlighted(bool active)
	{
		if (_highlightVisual != null)
		{
			_highlightVisual.Visible = active && !IsConsumed;
		}
	}

	public void TriggerInteraction()
	{
		if (IsConsumed) return;

		if (OneShot)
		{
			IsConsumed = true;
			SetHighlighted(false);
		}

		EmitSignal(SignalName.Interacted, this);
	}
}
