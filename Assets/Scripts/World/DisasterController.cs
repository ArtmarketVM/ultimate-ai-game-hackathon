using System.Collections.Generic;
using RocketRescue.Networking;
using RocketRescue.Player;
using Unity.Netcode;
using UnityEngine;
using RocketRescue.Audio;

namespace RocketRescue.World
{
    public enum DisasterStage { Calm, Alert, Storm, Collapse }

    public sealed class DisasterController : MonoBehaviour
    {
        sealed class PendingStrike
        {
            public Vector3 Position;
            public float TimeLeft;
            public GameObject Marker;
            public bool TargetsRocket;
        }

        static readonly Color[] AmbientColors =
        {
            new(0.35f, 0.48f, 0.62f), new(0.42f, 0.36f, 0.42f),
            new(0.38f, 0.22f, 0.24f), new(0.25f, 0.08f, 0.08f)
        };

        readonly List<PendingStrike> strikes = new();
        DisasterStage stage;
        float elapsed;
        float meteorTimer = 8f;
        float syncTimer;
        int rocketIntegrity = 3;

        public static DisasterController Instance { get; private set; }
        public DisasterStage Stage => stage;
        public int RocketIntegrity => rocketIntegrity;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (!PrototypeState.ExpeditionStarted) return;
            NetworkManager manager = NetworkManager.Singleton;
            bool networked = manager != null && manager.IsListening;
            bool authority = !networked || manager.IsServer;
            if (authority) SimulateAuthority(Time.deltaTime, networked);
            UpdateStrikes(Time.deltaTime, authority);
        }

        void SimulateAuthority(float deltaTime, bool networked)
        {
            if (PrototypeState.FlightActive || PrototypeState.IsFinished) return;
            elapsed += deltaTime;
            DisasterStage nextStage = (DisasterStage)Mathf.Clamp(Mathf.FloorToInt(elapsed / ExpeditionRules.StageSeconds), 0, 3);
            if (nextStage != stage)
            {
                stage = nextStage;
                ApplyStageVisuals();
            }

            if (networked && (syncTimer -= deltaTime) <= 0f)
            {
                syncTimer = 1f;
                NetworkPlayerAvatar.LocalInstance?.BroadcastDisasterState(stage, rocketIntegrity);
            }

            if (stage < DisasterStage.Alert) return;
            meteorTimer -= deltaTime;
            if (meteorTimer > 0f) return;
            meteorTimer = stage switch
            {
                DisasterStage.Alert => 10f,
                DisasterStage.Storm => 6f,
                _ => 3.5f
            };

            Vector3 position = RandomStrikePosition(out bool targetsRocket);
            CreateWarning(position, targetsRocket);
            if (networked) NetworkPlayerAvatar.LocalInstance?.BroadcastMeteorWarning(position, targetsRocket);
        }

        Vector3 RandomStrikePosition(out bool targetsRocket)
        {
            targetsRocket = stage == DisasterStage.Collapse && Random.value < 0.10f;
            if (targetsRocket)
                return new Vector3(Random.Range(-3f, 3f), 0.03f, Random.Range(10f, 16f));
            return new Vector3(Random.Range(-21f, 21f), 0.03f, Random.Range(-21f, 21f));
        }

        public void CreateWarning(Vector3 position, bool targetsRocket)
        {
            GameAudio.MeteorAt(position, true);
            GameObject marker = new("Meteor Warning");
            marker.transform.position = position;
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.transform.SetParent(marker.transform, false);
            marker.name = "Meteor Warning";
            disc.transform.localScale = new Vector3(4.5f, 0.04f, 4.5f);
            Collider markerCollider = disc.GetComponent<Collider>();
            if (markerCollider != null) Destroy(markerCollider);
            Renderer renderer = disc.GetComponent<Renderer>();
            renderer.material = new Material(Shader.Find("Standard"));
            Color warningColor = targetsRocket ? new Color(1f, 0.08f, 0.03f) : new Color(1f, 0.34f, 0.12f);
            renderer.material.color = warningColor;
            renderer.material.EnableKeyword("_EMISSION");
            renderer.material.SetColor("_EmissionColor", warningColor * 1.7f);
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "Warning Beam";
            beam.transform.SetParent(marker.transform, false);
            beam.transform.localPosition = Vector3.up * 2.5f;
            beam.transform.localScale = new Vector3(0.08f, 2.5f, 0.08f);
            Destroy(beam.GetComponent<Collider>());
            beam.GetComponent<Renderer>().sharedMaterial = renderer.material;
            strikes.Add(new PendingStrike { Position = position, TimeLeft = 2.2f, Marker = marker, TargetsRocket = targetsRocket });
        }

        void UpdateStrikes(float deltaTime, bool authority)
        {
            for (int i = strikes.Count - 1; i >= 0; i--)
            {
                PendingStrike strike = strikes[i];
                strike.TimeLeft -= deltaTime;
                if (strike.Marker != null)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 12f) * 0.15f;
                    Transform disc = strike.Marker.transform.GetChild(0);
                    disc.localScale = new Vector3(4.5f * pulse, 0.04f, 4.5f * pulse);
                }
                if (strike.TimeLeft > 0f) continue;

                if (strike.Marker != null) Destroy(strike.Marker);
                CreateImpactFlash(strike.Position);
                if (authority) ApplyImpactDamage(strike.Position, strike.TargetsRocket);
                strikes.RemoveAt(i);
            }
        }

        void ApplyImpactDamage(Vector3 position, bool targetsRocket)
        {
            foreach (NetworkPlayerAvatar avatar in FindObjectsByType<NetworkPlayerAvatar>(FindObjectsSortMode.None))
                if (!avatar.IsDowned && Vector3.Distance(position, avatar.transform.position) <= 2.7f)
                    avatar.ServerApplyDamage(1);

            OfflinePlayerHealth offline = OfflinePlayerHealth.Instance;
            if (offline != null && offline.gameObject.activeInHierarchy &&
                Vector3.Distance(position, offline.transform.position) <= 2.7f)
                offline.Damage(1);

            if (targetsRocket)
            {
                rocketIntegrity = Mathf.Max(0, rocketIntegrity - 1);
                if (rocketIntegrity == 0) PrototypeState.Fail();
            }
        }

        static void CreateImpactFlash(Vector3 position)
        {
            GameAudio.MeteorAt(position, false);
            GameObject burst = new("Meteor Impact Burst");
            burst.transform.position = position + Vector3.up * 0.25f;
            burst.AddComponent<MeteorImpactBurst>().Initialize(new Color(1f, 0.32f, 0.06f));
        }

        public void ApplyNetworkState(DisasterStage newStage, int integrity)
        {
            stage = newStage;
            rocketIntegrity = integrity;
            if (rocketIntegrity == 0) PrototypeState.Fail();
            ApplyStageVisuals();
        }

        void ApplyStageVisuals()
        {
            RenderSettings.ambientLight = AmbientColors[(int)stage];
            Color sky = stage switch
            {
                DisasterStage.Calm => new Color(0.19f, 0.3f, 0.47f),
                DisasterStage.Alert => new Color(0.32f, 0.23f, 0.34f),
                DisasterStage.Storm => new Color(0.34f, 0.14f, 0.18f),
                _ => new Color(0.18f, 0.03f, 0.04f)
            };
            foreach (Camera sceneCamera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                sceneCamera.backgroundColor = sky;
        }
    }
}
