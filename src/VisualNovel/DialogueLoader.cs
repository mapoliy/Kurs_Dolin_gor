using System;
using System.IO;
using System.Text.Json;

namespace KursachGame.VisualNovel;

public static class DialogueLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static DialogueFile Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data", "dialogues.json");
        var json = File.ReadAllText(path);
        var file = JsonSerializer.Deserialize<DialogueFile>(json, Options)
                   ?? throw new InvalidDataException("dialogues.json пуст или повреждён");
        return file;
    }
}
