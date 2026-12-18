namespace DaoTriThuc.Application.Ports
{
    public interface ISessionStore
    {
        void Save(SessionTokens session);
        SessionTokens? Load();
        void Clear();
    }
}
