using System;

namespace FleetDuel.Application
{
    /// <summary>Totals for one game mode. Public fields so Unity's JsonUtility can serialise it.</summary>
    [Serializable]
    public sealed class ModeStatistics
    {
        public int Wins;
        public int Losses;
        public int ShotsFired;
        public int Hits;

        public int Games => Wins + Losses;
        public float WinRate => Games == 0 ? 0f : (float)Wins / Games;
        public float Accuracy => ShotsFired == 0 ? 0f : (float)Hits / ShotsFired;

        public void Record(MatchView view)
        {
            if (view == null || view.Result == MatchResult.None)
            {
                return;
            }

            if (view.Result == MatchResult.Won)
            {
                Wins++;
            }
            else
            {
                Losses++;
            }

            ShotsFired += view.ShotsFired;
            Hits += view.Hits;
        }
    }
}
