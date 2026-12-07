using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // One scoped improvement: a brass task light should not look like the wooden counter.
    internal static class CanonicalShopLampFinishPass
    {
        internal const float TemperatureKelvin=2550f;
        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
               EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))
                return false;
            var lamp=furnishings.Find("eg-checkout/Lio · Messingleselampe");
            if(!lamp||!lamp.TryGetComponent<CanonicalShopLampRecoveryUse>(out var use)||!use.Light||!use.Shade)
                return false;
            var light=use.Light;
            var bulb=lamp.Find("Warmer Schirminnenrand");
            var point=lamp.Find("Enger Leselichtkreis");
            if(!bulb||!point||use.Shade.transform!=bulb||light.transform!=point||light.type!=LightType.Point||
               light.shadows!=LightShadows.None||light.range>.85f||light.range<=0f||
               light.enabled!=use.Shade.enabled||light.intensity<=0f||light.intensity>.36f)return false;
            var finish=new[]{"Messingfuß","Schaft","Schirm"}.Select(label=>{
                var node=lamp.Find(label);return node?node.GetComponent<MeshRenderer>():null;
            }).ToArray();
            if(finish.Any(r=>!r||r.sharedMaterial!=palette)||use.Shade.sharedMaterial!=palette)return false;
            var folder=Path.GetDirectoryName(furnishings.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var shadePath=folder+"/Shop Lio lamp frosted diffuser.mat";
            var fallbackPath=folder+"/Shop Lio lamp brass fallback.mat";
            if(AssetDatabase.LoadMainAssetAtPath(shadePath)||AssetDatabase.LoadMainAssetAtPath(fallbackPath))return false;
            var brass=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Shop profile matt-brass.mat");
            bool ownBrass=false,ownShade=false;
            Material shade=null,createdBrass=null;
            bool oldTemp=light.useColorTemperature;
            float oldNumber=light.colorTemperature;
            Color oldColor=light.color;
            try
            {
                if(!brass||brass.shader!=palette.shader)
                {
                    brass=createdBrass=new Material(palette.shader){name="Lios Leuchte · stumpfes Alt-Messing",color=new Color(.40f,.247f,.102f)};
                    brass.SetFloat("_Metallic",.73f);brass.SetFloat("_Smoothness",.27f);
                    AssetDatabase.CreateAsset(brass,fallbackPath);
                    ownBrass=AssetDatabase.Contains(brass);
                    if(!ownBrass)throw new InvalidOperationException("Fallback brass not saved.");
                }
                shade=new Material(palette.shader){name="Lios Leuchte · opalwarmer Diffusor",color=new Color(.68f,.53f,.36f)};
                shade.SetFloat("_Metallic",0f);shade.SetFloat("_Smoothness",.23f);
                shade.SetColor("_EmissionColor",new Color(.23f,.128f,.045f,1f));
                shade.EnableKeyword("_EMISSION");
                shade.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
                AssetDatabase.CreateAsset(shade,shadePath);
                ownShade=AssetDatabase.Contains(shade);
                if(!ownShade)throw new InvalidOperationException("Diffuser not saved.");
                foreach(var r in finish)r.sharedMaterial=brass;
                use.Shade.sharedMaterial=shade;
                // One 2550 K source only. Keep its tested range, intensity, shadow and touch coupling.
                light.color=Color.white;
                light.useColorTemperature=true;
                light.colorTemperature=TemperatureKelvin;
                return true;
            }
            catch(Exception e)
            {
                foreach(var r in finish)r.sharedMaterial=palette;
                use.Shade.sharedMaterial=palette;
                light.color=oldColor;light.useColorTemperature=oldTemp;light.colorTemperature=oldNumber;
                if(ownShade)AssetDatabase.DeleteAsset(shadePath);
                else if(shade)UnityEngine.Object.DestroyImmediate(shade);
                if(ownBrass)AssetDatabase.DeleteAsset(fallbackPath);
                else if(createdBrass)UnityEngine.Object.DestroyImmediate(createdBrass);
                Debug.LogWarning("Lios Lampenmaterial nicht angebunden: "+e.Message);
                return false;
            }
        }
    }
}
