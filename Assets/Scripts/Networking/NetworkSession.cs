using System;
using System.Threading.Tasks;
using RocketRescue.Player;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace RocketRescue.Networking
{
    public sealed class NetworkSession : MonoBehaviour
    {
        NetworkManager manager;
        UnityTransport transport;
        GameObject offlinePlayer;
        ISession activeSession;
        bool servicesReady;
        bool operationInProgress;
        bool returningToLobby;

        public void ReturnToLobby()
        {
            if (returningToLobby) return;
            returningToLobby = true;
            StartCoroutine(ReturnToLobbyRoutine());
        }

        System.Collections.IEnumerator ReturnToLobbyRoutine()
        {
            // Let the restart RPC reach peers before closing the transport.
            yield return new WaitForSecondsRealtime(1f);
            Shutdown();
            yield return new WaitForSecondsRealtime(1f);
            if (manager != null && manager.IsListening) manager.Shutdown();
            while (manager != null && manager.IsListening) yield return null;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
            returningToLobby = false;
        }

        public string Address { get; set; } = "127.0.0.1";
        public string JoinCode { get; set; } = string.Empty;
        public string Status { get; private set; } = "Offline";
        public bool IsRunning => manager != null && manager.IsListening;
        public bool IsBusy => operationInProgress;

        public static NetworkSession GetOrCreate()
        {
            NetworkSession existing = FindFirstObjectByType<NetworkSession>();
            if (existing != null) return existing;

            GameObject root = new("Network Session");
            DontDestroyOnLoad(root);
            return root.AddComponent<NetworkSession>();
        }

        void Awake()
        {
            transport = gameObject.AddComponent<UnityTransport>();
#if UNITY_WEBGL && !UNITY_EDITOR
            transport.UseWebSockets = true;
#endif
            manager = gameObject.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig();
            manager.NetworkConfig.NetworkTransport = transport;
            manager.NetworkConfig.EnableSceneManagement = false;
            manager.NetworkConfig.ConnectionApproval = true;
            manager.ConnectionApprovalCallback += ApproveConnection;
            manager.NetworkConfig.PlayerPrefab = Resources.Load<GameObject>("NetworkPlayer");
            manager.OnClientConnectedCallback += OnClientConnected;
            manager.OnClientDisconnectCallback += OnClientDisconnected;
        }

        void Start()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            if (Array.Exists(arguments, value => value.Equals("-host", StringComparison.OrdinalIgnoreCase)))
                StartHost();
            else if (Array.Exists(arguments, value => value.Equals("-client", StringComparison.OrdinalIgnoreCase)))
                StartClient();
        }

        void ApproveConnection(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.Approved = !RocketRescue.World.PrototypeState.ExpeditionStarted && manager.ConnectedClientsIds.Count < 4;
            response.CreatePlayerObject = response.Approved;
            response.Pending = false;
            response.Reason = response.Approved ? string.Empty : "Expedition already started or crew is full.";
        }

        public void StartHost()
        {
            if (!CanConnect()) return;
            NetworkPlayerAvatar.ResetServerModuleState();
            transport.SetConnectionData("127.0.0.1", 7777, "0.0.0.0");
            bool started = manager.StartHost();
            Status = started ? "Hosting on port 7777" : "Failed to start host";
            if (started) SetOfflinePlayerActive(false);
        }

        public async void StartRelayHost()
        {
            if (!CanConnect()) return;
            operationInProgress = true;
            Status = "Creating Relay game...";

            try
            {
                await EnsureServicesReady();
                NetworkPlayerAvatar.ResetServerModuleState();
                SessionOptions options = new SessionOptions { MaxPlayers = 4 }.WithRelayNetwork();
                activeSession = await MultiplayerService.Instance.CreateSessionAsync(options);
                JoinCode = activeSession.Code;
                Status = $"Relay host · Code: {JoinCode}";
                SetOfflinePlayerActive(false);
                Debug.Log($"Relay session created. Join code: {JoinCode}");
            }
            catch (Exception exception)
            {
                Status = $"Relay host failed: {exception.Message}";
                Debug.LogException(exception);
                SetOfflinePlayerActive(true);
            }
            finally
            {
                operationInProgress = false;
            }
        }

        public async void StartRelayClient()
        {
            if (!CanConnect()) return;
            string code = JoinCode.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code))
            {
                Status = "Enter a Relay join code";
                return;
            }

            operationInProgress = true;
            Status = $"Joining Relay game {code}...";

            try
            {
                await EnsureServicesReady();
                activeSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(code);
                JoinCode = activeSession.Code;
                Status = "Connected through Relay";
                SetOfflinePlayerActive(false);
                Debug.Log($"Joined Relay session: {JoinCode}");
            }
            catch (Exception exception)
            {
                Status = $"Relay join failed: {exception.Message}";
                Debug.LogException(exception);
                SetOfflinePlayerActive(true);
            }
            finally
            {
                operationInProgress = false;
            }
        }

        async Task EnsureServicesReady()
        {
            if (!servicesReady)
            {
                await UnityServices.InitializeAsync();
                servicesReady = true;
            }

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        public void StartClient()
        {
            if (!CanConnect()) return;
            string target = string.IsNullOrWhiteSpace(Address) ? "127.0.0.1" : Address.Trim();
            transport.SetConnectionData(target, 7777);
            bool started = manager.StartClient();
            Status = started ? $"Connecting to {target}..." : "Failed to start client";
            if (started) SetOfflinePlayerActive(false);
        }

        bool CanConnect()
        {
            if (IsRunning || operationInProgress || returningToLobby) return false;
            if (!RocketRescue.World.PrototypeState.ExpeditionStarted) return true;
            Status = "Return to staging before joining a crew.";
            return false;
        }

        public async void Shutdown()
        {
            ISession session = activeSession;
            activeSession = null;
            if (session != null)
            {
                try
                {
                    await session.LeaveAsync();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
            else if (manager != null && manager.IsListening)
            {
                manager.Shutdown();
            }
            JoinCode = string.Empty;
            NetworkPlayerAvatar.ResetServerModuleState();
            Status = "Offline";
            SetOfflinePlayerActive(true);
        }

        void OnClientConnected(ulong clientId)
        {
            if (manager.IsHost)
                Status = $"Host · {manager.ConnectedClientsIds.Count} player(s)";
            else if (clientId == manager.LocalClientId)
                Status = "Connected as client";
            Debug.Log($"Network client connected: {clientId}. {Status}");
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (manager == null) return;
            if (manager.IsHost && manager.IsListening)
                Status = $"Host · {manager.ConnectedClientsIds.Count} player(s)";
            else if (clientId == manager.LocalClientId)
            {
                Status = "Disconnected";
                SetOfflinePlayerActive(true);
            }
            Debug.Log($"Network client disconnected: {clientId}. {Status}");
        }

        void SetOfflinePlayerActive(bool active)
        {
            if (offlinePlayer == null)
            {
                FirstPersonController player = FindFirstObjectByType<FirstPersonController>();
                if (player != null && player.GetComponent<NetworkObject>() == null) offlinePlayer = player.gameObject;
            }
            if (offlinePlayer != null) offlinePlayer.SetActive(active);
        }

        void OnDestroy()
        {
            if (manager == null) return;
            manager.ConnectionApprovalCallback -= ApproveConnection;
            manager.OnClientConnectedCallback -= OnClientConnected;
            manager.OnClientDisconnectCallback -= OnClientDisconnected;
        }
    }
}
