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
    }
}
