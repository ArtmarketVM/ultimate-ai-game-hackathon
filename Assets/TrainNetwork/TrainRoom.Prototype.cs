using UnityEngine;

namespace Train.Networking
{
    public sealed partial class TrainRoom
    {
        const int Capacity = 3;
        const int PanelHeight = 360;

        void DrawGame() { }

        void DrawControls()
        {
            GUILayout.Label("WASD / arrows");
            foreach (var player in TrainPlayer.Players)
            {
                string local = player.IsOwner ? "You" : "Peer";
                string state = player.IsCaught ? "Caught" : "Free";
                GUILayout.Label($"{local} #{player.Id} {player.Role} {state} {player.Position:F1}");
                if (manager.IsHost && GUILayout.Button(player.IsCaught ? "Rescue" : "Catch"))
                    player.TrySetCaught(!player.IsCaught);
            }
        }
    }
}
