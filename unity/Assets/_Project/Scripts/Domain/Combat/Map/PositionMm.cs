namespace DaoTriThuc.Domain.Combat.Map
{
    public readonly struct PositionMm
    {
        public PositionMm(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }
    }
}
