using System.Collections.Generic;

namespace KursachGame.Core;

public class GameState
{
    // Позиция героя на карте (в тайлах, дробная — для плавного движения)
    public double PlayerX { get; set; }
    public double PlayerY { get; set; }

    // Направление взгляда героя: 0 вниз, 1 влево, 2 вправо, 3 вверх
    public int PlayerFacing { get; set; }

    // Сюжетные флаги.
    public Dictionary<string, string> Flags { get; set; } = new();

    // Имя героя (вводится на старте новой игры)
    public string PlayerName { get; set; } = "Алдар";

    // Индексы собранных кустов ромашек и лунных цветов
    public List<int> TakenFlowerIds { get; set; } = new();
    public List<int> TakenMoonFlowerIds { get; set; } = new();

    // Точка сохранения внутри диалога (null — герой на карте)
    public string? DialogueId { get; set; }
    public string? DialogueNode { get; set; }

    public bool EndingReached { get; set; }

    public void Set(string key, string value) => Flags[key] = value;

    public string Get(string key) => Flags.TryGetValue(key, out var v) ? v : "";

    public bool FlagEquals(string key, string value) => Get(key) == value;

    public int CountMetNpcs()
    {
        var count = 0;
        foreach (var npc in World.Npc.All)
        {
            if (FlagEquals(npc.DialogueId + "_met", "1")) count++;
        }
        return count;
    }
}
