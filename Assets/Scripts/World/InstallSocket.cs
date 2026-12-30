using RocketRescue.Interaction;
using UnityEngine;

namespace RocketRescue.World
{
    public sealed class InstallSocket : MonoBehaviour, IInteractable
    {
        [SerializeField] RocketModuleType acceptedType;
        Renderer marker;
        Color baseColor;
        bool complete;

        public string Prompt => $"[E] Install: {PrototypeState.DisplayName(acceptedType)}";
        public bool IsComplete => complete;
        public RocketModuleType AcceptedType => acceptedType;

        public void Configure(RocketModuleType type) => acceptedType = type;

        void Awake()
        {
            marker = GetComponentInChildren<Renderer>();
            if (marker != null) baseColor = marker.material.color;
        }

        public bool CanInteract(PlayerInteractor player) =>
            !complete && player.HeldItem != null && !player.HeldItem.IsBroken && player.HeldItem.ModuleType == acceptedType;
        public void Interact(PlayerInteractor player)
        {
            var avatar = player.GetComponent<RocketRescue.Networking.NetworkPlayerAvatar>();
            if (avatar != null && avatar.IsSpawned)
            {
                avatar.RequestModuleInstall(acceptedType);
                return;
            }
            Carryable item = player.ReleaseHeld();
            if (item == null) return;
            item.Install(transform);
            complete = true;
            if (marker != null) marker.material.color = new Color(0.3f, 1f, 0.45f);
            PrototypeState.Install(acceptedType);
        }

        public void ApplyNetworkInstall(Carryable item)
        {
            if (complete || item == null) return;
            item.ApplyNetworkInstall(transform);
            complete = true;
            if (marker != null) marker.material.color = new Color(0.3f, 1f, 0.45f);
            PrototypeState.Install(acceptedType);
        }

        public void SetHighlighted(bool highlighted)
        {
            if (marker != null && !complete)
                marker.material.color = highlighted ? Color.white : baseColor;
        }
    }
}
