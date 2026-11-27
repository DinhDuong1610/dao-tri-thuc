namespace DaoTriThuc.Domain.Common
{
    public interface IClock
    {
        long UtcNowUnixMs { get; }
    }
}
