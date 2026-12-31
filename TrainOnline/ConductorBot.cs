using UnityEngine;

namespace Train.Networking
{
    // Adapted from TrainLocal's TrainGame.Pursuit. Only the host calls this.
    public static class ConductorBot
    {
        public static Vector2 Pursuit(Round round)
        {
            Vector2 origin = round.Players[2].Position;
            Pawn target = null;
            foreach (var passenger in round.Players)
            {
                if (passenger.Role != Role.Passenger || passenger.Caught || passenger.Shield > 0) continue;
                if (target == null || (passenger.Position - origin).sqrMagnitude <
                    (target.Position - origin).sqrMagnitude)
                    target = passenger;
            }
            if (target == null) return Vector2.zero;

            Vector2 destination = target.Position;
            foreach (var seat in Round.Seats)
            {
                if (seat.center.x <= Mathf.Min(origin.x, destination.x) ||
                    seat.center.x >= Mathf.Max(origin.x, destination.x)) continue;
                // Travel along the central aisle before turning into another bay.
                if (origin.y < 110 || origin.y > 230) return new Vector2(0, 170 - origin.y);
                return new Vector2(destination.x - origin.x, 170 - origin.y);
            }
            return destination - origin;
        }
    }
}
