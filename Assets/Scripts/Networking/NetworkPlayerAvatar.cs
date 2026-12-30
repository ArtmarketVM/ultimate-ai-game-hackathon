using RocketRescue.Interaction;
using RocketRescue.Player;
using RocketRescue.UI;
using RocketRescue.World;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using RocketRescue.Audio;

namespace RocketRescue.Networking
{
    public sealed class NetworkPlayerAvatar : NetworkBehaviour, IHoldInteractable
    {
        static readonly Dictionary<RocketModuleType, HashSet<ulong>> ServerCarriers = new();
        static readonly HashSet<RocketModuleType> ServerInstalled = new();
        static bool serverLaunched;
        float moduleSyncTimer;

        public static NetworkPlayerAvatar LocalInstance { get; private set; }

        public static void ResetServerModuleState()
        {
            ServerCarriers.Clear();
            ServerInstalled.Clear();
            serverLaunched = false;
        }
        readonly NetworkVariable<Vector3> syncedPosition = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        readonly NetworkVariable<Quaternion> syncedRotation = new(
            Quaternion.identity,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        readonly NetworkVariable<Quaternion> syncedViewRotation = new(
            Quaternion.identity,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        readonly NetworkVariable<int> health = new(3);
        readonly NetworkVariable<bool> ready = new(false);
        public bool IsReady => ready.Value;

        public void ToggleReady()
        {
            if (IsOwner && IsSpawned) SetReadyServerRpc(!ready.Value);
        }

        [ServerRpc]
        void SetReadyServerRpc(bool value)
        {
            if (!PrototypeState.ExpeditionStarted) ready.Value = value;
        }

        public void StartReadyExpedition()
        {
            if (!IsServer || !IsOwner || PrototypeState.ExpeditionStarted) return;
            int count = 0;
            foreach (var avatar in FindObjectsByType<NetworkPlayerAvatar>(FindObjectsSortMode.None))
            {
                if (!avatar.IsSpawned) continue;
                if (!avatar.IsReady) return;
                count++;
            }
            if (count != NetworkManager.ConnectedClientsIds.Count || count == 0) return;
            StartExpeditionClientRpc(ExpeditionRules.QuickTest);
        }

        [ClientRpc]
        void StartExpeditionClientRpc(bool quickTest)
        {
            ExpeditionRules.QuickTest = quickTest;
            PrototypeState.StartExpedition();
        }
        readonly NetworkVariable<int> lives = new(3);
        readonly NetworkVariable<int> inventoryType0 = new((int)InventoryItemType.Repulsor);
        readonly NetworkVariable<int> inventoryCount0 = new(1);
        readonly NetworkVariable<int> inventoryType1 = new((int)InventoryItemType.None);
        readonly NetworkVariable<int> inventoryCount1 = new(0);

        FirstPersonController controller;
        PlayerInteractor interactor;
        Camera playerCamera;
        AudioListener audioListener;
        Renderer[] avatarRenderers;
        PlayerInventory inventory;
        public Transform CarryAnchor => playerCamera == null ? transform : playerCamera.transform;
        public int Health => health.Value;
        public int Lives => lives.Value;
        public bool IsDowned => health.Value <= 0;
        public bool IsEliminated => lives.Value <= 0;
        public string Prompt => IsDowned && lives.Value > 0 ? "[Hold E] Revive teammate" : string.Empty;
        public float HoldDuration => 2.5f;

        void Awake()
        {
            controller = GetComponent<FirstPersonController>();
            if (GetComponent<PlayerFootstepAudio>() == null) gameObject.AddComponent<PlayerFootstepAudio>();
            interactor = GetComponent<PlayerInteractor>();
            playerCamera = GetComponentInChildren<Camera>();
            audioListener = GetComponentInChildren<AudioListener>();
            Transform placeholder = transform.Find("Astronaut Suit");
            if (placeholder != null) placeholder.gameObject.SetActive(false);
            AstronautVisual.Attach(transform);
            avatarRenderers = GetComponentsInChildren<Renderer>();
            inventory = GetComponent<PlayerInventory>();
            if (inventory == null) inventory = gameObject.AddComponent<PlayerInventory>();
            controller.Landed += OnLanded;
        }

        public override void OnNetworkSpawn()
        {
            bool local = IsOwner;
            controller.enabled = local;
            interactor.enabled = local;
            playerCamera.enabled = local;
            audioListener.enabled = local;
            foreach (Renderer avatarRenderer in avatarRenderers)
                avatarRenderer.enabled = !local;
            health.OnValueChanged += OnHealthChanged;
            lives.OnValueChanged += OnLivesChanged;
            inventoryType0.OnValueChanged += OnInventoryChanged;
            inventoryCount0.OnValueChanged += OnInventoryChanged;
            inventoryType1.OnValueChanged += OnInventoryChanged;
            inventoryCount1.OnValueChanged += OnInventoryChanged;
            ApplyHealthState();
            ApplyInventoryState();

            if (local)
            {
                LocalInstance = this;
                transform.position = new Vector3((int)OwnerClientId * 1.5f, 1.1f, -12f);
                syncedPosition.Value = transform.position;
                syncedRotation.Value = transform.rotation;
                syncedViewRotation.Value = playerCamera.transform.localRotation;
                PrototypeHud hud = FindFirstObjectByType<PrototypeHud>();
                if (hud != null) hud.SetPlayer(interactor);
            }
        }

        public override void OnNetworkDespawn()
        {
            foreach (var entry in ServerCarriers)
                entry.Value.Remove(OwnerClientId);
            foreach (Carryable module in FindObjectsByType<Carryable>(FindObjectsSortMode.None))
                module.ReleaseDisconnectedCarrier(CarryAnchor);
            health.OnValueChanged -= OnHealthChanged;
            lives.OnValueChanged -= OnLivesChanged;
            inventoryType0.OnValueChanged -= OnInventoryChanged;
            inventoryCount0.OnValueChanged -= OnInventoryChanged;
            inventoryType1.OnValueChanged -= OnInventoryChanged;
            inventoryCount1.OnValueChanged -= OnInventoryChanged;
            if (LocalInstance == this) LocalInstance = null;
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer && IsOwner && (moduleSyncTimer -= Time.deltaTime) <= 0f)
            {
                moduleSyncTimer = 0.05f;
                foreach (Carryable module in FindObjectsByType<Carryable>(FindObjectsSortMode.None))
                    if (!module.IsInstalled)
                        SyncModulePoseClientRpc((int)module.ModuleType, module.transform.position,
                            module.transform.rotation);
            }
            if (IsOwner)
            {
                if (IsEliminated && !PrototypeState.IsFinished)
                    UpdateSpectatorCamera();
                syncedPosition.Value = transform.position;
                syncedRotation.Value = transform.rotation;
                syncedViewRotation.Value = playerCamera.transform.localRotation;
                return;
            }

            transform.position = Vector3.Lerp(transform.position, syncedPosition.Value, 14f * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, syncedRotation.Value, 14f * Time.deltaTime);
            playerCamera.transform.localRotation = Quaternion.Slerp(
                playerCamera.transform.localRotation,
                syncedViewRotation.Value,
                18f * Time.deltaTime);
        }

        public void RequestModulePickup(RocketModuleType type)
        {
            if (IsSpawned && IsOwner) RequestPickupServerRpc((int)type);
        }

        public void RequestReturnToLobby()
        {
            if (IsOwner && IsSpawned) ReturnToLobbyServerRpc();
        }

        [ServerRpc]
        void ReturnToLobbyServerRpc()
        {
            if (PrototypeState.IsFinished) ReturnToLobbyClientRpc();
        }

        [ClientRpc]
        void ReturnToLobbyClientRpc() => NetworkSession.GetOrCreate().ReturnToLobby();

        public void RequestModuleDrop(RocketModuleType type, Vector3 position, Quaternion rotation, Vector3 impulse)
        {
            if (IsSpawned && IsOwner) RequestDropServerRpc((int)type, position, rotation, impulse);
        }

        public void RequestModuleInstall(RocketModuleType type)
        {
            if (IsSpawned && IsOwner) RequestInstallServerRpc((int)type);
        }

        public void RequestRocketLaunch()
        {
            if (IsSpawned && IsOwner) RequestLaunchServerRpc();
        }

        public void RequestBeginLaunchSequence()
        {
            if (IsSpawned && IsOwner) RequestBeginLaunchSequenceServerRpc();
        }

        public void RequestBeginNavigationPuzzle()
        {
            if (IsSpawned && IsOwner) RequestBeginNavigationPuzzleServerRpc();
        }

        public void RequestNavigationRune(int rune)
        {
            if (IsSpawned && IsOwner) RequestNavigationRuneServerRpc(Mathf.Clamp(rune, 0, 2));
        }

        public void RequestLaunchAction(RocketModuleType action)
        {
            if (IsSpawned && IsOwner) RequestLaunchActionServerRpc((int)action);
        }

        public void RequestExtinguisherBlast()
        {
            if (IsSpawned && IsOwner) RequestExtinguisherBlastServerRpc();
        }

        public void RequestPickupInventoryItem(int pickupId, InventoryItemType type)
        {
            if (IsSpawned && IsOwner) RequestPickupInventoryItemServerRpc(pickupId, (int)type);
        }

        public void RequestUseInventoryItem(int slot, int targetModuleType = -1)
        {
            if (IsSpawned && IsOwner) RequestUseInventoryItemServerRpc(Mathf.Clamp(slot, 0, 1), targetModuleType);
        }

        public void RequestMonsterFrighten()
        {
            if (IsSpawned && IsOwner) RequestMonsterFrightenServerRpc();
        }

        public void BroadcastMonsterState(Vector3 position, Quaternion rotation, ThiefState state, bool carryingFuel)
        {
            if (IsServer) ApplyMonsterStateClientRpc(position, rotation, (int)state, carryingFuel);
        }

        public void BroadcastDisasterState(DisasterStage stage, int rocketIntegrity)
        {
            if (IsServer) ApplyDisasterStateClientRpc((int)stage, rocketIntegrity);
        }

        public void BroadcastMeteorWarning(Vector3 position, bool targetsRocket)
        {
            if (IsServer) ApplyMeteorWarningClientRpc(position, targetsRocket);
        }

        public void BroadcastModuleIntegrity(RocketModuleType type, int integrity)
        {
            if (IsServer) ApplyModuleIntegrityClientRpc((int)type, integrity);
        }

        public void ServerApplyDamage(int amount)
        {
            if (!IsServer || IsDowned || lives.Value <= 0) return;
            health.Value = Mathf.Max(0, health.Value - Mathf.Clamp(amount, 1, 2));
            if (health.Value == 0)
            {
                lives.Value = Mathf.Max(0, lives.Value - 1);
                if (lives.Value == 0) CheckForTeamDefeat();
            }
        }

        public void ServerStealModule(Carryable module, NetworkPlayerAvatar carrier)
        {
            if (!IsServer || module == null || carrier == null) return;
            RocketModuleType type = module.ModuleType;
            if (!ServerCarriers.TryGetValue(type, out HashSet<ulong> carriers) || !carriers.Remove(carrier.OwnerClientId)) return;
            if (carriers.Count == 0) ServerCarriers.Remove(type);
            ApplyDropClientRpc((int)type, carrier.OwnerClientId, module.transform.position, module.transform.rotation, Vector3.zero);
        }

        void OnLanded(float fallSpeed)
        {
            if (!IsOwner || IsDowned) return;
            int damage = fallSpeed >= 19f ? 2 : 1;
            RequestDamageServerRpc(damage);
        }

        void OnHealthChanged(int previous, int current) => ApplyHealthState();
        void OnLivesChanged(int previous, int current) => ApplyHealthState();
        void OnInventoryChanged(int previous, int current) => ApplyInventoryState();

        void ApplyInventoryState()
        {
            inventory?.ApplyNetworkState(inventoryType0.Value, inventoryCount0.Value,
                inventoryType1.Value, inventoryCount1.Value);
        }

        void ApplyHealthState()
        {
            if (!IsSpawned) return;
            if (IsOwner)
            {
                controller.enabled = !IsDowned;
                interactor.enabled = !IsDowned;
                if (IsDowned && interactor.HeldItem != null) interactor.DropHeld(false);
            }

            foreach (Renderer avatarRenderer in avatarRenderers)
            {
                if (avatarRenderer.material.HasProperty("_Color"))
                    avatarRenderer.material.color = IsDowned ? new Color(0.35f, 0.12f, 0.12f) : Color.white;
            }
        }

        void UpdateSpectatorCamera()
        {
            NetworkPlayerAvatar target = null;
            foreach (NetworkPlayerAvatar avatar in FindObjectsByType<NetworkPlayerAvatar>(FindObjectsSortMode.None))
            {
                if (avatar != this && !avatar.IsDowned && !avatar.IsEliminated)
                {
                    target = avatar;
                    break;
                }
            }
            if (target == null) return;
            Vector3 cameraPosition = target.transform.position - target.transform.forward * 4f + Vector3.up * 2.4f;
            playerCamera.transform.position = Vector3.Lerp(playerCamera.transform.position, cameraPosition, 6f * Time.deltaTime);
            playerCamera.transform.rotation = Quaternion.Slerp(playerCamera.transform.rotation,
                Quaternion.LookRotation(target.transform.position + Vector3.up - playerCamera.transform.position), 8f * Time.deltaTime);
        }

        void CheckForTeamDefeat()
        {
            if (!IsServer || PrototypeState.IsFinished) return;
            NetworkPlayerAvatar[] avatars = FindObjectsByType<NetworkPlayerAvatar>(FindObjectsSortMode.None);
            if (avatars.Length == 0) return;
            foreach (NetworkPlayerAvatar avatar in avatars)
                if (!avatar.IsEliminated) return;
            ApplyTeamDefeatClientRpc();
        }

        public bool CanInteract(PlayerInteractor player)
        {
            return IsDowned && lives.Value > 0 && player != null && player.GetComponent<NetworkPlayerAvatar>() != this;
        }

        public void Interact(PlayerInteractor player) { }

        public void CompleteHold(PlayerInteractor player)
        {
            NetworkPlayerAvatar reviver = player == null ? null : player.GetComponent<NetworkPlayerAvatar>();
            reviver?.RequestReviveServerRpc(OwnerClientId);
        }

        public void SetHighlighted(bool highlighted) { }

        [ServerRpc]
        void RequestDamageServerRpc(int amount)
        {
            ServerApplyDamage(amount);
        }

        [ServerRpc]
        void RequestPickupInventoryItemServerRpc(int pickupId, int typeValue)
        {
            WorldItemPickup pickup = FindPickup(pickupId);
            InventoryItemType type = (InventoryItemType)typeValue;
            if (pickup == null || !pickup.gameObject.activeSelf || pickup.ItemType != type) return;
            if (Vector3.Distance(transform.position, pickup.transform.position) > 4f) return;
            if (!ServerTryAddInventoryItem(type)) return;
            pickup.Collect();
            CollectInventoryItemClientRpc(pickupId);
        }

        [ServerRpc]
        void RequestUseInventoryItemServerRpc(int slot, int targetModuleType)
        {
            NetworkVariable<int> typeVariable = slot == 0 ? inventoryType0 : inventoryType1;
            NetworkVariable<int> countVariable = slot == 0 ? inventoryCount0 : inventoryCount1;
            InventoryItemType type = (InventoryItemType)typeVariable.Value;
            if (countVariable.Value <= 0) return;

            if (type == InventoryItemType.Medkit)
            {
                if (IsDowned || health.Value >= 3) return;
                health.Value = Mathf.Min(3, health.Value + 2);
                countVariable.Value--;
                if (countVariable.Value == 0) typeVariable.Value = (int)InventoryItemType.None;
            }
            else if (type == InventoryItemType.Repulsor)
            {
                ThiefMonster monster = FindFirstObjectByType<ThiefMonster>();
                if (monster != null && Vector3.Distance(transform.position, monster.transform.position) <= 10f)
                    monster.Frighten(transform.position);
            }
            else if (type == InventoryItemType.RepairKit && targetModuleType >= 0)
            {
                Carryable module = FindModule((RocketModuleType)targetModuleType);
                if (module == null || module.Integrity >= module.MaximumIntegrity ||
                    Vector3.Distance(transform.position, module.transform.position) > 6f) return;
                if (!module.Repair()) return;
                countVariable.Value--;
                if (countVariable.Value == 0) typeVariable.Value = (int)InventoryItemType.None;
                ApplyModuleIntegrityClientRpc(targetModuleType, module.Integrity);
            }
        }

        bool ServerTryAddInventoryItem(InventoryItemType type)
        {
            if ((InventoryItemType)inventoryType0.Value == type)
            {
                inventoryCount0.Value++;
                return true;
            }
            if ((InventoryItemType)inventoryType1.Value == type)
            {
                inventoryCount1.Value++;
                return true;
            }
            if ((InventoryItemType)inventoryType0.Value == InventoryItemType.None)
            {
                inventoryType0.Value = (int)type;
                inventoryCount0.Value = 1;
                return true;
            }
            if ((InventoryItemType)inventoryType1.Value == InventoryItemType.None)
            {
                inventoryType1.Value = (int)type;
                inventoryCount1.Value = 1;
                return true;
            }
            return false;
        }

        [ServerRpc]
        void RequestReviveServerRpc(ulong targetClientId)
        {
            NetworkPlayerAvatar target = FindAvatar(targetClientId);
            if (target == null || !target.IsDowned || target.lives.Value <= 0) return;
            if (Vector3.Distance(transform.position, target.transform.position) > 4f) return;
            target.health.Value = 2;
        }

        [ServerRpc]
        void RequestPickupServerRpc(int typeValue)
        {
            if (!PrototypeState.ExpeditionStarted) return;
            RocketModuleType type = (RocketModuleType)typeValue;
            Carryable module = FindModule(type);
            if (module == null || IsDowned || PrototypeState.IsFinished ||
                Vector3.Distance(CarryAnchor.position, module.GetComponent<Collider>().ClosestPoint(CarryAnchor.position)) > 4f) return;
            if (type == RocketModuleType.Navigator && !PrototypeState.NavigatorUnlocked) return;
            foreach (var existing in ServerCarriers)
                if (existing.Key != type && existing.Value.Contains(OwnerClientId)) return;
            if (ServerInstalled.Contains(type)) return;
            if (!ServerCarriers.TryGetValue(type, out HashSet<ulong> carriers))
            {
                carriers = new HashSet<ulong>();
                ServerCarriers[type] = carriers;
            }
            int capacity = type == RocketModuleType.Engine ? 2 : 1;
            if (carriers.Contains(OwnerClientId) || carriers.Count >= capacity) return;
            carriers.Add(OwnerClientId);
            ApplyPickupClientRpc(typeValue, OwnerClientId);
        }

        [ServerRpc]
        void RequestDropServerRpc(int typeValue, Vector3 position, Quaternion rotation, Vector3 impulse)
        {
            RocketModuleType type = (RocketModuleType)typeValue;
            Carryable module = FindModule(type);
            if (module == null) return;
            position = module.transform.position;
            rotation = module.transform.rotation;
            impulse = impulse.sqrMagnitude > 0.01f ? CarryAnchor.forward * 5f : Vector3.zero;
            if (!ServerCarriers.TryGetValue(type, out HashSet<ulong> carriers) || !carriers.Remove(OwnerClientId)) return;
            if (carriers.Count == 0) ServerCarriers.Remove(type);
            ApplyDropClientRpc(typeValue, OwnerClientId, position, rotation, impulse);
        }

        [ServerRpc]
        void RequestInstallServerRpc(int typeValue)
        {
            RocketModuleType type = (RocketModuleType)typeValue;
            if (ServerInstalled.Contains(type)) return;
            Carryable module = FindModule(type);
            InstallSocket socket = FindSocket(type);
            if (IsDowned || PrototypeState.IsFinished || module == null || socket == null || module.IsBroken) return;
            if (Vector3.Distance(CarryAnchor.position, socket.transform.position) > 4.5f) return;
            if (!ServerCarriers.TryGetValue(type, out HashSet<ulong> carriers) || !carriers.Contains(OwnerClientId)) return;
            ServerCarriers.Remove(type);
            ServerInstalled.Add(type);
            ApplyInstallClientRpc(typeValue);
        }

        [ServerRpc]
        void RequestLaunchServerRpc()
        {
            if (serverLaunched || ServerInstalled.Count < PrototypeState.RequiredCount) return;
            serverLaunched = true;
            ApplyLaunchClientRpc();
        }

        [ServerRpc]
        void RequestBeginLaunchSequenceServerRpc()
        {
            if (!PrototypeState.ReadyToLaunch || PrototypeState.IsFinished || PrototypeState.LaunchSequenceActive) return;
            ApplyBeginLaunchSequenceClientRpc();
        }

        [ServerRpc]
        void RequestBeginNavigationPuzzleServerRpc()
        {
            if (!PrototypeState.ExpeditionStarted) return;
            if (IsDowned || Vector3.Distance(CarryAnchor.position, new Vector3(-13f, 1f, 4.8f)) > 4f) return;
            if (PrototypeState.NavigatorUnlocked || PrototypeState.NavigationPuzzleActive || PrototypeState.IsFinished) return;
            ApplyBeginNavigationPuzzleClientRpc(Random.Range(0, 3), Random.Range(0, 3), Random.Range(0, 3));
        }

        [ServerRpc]
        void RequestNavigationRuneServerRpc(int rune)
        {
            if (IsDowned || rune < 0 || rune > 2) return;
            Vector3 panelPosition = new Vector3(-15.2f + rune * 2.2f, 1f, 6.5f);
            if (Vector3.Distance(CarryAnchor.position, panelPosition) > 4f) return;
            if (!PrototypeState.NavigationPuzzleActive || PrototypeState.NavigatorUnlocked || PrototypeState.IsFinished) return;
            ApplyNavigationRuneClientRpc(rune);
        }

        [ClientRpc]
        void ApplyBeginNavigationPuzzleClientRpc(int first, int second, int third)
        {
            PrototypeState.BeginNavigationPuzzle(first, second, third);
        }

        [ClientRpc]
        void ApplyNavigationRuneClientRpc(int rune)
        {
            PrototypeState.ApplyNavigationRune(rune);
        }

        [ServerRpc]
        void RequestLaunchActionServerRpc(int actionValue)
        {
            if (!PrototypeState.LaunchSequenceActive || PrototypeState.IsFinished) return;
            ApplyLaunchActionClientRpc(actionValue);
        }

        [ClientRpc]
        void ApplyBeginLaunchSequenceClientRpc()
        {
            PrototypeState.BeginLaunchSequence();
        }

        [ClientRpc]
        void ApplyLaunchActionClientRpc(int actionValue)
        {
            if (PrototypeState.ApplyLaunchAction((RocketModuleType)actionValue))
                PrototypeState.BeginFlight();
        }

        [ServerRpc]
        void RequestExtinguisherBlastServerRpc()
        {
            if (!PrototypeState.FlightActive) return;
            ApplyExtinguisherBlastClientRpc();
        }

        [ClientRpc]
        void ApplyExtinguisherBlastClientRpc()
        {
            PrototypeState.ApplyExtinguisherBlast();
        }

        [ClientRpc]
        void ApplyTeamDefeatClientRpc()
        {
            PrototypeState.Fail("CREW LOST");
        }

        [ClientRpc]
        void CollectInventoryItemClientRpc(int pickupId)
        {
            WorldItemPickup pickup = FindPickup(pickupId);
            if (pickup != null && pickup.gameObject.activeSelf) pickup.Collect();
        }

        [ServerRpc]
        void RequestMonsterFrightenServerRpc()
        {
            ThiefMonster monster = FindFirstObjectByType<ThiefMonster>();
            if (monster != null && Vector3.Distance(transform.position, monster.transform.position) <= 10f)
                monster.Frighten(transform.position);
        }

        [ClientRpc]
        void ApplyMonsterStateClientRpc(Vector3 position, Quaternion rotation, int stateValue, bool carryingFuel)
        {
            if (IsServer) return;
            ThiefMonster monster = FindFirstObjectByType<ThiefMonster>();
            if (monster != null)
                monster.ApplyNetworkState(position, rotation, (ThiefState)stateValue, carryingFuel);
        }

        [ClientRpc]
        void ApplyDisasterStateClientRpc(int stageValue, int rocketIntegrity)
        {
            if (IsServer) return;
            DisasterController.Instance?.ApplyNetworkState((DisasterStage)stageValue, rocketIntegrity);
        }

        [ClientRpc]
        void ApplyMeteorWarningClientRpc(Vector3 position, bool targetsRocket)
        {
            if (IsServer) return;
            DisasterController.Instance?.CreateWarning(position, targetsRocket);
        }

        [ClientRpc]
        void SyncModulePoseClientRpc(int typeValue, Vector3 position, Quaternion rotation)
        {
            if (IsServer) return;
            FindModule((RocketModuleType)typeValue)?.ApplyAuthoritativePose(position, rotation);
        }

        [ClientRpc]
        void ApplyModuleIntegrityClientRpc(int typeValue, int integrity)
        {
            Carryable module = FindModule((RocketModuleType)typeValue);
            if (module != null) module.ApplyIntegrity(integrity);
        }

        [ClientRpc]
        void ApplyPickupClientRpc(int typeValue, ulong carrierId)
        {
            NetworkPlayerAvatar carrier = FindAvatar(carrierId);
            Carryable module = FindModule((RocketModuleType)typeValue);
            if (carrier == null || module == null) return;
            module.ApplyNetworkCarry(carrier.CarryAnchor);
            if (carrier.IsOwner) carrier.interactor.ConfirmNetworkHold(module);
        }

        [ClientRpc]
        void ApplyDropClientRpc(int typeValue, ulong carrierId, Vector3 position, Quaternion rotation, Vector3 impulse)
        {
            Carryable module = FindModule((RocketModuleType)typeValue);
            NetworkPlayerAvatar carrier = FindAvatar(carrierId);
            if (module != null && carrier != null)
            {
                module.ApplyNetworkDrop(carrier.CarryAnchor, position, rotation, impulse);
                carrier.interactor.ForgetHeld(module);
            }
        }

        [ClientRpc]
        void ApplyInstallClientRpc(int typeValue)
        {
            RocketModuleType type = (RocketModuleType)typeValue;
            Carryable module = FindModule(type);
            InstallSocket socket = FindSocket(type);
            if (module != null && socket != null) socket.ApplyNetworkInstall(module);
        }

        [ClientRpc]
        void ApplyLaunchClientRpc()
        {
            PrototypeState.Launch();
        }

        static NetworkPlayerAvatar FindAvatar(ulong clientId)
        {
            foreach (NetworkPlayerAvatar avatar in FindObjectsByType<NetworkPlayerAvatar>(FindObjectsSortMode.None))
                if (avatar.OwnerClientId == clientId) return avatar;
            return null;
        }

        static Carryable FindModule(RocketModuleType type)
        {
            foreach (Carryable module in FindObjectsByType<Carryable>(FindObjectsSortMode.None))
                if (module.ModuleType == type) return module;
            return null;
        }

        static InstallSocket FindSocket(RocketModuleType type)
        {
            foreach (InstallSocket socket in FindObjectsByType<InstallSocket>(FindObjectsSortMode.None))
                if (socket.AcceptedType == type) return socket;
            return null;
        }

        static WorldItemPickup FindPickup(int pickupId)
        {
            foreach (WorldItemPickup pickup in FindObjectsByType<WorldItemPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (pickup.PickupId == pickupId) return pickup;
            return null;
        }
    }
}
