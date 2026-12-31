using UnityEngine;

namespace Train.Networking
{
    public enum ItemAction : byte { PickUp, Drop, Throw }

    public struct BagState
    {
        public byte Id, Carrier;
        public Vector2 Position;
        public float Angle;
    }

    // Train version of RocketRescue's server carrier checks and carry/drop poses.
    public sealed class Luggage
    {
        public const float Reach = 60f;
        const float HandDistance = 26f;
        const float ThrowSpeed = 360f;
        const float Braking = 900f;
        readonly Round round;
        readonly Vector2[] facing = { Vector2.right, Vector2.left };
        readonly Vector2[] velocity = new Vector2[2];
        readonly BagState[] bags =
        {
            new BagState { Id = 1, Position = new Vector2(220, 214) },
            new BagState { Id = 2, Position = new Vector2(600, 214) }
        };

        public Luggage(Round round)
        {
            this.round = round;
            round.Changed += OnRoundChanged;
        }

        public BagState Get(int id) => bags[id - 1];

        public bool TryAct(int slot, int id, ItemAction action)
        {
            if (slot < 1 || slot > 2 || id < 1 || id > bags.Length ||
                round.Result != Outcome.Playing) return false;
            var passenger = round.Players[slot - 1];
            if (passenger.Caught) return false;

            ref var bag = ref bags[id - 1];
            if (action == ItemAction.PickUp)
            {
                if (bag.Carrier != 0 || bags[0].Carrier == slot || bags[1].Carrier == slot ||
                    !CanReach(passenger.Position, bag.Position)) return false;
                bag.Carrier = (byte)slot;
                velocity[id - 1] = Vector2.zero;
                Follow(ref bag);
                return true;
            }

            if (bag.Carrier != slot || (action != ItemAction.Drop && action != ItemAction.Throw))
                return false;
            bag.Carrier = 0;
            velocity[id - 1] = action == ItemAction.Throw ? facing[slot - 1] * ThrowSpeed : Vector2.zero;
            return true;
        }

        public void Step(float dt, Vector2[] directions)
        {
            for (int i = 0; i < facing.Length; i++)
                if (directions[i] != Vector2.zero && !round.Players[i].Caught)
                    facing[i] = directions[i].normalized;

            for (int i = 0; i < bags.Length; i++)
            {
                ref var bag = ref bags[i];
                if (bag.Carrier != 0) Follow(ref bag);
                else if (velocity[i] != Vector2.zero)
                {
                    var target = bag.Position + velocity[i] * dt;
                    bag.Position = Travel(bag.Position, target);
                    velocity[i] = bag.Position == target
                        ? Vector2.MoveTowards(velocity[i], Vector2.zero, Braking * dt)
                        : Vector2.zero;
                }
            }
        }

        void OnRoundChanged(Change change, int actor, int target)
        {
            if (change != Change.Caught && change != Change.Finished) return;
            for (int i = 0; i < bags.Length; i++)
            {
                if (change == Change.Caught && bags[i].Carrier != target) continue;
                bags[i].Carrier = 0;
                velocity[i] = Vector2.zero;
            }
        }

        void Follow(ref BagState bag)
        {
            int index = bag.Carrier - 1;
            Vector2 origin = round.Players[index].Position;
            Vector2 forward = facing[index];
            bag.Position = Travel(origin, origin + forward * HandDistance);
            bag.Angle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
        }

        public static bool CanReach(Vector2 origin, Vector2 target)
        {
            return (target - origin).sqrMagnitude <= Reach * Reach && Travel(origin, target) == target;
        }

        // The bag fits inside a passenger's footprint. Check the path in short steps
        // so that a throw or a change in facing cannot move it through a seat.
        static Vector2 Travel(Vector2 origin, Vector2 target)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(origin, target) / 4f);
            var last = origin;
            for (int i = 1; i <= steps; i++)
            {
                var point = Vector2.Lerp(origin, target, (float)i / steps);
                if (!Clear(point)) break;
                last = point;
            }
            return last;
        }

        static bool Clear(Vector2 point)
        {
            const float radius = Round.Radius;
            if (point.x < radius || point.x > 820 - radius || point.y < radius || point.y > 340 - radius)
                return false;
            foreach (var seat in Round.Seats)
                if (point.x > seat.xMin - radius && point.x < seat.xMax + radius &&
                    point.y > seat.yMin - radius && point.y < seat.yMax + radius)
                    return false;
            return true;
        }
    }
}
