using Godot;
using System.Threading.Tasks;

/// <summary>
/// Autoload hiển thị màn hình soi chi tiết hồ sơ, nhật ký nghiên cứu, hoặc vật phẩm (nhẫn, sách võ).
/// Tự động khóa thao tác di chuyển trong lúc đang xem.
/// </summary>
public partial class InspectOverlay : CanvasLayer
{
	public static InspectOverlay Instance { get; private set; }

	public bool IsOpen { get; private set; }

	private ColorRect _dimmer;
	private PanelContainer _card;
	private Label _titleLabel;
	private ColorRect _placeholderPreview;
	private TextureRect _texturePreview;
	private Label _bodyLabel;
	private Button _btnClose;

	private TaskCompletionSource<bool> _closeTcs;
	private ulong _openedFrame;

	public override void _Ready()
	{
		Instance = this;
		_dimmer = GetNode<ColorRect>("Dimmer");
		_card = GetNode<PanelContainer>("CenterContainer/Card");
		_titleLabel = GetNode<Label>("CenterContainer/Card/Margin/VBox/TitleLabel");
		_placeholderPreview = GetNode<ColorRect>("CenterContainer/Card/Margin/VBox/PreviewBox/PlaceholderColor");
		_texturePreview = GetNode<TextureRect>("CenterContainer/Card/Margin/VBox/PreviewBox/TexturePreview");
		_bodyLabel = GetNode<Label>("CenterContainer/Card/Margin/VBox/Scroll/BodyLabel");
		_btnClose = GetNode<Button>("CenterContainer/Card/Margin/VBox/BtnClose");

		_btnClose.Pressed += RequestClose;
		_dimmer.GuiInput += OnDimmerGuiInput;
		HideOverlay();
	}

	private void OnDimmerGuiInput(InputEvent @event)
	{
		if (!IsOpen || Engine.GetProcessFrames() <= _openedFrame) return;
		if (@event is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
		{
			GetViewport().SetInputAsHandled();
			RequestClose();
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!IsOpen) return;
		if (Engine.GetProcessFrames() <= _openedFrame) return;

		if (@event.IsActionPressed("pause") || @event.IsActionPressed("interact"))
		{
			GetViewport().SetInputAsHandled();
			RequestClose();
		}
	}

	/// <summary>
	/// Mở popup soi tài liệu hoặc vật phẩm; hoàn tất Task khi người chơi đóng popup.
	/// </summary>
	public async Task ShowInspectAsync(
		string title,
		string body,
		Texture2D previewTexture = null,
		Color? placeholderColor = null)
	{
		IsOpen = true;
		_openedFrame = Engine.GetProcessFrames();

		_titleLabel.Text = title;
		_bodyLabel.Text = body;

		if (previewTexture != null)
		{
			_texturePreview.Texture = previewTexture;
			_texturePreview.Visible = true;
			_placeholderPreview.Visible = false;
		}
		else
		{
			_texturePreview.Visible = false;
			_placeholderPreview.Visible = placeholderColor.HasValue;
			if (placeholderColor.HasValue)
			{
				_placeholderPreview.Color = placeholderColor.Value;
			}
		}

		_dimmer.Visible = true;
		_card.Visible = true;
		_btnClose.GrabFocus();

		_closeTcs = new TaskCompletionSource<bool>();
		await _closeTcs.Task;
		HideOverlay();
	}

	private void RequestClose() => _closeTcs?.TrySetResult(true);

	private void HideOverlay()
	{
		IsOpen = false;
		_closeTcs = null;
		_dimmer.Visible = false;
		_card.Visible = false;
	}
}
