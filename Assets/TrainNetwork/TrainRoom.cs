using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Train.Networking
{
    public sealed partial class TrainRoom : MonoBehaviour
    {
        [SerializeField] GameObject playerPrefab;
        NetworkManager manager;
        ISession session;
        bool busy;
        string code = "";
        string status = "Create a room or enter a code";

        void Awake()
        {
            Application.runInBackground = true;
            var transport = gameObject.AddComponent<UnityTransport>();
#if UNITY_WEBGL && !UNITY_EDITOR
            transport.UseWebSockets = true;
#endif
            manager = gameObject.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                EnableSceneManagement = false,
                PlayerPrefab = playerPrefab,
                ConnectionApproval = true
            };
            manager.ConnectionApprovalCallback += Approve;
            manager.OnClientStopped += OnStopped;
        }

        void Approve(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            response.Approved = manager.ConnectedClientsIds.Count < Capacity;
            response.CreatePlayerObject = response.Approved;
            response.Reason = response.Approved ? "" : "Room full";
        }

        async Task Connect(bool create)
        {
            busy = true;
            status = "Connecting...";
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();

                var service = MultiplayerService.Instance;
                session = create
                    ? await service.CreateSessionAsync(new SessionOptions { MaxPlayers = Capacity }.WithRelayNetwork())
                    : await service.JoinSessionByCodeAsync(code.Trim().ToUpperInvariant());
                code = session.Code;
                status = manager.IsHost ? "Host" : "Client";
                if (!manager.IsListening) await Leave("Disconnected");
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                await Leave(error.Message);
            }
            finally
            {
                busy = false;
            }
        }

        void OnStopped(bool wasHost)
        {
            if (!busy && session != null) _ = Leave("Disconnected");
        }

        async Task Leave(string message)
        {
            busy = true;
            var previous = session;
            session = null;
            status = "Leaving...";
            try
            {
                if (previous != null) await previous.LeaveAsync();
            }
            catch (Exception error)
            {
                Debug.LogWarning(error.Message);
                message += " / " + error.Message;
            }
            finally
            {
                if (manager && manager.IsListening) manager.Shutdown();
                while (manager && (manager.IsListening || manager.ShutdownInProgress)) await Task.Yield();
                code = "";
                status = message;
                busy = false;
            }
        }

        void OnDestroy()
        {
            if (!manager) return;
            manager.ConnectionApprovalCallback -= Approve;
            manager.OnClientStopped -= OnStopped;
            if (session != null) _ = Leave("Closed");
        }

        void OnGUI()
        {
            if (!busy && session != null) DrawGame();
            GUILayout.BeginArea(new Rect(10, 10, 320, PanelHeight), GUI.skin.box);
            GUILayout.Label(status);
            if (!busy && session == null)
            {
                if (GUILayout.Button("Create room")) _ = Connect(true);
                code = GUILayout.TextField(code, 12);
                if (GUILayout.Button("Join") && !string.IsNullOrWhiteSpace(code)) _ = Connect(false);
            }
            else if (!busy)
            {
                GUILayout.Label($"Code {code}   Players {TrainPlayer.Players.Count}/{Capacity}");
                DrawControls();
                if (GUILayout.Button("Leave")) _ = Leave("Left room");
            }
            GUILayout.EndArea();
        }
    }
}
