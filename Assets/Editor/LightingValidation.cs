using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hellgate.Editor
{
    public static class LightingValidation
    {
        public static void RunBatch()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Campaign.unity");
            foreach (var path in new[] { "Assets/Campaign/Ember.mat", "Assets/Campaign/Cyan.mat", "Assets/Campaign/SupplyGreen.mat", "Assets/Materials/Weapons/Ember.mat" })
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                Require(material != null && material.shader != null && material.IsKeywordEnabled("_EMISSION"), "Missing emission: " + path);
                Require((material.globalIlluminationFlags & MaterialGlobalIlluminationFlags.EmissiveIsBlack) == 0, "Emission disabled: " + path);
            }
            var root = GameObject.Find("Campaign atmosphere");
            var volume = root != null ? root.GetComponent<Volume>() : null;
            Require(volume != null && volume.isGlobal && volume.weight > 0 && volume.sharedProfile != null, "Missing global atmosphere");
            Require(volume.sharedProfile.TryGet<Bloom>(out var bloom) && bloom.active && bloom.intensity.overrideState && bloom.intensity.value > 0, "Bloom inactive");
            Require(volume.sharedProfile.TryGet<ColorAdjustments>(out var color) && color.active, "Color adjustments inactive");
            Require(Camera.main != null && Camera.main.allowHDR && Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing, "Camera post-processing inactive");
            Debug.Log("HELLGATE Lighting PASS: emissive materials, global volume, bloom, color adjustments and HDR camera.");
            try { CampaignPreview.Run(); }
            finally { EditorSceneManager.OpenScene("Assets/Scenes/Campaign.unity"); }
            CampaignValidation.RunBatch();
        }
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
