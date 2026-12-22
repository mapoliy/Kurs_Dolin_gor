using System.Collections.Generic;

namespace KursachGame.World;

public class Npc
{
    public required string Name { get; init; }
    public required string Sprite { get; init; }   // ключ спрайта: fura, johan, lila, old, samu
    public required string DialogueId { get; init; }
    public int X { get; init; }                    // клетка карты
    public int Y { get; init; }

    public static readonly IReadOnlyList<Npc> All = new List<Npc>
    {
        new() { Name = "Лила",   Sprite = "lila",  DialogueId = "lila",  X = 11, Y = 8  },
        new() { Name = "Йохан",  Sprite = "johan", DialogueId = "johan", X = 15, Y = 9  },
        new() { Name = "Фура",   Sprite = "fura",  DialogueId = "fura",  X = 24, Y = 10 },
        new() { Name = "Саму",   Sprite = "samu",  DialogueId = "samu",  X = 28, Y = 13 },
        new() { Name = "Старейшина", Sprite = "old", DialogueId = "old", X = 11, Y = 16 },
    };
}
