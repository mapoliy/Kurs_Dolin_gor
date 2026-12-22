using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;
using KursachGame.Core;
using KursachGame.World;

namespace KursachGame.Overworld;

public class OverworldController
{
    private const double Speed = 5.0;      // тайлов в секунду
    private const double SprintMult = 1.8; // ускорение на Shift
    private const double Radius = 0.28;    // радиус коллизии героя (в тайлах)
    private const double InteractRange = 1.5;

    private readonly HashSet<Key> _pressed = new();

    public WorldMap Map { get; }
    public GameState State { get; private set; }

    public Npc? NearbyNpc { get; private set; }

    public OverworldController(WorldMap map, GameState state)
    {
        Map = map;
        State = state;
    }

    public void OnKeyDown(Key key) => _pressed.Add(key);
    public void OnKeyUp(Key key) => _pressed.Remove(key);

    public void StateRebind(GameState state)
    {
        State = state;
        _pressed.Clear();
    }

    public void Update(double dt)
    {
        var dx = 0.0;
        var dy = 0.0;
        if (_pressed.Contains(Key.Left) || _pressed.Contains(Key.A)) dx -= 1;
        if (_pressed.Contains(Key.Right) || _pressed.Contains(Key.D)) dx += 1;
        if (_pressed.Contains(Key.Up) || _pressed.Contains(Key.W)) dy -= 1;
        if (_pressed.Contains(Key.Down) || _pressed.Contains(Key.S)) dy += 1;

        if (dx != 0 || dy != 0)
        {
            var sprint = _pressed.Contains(Key.LeftShift) || _pressed.Contains(Key.RightShift);
            var len = Math.Sqrt(dx * dx + dy * dy);
            var step = Speed * (sprint ? SprintMult : 1.0) * dt;
            TryMove(State.PlayerX + dx / len * step, State.PlayerY);
            TryMove(State.PlayerX, State.PlayerY + dy / len * step);
            State.PlayerFacing = Math.Abs(dx) > Math.Abs(dy) ? (dx > 0 ? 2 : 1) : (dy > 0 ? 0 : 3);
        }

        NearbyNpc = Npc.All
            .Where(n => Dist(n.X + 0.5, n.Y + 0.5) <= InteractRange)
            .OrderBy(n => Dist(n.X + 0.5, n.Y + 0.5))
            .FirstOrDefault();
    }

    private double Dist(double x, double y) => Math.Sqrt((x - State.PlayerX) * (x - State.PlayerX) + (y - State.PlayerY) * (y - State.PlayerY));

    private void TryMove(double newX, double newY)
    {
        newX = Math.Clamp(newX, 1.5, Map.Width - 1.5);
        newY = Math.Clamp(newY, 1.5, Map.Height - 1.5);

        var ok = Map.IsWalkable((int)(newX - Radius), (int)(newY - Radius))
              && Map.IsWalkable((int)(newX + Radius), (int)(newY - Radius))
              && Map.IsWalkable((int)(newX - Radius), (int)(newY + Radius))
              && Map.IsWalkable((int)(newX + Radius), (int)(newY + Radius));
        if (ok)
        {
            State.PlayerX = newX;
            State.PlayerY = newY;
        }
    }

    public bool TryInteract() => NearbyNpc != null;

    public int NearbyFlower() => NearbyFlower(Flowers.All, State.TakenFlowerIds);

    public int NearbyMoonFlower() => NearbyFlower(MoonFlowers.All, State.TakenMoonFlowerIds);

    private int NearbyFlower(IReadOnlyList<(int X, int Y)> flowers, IReadOnlyCollection<int> taken)
    {
        for (var i = 0; i < flowers.Count; i++)
        {
            if (taken.Contains(i)) continue;
            var (fx, fy) = flowers[i];
            if (Dist(fx + 0.5, fy + 0.5) <= 0.95) return i;
        }
        return -1;
    }
}
