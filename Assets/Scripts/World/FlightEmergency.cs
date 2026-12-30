using RocketRescue.Interaction;
using UnityEngine;

namespace RocketRescue.World
{
    public sealed class FlightFire : MonoBehaviour
    {
        Renderer fireRenderer;
        Transform[] flames;
        Light fireLight;

        void Awake()
        {
            fireRenderer = GetComponent<Renderer>();
            if (fireRenderer != null) fireRenderer.enabled = false;
            flames = new Transform[6];
            Material material = new(Shader.Find("Standard")) { color = new Color(1f, 0.22f, 0.03f) };
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(1f, 0.12f, 0.01f) * 2.5f);
            for (int i = 0; i < flames.Length; i++)
            {
                GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flame.name = "Engine Flame";
                flame.transform.SetParent(transform, false);
                flame.transform.localPosition = new Vector3((i % 3 - 1) * 0.38f, (i / 3) * 0.55f, (i % 2 == 0 ? -1f : 1f) * 0.22f);
                flame.transform.localScale = new Vector3(0.55f, 1.15f, 0.55f);
                Destroy(flame.GetComponent<Collider>());
                flame.GetComponent<Renderer>().sharedMaterial = material;
                flames[i] = flame.transform;
            }
            fireLight = gameObject.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1f, 0.28f, 0.04f);
            fireLight.range = 9f;
        }

        void Update()
        {
            bool visible = PrototypeState.FlightActive && PrototypeState.FireRemaining > 0;
            foreach (Transform flame in flames) flame.gameObject.SetActive(visible);
            fireLight.enabled = visible;
            if (visible)
            {
                float strength = 0.75f + PrototypeState.FireRemaining * 0.16f;
                fireLight.intensity = 2.2f + Mathf.Sin(Time.time * 17f) * 0.5f;
                for (int i = 0; i < flames.Length; i++)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * (8f + i) + i * 1.7f) * 0.22f;
                    flames[i].localScale = new Vector3(0.5f, 1.05f * pulse, 0.5f) * strength;
                }
            }
        }
    }

    public sealed class ExtinguisherStation : MonoBehaviour, IInteractable
    {
        Renderer stationRenderer;
        Color idleColor;

        public string Prompt => "[E] Take fire extinguisher";

        void Awake()
        {
            stationRenderer = GetComponentInChildren<Renderer>();
            if (stationRenderer != null) idleColor = stationRenderer.material.color;
        }

        public bool CanInteract(PlayerInteractor player) => PrototypeState.FlightActive && !player.HasExtinguisher;
        public void Interact(PlayerInteractor player) => player.GiveExtinguisher();
        public void SetHighlighted(bool highlighted)
        {
            if (stationRenderer != null)
                stationRenderer.material.color = highlighted ? Color.Lerp(idleColor, Color.white, 0.5f) : idleColor;
        }
    }
}
