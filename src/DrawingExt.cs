using Avalonia;
using Avalonia.Media;

namespace KursachGame;

public static class DrawingExt
{
    public static void FillEllipse(this DrawingContext ctx, IBrush brush, Rect rect)
        => ctx.DrawEllipse(brush, null, rect);
}
