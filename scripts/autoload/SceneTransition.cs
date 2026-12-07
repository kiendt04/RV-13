using Godot;
using System.Threading.Tasks;

/// <summary>
/// Autoload quản lý hiệu ứng chuyển cảnh màn đen (Fade In / Fade Out)
/// và hiển thị chữ gõ từng ký tự cho Prologue / chuyển chương.
/// </summary>
public partial class SceneTransition : CanvasLayer
{
	public static SceneTransition Instance { get; private set; }

	private ColorRect _overlay;
	private Label _titleLabel;
	private bool _isTransitioning;

	public override void _Ready()
	{
		Instance = this;
		_overlay = GetNode<ColorRect>("Overlay");
		_titleLabel = GetNode<Label>("CenterContainer/TitleLabel");

		_overlay.Modulate = new Color(1, 1, 1, 0);
		_overlay.MouseFilter = Control.MouseFilterEnum.Ignore;
		_titleLabel.Text = string.Empty;
		_titleLabel.Modulate = new Color(1, 1, 1, 0);
	}

	/// <summary>
	/// Làm tối (hoặc lóe trắng) màn hình, đổi sang scene mới, rồi hiện dần lại.
	/// </summary>
	public async Task FadeToSceneAsync(string scenePath, float fadeDuration = 0.4f, Color? fadeColor = null)
	{
		if (_isTransitioning) return;
		_isTransitioning = true;
		_overlay.MouseFilter = Control.MouseFilterEnum.Stop;
		_overlay.Color = fadeColor ?? Colors.Black;

		try
		{
			await FadeOverlayAsync(1.0f, fadeDuration);
			Error err = GetTree().ChangeSceneToFile(scenePath);
			if (err != Error.Ok)
			{
				GD.PushError($"Không thể chuyển tới scene '{scenePath}': {err}");
			}
			await FadeOverlayAsync(0.0f, fadeDuration);
		}
		finally
		{
			_overlay.Color = Colors.Black;
			_overlay.MouseFilter = Control.MouseFilterEnum.Ignore;
			_isTransitioning = false;
		}
	}

	/// <summary>
	/// Hiện nền đen với dòng chữ gõ từng ký tự (ví dụ: "HÀ NỘI — NĂM 2210", "CHƯƠNG 1 — BA THÁNG Ở ĐÁY VỰC").
	/// </summary>
	public async Task ShowTitleCardAsync(string text, float holdSeconds = 2.0f, float charDelay = 0.045f, float fadeDuration = 0.35f)
	{
		if (_isTransitioning) return;
		_isTransitioning = true;
		_overlay.MouseFilter = Control.MouseFilterEnum.Stop;

		try
		{
			_titleLabel.Text = string.Empty;
			_titleLabel.Modulate = new Color(1, 1, 1, 1);

			await FadeOverlayAsync(1.0f, fadeDuration);

			foreach (char c in text)
			{
				_titleLabel.Text += c;
				await ToSignal(GetTree().CreateTimer(charDelay), SceneTreeTimer.SignalName.Timeout);
			}

			await ToSignal(GetTree().CreateTimer(holdSeconds), SceneTreeTimer.SignalName.Timeout);

			Tween labelTween = CreateTween();
			labelTween.TweenProperty(_titleLabel, "modulate:a", 0.0f, fadeDuration);
			await ToSignal(labelTween, Tween.SignalName.Finished);

			await FadeOverlayAsync(0.0f, fadeDuration);
			_titleLabel.Text = string.Empty;
		}
		finally
		{
			_overlay.MouseFilter = Control.MouseFilterEnum.Ignore;
			_isTransitioning = false;
		}
	}

	private async Task FadeOverlayAsync(float targetAlpha, float duration)
	{
		Tween tween = CreateTween();
		tween.TweenProperty(_overlay, "modulate:a", targetAlpha, duration);
		await ToSignal(tween, Tween.SignalName.Finished);
	}
}
