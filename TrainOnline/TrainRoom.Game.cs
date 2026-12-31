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
            {
                GUILayout.Label($"{Mathf.CeilToInt(state.Left)} s left");
                var held = state.HeldBy(local.Slot);
                if ((state.Caught & (1 << (local.Slot - 1))) != 0)
                    GUILayout.Label("Caught. Wait for rescue.");
                else
                    GUILayout.Label(held.Id != 0 ? $"Bag {held.Id}   G: drop   F: throw" : "Q: pick up nearby bag");
            }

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

            DrawBag(state.Bag1, local.Slot);
            DrawBag(state.Bag2, local.Slot);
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
                bool bagAbove = Above(state.Bag1, position) || Above(state.Bag2, position);
                GUI.Label(new Rect(rect.x, bagAbove ? rect.yMax : rect.y - 22, 110, 22),
                    name + (caught ? " caught" : shield ? " shield" : ""));
            }
            GUI.matrix = matrix;
            GUI.color = tint;
        }

        static bool Above(BagState bag, Vector2 position)
        {
            Vector2 offset = bag.Position - position;
            return offset.y < 0 && offset.y > -50 && Mathf.Abs(offset.x) < 32;
        }

        static void DrawBag(BagState bag, int localSlot)
        {
            Vector2 center = bag.Position + new Vector2(70, 200);
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(bag.Angle, center);
            GUI.color = bag.Carrier == localSlot ? Color.white : new Color(1f, 0.65f, 0.24f);
            GUI.DrawTexture(new Rect(center.x - 11, center.y - 8, 22, 16), Texture2D.whiteTexture);
            GUI.color = new Color(0.25f, 0.16f, 0.1f);
            GUI.DrawTexture(new Rect(center.x - 3, center.y - 10, 6, 3), Texture2D.whiteTexture);
            GUI.matrix = matrix;
            GUI.Label(new Rect(center.x - 4, center.y - 10, 16, 20), bag.Id.ToString());
        }
    }
}
