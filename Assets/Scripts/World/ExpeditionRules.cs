using UnityEngine;
using Unity.Netcode;
using RocketRescue.Networking;

namespace RocketRescue.World
{
    public static class ExpeditionRules
    {
        public static bool QuickTest { get; set; } = System.Array.Exists(System.Environment.GetCommandLineArgs(),
            value => value.Equals("-quick-test", System.StringComparison.OrdinalIgnoreCase));
        public static float StageSeconds => QuickTest ? 35f : 300f;
        public static bool CooperativeRuins
        {
            get
            {
                int alive = 0;
                foreach (var player in Object.FindObjectsByType<NetworkPlayerAvatar>(FindObjectsSortMode.None))
                    if (player.IsSpawned && !player.IsDowned) alive++;
                return alive > 1;
            }
        }
        public static bool CanReadSignal(Transform player) => !CooperativeRuins ||
            (player != null && Vector3.Distance(player.position, new Vector3(-13f, 1f, 4.8f)) < 2.5f);
    }
}
