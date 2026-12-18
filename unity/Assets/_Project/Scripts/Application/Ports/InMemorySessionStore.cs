using System;

namespace DaoTriThuc.Application.Ports
{
    public sealed class InMemorySessionStore : ISessionStore
    {
        private volatile SessionTokens? _session;

        public void Save(SessionTokens session) => _session = session ?? throw new ArgumentNullException(nameof(session));

        public SessionTokens? Load() => _session;

        public void Clear() => _session = null;
    }
}
