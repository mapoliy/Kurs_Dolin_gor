using System;
using System.IO;
using System.Text.Json;

namespace KursachGame.Core;

public static class SaveManager
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static string SavePath => Path.Combine(AppContext.BaseDirectory, "save.json");

    public static bool HasSave => File.Exists(SavePath);

    public static void Save(GameState state)
    {
        File.WriteAllText(SavePath, JsonSerializer.Serialize(state, Options));
    }

    public static GameState? Load()
    {
        try
        {
            var json = File.ReadAllText(SavePath);
            return JsonSerializer.Deserialize<GameState>(json);
        }
        catch
        {
            return null; // повреждённое сохранение — начинаем заново
        }
    }
}
