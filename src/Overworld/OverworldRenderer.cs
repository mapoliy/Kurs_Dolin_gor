using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using KursachGame.World;

namespace KursachGame.Overworld;

public class OverworldRenderer
{
    private static readonly Dictionary<string, Bitmap> SpriteCache = new();

    public static Bitmap LoadSprite(string key)
    {
        if (SpriteCache.TryGetValue(key, out var bmp)) return bmp;
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "assets", "char", key + ".png");
        bmp = new Bitmap(path);
        SpriteCache[key] = bmp;
        return bmp;
    }

    // Палитра фигурки
    private record FigurePalette(string Skin, string Hair, string Body, string Legs);

    [Flags]
    private enum FigureFeature { None = 0, Ears = 1, Tail = 2, Beard = 4, Bun = 8, Female = 16 }

    private static readonly Dictionary<string, (FigurePalette Pal, FigureFeature Features)> Figures = new()
    {
        ["hero"]  = (new("#E8C39E", "#4A3728", "#7B4FA3", "#3E3454"), FigureFeature.None),
        ["lila"]  = (new("#F0D4B4", "#3AA8A0", "#6FB7C9", "#4E8296"), FigureFeature.Female),
        ["johan"] = (new("#F0D4B4", "#B9BDC4", "#5B7A99", "#3E5266"), FigureFeature.None),
        ["fura"]  = (new("#F0C8A8", "#B5502A", "#8A2A2A", "#5E1E1E"), FigureFeature.Ears | FigureFeature.Tail | FigureFeature.Female),
        ["samu"]  = (new("#F0D4B4", "#D8B74A", "#7A5C3E", "#3E5C76"), FigureFeature.None),
        ["old"]   = (new("#F0D4B4", "#EDEDED", "#6E8B4A", "#4A5E33"), FigureFeature.Beard | FigureFeature.Bun),
    };

    // Палитра карты
    private static readonly IBrush Grass = Solid("#4C7A3F");
    private static readonly IBrush GrassDark = Solid("#42703A");
    private static readonly IBrush TreeFoliage = Solid("#2D5A2D");
    private static readonly IBrush TreeFoliageLight = Solid("#3A6B3A");
    private static readonly IBrush TreeTrunk = Solid("#5B4225");
    private static readonly IBrush Water = Solid("#3B6EA5");
    private static readonly IBrush WaterDeep = Solid("#2F5C8F");
    private static readonly IBrush Bridge = Solid("#8A6B45");
    private static readonly IBrush PathDirt = Solid("#9C8455");
    private static readonly IBrush HouseWall = Solid("#7A5C3E");
    private static readonly IBrush Door = Solid("#4A3520");
    private static readonly IBrush Floor = Solid("#6E5233");
    private static readonly IBrush FloorAlt = Solid("#65492E");
    private static readonly IBrush Shadow = Solid("#30000000");

    private static SolidColorBrush Solid(string hex) => SolidColorBrush.Parse(hex);

    private readonly WorldMap _map;

    public OverworldRenderer(WorldMap map) => _map = map;

    private static double TileSizeFor(Size view) =>
        Math.Clamp(Math.Min(view.Width / 16.0, view.Height / 10.0), 48, 96);

    public void Render(DrawingContext ctx, Size size, OverworldController ow)
    {
        var ts = TileSizeFor(size);
        var mapPxW = _map.Width * ts;
        var mapPxH = _map.Height * ts;
        var offX = Math.Clamp(ow.State.PlayerX * ts - size.Width / 2, 0, Math.Max(0, mapPxW - size.Width));
        var offY = Math.Clamp(ow.State.PlayerY * ts - size.Height / 2, 0, Math.Max(0, mapPxH - size.Height));
        offX = -offX;
        offY = -offY;

        ctx.FillRectangle(Solid("#181C16"), new Rect(size));
        DrawTiles(ctx, offX, offY, size, ts);
        DrawFlowers(ctx, offX, offY, ts, size, Flowers.All, ow.State.TakenFlowerIds, Brushes.White, Solid("#E3C53A"));
        DrawFlowers(ctx, offX, offY, ts, size, MoonFlowers.All, ow.State.TakenMoonFlowerIds, Solid("#629EFF"), Solid("#D2E4FF"));
        foreach (var npc in World.Npc.All)
            DrawNpc(ctx, npc, offX, offY, ts, ow, size);
        var hero = Figures["hero"];
        DrawFigure(ctx, hero.Pal, hero.Features, ow.State.PlayerX * ts + offX, (ow.State.PlayerY + 0.45) * ts + offY, ts, ow.State.PlayerFacing);
        DrawHud(ctx, size, ow);
        DrawInteractionPrompt(ctx, size, ow);
    }

    private void DrawTiles(DrawingContext ctx, double offX, double offY, Size size, double ts)
    {
        var x0 = Math.Max(0, (int)(-offX / ts));
        var y0 = Math.Max(0, (int)(-offY / ts));
        var x1 = Math.Min(_map.Width - 1, (int)((size.Width - offX) / ts) + 1);
        var y1 = Math.Min(_map.Height - 1, (int)((size.Height - offY) / ts) + 1);

        for (var ty = y0; ty <= y1; ty++)
        {
            for (var tx = x0; tx <= x1; tx++)
            {
                var px = tx * ts + offX;
                var py = ty * ts + offY;
                var rect = new Rect(px, py, ts + 0.5, ts + 0.5); // +0.5 против щелей при дробном скейле
                var tile = _map.TileAt(tx, ty);

                // Трава с редкой «рябью» — детерминированной, без Random
                var brush = ((tx * 31 + ty * 17) % 5 == 0) ? GrassDark : Grass;
                ctx.FillRectangle(brush, rect);

                switch (tile)
                {
                    case Tile.Grass:
                        if ((tx * 7 + ty * 11) % 4 == 0)
                        {
                            ctx.FillRectangle(Solid("#67934E"), Sq(px + ts * 0.24, py + ts * 0.6, ts * 0.05, ts * 0.22));
                            ctx.FillRectangle(Solid("#385F32"), Sq(px + ts * 0.72, py + ts * 0.25, ts * 0.04, ts * 0.16));
                        }
                        if ((tx * 19 + ty * 23) % 17 == 0)
                            ctx.FillRectangle(Solid("#71806A"), Sq(px + ts * 0.62, py + ts * 0.68, ts * 0.16, ts * 0.09));
                        break;
                    case Tile.Path:
                        ctx.FillRectangle(PathDirt, rect);
                        ctx.FillRectangle(Solid("#AA9465"), Sq(px + ts * 0.12, py + ts * 0.38, ts * 0.76, ts * 0.25));
                        ctx.FillRectangle(Solid("#756543"), Sq(px + ts * 0.18, py + ts * 0.72, ts * 0.12, ts * 0.07));
                        break;
                    case Tile.Water:
                        ctx.FillRectangle(Water, rect);
                        ctx.FillRectangle(WaterDeep, Sq(px, py + ts * 0.82, ts + 0.5, ts * 0.18));
                        ctx.FillRectangle(Solid("#5B87B8"), Sq(px + ts * 0.08, py + ts * 0.24, ts * 0.58, ts * 0.07));
                        ctx.FillRectangle(Solid("#79A5CC"), Sq(px + ts * 0.34, py + ts * 0.5, ts * 0.56, ts * 0.06));
                        break;
                    case Tile.Bridge:
                        ctx.FillRectangle(Bridge, rect);
                        for (var plank = 1; plank < 5; plank++)
                            ctx.FillRectangle(Solid("#654A2E"), Sq(px, py + ts * plank / 5, ts + 0.5, ts * 0.035));
                        ctx.FillRectangle(Solid("#A98456"), Sq(px + ts * 0.06, py, ts * 0.08, ts + 0.5));
                        ctx.FillRectangle(Solid("#A98456"), Sq(px + ts * 0.86, py, ts * 0.08, ts + 0.5));
                        break;
                    case Tile.Tree:
                        ctx.FillRectangle(brush, rect);
                        ctx.FillRectangle(Solid("#30000000"), Sq(px + ts * 0.16, py + ts * 0.83, ts * 0.72, ts * 0.12));
                        ctx.FillRectangle(TreeTrunk, Sq(px + ts * 0.42, py + ts * 0.5, ts * 0.18, ts * 0.45));
                        ctx.FillRectangle(Solid("#795A34"), Sq(px + ts * 0.45, py + ts * 0.54, ts * 0.05, ts * 0.36));
                        ctx.FillRectangle(TreeFoliage, Sq(px + ts * 0.06, py + ts * 0.08, ts * 0.88, ts * 0.52));
                        ctx.FillRectangle(Solid("#244B28"), Sq(px + ts * 0.14, py + ts * 0.48, ts * 0.72, ts * 0.2));
                        ctx.FillRectangle(TreeFoliageLight, Sq(px + ts * 0.2, py + ts * 0.14, ts * 0.42, ts * 0.28));
                        break;
                    case Tile.Wall:
                        ctx.FillRectangle(HouseWall, rect);
                        ctx.FillRectangle(Solid("#967451"), Sq(px, py, ts + 0.5, ts * 0.08));
                        if ((tx + ty) % 4 == 0)
                        {
                            ctx.FillRectangle(Solid("#3A2B20"), Sq(px + ts * 0.18, py + ts * 0.18, ts * 0.64, ts * 0.58));
                            ctx.FillRectangle(Solid("#83B4C4"), Sq(px + ts * 0.24, py + ts * 0.24, ts * 0.52, ts * 0.46));
                            ctx.FillRectangle(Solid("#B9D5D9"), Sq(px + ts * 0.28, py + ts * 0.28, ts * 0.2, ts * 0.12));
                            ctx.FillRectangle(Solid("#3A2B20"), Sq(px + ts * 0.48, py + ts * 0.24, ts * 0.05, ts * 0.46));
                        }
                        ctx.DrawRectangle(new Pen(Solid("#5E4630"), Math.Max(1, ts * 0.03)), rect);
                        break;
                    case Tile.Door:
                        ctx.FillRectangle(HouseWall, rect);
                        ctx.FillRectangle(Door, Sq(px + ts * 0.2, py + ts * 0.12, ts * 0.6, ts * 0.88));
                        ctx.FillRectangle(Solid("#6B4B2D"), Sq(px + ts * 0.28, py + ts * 0.22, ts * 0.44, ts * 0.26));
                        ctx.FillRectangle(Solid("#D8C14C"), Sq(px + ts * 0.65, py + ts * 0.5, ts * 0.07, ts * 0.07));
                        break;
                    case Tile.Floor:
                        ctx.FillRectangle(Floor, rect);
                        ctx.FillRectangle(FloorAlt, Sq(px, py + ts * 0.48, ts + 0.5, ts * 0.05));
                        ctx.FillRectangle(Solid("#806143"), Sq(px + ts * 0.12, py + ts * 0.18, ts * 0.64, ts * 0.12));
                        break;
                }

                if (tile == Tile.Grass && (tx * 13 + ty * 29) % 11 == 0)
                {
                    ctx.FillRectangle(Solid("#3E6B34"), Sq(px + ts * 0.29, py + ts * 0.32, ts * 0.035, ts * 0.18));
                    ctx.FillRectangle(Solid("#D8C14C"), Sq(px + ts * 0.25, py + ts * 0.25, ts * 0.12, ts * 0.12));
                    ctx.FillRectangle(Solid("#C4506B"), Sq(px + ts * 0.62, py + ts * 0.56, ts * 0.12, ts * 0.12));
                }
            }
        }
    }

    private static void DrawFlowers(
        DrawingContext ctx, double offX, double offY, double ts, Size view,
        IReadOnlyList<(int X, int Y)> flowers, IReadOnlyCollection<int> taken,
        IBrush petals, IBrush center)
    {
        for (var i = 0; i < flowers.Count; i++)
        {
            if (taken.Contains(i)) continue;
            var (fx, fy) = flowers[i];
            var cx = (fx + 0.5) * ts + offX;
            var cy = (fy + 0.55) * ts + offY;
            if (cx < -ts || cy < -ts || cx > view.Width + ts || cy > view.Height + ts) continue;

            ctx.FillRectangle(Solid("#3E6B34"), Sq(cx - ts * 0.03, cy, ts * 0.06, ts * 0.35));
            ctx.FillRectangle(petals, Sq(cx - ts * 0.09, cy - ts * 0.4, ts * 0.18, ts * 0.18));
            ctx.FillRectangle(petals, Sq(cx - ts * 0.09, cy - ts * 0.18, ts * 0.18, ts * 0.18));
            ctx.FillRectangle(petals, Sq(cx - ts * 0.2, cy - ts * 0.29, ts * 0.18, ts * 0.18));
            ctx.FillRectangle(petals, Sq(cx + ts * 0.02, cy - ts * 0.29, ts * 0.18, ts * 0.18));
            ctx.FillRectangle(center, Sq(cx - ts * 0.07, cy - ts * 0.27, ts * 0.14, ts * 0.14));
        }
    }

    private void DrawNpc(DrawingContext ctx, World.Npc npc, double offX, double offY, double ts, OverworldController ow, Size view)
    {
        var cx = (npc.X + 0.5) * ts + offX;
        var feet = (npc.Y + 0.92) * ts + offY;
        if (cx < -ts || feet < -ts || cx > view.Width + ts || feet > view.Height + ts) return;

        var fig = Figures[npc.Sprite];
        DrawFigure(ctx, fig.Pal, fig.Features, cx, feet, ts, facing: 0);

        if (ow.NearbyNpc == npc)
        {
            var name = Text(npc.Name, 13, Brushes.White);
            var box = new Rect(cx - name.Width / 2 - 8, feet - ts * 1.45, name.Width + 16, 22);
            ctx.FillRectangle(new SolidColorBrush(Color.Parse("#CC222222")), box, 6);
            ctx.DrawText(name, new Point(box.X + 8, box.Y + 3));
        }
    }

    private static void DrawFigure(DrawingContext ctx, FigurePalette pal, FigureFeature features, double cx, double feet, double ts, int facing)
    {
        var skin = Solid(pal.Skin);
        var hair = Solid(pal.Hair);
        var body = Solid(pal.Body);
        var legs = Solid(pal.Legs);
        var female = features.HasFlag(FigureFeature.Female);

        ctx.FillRectangle(Shadow, Sq(cx - ts * 0.32, feet - ts * 0.06, ts * 0.64, ts * 0.14));

        if (features.HasFlag(FigureFeature.Tail))
            ctx.FillRectangle(hair, Sq(cx + ts * 0.28, feet - ts * 0.66, ts * 0.14, ts * 0.5));

        ctx.FillRectangle(legs, Sq(cx - ts * 0.22, feet - ts * 0.3, ts * 0.18, ts * 0.3));
        ctx.FillRectangle(legs, Sq(cx + ts * 0.04, feet - ts * 0.3, ts * 0.18, ts * 0.3));

        var bodyWidth = female ? 0.48 : 0.62;
        ctx.FillRectangle(body, Sq(cx - ts * (bodyWidth / 2 + 0.12), feet - ts * 0.9, ts * 0.12, ts * 0.4));
        ctx.FillRectangle(body, Sq(cx + ts * (bodyWidth / 2), feet - ts * 0.9, ts * 0.12, ts * 0.4));
        ctx.FillRectangle(body, Sq(cx - ts * bodyWidth / 2, feet - ts * 0.96, ts * bodyWidth, ts * 0.66));
        if (female)
            ctx.FillRectangle(body, Sq(cx - ts * 0.34, feet - ts * 0.46, ts * 0.68, ts * 0.32));

        ctx.FillRectangle(skin, Sq(cx - ts * 0.25, feet - ts * 1.5, ts * 0.5, ts * 0.5));
        ctx.FillRectangle(hair, Sq(cx - ts * 0.27, feet - ts * 1.56, ts * 0.54, ts * 0.24));
        if (female)
        {
            ctx.FillRectangle(hair, Sq(cx - ts * 0.29, feet - ts * 1.42, ts * 0.12, ts * 0.44));
            ctx.FillRectangle(hair, Sq(cx + ts * 0.17, feet - ts * 1.42, ts * 0.12, ts * 0.44));
        }

        if (features.HasFlag(FigureFeature.Ears))
        {
            ctx.FillRectangle(hair, Sq(cx - ts * 0.3, feet - ts * 1.8, ts * 0.17, ts * 0.28));
            ctx.FillRectangle(hair, Sq(cx + ts * 0.13, feet - ts * 1.8, ts * 0.17, ts * 0.28));
        }
        if (features.HasFlag(FigureFeature.Bun))
            ctx.FillRectangle(hair, Sq(cx - ts * 0.12, feet - ts * 1.75, ts * 0.24, ts * 0.22));
        if (features.HasFlag(FigureFeature.Beard))
            ctx.FillRectangle(hair, Sq(cx - ts * 0.2, feet - ts * 1.15, ts * 0.4, ts * 0.32));

        var (ex, ey) = facing switch
        {
            1 => (-0.15, -1.3),
            2 => (0.05, -1.3),
            3 => (-0.05, -1.38),
            _ => (-0.05, -1.26),
        };
        var eye = ts * 0.08;
        ctx.FillRectangle(Brushes.Black, Sq(cx + ex * ts, feet + ey * ts, eye, eye));
        ctx.FillRectangle(Brushes.Black, Sq(cx + (ex + 0.12) * ts, feet + ey * ts, eye, eye));
    }

    private static Rect Sq(double x, double y, double w, double h) => new(x, y, w, h);

    private static void DrawHud(DrawingContext ctx, Size size, OverworldController ow)
    {
        var met = ow.State.CountMetNpcs();
        var goals = new List<string>
        {
            met >= 5 ? "Все жители знакомы! Иди к Старейшине." : $"Узнай жителей: {met} из 5",
        };
        if (ow.State.FlagEquals("lila_quest", "accepted"))
            goals.Add($"Ромашки для Лилы: {Math.Min(ow.State.TakenFlowerIds.Count, Flowers.Required)}/{Flowers.Required}");
        if (ow.State.FlagEquals("johan_quest", "accepted"))
            goals.Add($"Лунный цвет для Йохана: {Math.Min(ow.State.TakenMoonFlowerIds.Count, MoonFlowers.Required)}/{MoonFlowers.Required}");

        var controls = Text("WASD — идти · Shift — бег · E — действие · F5/F9 — сохр./загр. · Esc — меню", 11, Solid("#AAAAAA"));
        var panelW = Math.Min(size.Width - 20, Math.Max(360, controls.Width + 24));
        var panelH = 66 + goals.Count * 20;
        var panel = new Rect(10, 10, panelW, panelH);
        ctx.FillRectangle(new SolidColorBrush(Color.Parse("#B0202020")), panel, 8);
        ctx.DrawRectangle(new Pen(Solid("#606F58"), 1.2), panel, 8);
        ctx.FillRectangle(Solid("#D8C14C"), Sq(panel.X, panel.Y, 5, panel.Height));
        ctx.DrawText(Text("Долина", 15, Brushes.White), new Point(22, 18));
        for (var i = 0; i < goals.Count; i++)
            ctx.DrawText(Text(goals[i], 13, Solid("#D8C14C")), new Point(22, 44 + i * 20));
        ctx.DrawText(controls, new Point(22, panel.Bottom - 22));
    }

    private void DrawInteractionPrompt(DrawingContext ctx, Size size, OverworldController ow)
    {
        string? label = null;
        if (ow.NearbyNpc != null) label = $"[E] Поговорить: {ow.NearbyNpc.Name}";
        else if (ow.NearbyFlower() >= 0) label = "[E] Сорвать ромашку";
        else if (ow.NearbyMoonFlower() >= 0) label = "[E] Сорвать лунный цвет";
        if (label == null) return;
        var t = Text(label, 15, Brushes.White);
        var w = t.Width + 28;
        var box = new Rect((size.Width - w) / 2, size.Height - 64, w, 36);
        ctx.FillRectangle(new SolidColorBrush(Color.Parse("#D0222222")), box, 8);
        ctx.DrawRectangle(new Pen(Solid("#D8C14C"), 1.5), box, 8);
        ctx.DrawText(t, new Point(box.X + 14, box.Y + 8));
    }

    private static FormattedText Text(string s, double size, IBrush brush) => new(
        s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
        Typeface.Default, size, brush);
}
