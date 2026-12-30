namespace RocketRescue.Interaction
{
    public interface IHoldInteractable : IInteractable
    {
        float HoldDuration { get; }
        void CompleteHold(PlayerInteractor player);
    }
}
