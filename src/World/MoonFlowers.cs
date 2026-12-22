using System.Collections.Generic;

namespace KursachGame.World;

public static class MoonFlowers
{
    public const int Required = 4;

    public static readonly IReadOnlyList<(int X, int Y)> All = new List<(int, int)>
    {
        (50, 20), (53, 18), (57, 21), (60, 19),
        (49, 28), (54, 30), (58, 27), (61, 32),
    };
}
