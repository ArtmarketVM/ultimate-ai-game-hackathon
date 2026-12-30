using UnityEngine;

namespace RocketRescue.World
{
    public sealed class MeteorImpactBurst : MonoBehaviour
    {
        Vector3[] velocities;
        Renderer[] renderers;
        float age;

        public void Initialize(Color color)
        {
            velocities = new Vector3[10];
            renderers = new Renderer[10];
            Material material = new(Shader.Find("Standard")) { color = color };
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 2.2f);
            for (int i = 0; i < velocities.Length; i++)
            {
                GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                shard.name = "Meteor Spark";
                shard.transform.SetParent(transform, false);
                shard.transform.localScale = Vector3.one * Random.Range(0.12f, 0.28f);
                Destroy(shard.GetComponent<Collider>());
                renderers[i] = shard.GetComponent<Renderer>();
                renderers[i].sharedMaterial = material;
                Vector2 circle = Random.insideUnitCircle.normalized;
                velocities[i] = new Vector3(circle.x * Random.Range(3f, 7f), Random.Range(3f, 8f), circle.y * Random.Range(3f, 7f));
            }
            Light flash = gameObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = color;
            flash.range = 9f;
            flash.intensity = 4f;
        }

        void Update()
        {
            age += Time.deltaTime;
            for (int i = 0; i < velocities.Length; i++)
            {
                Transform shard = renderers[i].transform;
                velocities[i] += Vector3.down * 13f * Time.deltaTime;
                shard.position += velocities[i] * Time.deltaTime;
                shard.localScale *= 1f - Time.deltaTime * 1.8f;
            }
            Light flash = GetComponent<Light>();
            if (flash != null) flash.intensity = Mathf.Lerp(4f, 0f, age / 0.8f);
            if (age >= 1.1f) Destroy(gameObject);
        }
    }
}
