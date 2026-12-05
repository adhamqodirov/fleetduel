using FleetDuel.Core;

namespace FleetDuel.Application
{
    /// <summary>A resolved shot, from the local player's point of view. Drives the shot animations.</summary>
    public sealed class ShotEvent
    {
        public ShotEvent(bool byMe, ShotResult result)
        {
            ByMe = byMe;
            Result = result;
        }

        /// <summary>True when the local player fired (at the enemy grid); false for incoming shots.</summary>
        public bool ByMe { get; }

        public ShotResult Result { get; }
    }
}
