using System.Collections.Generic;

namespace KursachGame.World;

public class WorldMap
{
    public const int TileSize = 32;
    public int Width { get; }
    public int Height { get; }
    private readonly Tile[,] _tiles;

    public const string VillageName = "Долина";

    private WorldMap(int width, int height)
    {
        Width = width;
        Height = height;
        _tiles = new Tile[width, height];
    }

    public Tile TileAt(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height) return Tile.Tree;
        return _tiles[x, y];
    }

    public void SetTile(int x, int y, Tile t)
    {
        if (x >= 0 && y >= 0 && x < Width && y < Height) _tiles[x, y] = t;
    }

    public bool IsWalkable(int x, int y) => TileAt(x, y) is Tile.Grass or Tile.Path or Tile.Bridge or Tile.Door or Tile.Floor;

    public (double X, double Y) StartPosition => (2.5, 8.5);

    public static WorldMap Build()
    {
        const int w = 64, h = 42;
        var map = new WorldMap(w, h);

        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                map._tiles[x, y] = Tile.Grass;

        for (var x = 0; x < w; x++) { map._tiles[x, 0] = Tile.Tree; map._tiles[x, h - 1] = Tile.Tree; }
        for (var y = 0; y < h; y++) { map._tiles[0, y] = Tile.Tree; map._tiles[w - 1, y] = Tile.Tree; }

        for (var y = 1; y < h - 1; y++)
            for (var x = 1; x < w - 1; x++)
                if ((x * 73856093 ^ y * 19349663) % 19 == 0)
                    map._tiles[x, y] = Tile.Tree;

        for (var y = 2; y <= 29; y++)
            for (var x = 2; x <= 34; x++)
                map._tiles[x, y] = Tile.Grass;

        foreach (var (x, y) in RoadCells())
            map._tiles[x, y] = Tile.Path;

        for (var y = 1; y < h - 1; y++)
            if (y != 24) map._tiles[44, y] = Tile.Water;
        map._tiles[44, 24] = Tile.Bridge;

        map.BuildHouse(6, 4, 5, 4, facingDown: true);
        map.BuildHouse(13, 10, 5, 4, facingDown: false);
        map.BuildHouse(22, 6, 5, 4, facingDown: true);
        map.BuildHouse(26, 14, 5, 4, facingDown: false);
        map.BuildHouse(9, 17, 6, 4, facingDown: false);
        map.BuildHouse(3, 23, 5, 4, facingDown: false);

        foreach (var npc in Npc.All) map._tiles[npc.X, npc.Y] = Tile.Path;
        map._tiles[(int)map.StartPosition.X, (int)map.StartPosition.Y] = Tile.Path;

        foreach (var (fx, fy) in Flowers.All) map._tiles[fx, fy] = Tile.Grass;
        foreach (var (fx, fy) in MoonFlowers.All) map._tiles[fx, fy] = Tile.Grass;

        return map;
    }

    private static IEnumerable<(int X, int Y)> RoadCells()
    {
        for (var x = 1; x <= 24; x++) yield return (x, 8);
        for (var y = 8; y <= 24; y++) yield return (18, y);
        for (var x = 18; x <= 62; x++) yield return (x, 24);
        for (var y = 8; y <= 13; y++) yield return (24, y);
        for (var x = 18; x <= 28; x++) yield return (x, 13);
        for (var y = 13; y <= 24; y++) yield return (28, y);
        for (var y = 16; y <= 24; y++) yield return (11, y);
        for (var x = 11; x <= 18; x++) yield return (x, 16);
    }

    private void BuildHouse(int x, int y, int w, int h, bool facingDown)
    {
        for (var j = 0; j < h; j++)
            for (var i = 0; i < w; i++)
            {
                var border = i == 0 || j == 0 || i == w - 1 || j == h - 1;
                SetTile(x + i, y + j, border ? Tile.Wall : Tile.Floor);
            }
        var doorX = x + w / 2;
        var doorY = facingDown ? y + h - 1 : y;
        SetTile(doorX, doorY, Tile.Door);
    }
}
