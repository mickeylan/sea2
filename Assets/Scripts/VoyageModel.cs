using System;
using Sea2.Engine;

namespace Sea2.Prototype
{
    public enum Area { Harbor, Sea }
    public enum Confirmation { None, Depart, Return }

    // All gameplay values here are prototype choices, not recovered original rules.
    // Coordinates are map cells; +Y points south, independently of Unity world axes.
    public sealed class VoyageModel
    {
        public const int MapSize = 96;
        public const int Capacity = 100;
        public const int StepsPerDay = 12;
        public const int DockX = 48;
        public const int DockY = 68;
        public const int BeaconX = 48;
        public const int BeaconY = 48;
        private static readonly int[,] Occupants = { { 44, 64 }, { 54, 64 } };
        private static readonly GridWorld SeaWorld = new GridWorld(MapSize, MapSize);
        private readonly GridWorld harborWorld;
        private readonly StepClock voyageClock = new StepClock(StepsPerDay);
        private GridPosition position;

        public Area CurrentArea { get; private set; }
        public Confirmation Pending { get; private set; }
        public int X { get { return position.X; } }
        public int Y { get { return position.Y; } }
        public int Supply { get; private set; }
        public int Day { get; private set; }
        public int SeaSteps { get { return voyageClock.StepInPeriod; } }
        public string MessageId { get; private set; }
        public int OccupantCount { get { return Occupants.GetLength(0); } }

        public VoyageModel()
        {
            harborWorld = new GridWorld(MapSize, MapSize,
                (x, y) => y >= 73 || IsBuilding(x, y), IsDynamicBlocked);
            Reset();
        }

        public void Reset()
        {
            CurrentArea = Area.Harbor;
            Pending = Confirmation.None;
            position = new GridPosition(DockX, DockY + 1);
            Supply = 0;
            Day = 1;
            voyageClock.Reset();
            MessageId = TextIds.Ready;
        }

        public int OccupantX(int index) { return Occupants[index, 0]; }
        public int OccupantY(int index) { return Occupants[index, 1]; }

        public static bool InBounds(int x, int y)
        {
            return SeaWorld.Contains(x, y);
        }

        public static bool IsBuilding(int x, int y)
        {
            // Rows of separated buildings leave streets and a clear dock approach.
            return x >= 6 && x <= 89 && y >= 8 && y <= 59
                && x % 12 >= 2 && x % 12 <= 8
                && y % 12 >= 2 && y % 12 <= 8;
        }

        public bool IsDynamicBlocked(int x, int y)
        {
            for (int i = 0; i < OccupantCount; i++)
                if (Math.Abs(x - OccupantX(i)) <= 1 && Math.Abs(y - OccupantY(i)) <= 1)
                    return true;
            return false;
        }

        public bool IsBlocked(int x, int y)
        {
            return ActiveWorld.IsBlocked(x, y);
        }

        private GridWorld ActiveWorld { get { return CurrentArea == Area.Harbor ? harborWorld : SeaWorld; } }

        public bool AtActionPoint
        {
            get
            {
                int tx = CurrentArea == Area.Harbor ? DockX : BeaconX;
                int ty = CurrentArea == Area.Harbor ? DockY : BeaconY;
                return Math.Abs(X - tx) + Math.Abs(Y - ty) <= 1;
            }
        }

        public bool Move(int dx, int dy)
        {
            if (Pending != Confirmation.None) return false;
            GridPosition next;
            MoveResult result = ActiveWorld.TryStep(position, dx, dy, out next);
            if (result != MoveResult.Moved)
            {
                if (result == MoveResult.Blocked) MessageId = TextIds.Blocked;
                return false;
            }
            position = next;
            // The engine signals a period; the game owns day/supply consequences.
            if (CurrentArea == Area.Sea && voyageClock.Advance())
            {
                Day++;
                Supply = Math.Max(0, Supply - 1);
                MessageId = Supply == 0 ? TextIds.EmptySupply : TextIds.NewDay;
            }
            return true;
        }

        public bool FillSupply()
        {
            if (Pending != Confirmation.None || CurrentArea != Area.Harbor) return false;
            if (!AtActionPoint) { MessageId = TextIds.DockRequired; return false; }
            Supply = Capacity;
            MessageId = TextIds.SupplyFilled;
            return true;
        }

        public bool RequestTransition()
        {
            if (Pending != Confirmation.None) return false;
            if (!AtActionPoint)
            {
                MessageId = CurrentArea == Area.Harbor ? TextIds.DockRequired : TextIds.ReturnPointRequired;
                return false;
            }
            if (CurrentArea == Area.Harbor && Supply == 0)
            {
                MessageId = TextIds.SupplyRequired;
                return false;
            }
            Pending = CurrentArea == Area.Harbor ? Confirmation.Depart : Confirmation.Return;
            return true;
        }

        public bool ResolveTransition(bool confirmed)
        {
            Confirmation action = Pending;
            if (action == Confirmation.None) return false;
            Pending = Confirmation.None;
            if (!confirmed) return false;
            if (action == Confirmation.Depart)
            {
                Supply--;
                CurrentArea = Area.Sea;
                position = new GridPosition(BeaconX, BeaconY + 2);
                MessageId = TextIds.Departed;
            }
            else
            {
                CurrentArea = Area.Harbor;
                position = new GridPosition(DockX, DockY + 1);
                MessageId = TextIds.Arrived;
            }
            return true;
        }
    }
}
