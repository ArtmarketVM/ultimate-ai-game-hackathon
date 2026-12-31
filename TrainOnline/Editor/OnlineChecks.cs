using System;
using UnityEngine;

namespace Train.Networking
{
    public static class OnlineChecks
    {
        public static void Build()
        {
            Run();
            TrainBuild.WebGL();
        }

        [UnityEditor.MenuItem("Train/Check online rules")]
        public static void Run()
        {
            RoundChecks.Run();
            CheckLuggage();
            var round = new Round(new Rules());
            var moves = new Vector2[3];
            var help = new bool[3];
            int captures = 0;
            round.Changed += (change, actor, target) =>
            {
                if (change == Change.Caught && actor == 3 && target <= 2) captures++;
            };
            for (int tick = 0; tick < 500 && round.Result == Outcome.Playing; tick++)
            {
                moves[2] = ConductorBot.Pursuit(round);
                round.Step(0.02f, moves, help);
            }
            if (round.Result != Outcome.Conductor || captures != 2)
                throw new Exception("Bot must catch both idle passengers exactly once.");
            if (ConductorBot.Pursuit(round) != Vector2.zero)
                throw new Exception("Bot must stop when no target is free.");
            Debug.Log("PASS conductor bot catches both idle passengers and stops");
        }

        static void CheckLuggage()
        {
            var round = new Round(new Rules { reach = 0 });
            var luggage = new Luggage(round);
            var moves = new Vector2[3];
            var help = new bool[3];
            void Tick(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    round.Step(0.02f, moves, help);
                    luggage.Step(0.02f, moves);
                }
            }

            if (luggage.TryAct(2, 1, ItemAction.PickUp) ||
                luggage.TryAct(3, 1, ItemAction.PickUp) ||
                luggage.TryAct(1, 0, ItemAction.PickUp))
                throw new Exception("Invalid or distant pickup accepted.");
            moves[1] = Vector2.left;
            Tick(116);
            moves[1] = Vector2.zero;
            if (!luggage.TryAct(1, 1, ItemAction.PickUp) ||
                luggage.TryAct(2, 1, ItemAction.PickUp) ||
                luggage.TryAct(2, 1, ItemAction.Drop) ||
                luggage.TryAct(2, 1, ItemAction.Throw))
                throw new Exception("Bag ownership conflict.");
            Debug.Log("PASS bag distance, slot and exclusive ownership");

            moves[0] = Vector2.right;
            Tick(5);
            if (luggage.Get(1).Position.x <= 246 || !luggage.TryAct(1, 1, ItemAction.Drop) ||
                !luggage.TryAct(2, 1, ItemAction.PickUp))
                throw new Exception("Carry, drop or handoff failed.");
            var start = luggage.Get(1).Position;
            if (!luggage.TryAct(2, 1, ItemAction.Throw)) throw new Exception("Throw rejected.");
            Tick(25);
            var landed = luggage.Get(1);
            Tick(10);
            if (landed.Carrier != 0 || landed.Position.x >= start.x ||
                landed.Position != luggage.Get(1).Position || luggage.Get(2).Position != new Vector2(600, 214))
                throw new Exception("Throw, braking or independent bag IDs failed.");
            Debug.Log("PASS bag carry, handoff, throw and independent IDs");

            round = new Round(new Rules());
            luggage = new Luggage(round);
            moves[0] = Vector2.zero;
            moves[2] = Vector2.left;
            luggage.TryAct(1, 1, ItemAction.PickUp);
            Tick(100);
            if (!round.Players[0].Caught || luggage.Get(1).Carrier != 0 ||
                luggage.TryAct(1, 1, ItemAction.PickUp))
                throw new Exception("Caught passenger retained a bag.");
            Debug.Log("PASS caught passenger drops luggage");
        }
    }
}
