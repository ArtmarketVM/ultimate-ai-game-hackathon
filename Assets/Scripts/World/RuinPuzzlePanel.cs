using RocketRescue.Interaction;
using RocketRescue.Networking;
using UnityEngine;

namespace RocketRescue.World
{
    public sealed class RuinPuzzlePanel : MonoBehaviour, IInteractable
    {
        int rune = -1;
        Renderer panelRenderer;
        Color idleColor;

        public string Prompt => rune < 0
            ? "[E] Activate ruin signal"
            : $"[E] Press {PrototypeState.NavigationRuneName(rune).ToLowerInvariant()} rune";

        public void Configure(int runeIndex)
        {
            rune = runeIndex;
            panelRenderer = GetComponentInChildren<Renderer>();
            if (panelRenderer != null) idleColor = panelRenderer.material.color;
        }

        void Update()
        {
            if (panelRenderer == null || rune < 0) return;
            bool required = !ExpeditionRules.CooperativeRuins && PrototypeState.NavigationPuzzleActive && PrototypeState.RequiredNavigationRune == rune;
            panelRenderer.material.color = required
                ? Color.Lerp(idleColor, Color.white, Mathf.PingPong(Time.time * 2.5f, 0.7f))
                : idleColor;
        }

        public bool CanInteract(PlayerInteractor player) => !PrototypeState.NavigatorUnlocked &&
            (rune < 0 ? !PrototypeState.NavigationPuzzleActive : PrototypeState.NavigationPuzzleActive);

        public void Interact(PlayerInteractor player)
        {
            NetworkPlayerAvatar avatar = NetworkPlayerAvatar.LocalInstance;
            if (rune < 0)
            {
                if (avatar != null) avatar.RequestBeginNavigationPuzzle();
                else PrototypeState.BeginNavigationPuzzle(Random.Range(0, 3), Random.Range(0, 3), Random.Range(0, 3));
            }
            else
            {
                if (avatar != null) avatar.RequestNavigationRune(rune);
                else PrototypeState.ApplyNavigationRune(rune);
            }
        }

        public void SetHighlighted(bool highlighted)
        {
            if (panelRenderer != null && (rune < 0 || !PrototypeState.NavigationPuzzleActive))
                panelRenderer.material.color = highlighted ? Color.Lerp(idleColor, Color.white, 0.5f) : idleColor;
        }
    }
}
