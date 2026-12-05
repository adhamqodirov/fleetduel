using System;
using FleetDuel.Core.Bot;

namespace FleetDuel.Application
{
    /// <summary>Player preferences (stored locally).</summary>
    [Serializable]
    public sealed class GameSettings
    {
        public bool SoundEnabled = true;
        public bool VibrationEnabled = true;
        public BotDifficulty BotDifficulty = BotDifficulty.Normal;
    }
}
