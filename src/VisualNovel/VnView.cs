using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using KursachGame.Overworld;

namespace KursachGame.VisualNovel;

public class VnView
{
    private readonly DialogueEngine _engine;
    private int _choiceIndex;
    private int _choiceScroll;

    private readonly List<(Rect Rect, int Index)> _choiceRects = new();

    public event Action? DialogueFinished;

    public VnView(DialogueEngine engine) => _engine = engine;

    public DialogueEngine Engine => _engine;

    public void OnKeyDown(Key key)
    {
        if (_engine.HasChoices)
        {
            var choices = _engine.AvailableChoices();
            if (choices.Count == 0) return;
            if (key == Key.Down || key == Key.S) _choiceIndex = (_choiceIndex + 1) % choices.Count;
            else if (key == Key.Up || key == Key.W) _choiceIndex = (_choiceIndex - 1 + choices.Count) % choices.Count;
            else if (key == Key.Enter || key == Key.Space)
            {
                _engine.Choose(choices[Math.Clamp(_choiceIndex, 0, choices.Count - 1)]);
                _choiceIndex = 0;
                _choiceScroll = 0;
            }
            else if (key >= Key.D1 && key <= Key.D9)
            {
                var i = (int)key - (int)Key.D1;
                if (i < choices.Count) _engine.Choose(choices[i]);
                _choiceIndex = 0;
                _choiceScroll = 0;
            }
            return;
        }

        if (key == Key.Enter || key == Key.Space || key == Key.E || key == Key.Escape)
        {
            if (_engine.IsEndNode)
            {
                _engine.ApplyCurrentNodeFlags();
                DialogueFinished?.Invoke();
            }
            else
            {
                _engine.GoNext();
                _choiceIndex = 0;
            }
        }
    }

    public void OnPointerPressed(Point point)
    {
        if (_engine.HasChoices)
        {
            foreach (var (rect, index) in _choiceRects)
            {
                if (rect.Contains(point))
                {
                    var choices = _engine.AvailableChoices();
                    if (index < choices.Count) _engine.Choose(choices[index]);
                    _choiceIndex = 0;
                    _choiceScroll = 0;
                    return;
                }
            }
            return;
        }
        OnKeyDown(Key.Enter); // клик = «дальше»
    }

    public void Render(DrawingContext ctx, Size size)
    {
        _choiceRects.Clear();
        DrawBackground(ctx, size);
        DrawSprite(ctx, size);
        DrawTextBox(ctx, size);
    }

