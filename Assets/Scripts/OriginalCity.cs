using System;
using Sea2.Engine;

namespace Sea2.Prototype
{
    // Static rules transcribed from city-map-resources / city-layout-and-departure /
    // mainline-city-engine-findings.md. Not the complete walking/avoidance routine.
    public sealed class OriginalCity
    {
        public const int MapSize = 96;
        public const int ViewSize = 24;
        public const int MaxViewOffset = 72;
        private readonly byte[] tiles, entrances;
        private readonly byte low, middle, high;

        public OriginalCity(byte[] map, byte[] layout, byte l, byte m, byte h)
        {
            if (map == null || map.Length != MapSize * MapSize)
                throw new ArgumentException("Expected a 96x96 tile map.", "map");
            if (layout == null || layout.Length != 24)
                throw new ArgumentException("Expected twelve coordinate pairs.", "layout");
            // Adapter validation for the seven recovered families; not a claim
            // that the DOS engine checked parameter order at runtime.
            if (l > m || m > h) throw new ArgumentException("Expected L <= M <= H.");
            for (int i = 0; i < map.Length; i++)
                if (map[i] >= 240) throw new ArgumentException("Tile exceeds the 240-tile family.", "map");
            tiles = (byte[])map.Clone();
            entrances = (byte[])layout.Clone();
            low = l; middle = m; high = h;
        }

        public byte Tile(int x, int y)
        {
            if (x < 0 || y < 0 || x >= MapSize || y >= MapSize)
                throw new ArgumentOutOfRangeException("x/y");
            return tiles[y * MapSize + x];
        }

        public static bool TerrainRefuses(byte a, byte b, byte l, byte m, byte h)
        {
            return a >= m || (b >= l && b < m) || b >= h;
        }

        // Refuse to extrapolate original edge behavior. A false return means
        // the original two-cell sample does not fit; 'refuses' is not a rule.
        public bool TryTerrainRefusal(int x, int y, out bool refuses)
        {
            refuses = false;
            if (x < 0 || y < 0 || x >= MapSize - 1 || y >= MapSize - 1) return false;
            refuses = TerrainRefuses(Tile(x, y + 1), Tile(x + 1, y + 1), low, middle, high);
            return true;
        }

        public GridPosition Entrance(int slot)
        {
            if (slot < 0 || slot >= 12) throw new ArgumentOutOfRangeException("slot");
            return new GridPosition(entrances[slot * 2], entrances[slot * 2 + 1]);
        }

        // Exact first-match behavior: do not erase (0,0) pairs or manufacture
        // facility names; FF,FF remains the raw out-of-map sentinel.
        public int FindEntrance(int x, int y)
        {
            if (x < 0 || y < 0 || x >= MapSize || y >= MapSize) return -1;
            for (int slot = 0; slot < 12; slot++)
            {
                GridPosition entry = Entrance(slot);
                if (entry.X == x && entry.Y == y) return slot;
            }
            return -1;
        }

        public CityArrival ArrivalFromSea()
        {
            GridPosition entry = Entrance(3);
            if (entry.X >= MapSize || entry.Y >= MapSize - 1)
                throw new InvalidOperationException("Slot 3 has no representable below-entry landing.");
            int vx = Math.Max(0, Math.Min(MaxViewOffset, entry.X - 12));
            int vy = Math.Max(0, Math.Min(MaxViewOffset, entry.Y - 13));
            return new CityArrival(new GridPosition(entry.X, entry.Y + 1), new GridPosition(vx, vy));
        }

        // Only the ordinary eight-record initialization. Conditional relocation
        // around slot 3 is deliberately not applied without its unknown gates.
        public CityOccupant[] InitialOccupants()
        {
            CityOccupant[] records = new CityOccupant[8];
            int[] slots = { 0, 1, 2, 4 };
            for (int i = 0; i < slots.Length; i++)
            {
                GridPosition entry = Entrance(slots[i]);
                records[i] = i == 2 ? new CityOccupant(entry.X, entry.Y, 2)
                    : new CityOccupant(unchecked((byte)(entry.X - 2)), unchecked((byte)(entry.Y + 1)), 2);
                records[i + 4] = i == 2 ? new CityOccupant(255, 255, 2)
                    : new CityOccupant(unchecked((byte)(entry.X + 2)), unchecked((byte)(entry.Y + 1)), i);
            }
            return records;
        }
    }

    public struct CityOccupant
    {
        public readonly int X, Y, Type;
        public CityOccupant(int x, int y, int type) { X = x; Y = y; Type = type; }
        // Geometry ONLY, not a movement-block result: no [12,60) time gate,
        // record-type filtering, excluded-index handling, or interaction effects.
        public bool Contains(int x, int y) { return Math.Abs((long)x - X) <= 1 && Math.Abs((long)y - Y) <= 1; }
    }

    public struct CityArrival
    {
        public readonly GridPosition World, Viewport;
        public CityArrival(GridPosition world, GridPosition viewport) { World = world; Viewport = viewport; }
        public GridPosition Local { get { return new GridPosition(World.X - Viewport.X, World.Y - Viewport.Y); } }
    }

    public static class OriginalCityViewport
    {
        // After an already accepted one-cell move, compensate scrolling without
        // changing world coordinates. Candidate acceptance/avoidance is separate.
        public static bool TryStep(GridPosition local, GridPosition viewport, int dx, int dy,
            out GridPosition nextLocal, out GridPosition nextViewport)
        {
            nextLocal = local; nextViewport = viewport;
            if (Math.Abs((long)dx) + Math.Abs((long)dy) != 1) return false;
            if (local.X < 0 || local.Y < 0 || local.X > 22 || local.Y > 22
                || viewport.X < 0 || viewport.Y < 0 || viewport.X > 72 || viewport.Y > 72) return false;
            int x = local.X + dx, y = local.Y + dy;
            if (x < 0 || y < 0 || x > 22 || y > 22) return false;
            int vx = viewport.X, vy = viewport.Y;
            if (dx < 0 && x < 4 && vx > 0) { x++; vx--; }
            else if (dx > 0 && x > 18 && vx < 72) { x--; vx++; }
            if (dy < 0 && y < 4 && vy > 0) { y++; vy--; }
            else if (dy > 0 && y > 18 && vy < 72) { y--; vy++; }
            nextLocal = new GridPosition(x, y);
            nextViewport = new GridPosition(vx, vy);
            return true;
        }
    }
}
