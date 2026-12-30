using RocketRescue.Interaction;
using RocketRescue.Networking;
using RocketRescue.Player;
using UnityEngine;

namespace RocketRescue.World
{
    public sealed class WorldItemPickup : MonoBehaviour, IInteractable
    {
        public int PickupId { get; private set; }
        public InventoryItemType ItemType { get; private set; }
        Renderer itemRenderer;
        Color idleColor;

        public string Prompt => $"[E] Pick up {PlayerInventory.DisplayName(ItemType).ToLowerInvariant()}";

        public void Configure(int pickupId, InventoryItemType itemType)
        {
            PickupId = pickupId;
            ItemType = itemType;
            itemRenderer = GetComponentInChildren<Renderer>();
            if (itemRenderer != null) idleColor = itemRenderer.material.color;
        }

        public bool CanInteract(PlayerInteractor player) => gameObject.activeSelf;

        public void Interact(PlayerInteractor player)
        {
            NetworkPlayerAvatar avatar = player.GetComponent<NetworkPlayerAvatar>();
            if (avatar != null && avatar.IsSpawned)
            {
                avatar.RequestPickupInventoryItem(PickupId, ItemType);
                return;
            }
            PlayerInventory inventory = player.GetComponent<PlayerInventory>();
            if (inventory != null && inventory.TryAdd(ItemType)) Collect();
        }

        public void Collect()
        {
            SetHighlighted(false);
            gameObject.SetActive(false);
        }

        public void SetHighlighted(bool highlighted)
        {
            if (itemRenderer != null)
                itemRenderer.material.color = highlighted ? Color.Lerp(idleColor, Color.white, 0.55f) : idleColor;
        }
    }
}