    // Фон
    private static void DrawBackground(DrawingContext ctx, Size size)
    {
        var grad = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(Color.Parse("#1B2A4A"), 0),
                new GradientStop(Color.Parse("#3A2A4A"), 0.6),
                new GradientStop(Color.Parse("#6B3A3A"), 1),
            },
        };
        ctx.FillRectangle(grad, new Rect(size));

        for (var i = 0; i < 60; i++)
        {
            var x = (i * 173) % (int)size.Width;
            var y = (i * 97 + 31) % (int)(size.Height * 0.7);
            var r = 1 + (i * 7) % 3;
            ctx.FillRectangle(new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)), new Rect(x, y, r, r));
        }

        var unit = Math.Max(4, size.Height / 180);
        var moonX = size.Width * 0.1;
        var moonY = size.Height * 0.12;
        var moonWidths = new[] { 3, 5, 7, 7, 7, 5, 3 };
        for (var row = 0; row < moonWidths.Length; row++)
        {
            var width = moonWidths[row] * unit;
            ctx.FillRectangle(Solid("#E8E1BC"), new Rect(moonX - width / 2, moonY + row * unit, width, unit));
        }
        ctx.FillRectangle(Solid("#C9C3A5"), new Rect(moonX - unit, moonY + 2 * unit, unit * 2, unit));
        ctx.FillRectangle(Solid("#C9C3A5"), new Rect(moonX + unit, moonY + 4 * unit, unit, unit));

        for (var i = 0; i < 32; i++)
        {
            var x = i * size.Width / 31;
            var farH = size.Height * (0.08 + ((i * 17) % 7) * 0.012);
            ctx.FillRectangle(Solid("#24233D"), new Rect(x - size.Width / 24, size.Height * 0.72 - farH, size.Width / 12 + 1, farH + size.Height * 0.28));
            var nearH = size.Height * (0.04 + ((i * 11) % 5) * 0.014);
            ctx.FillRectangle(Solid("#302A43"), new Rect(x - size.Width / 30, size.Height * 0.82 - nearH, size.Width / 15 + 1, nearH + size.Height * 0.18));
        }
        for (var i = 0; i < 18; i++)
        {
            var x = (i * 239 + 71) % (int)size.Width;
            var y = size.Height * 0.45 + (i * 43) % (int)(size.Height * 0.35);
            ctx.FillRectangle(Solid("#80D8C14C"), new Rect(x, y, 3, 3));
            ctx.FillRectangle(Solid("#30D8C14C"), new Rect(x - 2, y - 2, 7, 7));
        }
    }

    private void DrawSprite(DrawingContext ctx, Size size)
    {
        var key = _engine.SpriteKey;
        if (key == null) return;

        var left = string.Equals(_engine.Current.Side, "left", StringComparison.OrdinalIgnoreCase);
        var file = left ? key + "_flip" : key;
        Bitmap bmp;
        try { bmp = OverworldRenderer.LoadSprite(file); }
        catch { return; }

        var h = size.Height * 0.78;
        var w = h * bmp.Size.Width / bmp.Size.Height;
        var x = left ? size.Width * 0.18 - w / 2 : size.Width * 0.82 - w / 2;
        var y = size.Height - 170 - h;

        ctx.DrawImage(bmp, new Rect(x, y, w, h));
    }

    private void DrawTextBox(DrawingContext ctx, Size size)
    {
        if (_engine.HasChoices)
        {
            DrawChoices(ctx, size);
            return;
        }

        var t = Fmt(_engine.Text, 17, Brushes.White);
        t.MaxTextWidth = size.Width - 88;
        var boxH = Math.Min(Math.Max(120, size.Height - 40), Math.Max(150, t.Height + 72));
        var box = new Rect(20, size.Height - boxH - 20, size.Width - 40, boxH);
        DrawFrame(ctx, box);
        ctx.DrawText(t, new Point(box.X + 24, box.Y + 26));

        var mark = Fmt("▼", 16, Solid("#D8C14C"));
        ctx.DrawText(mark, new Point(box.Right - 34, box.Bottom - 30));
    }

    private void DrawFrame(DrawingContext ctx, Rect box)
    {
        ctx.FillRectangle(new SolidColorBrush(Color.Parse("#E0181820")), box, 12);
        ctx.DrawRectangle(new Pen(Solid("#D8C14C"), 2), box, 12);

        var isHero = _engine.Current.Speaker == "hero";
        var nameT = Fmt(_engine.SpeakerName, 17, Brushes.White);
        var nameBox = new Rect(box.X + 20, box.Y - 18, nameT.Width + 24, 32);
        ctx.FillRectangle(new SolidColorBrush(Color.Parse(isHero ? "#CC3E5C76" : "#CC7A4A2A")), nameBox, 8);
        ctx.DrawRectangle(new Pen(Solid("#D8C14C"), 1.5), nameBox, 8);
        ctx.DrawText(nameT, new Point(nameBox.X + 12, nameBox.Y + 5));
    }

    private void DrawChoices(DrawingContext ctx, Size size)
    {
        var choices = _engine.AvailableChoices();
        _choiceIndex = Math.Clamp(_choiceIndex, 0, Math.Max(0, choices.Count - 1));
        _choiceScroll = Math.Clamp(_choiceScroll, 0, Math.Max(0, choices.Count - 1));

        var textWidth = size.Width - 88;
        var prompt = Fmt(_engine.Text, 15, Solid("#CCCCCC"));
        prompt.MaxTextWidth = textWidth;

        var labels = choices.Select((choice, i) =>
        {
            var label = Fmt($"{i + 1}. {choice.Text}", 15, i == _choiceIndex ? Brushes.White : Solid("#BBBBBB"));
            label.MaxTextWidth = textWidth - 20;
            return label;
        }).ToList();
        var rowHeights = labels.Select(label => Math.Max(30, label.Height + 10)).ToList();

        var contentH = 14 + prompt.Height + 12 + rowHeights.Sum(h => h + 4) + 12;
        var boxH = Math.Min(Math.Max(120, size.Height - 40), Math.Max(150, contentH));
        var box = new Rect(20, size.Height - boxH - 20, size.Width - 40, boxH);
        DrawFrame(ctx, box);
        ctx.DrawText(prompt, new Point(box.X + 24, box.Y + 14));

        var top = box.Y + 14 + prompt.Height + 12;
        var bottom = box.Bottom - 12;
        if (_choiceIndex < _choiceScroll) _choiceScroll = _choiceIndex;

        bool SelectionFits(int start)
        {
            var height = 0.0;
            for (var i = start; i <= _choiceIndex; i++) height += rowHeights[i] + 4;
            return height <= bottom - top;
        }
        while (_choiceScroll < _choiceIndex && !SelectionFits(_choiceScroll)) _choiceScroll++;

        var y = top;
        var lastDrawn = _choiceScroll - 1;
        for (var i = _choiceScroll; i < choices.Count; i++)
        {
            var rowH = rowHeights[i];
            if (y + rowH > bottom) break;
            var selected = i == _choiceIndex;
            var row = new Rect(box.X + 24, y, box.Width - 48, rowH);
            if (selected)
            {
                ctx.FillRectangle(new SolidColorBrush(Color.Parse("#55D8C14C")), row, 6);
                ctx.DrawRectangle(new Pen(Solid("#D8C14C"), 1.5), row, 6);
            }
            ctx.DrawText(labels[i], new Point(row.X + 10, row.Y + 5));
            _choiceRects.Add((row, i));
            lastDrawn = i;
            y += rowH + 4;
        }

        if (_choiceScroll > 0)
            ctx.DrawText(Fmt("↑", 15, Solid("#D8C14C")), new Point(box.Right - 36, box.Y + 12));
        if (lastDrawn < choices.Count - 1)
            ctx.DrawText(Fmt("↓", 15, Solid("#D8C14C")), new Point(box.Right - 36, box.Bottom - 28));
    }

    private static FormattedText Fmt(string s, double size, IBrush brush) => new(
        s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, size, brush);

    private static SolidColorBrush Solid(string hex) => SolidColorBrush.Parse(hex);
}
