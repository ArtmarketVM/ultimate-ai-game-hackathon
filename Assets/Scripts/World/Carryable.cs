using RocketRescue.Interaction;
using RocketRescue.Networking;
using System.Collections.Generic;
using UnityEngine;
using RocketRescue.Audio;

namespace RocketRescue.World
{
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public sealed class Carryable : MonoBehaviour, IInteractable
    {
        [SerializeField] bool heavy;
        [SerializeField] RocketModuleType moduleType;
        [SerializeField] Vector3 heldOffset = new(0f, -0.35f, 1.8f);
        Rigidbody body;
        Renderer[] renderers;
        readonly List<Transform> holders = new();
        Color[] baseColors;
        bool installed;
        bool applyingNetworkState;
        Vector3 spawnPosition;
        Quaternion spawnRotation;
        float lastImpactTime = -10f;
        bool damagingImpactArmed;
        Vector3 networkPosition;
        Quaternion networkRotation;
        bool hasNetworkPose;
        bool IsReplica => Unity.Netcode.NetworkManager.Singleton != null &&
            Unity.Netcode.NetworkManager.Singleton.IsListening && !Unity.Netcode.NetworkManager.Singleton.IsServer;

        public int MaximumIntegrity => 3;
        public int Integrity { get; private set; } = 3;
        public bool IsBroken => Integrity <= 0;

        public string Prompt => IsBroken ? $"BROKEN — use a repair kit: {PrototypeState.DisplayName(moduleType)}" : heavy
            ? (holders.Count == 1 ? $"[E] Help carry: {PrototypeState.DisplayName(moduleType)}" : $"[E] Drag: {PrototypeState.DisplayName(moduleType)}")
            : $"[E] Pick up: {PrototypeState.DisplayName(moduleType)}";
        public bool IsHeavy => heavy;
        public RocketModuleType ModuleType => moduleType;
        public bool IsCarried => holders.Count > 0;
        public bool IsInstalled => installed;

        public bool TryGetPlayerCarrier(out NetworkPlayerAvatar carrier)
        {
            foreach (NetworkPlayerAvatar avatar in FindObjectsByType<NetworkPlayerAvatar>(FindObjectsSortMode.None))
            {
                if (!holders.Contains(avatar.CarryAnchor)) continue;
                carrier = avatar;
                return true;
            }
            carrier = null;
            return false;
        }

        public bool TryGetOfflineCarrier(out PlayerInteractor carrier)
        {
            foreach (PlayerInteractor player in FindObjectsByType<PlayerInteractor>(FindObjectsSortMode.None))
            {
                if (player.GetComponent<Unity.Netcode.NetworkObject>() != null || !holders.Contains(player.HoldAnchor)) continue;
                carrier = player;
                return true;
            }
            carrier = null;
            return false;
        }

        public void Configure(RocketModuleType type, bool isHeavy)
        {
            moduleType = type;
            heavy = isHeavy;
        }

        public void ReleaseDisconnectedCarrier(Transform carrier)
        {
            if (!holders.Remove(carrier) || holders.Count > 0 || installed) return;
            body.useGravity = true;
            body.linearDamping = 0.2f;
        }

        public void ApplyAuthoritativePose(Vector3 position, Quaternion rotation)
        {
            if (installed || !IsReplica) return;
            networkPosition = position;
            networkRotation = rotation;
            hasNetworkPose = true;
            body.isKinematic = true;
        }

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            renderers = GetComponentsInChildren<Renderer>();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].material.color;
        }

        void FixedUpdate()
        {
            body.isKinematic = installed || IsReplica;
            if (IsReplica)
            {
                if (!installed && hasNetworkPose)
                {
                    float blend = 1f - Mathf.Exp(-20f * Time.fixedDeltaTime);
                    body.MovePosition(Vector3.Distance(body.position, networkPosition) > 3f
                        ? networkPosition : Vector3.Lerp(body.position, networkPosition, blend));
                    body.MoveRotation(Quaternion.Slerp(body.rotation, networkRotation, blend));
                }
                return;
            }
            hasNetworkPose = false;
            if (!installed && transform.position.y < -5f)
            {
                holders.Clear();
                transform.SetPositionAndRotation(spawnPosition, spawnRotation);
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            holders.RemoveAll(item => item == null);
            if (holders.Count == 0 || installed) return;
            Vector3 target = Vector3.zero;
            foreach (Transform activeHolder in holders) target += activeHolder.TransformPoint(heldOffset);
            target /= holders.Count;
            if (heavy)
            {
                Vector3 delta = target - body.position;
                float maxSpeed = holders.Count > 1 ? 6f : 3f;
                body.linearVelocity = Vector3.ClampMagnitude(delta * 5f, maxSpeed);
            }
            else
            {
                body.MovePosition(Vector3.Lerp(body.position, target, 18f * Time.fixedDeltaTime));
                body.MoveRotation(Quaternion.Slerp(body.rotation, holders[0].rotation, 14f * Time.fixedDeltaTime));
            }
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!PrototypeState.ExpeditionStarted) return;
            bool hardImpact = damagingImpactArmed || collision.relativeVelocity.magnitude >= 4f;
            if (installed || IsCarried || Time.time - lastImpactTime < 0.6f || !hardImpact) return;
            NetworkPlayerAvatar avatar = NetworkPlayerAvatar.LocalInstance;
            if (avatar != null && !avatar.IsServer) return;
            lastImpactTime = Time.time;
            damagingImpactArmed = false;
            ApplyIntegrity(Mathf.Max(0, Integrity - 1));
            GameAudio.PlayClunk(0.8f);
            if (avatar != null) avatar.BroadcastModuleIntegrity(moduleType, Integrity);
        }

        public bool CanInteract(PlayerInteractor player)
        {
            if (installed) return false;
            if (moduleType == RocketModuleType.Navigator && !PrototypeState.NavigatorUnlocked) return false;
            if (player.HeldItem == this) return true;
            if (player.HeldItem != null) return false;
            return heavy ? holders.Count < 2 : holders.Count == 0;
        }

        public void Interact(PlayerInteractor player)
        {
            if (player.HeldItem == this) player.DropHeld(false);
            else if (CanInteract(player)) player.Hold(this);
        }

        public void BeginCarry(Transform newHolder)
        {
            if (holders.Count == 0) GameAudio.PlayClunk(0.45f);
            if (!holders.Contains(newHolder)) holders.Add(newHolder);
            body.useGravity = heavy;
            body.linearDamping = heavy ? 5f : 12f;
            body.angularDamping = 8f;
            if (!applyingNetworkState) NetworkPlayerAvatar.LocalInstance?.RequestModulePickup(moduleType);
        }

        public void EndCarry(Transform releasedBy, Vector3 impulse)
        {
            var avatar = NetworkPlayerAvatar.LocalInstance;
            if (!applyingNetworkState && avatar != null && avatar.IsSpawned)
            {
                avatar.RequestModuleDrop(moduleType, transform.position, transform.rotation, impulse);
                return;
            }
            holders.Remove(releasedBy);
            if (holders.Count == 0)
            {
                body.useGravity = true;
                body.linearDamping = 0.2f;
                body.AddForce(impulse, ForceMode.VelocityChange);
                damagingImpactArmed = impulse.magnitude >= 4f;
            }
            if (!applyingNetworkState)
                NetworkPlayerAvatar.LocalInstance?.RequestModuleDrop(moduleType, transform.position, transform.rotation, impulse);
            GameAudio.PlayClunk(0.38f);
        }

        public void Install(Transform socket)
        {
            if (IsBroken) return;
            installed = true;
            holders.Clear();
            ClearPlayerReferences();
            body.isKinematic = true;
            transform.SetPositionAndRotation(socket.position, socket.rotation);
            SetHighlighted(false);
            GameAudio.PlayClunk(0.9f);
            if (!applyingNetworkState) NetworkPlayerAvatar.LocalInstance?.RequestModuleInstall(moduleType);
        }

        public bool Repair()
        {
            if (Integrity >= MaximumIntegrity) return false;
            ApplyIntegrity(MaximumIntegrity);
            return true;
        }

        public void ApplyIntegrity(int value)
        {
            Integrity = Mathf.Clamp(value, 0, MaximumIntegrity);
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].material.color = ConditionColor(i);
        }

        Color ConditionColor(int index)
        {
            float condition = Mathf.Lerp(0.35f, 1f, Integrity / (float)MaximumIntegrity);
            return IsBroken
                ? Color.Lerp(baseColors[index] * condition, new Color(0.25f, 0.05f, 0.03f), 0.55f)
                : baseColors[index] * condition;
        }

        public void ApplyNetworkCarry(Transform remoteHolder)
        {
            if (holders.Count == 0) GameAudio.ClunkAt(transform.position, 0.45f);
            applyingNetworkState = true;
            if (!holders.Contains(remoteHolder)) holders.Add(remoteHolder);
            body.isKinematic = IsReplica;
            body.useGravity = heavy;
            body.linearDamping = heavy ? 5f : 12f;
            body.angularDamping = 8f;
            applyingNetworkState = false;
        }

        public void ApplyNetworkDrop(Transform releasedBy, Vector3 position, Quaternion rotation, Vector3 impulse)
        {
            applyingNetworkState = true;
            holders.Remove(releasedBy);
            if (holders.Count == 0)
            {
                transform.SetPositionAndRotation(position, rotation);
                body.isKinematic = IsReplica;
                body.useGravity = true;
                body.linearDamping = 0.2f;
                if (!IsReplica) body.linearVelocity += impulse;
                else ApplyAuthoritativePose(position, rotation);
                damagingImpactArmed = impulse.magnitude >= 4f;
            }
            applyingNetworkState = false;
        }

        public void ApplyNetworkInstall(Transform socket)
        {
            GameAudio.ClunkAt(socket.position, 0.9f);
            applyingNetworkState = true;
            installed = true;
            holders.Clear();
            ClearPlayerReferences();
            body.isKinematic = true;
            transform.SetPositionAndRotation(socket.position, socket.rotation);
            SetHighlighted(false);
            applyingNetworkState = false;
        }

        public void SetMonsterCarrier(Transform monster, bool active)
        {
            if (installed || monster == null) return;
            if (active)
            {
                if (!holders.Contains(monster)) holders.Add(monster);
                body.isKinematic = IsReplica;
                body.useGravity = false;
                body.linearDamping = 12f;
            }
            else
            {
                holders.Remove(monster);
                if (holders.Count == 0)
                {
                    body.useGravity = true;
                    body.linearDamping = 0.2f;
                }
            }
        }

        void ClearPlayerReferences()
        {
            foreach (PlayerInteractor player in FindObjectsByType<PlayerInteractor>(FindObjectsSortMode.None))
                player.ForgetHeld(this);
        }

        public void SetHighlighted(bool highlighted)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                Color conditionColor = ConditionColor(i);
                renderers[i].material.color = highlighted ? Color.Lerp(conditionColor, Color.white, 0.45f) : conditionColor;
            }
        }
    }
}
