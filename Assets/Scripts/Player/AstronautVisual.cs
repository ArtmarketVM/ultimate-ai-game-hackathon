using UnityEngine;

namespace RocketRescue.Player
{
    public static class AstronautVisual
    {
        const string ResourcePath = "Art/Characters/Astronaut";
        const float TargetHeight = 1.75f;

        public static GameObject Attach(Transform playerRoot)
        {
            if (playerRoot == null) return null;

            GameObject modelPrefab = Resources.Load<GameObject>(ResourcePath);
            if (modelPrefab == null)
            {
                Debug.LogWarning($"Astronaut model was not found at Resources/{ResourcePath}.");
                return null;
            }

            GameObject model = Object.Instantiate(modelPrefab, playerRoot);
            model.name = "Astronaut Model";
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            model.transform.localScale = Vector3.one;

            if (!TryGetBounds(model, out Bounds bounds) || bounds.size.y <= 0.001f)
                return model;

            float scale = TargetHeight / bounds.size.y;
            model.transform.localScale = Vector3.one * scale;

            if (TryGetBounds(model, out bounds))
                model.transform.position += Vector3.up * (playerRoot.position.y - bounds.min.y);

            model.AddComponent<AstronautAnimationDriver>().Initialize(playerRoot);

            return model;
        }

        static bool TryGetBounds(GameObject root, out Bounds bounds)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                bounds = default;
                return false;
            }

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return true;
        }
    }
}
