using Unity.Services.CloudCode.Core;

namespace FleetDuel.CloudCode.Tests
{
    /// <summary>Minimal execution context for calling endpoints directly in tests.</summary>
    internal sealed class FakeExecutionContext : IExecutionContext
    {
        public FakeExecutionContext(string playerId)
        {
            PlayerId = playerId;
        }

        public string ProjectId => "test-project";
        public string PlayerId { get; }
        public string EnvironmentId => "test-env";
        public string EnvironmentName => "test";
        public string AccessToken => "token";
        public string UserId => null;
        public string Issuer => null;
        public string ServiceToken => "service-token";
        public string AnalyticsUserId => null;
        public string UnityInstallationId => null;
        public string CorrelationId => "correlation";
        public string ScopeId => null;
        public int CallDepth => 0;
        public ISession Session => null;
    }
}
