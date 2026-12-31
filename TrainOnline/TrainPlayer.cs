using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Train.Networking
{
    public sealed class TrainPlayer : NetworkBehaviour
    {
        public struct Snapshot : INetworkSerializeByMemcpy
        {
            public uint RoundId;
            public float Left;
            public Outcome Result;
            public Vector2 First, Second, Conductor;
            public byte Caught, Shield;
            public BagState Bag1, Bag2;

            public Vector2 Position(int slot) => slot == 1 ? First : slot == 2 ? Second : Conductor;

            public BagState HeldBy(int slot)
            {
                if (Bag1.Carrier == slot) return Bag1;
                return Bag2.Carrier == slot ? Bag2 : default;
            }

            public BagState NearestFree(int slot)
            {
                Vector2 origin = Position(slot);
                bool first = Bag1.Carrier == 0 && Luggage.CanReach(origin, Bag1.Position);
                bool second = Bag2.Carrier == 0 && Luggage.CanReach(origin, Bag2.Position);
                if (!first) return second ? Bag2 : default;
                if (!second) return Bag1;
                return (origin - Bag1.Position).sqrMagnitude <= (origin - Bag2.Position).sqrMagnitude
                    ? Bag1 : Bag2;
            }
        }

        static readonly List<TrainPlayer> players = new();
        public static IReadOnlyList<TrainPlayer> Players => players;
        public static TrainPlayer Host => players.Find(p => p.OwnerClientId == NetworkManager.ServerClientId);
        public static TrainPlayer Local => players.Find(p => p.IsOwner);
        public int Slot => OwnerClientId == NetworkManager.ServerClientId ? 1 : 2;
        public Snapshot State => snapshot.Value;
        public event Action<uint, Change, int, int> RoundChanged;

        readonly NetworkVariable<Snapshot> snapshot = new();
        readonly Vector2[] directions = new Vector2[3];
        readonly bool[] help = new bool[3];
        Round round;
        Luggage luggage;
        Vector2 input;
        bool rescue;
        float lastInput, nextSend;
        uint sequence, received;

        public override void OnNetworkSpawn()
        {
            players.Add(this);
        }

        public override void OnNetworkDespawn()
        {
            players.Remove(this);
            if (Host != null && Host.IsServer) Host.CancelRound();
        }

        void CancelRound()
        {
            round = null;
            luggage = null;
            var state = State;
            state.Left = 0;
            state.Result = Outcome.Playing;
            state.Bag1 = state.Bag2 = default;
            snapshot.Value = state;
        }

        public void StartRound()
        {
            if (!IsServer || !IsOwner || players.Count != 2 || round?.Result == Outcome.Playing) return;
            round = new Round(new Rules());
            luggage = new Luggage(round);
            round.Changed += (kind, actor, target) => ChangeRpc(State.RoundId, kind, actor, target);
            foreach (var player in players)
            {
                player.input = Vector2.zero;
                player.rescue = false;
            }
            Publish(State.RoundId + 1);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void ChangeRpc(uint roundId, Change kind, int actor, int target)
        {
            RoundChanged?.Invoke(roundId, kind, actor, target);
        }

        void Update()
        {
            if (!IsSpawned || !IsOwner || Host == null) return;
            var state = Host.State;
            if (state.Left <= 0 || state.Result != Outcome.Playing) return;
            HandleLuggage(state);
            if (Time.unscaledTime < nextSend) return;
            nextSend = Time.unscaledTime + 0.05f;
            var vector = new Vector2(Input.GetAxisRaw("Horizontal"), -Input.GetAxisRaw("Vertical"));
            bool held = Input.GetKey(KeyCode.E);
            if (IsServer) Accept(state.RoundId, ++sequence, vector, held);
            else InputRpc(state.RoundId, ++sequence, vector, held);
        }

        void HandleLuggage(Snapshot state)
        {
            if ((state.Caught & (1 << (Slot - 1))) != 0) return;
            var held = state.HeldBy(Slot);
            if (held.Id == 0 && Input.GetKeyDown(KeyCode.Q))
            {
                var nearest = state.NearestFree(Slot);
                if (nearest.Id != 0) ItemRpc(state.RoundId, nearest.Id, ItemAction.PickUp);
            }
            else if (held.Id != 0 && Input.GetKeyDown(KeyCode.G))
                ItemRpc(state.RoundId, held.Id, ItemAction.Drop);
            else if (held.Id != 0 && Input.GetKeyDown(KeyCode.F))
                ItemRpc(state.RoundId, held.Id, ItemAction.Throw);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void ItemRpc(uint roundId, byte id, ItemAction action)
        {
            var host = Host;
            if (host == null || host.luggage == null || host.State.RoundId != roundId) return;
            if (host.luggage.TryAct(Slot, id, action)) host.Publish(roundId);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner, Delivery = RpcDelivery.Unreliable)]
        void InputRpc(uint roundId, uint seq, Vector2 direction, bool held)
        {
            Accept(roundId, seq, direction, held);
        }

        void Accept(uint roundId, uint seq, Vector2 direction, bool held)
        {
            if (Host?.round == null || Host.State.RoundId != roundId || seq <= received ||
                !(direction.sqrMagnitude <= 2f)) return;
            received = seq;
            input = Vector2.ClampMagnitude(direction, 1f);
            rescue = held;
            lastInput = Time.unscaledTime;
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || round == null || round.Result != Outcome.Playing) return;
            foreach (var player in players)
            {
                int index = player.Slot - 1;
                bool fresh = Time.unscaledTime - player.lastInput < 0.3f;
                directions[index] = fresh ? player.input : Vector2.zero;
                help[index] = fresh && player.rescue;
            }
            directions[2] = ConductorBot.Pursuit(round);
            round.Step(Time.fixedDeltaTime, directions, help);
            luggage.Step(Time.fixedDeltaTime, directions);
            Publish(State.RoundId);
        }

        void Publish(uint roundId)
        {
            var state = new Snapshot
            {
                RoundId = roundId,
                Left = round.Left,
                Result = round.Result,
                First = round.Players[0].Position,
                Second = round.Players[1].Position,
                Conductor = round.Players[2].Position,
                Bag1 = luggage.Get(1),
                Bag2 = luggage.Get(2)
            };
            foreach (var pawn in round.Players)
            {
                byte bit = (byte)(1 << (pawn.Id - 1));
                if (pawn.Caught) state.Caught |= bit;
                if (pawn.Shield > 0) state.Shield |= bit;
            }
            snapshot.Value = state;
        }
    }
}
