using System;
using System.Collections.Generic;

namespace FleetDuel.Core
{
    /// <summary>Outcome of one shot at one board.</summary>
    public sealed class ShotResult
    {
        private static readonly Coord[] NoCells = Array.Empty<Coord>();

        private ShotResult(ShotResultKind kind, Coord target, Ship sunkShip, IReadOnlyList<Coord> surroundingCells)
        {
            Kind = kind;
            Target = target;
            SunkShip = sunkShip;
            SurroundingCells = surroundingCells ?? NoCells;
        }

        public ShotResultKind Kind { get; }
        public Coord Target { get; }

        /// <summary>The ship that was sunk by this shot; null unless <see cref="Kind"/> is Sunk.</summary>
        public Ship SunkShip { get; }

        /// <summary>
        /// For Sunk under the no-touch rule: water cells around the sunk ship, so they can be auto-marked.
        /// They are not recorded as shots. Empty otherwise.
        /// </summary>
        public IReadOnlyList<Coord> SurroundingCells { get; }

        /// <summary>True for Hit and Sunk.</summary>
        public bool IsHit => Kind == ShotResultKind.Hit || Kind == ShotResultKind.Sunk;

        /// <summary>True when the shot changed the board (Miss, Hit, Sunk).</summary>
        public bool IsNewShot => Kind == ShotResultKind.Miss || IsHit;

        public static ShotResult Miss(Coord target) => new ShotResult(ShotResultKind.Miss, target, null, null);
        public static ShotResult Hit(Coord target) => new ShotResult(ShotResultKind.Hit, target, null, null);
        public static ShotResult AlreadyShot(Coord target) => new ShotResult(ShotResultKind.AlreadyShot, target, null, null);
        public static ShotResult Invalid(Coord target) => new ShotResult(ShotResultKind.Invalid, target, null, null);

        public static ShotResult Sunk(Coord target, Ship ship, IReadOnlyList<Coord> surroundingCells) =>
            new ShotResult(ShotResultKind.Sunk, target, ship ?? throw new ArgumentNullException(nameof(ship)), surroundingCells);

        public override string ToString() =>
            Kind == ShotResultKind.Sunk ? $"{Target}: Sunk {SunkShip.Type.Name}" : $"{Target}: {Kind}";
    }
}
