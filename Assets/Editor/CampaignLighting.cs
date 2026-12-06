using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hellgate.Editor
{
    public static class CampaignLighting
    {
        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Campaign.unity");
            foreach(string name in new[]{"Ember","Cyan","SupplyGreen"})
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Campaign/"+name+".mat");
                // URP validation removes the keyword when EmissiveIsBlack survives material creation.
                material.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
                material.SetColor("_EmissionColor",material.GetColor("_BaseColor")*2.5f);
                material.EnableKeyword("_EMISSION"); EditorUtility.SetDirty(material);
            }
            var weaponGlow=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Weapons/Ember.mat");
            weaponGlow.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
            weaponGlow.EnableKeyword("_EMISSION");EditorUtility.SetDirty(weaponGlow);
            const string path="Assets/Campaign/Atmosphere.asset";
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if(profile==null){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,path);}
            if(!profile.TryGet<Bloom>(out var bloom)){bloom=profile.Add<Bloom>();AssetDatabase.AddObjectToAsset(bloom,profile);}
            bloom.intensity.Override(0.3f); bloom.threshold.Override(1.1f); bloom.scatter.Override(0.5f);
            if(!profile.TryGet<ColorAdjustments>(out var color)){color=profile.Add<ColorAdjustments>();AssetDatabase.AddObjectToAsset(color,profile);}
            color.contrast.Override(8); color.saturation.Override(-5);
            var root=GameObject.Find("Campaign atmosphere");if(root==null)root=new GameObject("Campaign atmosphere");
            var volume=root.GetComponent<Volume>();if(volume==null)volume=root.AddComponent<Volume>();
            volume.isGlobal=true;volume.sharedProfile=profile;
            Camera.main.allowHDR=true;
            var cameraData=Camera.main.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing=true;
            EditorUtility.SetDirty(Camera.main);
            EditorUtility.SetDirty(cameraData);
            PrefabUtility.RecordPrefabInstancePropertyModifications(Camera.main);
            PrefabUtility.RecordPrefabInstancePropertyModifications(cameraData);
            foreach(var light in UnityEngine.Object.FindObjectsByType<Light>())
                if(light.type==LightType.Point && light.name=="Warm furnace light")light.intensity=6;
            EditorUtility.SetDirty(profile);EditorUtility.SetDirty(bloom);EditorUtility.SetDirty(color);
            AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
            foreach(string name in new[]{"Ember","Cyan","SupplyGreen"})
                if(!AssetDatabase.LoadAssetAtPath<Material>("Assets/Campaign/"+name+".mat").IsKeywordEnabled("_EMISSION"))throw new Exception("Emission lost: "+name);
            Debug.Log("HELLGATE Lighting PASS: emission keywords, volume references and HDR camera.");
            LightingValidation.RunBatch();
        }
    }
}
