namespace DaoTriThuc.Application.Ports
{
    public record LoginRequest(string Username, string Pin, string ClientVersion);
    public record SessionTokens(string AccessToken, string RefreshToken, string ExpiresAt);
    public record StudentProfile(string Id, string DisplayName, string ClassId, string RegionId, string IslandId);
    public record LoginResponse(SessionTokens Session, StudentProfile Student, string MinClientVersion, string ServerTime);

    public record GetAppConfigRequest();
    public record GetAppConfigResponse(string MinClientVersion, string ConfigVersion, string ServerTime,
        int PollIntervalSeconds);
}
