using RocketRescue.Interaction;
using RocketRescue.Networking;
using UnityEngine;

namespace RocketRescue.World
{
    public sealed class PreflightPanel : MonoBehaviour, IInteractable
    {
        RocketModuleType action;
        Renderer panelRenderer;
        Color idleColor;

        public string Prompt => PrototypeState.LaunchSequenceActive
            ? $"[E] {PrototypeState.LaunchActionName(action)}"
            : "Start the launch checklist first";

        public void Configure(RocketModuleType type)
        {
            action = type;
            panelRenderer = GetComponentInChildren<Renderer>();
            if (panelRenderer != null) idleColor = panelRenderer.material.color;
        }

        void Update()
        {
            if (panelRenderer == null) return;
            bool required = PrototypeState.LaunchSequenceActive && PrototypeState.RequiredLaunchAction == action;
            panelRenderer.material.color = required
                ? Color.Lerp(idleColor, Color.white, Mathf.PingPong(Time.time * 2f, 0.65f))
                : idleColor;
        }

        public bool CanInteract(PlayerInteractor player) =>
            PrototypeState.LaunchSequenceActive && !PrototypeState.IsFinished;

        public void Interact(PlayerInteractor player)
        {
            NetworkPlayerAvatar avatar = NetworkPlayerAvatar.LocalInstance;
            if (avatar != null) avatar.RequestLaunchAction(action);
            else if (PrototypeState.ApplyLaunchAction(action)) PrototypeState.BeginFlight();
        }

        public void SetHighlighted(bool highlighted) { }
    }
}
