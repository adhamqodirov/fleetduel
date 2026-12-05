using System;
using FleetDuel.Core;
using Unity.Services.CloudCode.Core;

namespace FleetDuel.CloudCode
{
    /// <summary>B2 spike endpoint: a signed-in client calls this to check the whole pipeline end to end.</summary>
    public sealed class HealthEndpoints
    {
        [CloudCodeFunction("Ping")]
        public PingResponse Ping(IExecutionContext context)
        {
            RulesSettings rules = RulesSettings.Default;
            return new PingResponse
            {
                Message = "pong",
                PlayerId = context.PlayerId,
                GridSize = rules.GridSize,
                FleetSize = rules.Fleet.Count,
                ServerTimeUtc = DateTime.UtcNow.ToString("O")
            };
        }
    }
}
