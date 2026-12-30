using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Train.Networking
{
    public enum TrainRole : byte { Driver, Guard, Medic }

    public sealed class TrainPlayer : NetworkBehaviour
    {
        static readonly List<TrainPlayer> players = new();
        public static IReadOnlyList<TrainPlayer> Players => players;
        public static event Action<TrainPlayer> Spawned;
        public static event Action<TrainPlayer> Despawned;
        public static event Action<TrainPlayer> Caught;
        public static event Action<TrainPlayer> Rescued;

        readonly NetworkVariable<TrainRole> role = new();
        readonly NetworkVariable<bool> caught = new();
        readonly NetworkVariable<Vector3> position = new();
        public ulong Id => OwnerClientId;
        public TrainRole Role => role.Value;
        public bool IsCaught => caught.Value;
        public Vector3 Position => position.Value;

        Vector2 input;
        float lastInput;
        float nextSend;
        Renderer body;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                int slot = 0;
                while (players.Exists(player => (int)player.Role == slot)) slot++;
                role.Value = (TrainRole)slot;
                position.Value = new Vector3((slot - 1) * 2f, 1f, 0f);
            }

            var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.transform.SetParent(transform, false);
            body = capsule.GetComponent<Renderer>();
            transform.position = Position;
            caught.OnValueChanged += OnCaughtChanged;
            ShowState();
            players.Add(this);
            Spawned?.Invoke(this);
        }

        public override void OnNetworkDespawn()
        {
            caught.OnValueChanged -= OnCaughtChanged;
            players.Remove(this);
            Despawned?.Invoke(this);
        }

        void OnCaughtChanged(bool previous, bool current)
        {
            ShowState();
            if (current) Caught?.Invoke(this);
            else Rescued?.Invoke(this);
        }

        void ShowState()
        {
            Color color = Role switch
            {
                TrainRole.Driver => Color.cyan,
                TrainRole.Guard => Color.yellow,
                _ => Color.green
            };
            body.material.color = IsCaught ? Color.red : color;
        }

        public bool TrySetCaught(bool value)
        {
            if (!IsSpawned || !IsServer || IsCaught == value) return false;
            input = Vector2.zero;
            caught.Value = value;
            return true;
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsOwner && !IsCaught && Time.unscaledTime >= nextSend)
            {
                nextSend = Time.unscaledTime + 0.05f;
                var direction = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                if (IsServer) AcceptInput(direction);
                else MoveRpc(direction);
            }

            if (IsServer && !IsCaught && Time.unscaledTime - lastInput < 0.3f && input != Vector2.zero)
            {
                var target = Position + new Vector3(input.x, 0, input.y) * (4f * Time.deltaTime);
                target.x = Mathf.Clamp(target.x, -6f, 6f);
                target.z = Mathf.Clamp(target.z, -3f, 3f);
                position.Value = target;
            }

            transform.position = IsServer ? Position :
                Vector3.Lerp(transform.position, Position, 1f - Mathf.Exp(-18f * Time.deltaTime));
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner, Delivery = RpcDelivery.Unreliable)]
        void MoveRpc(Vector2 direction)
        {
            AcceptInput(direction);
        }

        void AcceptInput(Vector2 direction)
        {
            if (IsCaught || !(direction.sqrMagnitude <= 2f)) return;
            input = Vector2.ClampMagnitude(direction, 1f);
            lastInput = Time.unscaledTime;
        }
    }
}
