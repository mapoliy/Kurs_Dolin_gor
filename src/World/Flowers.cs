using System.Collections.Generic;

namespace KursachGame.World;

public static class Flowers
{
    public const int Required = 3;

    public static readonly IReadOnlyList<(int X, int Y)> All = new List<(int, int)>
    {
        (41, 21), (42, 19), (40, 23), (46, 21),
        (47, 26), (42, 27), (46, 23), (40, 26),
    };
}
