using RocketRescue.Player;
using UnityEngine;

namespace RocketRescue.Audio
{
    [RequireComponent(typeof(CharacterController), typeof(FirstPersonController))]
    public sealed class PlayerFootstepAudio : MonoBehaviour
    {
        CharacterController character;
        FirstPersonController controller;
        float distance;

        void Awake()
        {
            character = GetComponent<CharacterController>();
            controller = GetComponent<FirstPersonController>();
        }

        void Update()
        {
            if (!controller.enabled || !character.enabled || !character.isGrounded) return;
            Vector3 velocity = character.velocity; velocity.y = 0f;
            float speed = velocity.magnitude;
            if (speed < 0.4f) return;
            distance += speed * Time.deltaTime;
            float stride = controller.IsSprinting ? 1.45f : 1.15f;
            if (distance < stride) return;
            distance %= stride;
            GameAudio.PlayStep(speed);
        }
    }
}
