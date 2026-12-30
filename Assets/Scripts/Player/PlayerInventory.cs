using RocketRescue.Interaction;
using RocketRescue.Networking;
using RocketRescue.World;
using UnityEngine;

namespace RocketRescue.Player
{
    public enum InventoryItemType
    {
        None,
        Repulsor,
        Medkit,
        RepairKit
    }

    public sealed class PlayerInventory : MonoBehaviour
    {
        readonly InventoryItemType[] types = { InventoryItemType.Repulsor, InventoryItemType.None };
        readonly int[] counts = { 1, 0 };

        public int SelectedSlot { get; private set; }
        public InventoryItemType SelectedType => types[SelectedSlot];
        public int SelectedCount => counts[SelectedSlot];
        public InventoryItemType GetType(int slot) => types[Mathf.Clamp(slot, 0, 1)];
        public int GetCount(int slot) => counts[Mathf.Clamp(slot, 0, 1)];

        public void HandleSelection()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectedSlot = 0;
            if (Input.GetKeyDown(KeyCode.Alpha2)) SelectedSlot = 1;
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f) SelectedSlot = 1 - SelectedSlot;
        }

        public bool TryAdd(InventoryItemType type)
        {
            for (int i = 0; i < 2; i++)
            {
                if (types[i] != type) continue;
                counts[i]++;
                return true;
            }
            for (int i = 0; i < 2; i++)
            {
                if (types[i] != InventoryItemType.None) continue;
                types[i] = type;
                counts[i] = 1;
                return true;
            }
            return false;
        }

        public void ApplyNetworkState(int type0, int count0, int type1, int count1)
        {
            types[0] = (InventoryItemType)type0;
            counts[0] = count0;
            types[1] = (InventoryItemType)type1;
            counts[1] = count1;
        }

        public void UseSelected()
        {
            NetworkPlayerAvatar avatar = GetComponent<NetworkPlayerAvatar>();
            Carryable repairTarget = SelectedType == InventoryItemType.RepairKit ? FindRepairTarget() : null;
            if (avatar != null && avatar.IsSpawned)
            {
                avatar.RequestUseInventoryItem(SelectedSlot, repairTarget == null ? -1 : (int)repairTarget.ModuleType);
                return;
            }

            if (SelectedType == InventoryItemType.Medkit)
            {
                OfflinePlayerHealth health = GetComponent<OfflinePlayerHealth>();
                if (health != null && health.Heal(2)) ConsumeSelected();
            }
            else if (SelectedType == InventoryItemType.Repulsor)
            {
                ThiefMonster monster = FindFirstObjectByType<ThiefMonster>();
                if (monster != null) monster.Frighten(transform.position);
            }
            else if (SelectedType == InventoryItemType.RepairKit && repairTarget != null && repairTarget.Repair())
            {
                ConsumeSelected();
            }
        }

        Carryable FindRepairTarget()
        {
            Camera view = GetComponentInChildren<Camera>();
            if (view == null || !Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit, 5f)) return null;
            Carryable target = hit.collider.GetComponentInParent<Carryable>();
            return target != null && target.Integrity < target.MaximumIntegrity ? target : null;
        }

        public bool HasSelectedRepulsor => SelectedType == InventoryItemType.Repulsor && SelectedCount > 0;

        void ConsumeSelected()
        {
            counts[SelectedSlot] = Mathf.Max(0, counts[SelectedSlot] - 1);
            if (counts[SelectedSlot] == 0) types[SelectedSlot] = InventoryItemType.None;
        }

        public static string DisplayName(InventoryItemType type) => type switch
        {
            InventoryItemType.Repulsor => "REPULSOR",
            InventoryItemType.Medkit => "MEDKIT",
            InventoryItemType.RepairKit => "REPAIR KIT",
            _ => "EMPTY"
        };
    }
}
