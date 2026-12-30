using RocketRescue.Interaction;
using RocketRescue.Networking;
using UnityEngine;

namespace RocketRescue.World
{
    public sealed class LaunchPanel : MonoBehaviour, IInteractable
    {
        Renderer panelRenderer;
        Color idleColor;

        public string Prompt => PrototypeState.ReadyToLaunch
            ? (PrototypeState.LaunchSequenceActive ? "Complete the launch checklist" : "[E] START LAUNCH CHECKLIST")
            : $"Rocket not ready: {PrototypeState.InstalledCount}/{PrototypeState.RequiredCount}";

        void Awake()
        {
            panelRenderer = GetComponentInChildren<Renderer>();
            if (panelRenderer != null) idleColor = panelRenderer.material.color;
        }

        void Update()
        {
            if (panelRenderer != null && PrototypeState.ReadyToLaunch && !PrototypeState.HasLaunched)
                panelRenderer.material.color = Color.Lerp(new Color(0.1f, 0.8f, 1f), Color.white, Mathf.PingPong(Time.time * 1.5f, 0.45f));
        }

        public bool CanInteract(PlayerInteractor player) => !PrototypeState.IsFinished;

        public void Interact(PlayerInteractor player)
        {
            if (!PrototypeState.ReadyToLaunch || PrototypeState.HasFailed || PrototypeState.LaunchSequenceActive) return;
            NetworkPlayerAvatar networkPlayer = NetworkPlayerAvatar.LocalInstance;
            if (networkPlayer != null && networkPlayer.IsSpawned)
                networkPlayer.RequestBeginLaunchSequence();
            else
                PrototypeState.BeginLaunchSequence();
            if (panelRenderer != null) panelRenderer.material.color = new Color(0.25f, 1f, 0.45f);
        }

        public void SetHighlighted(bool highlighted)
        {
            if (panelRenderer != null && !PrototypeState.ReadyToLaunch)
                panelRenderer.material.color = highlighted ? Color.Lerp(idleColor, Color.white, 0.35f) : idleColor;
        }
    }
}
