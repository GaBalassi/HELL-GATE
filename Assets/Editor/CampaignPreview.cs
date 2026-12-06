using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hellgate.Editor
{
    public static class CampaignPreview
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Campaign.unity");
            ShaderUtil.allowAsyncCompilation = false;
            typeof(RenderPipelineManager).GetMethod("TryPrepareRenderPipeline", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .Invoke(null, new object[] { GraphicsSettings.currentRenderPipeline });
            var enemy = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Ashbound.prefab"));
            enemy.transform.SetPositionAndRotation(new Vector3(-3, 0, 31), Quaternion.Euler(0, 180, 0));
            var ember = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Campaign/Ember.prefab"));
            ember.transform.position = new Vector3(4, 0, 36);
            Capture(new Vector3(0, 1.68f, 24), new Vector3(0, 1.5f, 34), "Logs/campaign-foundry.png");
            var arsenal = UnityEngine.Object.FindAnyObjectByType<Arsenal>();
            arsenal.UnlockShotgun();
            var boss = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Campaign/Warden.prefab"));
            boss.transform.SetPositionAndRotation(new Vector3(0, 0, 120), Quaternion.Euler(0, 180, 0));
            Capture(new Vector3(0, 1.68f, 111), new Vector3(0, 2, 120), "Logs/campaign-warden.png");
        }
        static void Capture(Vector3 position, Vector3 target, string path)
        {
            var camera = Camera.main; camera.transform.position = position; camera.transform.LookAt(target);
            var texture = new RenderTexture(1280, 720, 24);
            var request = new RenderPipeline.StandardRequest { destination = texture };
            RenderPipeline.SubmitRenderRequest(camera, request); RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = texture;
            var picture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); picture.Apply();
            File.WriteAllBytes(path, picture.EncodeToPNG()); RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(picture); UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
