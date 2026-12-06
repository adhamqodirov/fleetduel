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

        /// <summary>True once the player (or first-run detection) picked a language.</summary>
        public bool LanguageChosen;

        public Language Language = Language.English;

        /// <summary>Display name shown to opponents; generated on first launch, editable in Settings.</summary>
        public string PlayerName = string.Empty;
    }
}
