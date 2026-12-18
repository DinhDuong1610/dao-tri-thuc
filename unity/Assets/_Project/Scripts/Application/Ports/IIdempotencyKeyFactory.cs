namespace DaoTriThuc.Application.Ports
{
    public interface IIdempotencyKeyFactory
    {
        string NewKey();
    }
}
