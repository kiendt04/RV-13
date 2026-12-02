using Godot;
using System.Threading.Tasks;

/// <summary>
/// Kết Phần 1 (Bước 35) — Thế giới đã sụp đổ:
/// Long và Ông Bảo thoát ra ngoài Trấn Thiên nhưng thế giới đã bước vào tận thế.
/// Gieo câu hỏi cho Phần 2 (truy tìm kẻ chủ mưu & mẫu virus bị giấu đi), sau đó quay về Main Menu.
/// </summary>
public partial class EndingPart1 : Control
{
	private const string MainMenuPath = "res://scenes/ui/main_menu.tscn";

	private PanelContainer _creditsPanel;
	private Button _btnReturnMenu;

	public override async void _Ready()
	{
		_creditsPanel = GetNode<PanelContainer>("CreditsPanel");
		_btnReturnMenu = GetNode<Button>("CreditsPanel/Margin/VBox/BtnReturnMenu");
		_creditsPanel.Visible = false;
		_btnReturnMenu.Pressed += OnReturnMenuPressed;
		AudioManager.Instance?.PlayBgm("res://assets/audio/bgm_apocalypse.wav", -10.0f);

		await PlayEndingSequenceAsync();
	}

	private async Task PlayEndingSequenceAsync()
	{
		await ToSignal(GetTree().CreateTimer(0.9f), SceneTreeTimer.SignalName.Timeout);
		if (!IsInsideTree()) return;

		await DialogueBox.Instance.ShowLinesAsync(new[]
		{
			new DialogueLine
			{
				Speaker = "LONG",
				Text = "Ngoài này... Toàn bộ thành phố... sụp đổ hết rồi."
			},
			new DialogueLine
			{
				Speaker = "ÔNG BẢO",
				Text = "Thế giới mà chúng ta từng biết đã kết thúc ngay trong đêm nay rồi, Long ạ."
			},
			new DialogueLine
			{
				Speaker = "LONG",
				Text = "Triệu chứng trên bọn họ giống hệt NTK-2706. Mười nước lớn bùng phát cùng một đêm... Chắc chắn có kẻ đứng sau sắp đặt."
			},
			new DialogueLine
			{
				Speaker = "ÔNG BẢO",
				Text = "Và kẻ đó cũng chính là kẻ đã gài bẫy cậu, hại chết vợ chưa cưới của cậu, và giấu đi mẫu virus còn sót lại."
			},
			new DialogueLine
			{
				Speaker = "LONG",
				Text = "Dù thế giới này có sụp đổ... tôi nhất định sẽ sống sót cùng ông, và tìm ra kẻ chủ mưu."
			}
		});
		if (!IsInsideTree()) return;

		await SceneTransition.Instance.ShowTitleCardAsync(
			"KẾT THÚC PHẦN 1 — THẾ GIỚI ĐÃ SỤP ĐỔ",
			holdSeconds: 2.6f
		);
		if (!IsInsideTree()) return;

		_creditsPanel.Visible = true;
		_btnReturnMenu.GrabFocus();
	}

	private async void OnReturnMenuPressed()
	{
		_btnReturnMenu.Disabled = true;
		await SceneTransition.Instance.FadeToSceneAsync(MainMenuPath, 0.5f);
	}
}
