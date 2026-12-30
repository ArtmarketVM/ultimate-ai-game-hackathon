using System.Collections;
using RocketRescue.Interaction;
using RocketRescue.World;
using UnityEngine;

namespace RocketRescue.Player
{
    [RequireComponent(typeof(FirstPersonController), typeof(PlayerInteractor))]
    public sealed class OfflinePlayerHealth : MonoBehaviour
    {
        FirstPersonController controller;
        PlayerInteractor interactor;
        Vector3 spawnPosition;
        int health = 3;
        int lives = 3;
        bool downed;

        public static OfflinePlayerHealth Instance { get; private set; }
        public int Health => health;
        public int Lives => lives;
        public bool IsDowned => downed;

        void Awake()
        {
            Instance = this;
            controller = GetComponent<FirstPersonController>();
            interactor = GetComponent<PlayerInteractor>();
            spawnPosition = transform.position;
            controller.Landed += OnLanded;
        }

        void OnDestroy()
        {
            if (controller != null) controller.Landed -= OnLanded;
            if (Instance == this) Instance = null;
        }

        void OnLanded(float fallSpeed)
        {
            Damage(fallSpeed >= 19f ? 2 : 1);
        }

        public void Damage(int amount)
        {
            if (downed || lives <= 0) return;
            health = Mathf.Max(0, health - Mathf.Clamp(amount, 1, 2));
            if (health > 0) return;

            lives--;
            downed = true;
            if (interactor.HeldItem != null) interactor.DropHeld(false);
            controller.enabled = false;
            interactor.enabled = false;
            if (lives <= 0)
            {
                PrototypeState.Fail("CREW LOST");
                return;
            }
            StartCoroutine(Respawn());
        }

        public bool Heal(int amount)
        {
            if (downed || health >= 3) return false;
            health = Mathf.Min(3, health + Mathf.Max(1, amount));
            return true;
        }

        IEnumerator Respawn()
        {
            yield return new WaitForSeconds(2.5f);
            if (lives <= 0) yield break;

            CharacterController characterController = GetComponent<CharacterController>();
            characterController.enabled = false;
            transform.position = spawnPosition;
            characterController.enabled = true;
            health = 3;
            downed = false;
            controller.enabled = true;
            interactor.enabled = true;
        }
    }
}
