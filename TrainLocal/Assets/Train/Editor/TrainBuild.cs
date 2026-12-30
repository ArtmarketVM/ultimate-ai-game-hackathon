using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Train
{
    public static class TrainBuild
    {
        const string Path="Assets/Train/Carriage.unity";
        public static void Run()
        {
            RoundChecks.Run();
            if(!System.IO.File.Exists(Path))
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                new GameObject("Local Train").AddComponent<TrainGame>();
                var cam=new GameObject("Backdrop").AddComponent<Camera>();
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=Color.black;
                if(!EditorSceneManager.SaveScene(scene,Path)) throw new Exception("Scene save failed");
            }
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Path,true)};
            PlayerSettings.productName="Skydive Train";
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
            var report=BuildPipeline.BuildPlayer(new[]{Path},"Builds/WebGL",BuildTarget.WebGL,BuildOptions.None);
            Debug.Log("Train WebGL: "+report.summary.result);
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Train build failed");
        }
    }
}
