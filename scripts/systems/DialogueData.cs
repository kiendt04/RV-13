using Godot;
using System.Collections.Generic;
using System.Text.Json;

/// <summary>
/// Một lựa chọn thoại của người chơi (tối đa 3 đáp án như ở Cảnh 1 Prologue).
/// </summary>
public class DialogueChoice
{
	public int ChoiceId { get; set; }
	public string Text { get; set; } = string.Empty;
	public List<DialogueLine> FollowUpLines { get; set; } = new();
}

/// <summary>
/// Một dòng thoại đơn lẻ trong hội thoại.
/// </summary>
public class DialogueLine
{
	public string Speaker { get; set; } = string.Empty;
	public string Text { get; set; } = string.Empty;
	public string PortraitId { get; set; } = string.Empty;
	public string EventId { get; set; } = string.Empty;
	public List<DialogueChoice> Choices { get; set; } = new();
}

/// <summary>
/// Tập hợp các dòng thoại đọc từ JSON.
/// </summary>
public class DialogueSequence
{
	public string Id { get; set; } = string.Empty;
	public List<DialogueLine> Lines { get; set; } = new();
}

/// <summary>
/// Tiện ích nạp dữ liệu hội thoại từ file JSON trong thư mục res://data/dialogues/.
/// </summary>
public static class DialogueLoader
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true
	};

	public static DialogueSequence LoadSequence(string resourcePath)
	{
		if (!FileAccess.FileExists(resourcePath))
		{
			GD.PushError($"Không tìm thấy file hội thoại: {resourcePath}");
			return new DialogueSequence();
		}

		using FileAccess file = FileAccess.Open(resourcePath, FileAccess.ModeFlags.Read);
		string json = file.GetAsText();
		return JsonSerializer.Deserialize<DialogueSequence>(json, JsonOptions) ?? new DialogueSequence();
	}
}
