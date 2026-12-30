using RocketRescue.Interaction;
using RocketRescue.Networking;
using RocketRescue.Player;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace RocketRescue.EditorTools
{
    public static class NetworkPlayerPrefabBuilder
    {
        public static void Build()
        {
            const string folder = "Assets/Resources";
            const string path = folder + "/NetworkPlayer.prefab";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Resources");

            GameObject root = new("Network Player");
            CharacterController character = root.AddComponent<CharacterController>();
            character.height = 1.8f;
            character.radius = 0.35f;
            character.center = new Vector3(0f, 0.9f, 0f);
            root.AddComponent<NetworkObject>();

            GameObject cameraObject = new("Player Camera");
            cameraObject.transform.SetParent(root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 75f;
            camera.enabled = false;
            cameraObject.AddComponent<AudioListener>().enabled = false;

            GameObject suit = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            suit.name = "Astronaut Suit";
            suit.transform.SetParent(root.transform, false);
            suit.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            suit.transform.localScale = new Vector3(0.72f, 0.88f, 0.72f);
            Object.DestroyImmediate(suit.GetComponent<Collider>());
            Material material = new(Shader.Find("Standard"));
            material.color = new Color(0.15f, 0.48f, 0.95f);
            suit.GetComponent<Renderer>().sharedMaterial = material;

            root.AddComponent<FirstPersonController>();
            root.AddComponent<PlayerInteractor>();
            root.AddComponent<NetworkPlayerAvatar>();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Created network player prefab at {path}");
        }
    }
}
