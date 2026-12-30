using UnityEngine;

namespace RocketRescue.World
{
    public static class RuntimeModelVisual
    {
        public static GameObject Attach(Transform parent, string resourcePath, float targetHeight,
            float localFloorOffset = 0f)
        {
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                Debug.LogWarning($"Model was not found at Resources/{resourcePath}.");
                return null;
            }

            GameObject model = Object.Instantiate(prefab, parent);
            model.name = prefab.name + " Model";
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            model.transform.localScale = Vector3.one;

            if (!TryGetBounds(model, out Bounds bounds) || bounds.size.y <= 0.001f)
                return model;

            model.transform.localScale *= targetHeight / bounds.size.y;
            if (TryGetBounds(model, out bounds))
            {
                float desiredFloor = parent.TransformPoint(Vector3.up * localFloorOffset).y;
                model.transform.position += Vector3.up * (desiredFloor - bounds.min.y);
            }
            return model;
        }

        public static void HideRenderers(Transform root)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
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
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return true;
        }
    }
}
