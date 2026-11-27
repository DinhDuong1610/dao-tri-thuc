namespace DaoTriThuc.Domain.Common
{
    public interface IRandom
    {
        uint NextUInt();

        int Next(int minInclusive, int maxExclusive);
    }
}
