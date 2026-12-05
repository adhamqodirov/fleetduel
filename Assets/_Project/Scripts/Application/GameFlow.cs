using System;

namespace FleetDuel.Application
{
    /// <summary>
    /// Small explicit state machine (ARCHITECTURE.md §6): Placement → WaitingForOpponent → MyTurn ⇄ OpponentTurn → Finished.
    /// Driven only by <see cref="MatchView"/> updates, so bot and online matches share the same screen logic.
    /// </summary>
    public sealed class GameFlow : IDisposable
    {
        private readonly IMatchSession _session;

        public GameFlow(IMatchSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            State = Derive(session.View);
            _session.StateChanged += OnStateChanged;
        }

        public event Action<GameFlowState, GameFlowState> Changed;

        public GameFlowState State { get; private set; }

        public static GameFlowState Derive(MatchView view)
        {
            switch (view.Phase)
            {
                case MatchPhase.Placement:
                    return GameFlowState.Placement;
                case MatchPhase.WaitingForOpponent:
                    return GameFlowState.WaitingForOpponent;
                case MatchPhase.Finished:
                    return GameFlowState.Finished;
                default:
                    return view.IsMyTurn ? GameFlowState.MyTurn : GameFlowState.OpponentTurn;
            }
        }

        public void Dispose() => _session.StateChanged -= OnStateChanged;

        private void OnStateChanged(MatchView view)
        {
            GameFlowState next = Derive(view);
            if (next == State)
            {
                return;
            }

            // Finished is terminal.
            if (State == GameFlowState.Finished)
            {
                return;
            }

            GameFlowState previous = State;
            State = next;
            Changed?.Invoke(previous, next);
        }
    }
}
