using RocketRescue.Networking;
using RocketRescue.World;
using RocketRescue.Player;
using UnityEngine;
using RocketRescue.Audio;

namespace RocketRescue.Interaction
{
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] float reach = 3.2f;
        Camera view;
        IInteractable focused;
        float holdProgress;
        bool enteredFlight;
        PlayerInventory inventory;

        public Carryable HeldItem { get; private set; }
        public string CurrentPrompt { get; private set; } = string.Empty;
        public Transform HoldAnchor => view == null ? transform : view.transform;
        public bool HasExtinguisher { get; private set; }

        void Awake()
        {
            view = GetComponentInChildren<Camera>();
            inventory = GetComponent<PlayerInventory>();
            if (inventory == null) inventory = gameObject.AddComponent<PlayerInventory>();
        }

        void Update()
        {
            if (!PrototypeState.ExpeditionStarted) { CurrentPrompt = string.Empty; return; }
            if (PrototypeState.FlightActive && !enteredFlight) EnterFlightDeck();
            inventory.HandleSelection();
            FindFocus();
            HandleInteraction();
            if (Input.GetMouseButtonDown(1)) UseRepulsor();
            if (Input.GetMouseButtonDown(0))
            {
                if (HeldItem != null) DropHeld(true);
                else inventory.UseSelected();
            }
            if (HeldItem != null && Input.GetKeyDown(KeyCode.G)) DropHeld(false);
        }

        void HandleInteraction()
        {
            if (PrototypeState.FlightActive && !HasExtinguisher && Input.GetKeyDown(KeyCode.E))
            {
                ExtinguisherStation station = FindFirstObjectByType<ExtinguisherStation>();
                if (station != null && Vector3.Distance(transform.position, station.transform.position) <= 6f)
                {
                    station.Interact(this);
                    return;
                }
            }

            if (focused is IHoldInteractable holdable)
            {
                if (Input.GetKey(KeyCode.E))
                {
                    holdProgress += Time.deltaTime;
                    CurrentPrompt = $"{holdable.Prompt} {Mathf.Clamp01(holdProgress / holdable.HoldDuration):P0}";
                    if (holdProgress >= holdable.HoldDuration)
                    {
                        holdable.CompleteHold(this);
                        holdProgress = 0f;
                    }
                }
                else holdProgress = 0f;
                return;
            }

            holdProgress = 0f;
            if (Input.GetKeyDown(KeyCode.E)) focused?.Interact(this);
        }

        void UseRepulsor()
        {
            if (PrototypeState.FlightActive && HasExtinguisher)
            {
                GameAudio.PlaySpray();
                FlightFire fire = FindFirstObjectByType<FlightFire>();
                Vector3 toFire = fire == null ? Vector3.zero : fire.transform.position - view.transform.position;
                if (fire != null && toFire.magnitude <= 8f && Vector3.Angle(view.transform.forward, toFire) <= 22f)
                {
                    if (NetworkPlayerAvatar.LocalInstance != null)
                        NetworkPlayerAvatar.LocalInstance.RequestExtinguisherBlast();
                    else
                        PrototypeState.ApplyExtinguisherBlast();
                }
                return;
            }

            if (!inventory.HasSelectedRepulsor) return;
            if (NetworkPlayerAvatar.LocalInstance != null)
            {
                NetworkPlayerAvatar.LocalInstance.RequestMonsterFrighten();
                return;
            }

            ThiefMonster monster = FindFirstObjectByType<ThiefMonster>();
            if (monster != null) monster.Frighten(transform.position);
        }

        void EnterFlightDeck()
        {
            enteredFlight = true;
            ulong playerIndex = NetworkPlayerAvatar.LocalInstance == null ? 0 : NetworkPlayerAvatar.LocalInstance.OwnerClientId;
            CharacterController characterController = GetComponent<CharacterController>();
            characterController.enabled = false;
            transform.position = new Vector3((float)playerIndex * 1.4f - 1f, 30.2f, -3f);
            characterController.enabled = true;
        }

        public void GiveExtinguisher()
        {
            if (HasExtinguisher) return;
            HasExtinguisher = true;

            GameObject bottle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bottle.name = "Held Fire Extinguisher";
            bottle.transform.SetParent(view.transform, false);
            bottle.transform.localPosition = new Vector3(0.48f, -0.42f, 0.85f);
            bottle.transform.localRotation = Quaternion.Euler(72f, 0f, -18f);
            bottle.transform.localScale = new Vector3(0.16f, 0.32f, 0.16f);
            Destroy(bottle.GetComponent<Collider>());
            Renderer bottleRenderer = bottle.GetComponent<Renderer>();
            bottleRenderer.material.color = new Color(0.9f, 0.06f, 0.03f);

            GameObject nozzle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nozzle.name = "Extinguisher Nozzle";
            nozzle.transform.SetParent(bottle.transform, false);
            nozzle.transform.localPosition = new Vector3(0f, 1.15f, 0.35f);
            nozzle.transform.localScale = new Vector3(0.35f, 0.18f, 0.75f);
            Destroy(nozzle.GetComponent<Collider>());
            nozzle.GetComponent<Renderer>().material.color = new Color(0.08f, 0.08f, 0.08f);
        }

        void FindFocus()
        {
            IInteractable next = null;
            float interactionReach = PrototypeState.FlightActive ? 6f : reach;
            if (Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit, interactionReach, ~0, QueryTriggerInteraction.Collide))
            {
                next = hit.collider.GetComponentInParent<IInteractable>();
                if (next != null && !next.CanInteract(this)) next = null;
            }
            if (next == null && PrototypeState.FlightActive && !HasExtinguisher)
            {
                ExtinguisherStation station = FindFirstObjectByType<ExtinguisherStation>();
                if (station != null && Vector3.Distance(transform.position, station.transform.position) <= 6f)
                    next = station;
            }
            if (ReferenceEquals(next, focused)) return;
            holdProgress = 0f;
            focused?.SetHighlighted(false);
            focused = next;
            focused?.SetHighlighted(true);
            CurrentPrompt = focused == null ? string.Empty : focused.Prompt;
        }

        public void Hold(Carryable item)
        {
            NetworkPlayerAvatar avatar = GetComponent<NetworkPlayerAvatar>();
            if (avatar != null && avatar.IsSpawned)
            {
                avatar.RequestModulePickup(item.ModuleType);
                return;
            }
            if (HeldItem != null) DropHeld(false);
            HeldItem = item;
            item.BeginCarry(HoldAnchor);
        }

        public Carryable ReleaseHeld()
        {
            Carryable item = HeldItem;
            HeldItem = null;
            return item;
        }

        public void ConfirmNetworkHold(Carryable item) => HeldItem = item;

        public void DropHeld(bool throwItem)
        {
            Carryable item = ReleaseHeld();
            if (item != null) item.EndCarry(HoldAnchor, throwItem ? view.transform.forward * 5f : Vector3.zero);
        }

        public void ForgetHeld(Carryable item)
        {
            if (HeldItem == item) HeldItem = null;
        }
    }
}
