using System;

namespace FleetDuel.Core
{
    /// <summary>
    /// Referee for a two-player battle: turn order, extra-shot rule and win detection.
    /// Players are 0 and 1; each owns one board and fires at the other's.
    /// </summary>
    public sealed class MatchRules
    {
        public const int NoPlayer = -1;

        private readonly Board[] _boards;

        public MatchRules(RulesSettings rules, Board player0Board, Board player1Board, int firstPlayer)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _boards = new[]
            {
                player0Board ?? throw new ArgumentNullException(nameof(player0Board)),
                player1Board ?? throw new ArgumentNullException(nameof(player1Board))
            };

            if (!IsPlayer(firstPlayer))
            {
                throw new ArgumentOutOfRangeException(nameof(firstPlayer), firstPlayer, "Player must be 0 or 1.");
            }

            CurrentPlayer = firstPlayer;
            Winner = NoPlayer;
        }

        public RulesSettings Rules { get; }
        public int CurrentPlayer { get; private set; }
        public bool IsFinished { get; private set; }
        public int Winner { get; private set; }

        public static int Opponent(int player) => 1 - player;

        public static bool IsPlayer(int player) => player == 0 || player == 1;

        /// <summary>The board owned by <paramref name="player"/> (the one the opponent fires at).</summary>
        public Board GetBoard(int player)
        {
            if (!IsPlayer(player))
            {
                throw new ArgumentOutOfRangeException(nameof(player), player, "Player must be 0 or 1.");
            }

            return _boards[player];
        }

        public ShotOutcome Fire(int shooter, Coord target)
        {
            if (!IsPlayer(shooter))
            {
                return Reject(FireError.InvalidPlayer, shooter);
            }

            if (IsFinished)
            {
                return Reject(FireError.MatchFinished, shooter);
            }

            if (shooter != CurrentPlayer)
            {
                return Reject(FireError.NotYourTurn, shooter);
            }

            Board targetBoard = _boards[Opponent(shooter)];
            ShotResult result = ShotResolver.Fire(targetBoard, target);

            switch (result.Kind)
            {
                case ShotResultKind.Miss:
                    CurrentPlayer = Opponent(shooter);
                    break;
                case ShotResultKind.Hit:
                case ShotResultKind.Sunk:
                    if (targetBoard.AllShipsSunk)
                    {
                        Finish(shooter);
                    }
                    else if (!Rules.ExtraShotOnHit)
                    {
                        CurrentPlayer = Opponent(shooter);
                    }

                    break;
            }

            return new ShotOutcome(FireError.None, shooter, result, CurrentPlayer, IsFinished, Winner);
        }

        /// <summary>Hands the turn to the other player (e.g. on a turn timeout). No effect after the match ends.</summary>
        public void PassTurn()
        {
            if (!IsFinished)
            {
                CurrentPlayer = Opponent(CurrentPlayer);
            }
        }

        /// <summary><paramref name="player"/> gives up; the opponent wins. No effect after the match ends.</summary>
        public void Forfeit(int player)
        {
            if (!IsPlayer(player))
            {
                throw new ArgumentOutOfRangeException(nameof(player), player, "Player must be 0 or 1.");
            }

            if (!IsFinished)
            {
                Finish(Opponent(player));
            }
        }

        private void Finish(int winner)
        {
            IsFinished = true;
            Winner = winner;
        }

        private ShotOutcome Reject(FireError error, int shooter) =>
            new ShotOutcome(error, shooter, null, CurrentPlayer, IsFinished, Winner);
    }
}
