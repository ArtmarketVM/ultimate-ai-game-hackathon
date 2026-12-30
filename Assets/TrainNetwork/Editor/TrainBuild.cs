using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Train.Networking
{
    public static class TrainBuild
    {
        const string Folder = "Assets/TrainNetwork/";
        const string Scene = Folder + "Train.unity";

        [MenuItem("Train/Create network scene")]
        public static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var player = new GameObject("TrainPlayer", typeof(NetworkObject), typeof(TrainPlayer));
            var prefab = PrefabUtility.SaveAsPrefabAsset(player, Folder + "TrainPlayer.prefab");
            Object.DestroyImmediate(player);
            // Reimport with a persistent GlobalObjectId so NGO can calculate the prefab hash.
            AssetDatabase.ImportAsset(Folder + "TrainPlayer.prefab", ImportAssetOptions.ForceUpdate);
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "TrainPlayer.prefab");
            EditorUtility.SetDirty(prefab.GetComponent<NetworkObject>());
            AssetDatabase.SaveAssets();

            var room = new GameObject("TrainRoom").AddComponent<TrainRoom>();
            var serialized = new SerializedObject(room);
            serialized.FindProperty("playerPrefab").objectReferenceValue = prefab;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(new Vector3(0, 12, -8), Quaternion.Euler(55, 0, 0));
            camera.orthographic = true;
            camera.orthographicSize = 6;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.12f, 0.17f);
            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(55, -30, 0);
            EditorSceneManager.SaveScene(scene, Scene);
        }

        [MenuItem("Train/Build WebGL")]
        public static void WebGL()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "TrainPlayer.prefab");
            if (prefab == null || prefab.GetComponent<NetworkObject>().PrefabIdHash == 0)
                throw new System.InvalidOperationException("Create the network scene before building.");
            var report = BuildPipeline.BuildPlayer(new[] { Scene }, "Builds/Train",
                BuildTarget.WebGL, BuildOptions.None);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception(report.summary.result.ToString());
        }
    }
}
