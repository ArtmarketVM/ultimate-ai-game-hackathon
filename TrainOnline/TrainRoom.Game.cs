using UnityEngine;

namespace Train.Networking
{
    public sealed partial class TrainRoom
    {
        const int Capacity = 2;
        const int PanelHeight = 180;

        void DrawControls()
        {
            var host = TrainPlayer.Host;
            var local = TrainPlayer.Local;
            if (host == null || local == null) return;

            GUILayout.Label($"Passenger {local.Slot}   WASD / arrows   E: rescue");
            if (TrainPlayer.Players.Count < Capacity)
            {
                GUILayout.Label("Waiting for the other passenger");
                return;
            }

            var state = host.State;
            if (state.Result != Outcome.Playing)
                GUILayout.Label(state.Result == Outcome.Conductor ? "Conductor wins!" : "Passengers win!");
            else if (state.Left > 0)
                GUILayout.Label($"{Mathf.CeilToInt(state.Left)} s left");

            if (manager.IsHost && (state.Left <= 0 || state.Result != Outcome.Playing) &&
                GUILayout.Button("Start round"))
                host.StartRound();
        }

        void DrawGame()
        {
            var host = TrainPlayer.Host;
            var local = TrainPlayer.Local;
            if (host == null || local == null || TrainPlayer.Players.Count < Capacity) return;
            var state = host.State;
            if (state.Left <= 0 && state.Result == Outcome.Playing) return;

            var matrix = GUI.matrix;
            var tint = GUI.color;
            float scale = Mathf.Min(Screen.width / 960f, Screen.height / 600f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 960 * scale) / 2,
                (Screen.height - 600 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
            GUI.color = new Color(0.28f, 0.35f, 0.4f);
            GUI.DrawTexture(new Rect(70, 200, 820, 340), Texture2D.whiteTexture);
            GUI.color = new Color(0.14f, 0.18f, 0.23f);
            foreach (var seat in Round.Seats)
                GUI.DrawTexture(new Rect(seat.x + 70, seat.y + 200, seat.width, seat.height), Texture2D.whiteTexture);

            for (int slot = 3; slot >= 1; slot--)
            {
                Vector2 position = state.Position(slot);
                int mask = 1 << (slot - 1);
                bool caught = (state.Caught & mask) != 0;
                bool shield = (state.Shield & mask) != 0;
                GUI.color = caught ? Color.red : shield ? Color.green : slot == 3 ? Color.yellow : Color.cyan;
                var rect = new Rect(position.x + 54, position.y + 184, 32, 32);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = Color.white;
                string name = slot == 3 ? "Bot" : slot == local.Slot ? "You" : "Peer";
                GUI.Label(new Rect(rect.x, rect.y - 22, 110, 22),
                    name + (caught ? " caught" : shield ? " shield" : ""));
            }
            GUI.matrix = matrix;
            GUI.color = tint;
        }
    }
}
