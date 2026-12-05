namespace FleetDuel.CloudCode.Tests
{
    public class HealthEndpointsTests
    {
        [Fact]
        public void Ping_EchoesThePlayer_AndReportsTheSharedRules()
        {
            PingResponse response = new HealthEndpoints().Ping(new FakeExecutionContext("player-1"));

            Assert.Equal("pong", response.Message);
            Assert.Equal("player-1", response.PlayerId);
            Assert.Equal(10, response.GridSize);
            Assert.Equal(5, response.FleetSize);
        }
    }
}
