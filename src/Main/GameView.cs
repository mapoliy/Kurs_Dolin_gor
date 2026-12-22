using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using KursachGame.Core;
using KursachGame.Overworld;
using KursachGame.VisualNovel;
using KursachGame.World;

namespace KursachGame.Main;

public enum Screen { Title, NameEntry, Overworld, Vn, Ending }

public class GameView : UserControl
{
    private readonly WorldMap _map;
    private GameState _state;
    private readonly DialogueFile _dialogues;
    private readonly OverworldController _ow;
    private readonly OverworldRenderer _owRenderer;
    private readonly DispatcherTimer _timer;

    private Screen _screen = Screen.Title;
    private VnView? _vn;
    private int _titleIndex;
    private int? _titleHover;
    private readonly List<Rect> _titleRects = new();

    // Ввод имени героя
    private string _nameBuffer = "";

    // Всплывающее сообщение (сбор цветов и т.п.)
    private string? _toast;
    private DateTime _toastUntil;

    public GameView()
    {
        Focusable = true;
        _map = WorldMap.Build();
        _state = NewGameState("");
        _dialogues = DialogueLoader.Load();
        _ow = new OverworldController(_map, _state);
        _owRenderer = new OverworldRenderer(_map);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += (_, _) =>
        {
            if (_screen == Screen.Overworld)
            {
                _ow.Update(1.0 / 60.0);
                if (_toast != null && DateTime.Now > _toastUntil) _toast = null;
                InvalidateVisual();
            }
        };
        _timer.Start();
    }

    private static GameState NewGameState(string playerName)
    {
        var map = WorldMap.Build();
        return new GameState
        {
            PlayerX = map.StartPosition.X,
            PlayerY = map.StartPosition.Y,
            PlayerName = string.IsNullOrWhiteSpace(playerName) ? "Алдар" : playerName.Trim(),
        };
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Focus();
    }

