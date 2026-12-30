using RocketRescue.Networking;
using Unity.Netcode;
using UnityEngine;
using RocketRescue.Audio;

namespace RocketRescue.World
{
    public enum ThiefState { Patrol, Chase, Steal, Frightened }

    public sealed class ThiefMonster : MonoBehaviour
    {
        const float ChaseRange = 9f;
        const float ChaseSpeed = 7.27f;
        Vector3 nestPosition;
        Vector3 patrolTarget;
        Vector3 networkTarget;
        Vector3 frightSource;
        Carryable fuelCell;
        ThiefState state;
        float stateTimer;
        float stealCooldown;
        float damageCooldown;
        float syncTimer;
        bool carryingFuel;

        public void Configure(Vector3 nest)
        {
            nestPosition = nest;
            patrolTarget = nest + Vector3.right * 3f;
            networkTarget = transform.position;
        }

        void Update()
        {
            if (!PrototypeState.ExpeditionStarted || PrototypeState.IsFinished) return;
            NetworkManager manager = NetworkManager.Singleton;
            bool networked = manager != null && manager.IsListening;
            if (!networked || manager.IsServer)
            {
                Simulate(Time.deltaTime);
                if (networked && (syncTimer -= Time.deltaTime) <= 0f)
                {
                    syncTimer = 0.08f;
                    NetworkPlayerAvatar.LocalInstance?.BroadcastMonsterState(transform.position, transform.rotation, state, carryingFuel);
                }
            }
            else transform.position = Vector3.Lerp(transform.position, networkTarget, 14f * Time.deltaTime);
        }

        void Simulate(float deltaTime)
        {
            FindFuelCell();
            stateTimer -= deltaTime;
            stealCooldown -= deltaTime;
            damageCooldown -= deltaTime;

            if (state == ThiefState.Frightened)
            {
                Vector3 away = (transform.position - frightSource).normalized;
                if (away.sqrMagnitude < 0.1f) away = Vector3.back;
                MoveTowards(transform.position + away * 5f, 5.5f, deltaTime);
                if (stateTimer <= 0f) state = ThiefState.Patrol;
                return;
            }

            TryDamagePlayer();

            if (carryingFuel)
            {
                state = ThiefState.Steal;
                MoveTowards(nestPosition, 3.7f, deltaTime);
                if (Vector3.Distance(transform.position, nestPosition) < 0.8f)
                {
                    carryingFuel = false;
                    fuelCell?.SetMonsterCarrier(transform, false);
                    stealCooldown = 5f;
                    state = ThiefState.Patrol;
                }
                return;
            }

            UpdateFuelBehavior(deltaTime);
        }

        void TryDamagePlayer()
        {
            if (damageCooldown > 0f) return;
            foreach (NetworkPlayerAvatar avatar in FindObjectsByType<NetworkPlayerAvatar>(FindObjectsSortMode.None))
            {
                if (avatar.IsDowned || Vector3.Distance(transform.position, avatar.transform.position) > 1.45f) continue;
                avatar.ServerApplyDamage(1);
                damageCooldown = 1.5f;
                return;
            }

            RocketRescue.Player.OfflinePlayerHealth offlineHealth = RocketRescue.Player.OfflinePlayerHealth.Instance;
            if (offlineHealth != null && offlineHealth.gameObject.activeInHierarchy &&
                !offlineHealth.IsDowned && Vector3.Distance(transform.position, offlineHealth.transform.position) <= 1.45f)
            {
                offlineHealth.Damage(1);
                damageCooldown = 1.5f;
            }
        }

        void UpdateFuelBehavior(float deltaTime)
        {
            if (fuelCell != null && !fuelCell.IsInstalled)
            {
                float distance = Vector3.Distance(transform.position, fuelCell.transform.position);
                if (fuelCell.IsCarried && distance < ChaseRange)
                {
                    if (distance < 1.35f && TryStealFromCarrier())
                    {
                        carryingFuel = true;
                        fuelCell.SetMonsterCarrier(transform, true);
                        state = ThiefState.Steal;
                    }
                    else
                    {
                        state = ThiefState.Chase;
                        MoveTowards(fuelCell.transform.position, ChaseSpeed, deltaTime);
                    }
                    return;
                }
                if (!fuelCell.IsCarried && stealCooldown <= 0f && distance < ChaseRange)
                {
                    state = distance < 1.35f ? ThiefState.Steal : ThiefState.Chase;
                    if (distance < 1.35f)
                    {
                        carryingFuel = true;
                        fuelCell.SetMonsterCarrier(transform, true);
                    }
                    else MoveTowards(fuelCell.transform.position, 3.8f, deltaTime);
                    return;
                }
            }

            state = ThiefState.Patrol;
            if (Vector3.Distance(transform.position, patrolTarget) < 0.6f)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                patrolTarget = nestPosition + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Random.Range(2f, 4.5f);
            }
            MoveTowards(patrolTarget, 2.2f, deltaTime);
        }

        bool TryStealFromCarrier()
        {
            if (fuelCell.TryGetPlayerCarrier(out NetworkPlayerAvatar networkCarrier))
            {
                NetworkPlayerAvatar.LocalInstance?.ServerStealModule(fuelCell, networkCarrier);
                return true;
            }
            if (fuelCell.TryGetOfflineCarrier(out RocketRescue.Interaction.PlayerInteractor offlineCarrier))
            {
                offlineCarrier.DropHeld(false);
                return true;
            }
            return false;
        }

        void FindFuelCell()
        {
            if (fuelCell != null) return;
            foreach (Carryable item in FindObjectsByType<Carryable>(FindObjectsSortMode.None))
                if (item.ModuleType == RocketModuleType.Fuel) fuelCell = item;
        }

        void MoveTowards(Vector3 target, float speed, float deltaTime)
        {
            target.y = transform.position.y;
            Vector3 direction = target - transform.position;
            if (direction.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 10f * deltaTime);
            transform.position += direction.normalized * Mathf.Min(speed * deltaTime, direction.magnitude);
        }

        public void Frighten(Vector3 source)
        {
            if (Vector3.Distance(source, transform.position) > 10f) return;
            if (carryingFuel)
            {
                carryingFuel = false;
                fuelCell?.SetMonsterCarrier(transform, false);
            }
            frightSource = source;
            state = ThiefState.Frightened;
            stateTimer = 4f;
            GameAudio.PlayMonster();
        }

        public void ApplyNetworkState(Vector3 position, Quaternion rotation, ThiefState newState, bool hasFuel)
        {
            networkTarget = position;
            transform.rotation = rotation;
            state = newState;
            carryingFuel = hasFuel;
            FindFuelCell();
            fuelCell?.SetMonsterCarrier(transform, hasFuel);
        }
    }
}