    // ---------- Ввод ----------

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (_screen)
        {
            case Screen.Title: HandleTitleKey(e.Key); break;
            case Screen.NameEntry: HandleNameKey(e.Key); break;
            case Screen.Overworld: HandleOverworldKey(e.Key); break;
            case Screen.Vn:
                _vn?.OnKeyDown(e.Key);
                InvalidateVisual();
                break;
            case Screen.Ending:
                _screen = Screen.Overworld;
                InvalidateVisual();
                break;
        }
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (_screen != Screen.NameEntry || e.Text == null) return;
        foreach (var c in e.Text)
        {
            if (char.IsLetter(c) && _nameBuffer.Length < 16) _nameBuffer += c;
        }
        InvalidateVisual();
    }

    private void HandleNameKey(Key key)
    {
        if (key == Key.Escape)
        {
            _screen = Screen.Title;
        }
        else if (key == Key.Back && _nameBuffer.Length > 0)
        {
            _nameBuffer = _nameBuffer[..^1];
        }
        else if (key == Key.Enter || key == Key.Return)
        {
            StartNewGame(_nameBuffer);
        }
        InvalidateVisual();
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        _ow.OnKeyUp(e.Key);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetPosition(this);
        switch (_screen)
        {
            case Screen.Title:
                var items = MenuItems();
                for (var i = 0; i < _titleRects.Count && i < items.Count; i++)
                {
                    if (_titleRects[i].Contains(point) && items[i].Enabled)
                    {
                        _titleIndex = i;
                        _titleHover = null;
                        items[i].Action();
                        InvalidateVisual();
                        return;
                    }
                }
                break;
            case Screen.Vn:
                _vn?.OnPointerPressed(point);
                InvalidateVisual();
                break;
            case Screen.Ending:
                _screen = Screen.Overworld;
                InvalidateVisual();
                break;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_screen != Screen.Title) return;
        var point = e.GetPosition(this);
        int? hover = null;
        for (var i = 0; i < _titleRects.Count; i++)
        {
            if (_titleRects[i].Contains(point)) { hover = i; break; }
        }
        if (hover != _titleHover)
        {
            _titleHover = hover;
            InvalidateVisual();
        }
    }

    private void HandleTitleKey(Key key)
    {
        var items = MenuItems();
        if (key == Key.Down || key == Key.S) _titleIndex = (_titleIndex + 1) % items.Count;
        else if (key == Key.Up || key == Key.W) _titleIndex = (_titleIndex - 1 + items.Count) % items.Count;
        else if (key == Key.Enter || key == Key.Space)
        {
            var (label, enabled, action) = items[_titleIndex];
            if (enabled) action();
        }
        else if (key == Key.Escape)
        {
            CloseApp();
        }
        InvalidateVisual();
    }

    private void HandleOverworldKey(Key key)
    {
        if (key == Key.E || key == Key.Enter || key == Key.Space)
        {
            if (_ow.TryInteract() && _ow.NearbyNpc != null)
            {
                StartDialogue(_ow.NearbyNpc.DialogueId);
            }
            else
            {
                PickFlower();
            }
        }
        else if (key == Key.F5)
        {
            SaveManager.Save(_state);
        }
        else if (key == Key.F9)
        {
            LoadGame();
        }
        else if (key == Key.Escape)
        {
            SaveManager.Save(_state);
            _screen = Screen.Title;
        }
        else
        {
            _ow.OnKeyDown(key);
        }
        InvalidateVisual();
    }

    // ---------- Переходы ----------

    private void StartNewGame(string playerName)
    {
        _state = NewGameState(playerName);
        _ow.StateRebind(_state);
        _nameBuffer = "";
        _screen = Screen.Overworld;
        ShowToast($"Добро пожаловать, {_state.PlayerName}!");
    }

    private void PickFlower()
    {
        var daisy = _ow.NearbyFlower();
        if (daisy >= 0)
        {
            _state.TakenFlowerIds.Add(daisy);
            var n = _state.TakenFlowerIds.Count;
            _state.Set("lila_flowers", n.ToString());
            if (n >= World.Flowers.Required) _state.Set("lila_flowers_enough", "1");
            ShowToast(n >= World.Flowers.Required
                ? $"Ромашка собрана ({n}/{World.Flowers.Required}) — отнеси их Лиле."
                : $"Ромашка собрана ({n}/{World.Flowers.Required})");
            return;
        }

        var moon = _ow.NearbyMoonFlower();
        if (moon < 0) return;
        _state.TakenMoonFlowerIds.Add(moon);
        var count = _state.TakenMoonFlowerIds.Count;
        _state.Set("johan_moonflowers", count.ToString());
        if (count >= World.MoonFlowers.Required) _state.Set("johan_moonflowers_enough", "1");
        ShowToast(count >= World.MoonFlowers.Required
            ? $"Лунный цвет собран ({count}/{World.MoonFlowers.Required}) — отнеси букет Йохану."
            : $"Лунный цвет собран ({count}/{World.MoonFlowers.Required})");
    }

    private void ShowToast(string text, double seconds = 2.6)
    {
        _toast = text;
        _toastUntil = DateTime.Now.AddSeconds(seconds);
    }

    private void LoadGame()
    {
        var loaded = SaveManager.Load();
        if (loaded == null) return;
        _state = loaded;
        _ow.StateRebind(_state);

        if (!string.IsNullOrEmpty(_state.DialogueId))
        {
            StartDialogue(_state.DialogueId, _state.DialogueNode);
        }
        else
        {
            _screen = _state.EndingReached && _state.FlagEquals("ending", "1") ? Screen.Overworld : Screen.Overworld;
        }
    }

    private void StartDialogue(string dialogueId, string? node = null)
    {
        var engine = new DialogueEngine(_dialogues, _state, dialogueId);
        if (node != null) engine.JumpTo(node);
        _vn = new VnView(engine);
        _vn.DialogueFinished += OnDialogueFinished;
        _screen = Screen.Vn;
    }

    private void OnDialogueFinished()
    {
        _state.DialogueId = null;
        _state.DialogueNode = null;

        if (_state.FlagEquals("ending", "1") && !_state.EndingReached)
        {
            _state.EndingReached = true;
            SaveManager.Save(_state);
            _screen = Screen.Ending;
        }
        else
        {
            SaveManager.Save(_state);
            _screen = Screen.Overworld;
        }
    }

    private void CloseApp()
    {
        if (Avalonia.Application.Current?.ApplicationLifetime
            is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime lifetime)
        {
            lifetime.Shutdown();
        }
        else
        {
            Environment.Exit(0);
        }
    }

    private List<(string Label, bool Enabled, Action Action)> MenuItems() => new()
    {
        ("Новая игра", true, () => { _nameBuffer = ""; _screen = Screen.NameEntry; }),
        ("Продолжить", SaveManager.HasSave, LoadGame),
        ("Выход", true, CloseApp),
    };

    // ---------- Отрисовка ----------

    public override void Render(DrawingContext ctx)
    {
        var size = Bounds.Size;
        switch (_screen)
        {
            case Screen.Title: DrawTitle(ctx, size); break;
            case Screen.NameEntry: DrawNameEntry(ctx, size); break;
            case Screen.Overworld:
                _owRenderer.Render(ctx, size, _ow);
                DrawToast(ctx, size);
                break;
            case Screen.Vn: _vn?.Render(ctx, size); break;
            case Screen.Ending: DrawEnding(ctx, size); break;
        }
    }

    private void DrawToast(DrawingContext ctx, Size size)
    {
        if (_toast == null) return;
        var t = Fmt(_toast, 14, Brushes.White);
        var w = t.Width + 28;
        var box = new Rect((size.Width - w) / 2, size.Height - 112, w, 34);
        ctx.FillRectangle(new SolidColorBrush(Color.Parse("#CC14352A")), box, 8);
        ctx.DrawRectangle(new Pen(Solid("#4CAF50"), 1.5), box, 8);
        ctx.DrawText(t, new Point(box.X + 14, box.Y + 7));
    }

    private void DrawNameEntry(DrawingContext ctx, Size size)
    {
        DrawTitleBackground(ctx, size);

        var title = Fmt("Как тебя зовут, странник?", 32, Brushes.White);
        ctx.DrawText(title, new Point((size.Width - title.Width) / 2, size.Height * 0.3));

        // Поле ввода
        var boxW = Math.Min(420, size.Width * 0.6);
        var box = new Rect((size.Width - boxW) / 2, size.Height * 0.45, boxW, 56);
        ctx.FillRectangle(new SolidColorBrush(Color.Parse("#E0181820")), box, 10);
        ctx.DrawRectangle(new Pen(Solid("#D8C14C"), 2), box, 10);

        var shown = _nameBuffer.Length > 0 ? _nameBuffer + "_" : "Алдар";
        var nameT = Fmt(shown, 24, _nameBuffer.Length > 0 ? Brushes.White : Solid("#777777"));
        ctx.DrawText(nameT, new Point(box.X + 18, box.Y + 13));

        var hint = Fmt("Буквы — ввод · Backspace — стереть · Enter — в путь · Esc — назад", 13, Solid("#999999"));
        ctx.DrawText(hint, new Point((size.Width - hint.Width) / 2, box.Bottom + 24));
    }

    private void DrawTitleBackground(DrawingContext ctx, Size size)
    {
        var grad = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(Color.Parse("#141E30"), 0),
                new GradientStop(Color.Parse("#3A2A4A"), 1),
            },
        };
        ctx.FillRectangle(grad, new Rect(size));

        for (var i = 0; i < 70; i++)
        {
            var x = (i * 181 + 37) % (int)size.Width;
            var y = (i * 89 + 19) % (int)(size.Height * 0.75);
            var r = 1 + (i * 5) % 3;
            ctx.FillRectangle(Solid("#70FFFFFF"), new Rect(x, y, r, r));
        }

        var unit = Math.Max(4, size.Height / 150);
        var moonX = size.Width * 0.82;
        var moonY = size.Height * 0.1;
        foreach (var (row, width) in new[] { (0, 3), (1, 5), (2, 7), (3, 7), (4, 7), (5, 5), (6, 3) })
            ctx.FillRectangle(Solid("#E8E1BC"), new Rect(moonX - width * unit / 2, moonY + row * unit, width * unit, unit));
        ctx.FillRectangle(Solid("#C9C3A5"), new Rect(moonX - unit, moonY + 2 * unit, unit * 2, unit));

        for (var i = 0; i < 28; i++)
        {
            var x = i * size.Width / 27;
            var h = size.Height * (0.04 + ((i * 13) % 6) * 0.015);
            ctx.FillRectangle(Solid("#202038"), new Rect(x - size.Width / 20, size.Height * 0.88 - h, size.Width / 10 + 1, h + size.Height * 0.12));
        }
        ctx.FillRectangle(Solid("#30D8C14C"), new Rect(0, size.Height - 8, size.Width, 2));
    }

    private void DrawTitle(DrawingContext ctx, Size size)
    {
        DrawTitleBackground(ctx, size);

        var title = Fmt("Долина и Холм", 52, Brushes.White);
        ctx.DrawText(title, new Point((size.Width - title.Width) / 2, size.Height * 0.22));
        var sub = Fmt("визуальная новелла · choose your own adventure", 16, Solid("#D8C14C"));
        ctx.DrawText(sub, new Point((size.Width - sub.Width) / 2, size.Height * 0.22 + 70));

        var items = MenuItems();
        var y = size.Height * 0.48;
        _titleRects.Clear();
        for (var i = 0; i < items.Count; i++)
        {
            var selected = i == (_titleHover ?? _titleIndex);
            var (label, enabled, _) = items[i];
            var t = Fmt(label, 24, !enabled ? Solid("#555555") : selected ? Brushes.White : Solid("#999999"));
            var x = (size.Width - t.Width) / 2;
            if (selected && enabled)
            {
                var r = new Rect(x - 26, y - 8, t.Width + 52, t.Height + 16);
                ctx.FillRectangle(new SolidColorBrush(Color.Parse("#33D8C14C")), r, 10);
            }
            _titleRects.Add(new Rect(x - 26, y - 8, t.Width + 52, t.Height + 16));
            ctx.DrawText(t, new Point(x, y));
            y += 54;
        }

        var hint = Fmt("↑↓ — выбор · Enter — подтвердить", 13, Solid("#777777"));
        ctx.DrawText(hint, new Point((size.Width - hint.Width) / 2, size.Height - 44));
    }

    private void DrawEnding(DrawingContext ctx, Size size)
    {
        ctx.FillRectangle(new SolidColorBrush(Color.Parse("#101018")), new Rect(size));

        var glow = new RadialGradientBrush
        {
            Center = new RelativePoint(0.5, 0.35, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(0.5, 0.35, RelativeUnit.Relative),
            RadiusX = new RelativeScalar(0.6, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(0.5, RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new GradientStop(Color.Parse("#554433"), 0),
                new GradientStop(Color.Parse("#101018"), 1),
            },
        };
        ctx.FillRectangle(glow, new Rect(size));

        var t1 = Fmt("Финал", 46, Solid("#D8C14C"));
        ctx.DrawText(t1, new Point((size.Width - t1.Width) / 2, size.Height * 0.2));

        var lines = new[]
        {
            $"Колокол на ветру звонит в честь {_state.PlayerName}.",
            "Долина запомнит странника, который видел в людях — людей.",
            "",
            $"Жителей узнано: {_state.CountMetNpcs()} из 5",
            $"Выбор героя: {(_state.Get("ending") == "1" ? "судьба сделана" : "—")}",
        };
        var y = size.Height * 0.4;
        foreach (var line in lines)
        {
            var t = Fmt(line, 17, Brushes.White);
            ctx.DrawText(t, new Point((size.Width - t.Width) / 2, y));
            y += 30;
        }

        var any = Fmt("Нажмите любую клавишу, чтобы продолжить бродить по миру", 14, Solid("#888888"));
        ctx.DrawText(any, new Point((size.Width - any.Width) / 2, size.Height - 60));
    }

    private static FormattedText Fmt(string s, double size, IBrush brush) => new(
        s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, size, brush);

    private static SolidColorBrush Solid(string hex) => SolidColorBrush.Parse(hex);
}
