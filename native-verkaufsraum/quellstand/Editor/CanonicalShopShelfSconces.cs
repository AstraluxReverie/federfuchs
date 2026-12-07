using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;
using Object=UnityEngine.Object;

namespace Federfuchs.Native.Editor
{
    // One warm shadowless spot per brass fixture, directly operable on the existing local touch route.
    internal static class CanonicalShopShelfSconces
    {
        internal const string Holder="Bücherwand · zwei schaltbare Messingleuchten";
        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))
                return false;
            var shelf=furnishings.Find("eg-shop-west-bookshelf");
            if(!shelf||shelf.Find(Holder)||Quaternion.Angle(shelf.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(shelf.position,new Vector3(-12.1f,.175f,5.20f))>.005f||
                Vector3.Distance(shelf.lossyScale,Vector3.one)>.001f)return false;
            var hulls=shelf.GetComponentsInChildren<BoxCollider>(false).Where(x=>x.enabled&&!x.isTrigger).ToArray();
            if(hulls.Length!=1||Mathf.Abs(hulls[0].bounds.max.x+11.8775f)>.006f)return false;
            string folder=Path.GetDirectoryName(furnishings.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var brass=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Shop profile matt-brass.mat");
            const string asset="Shop shelf sconce honeyed glass.mat";
            string dst=folder+"/"+asset;
            if(!brass||brass.shader!=palette.shader||AssetDatabase.LoadMainAssetAtPath(dst))return false;
            Material glass=null;GameObject parent=null;
            bool stored=false;
            try
            {
                glass=new Material(palette.shader){name="Bücherwand · honigfarbenes Schirmglas",color=new Color(.69f,.43f,.16f)};
                glass.SetFloat("_Smoothness",.27f);glass.SetColor("_EmissionColor",new Color(.39f,.185f,.056f));
                glass.EnableKeyword("_EMISSION");glass.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
                AssetDatabase.CreateAsset(glass,dst);
                stored=AssetDatabase.Contains(glass);
                if(!stored)throw new InvalidOperationException("No authored shade material.");
                parent=new GameObject(Holder);
                parent.transform.SetParent(shelf,false);
                foreach(var (label,z) in new[]{("eg-shop-shelf-lamp-south",-.82f),("eg-shop-shelf-lamp-north",.82f)})
                {
                    var mount=new GameObject(label).transform;
                    mount.SetParent(parent.transform,false);mount.localPosition=new Vector3(.218f,1.98f,z);
                    Part(mount,"Messingrücken",new Vector3(.009f,0,0),new Vector3(.031f,.115f,.074f),brass);
                    Part(mount,"Messingarm",new Vector3(.047f,.018f,0),new Vector3(.093f,.024f,.025f),brass);
                    Part(mount,"Messingkappe",new Vector3(.087f,.007f,0),new Vector3(.095f,.032f,.097f),brass);
                    var shade=Part(mount,"Opalschirm",new Vector3(.086f,-.044f,0),new Vector3(.072f,.067f,.077f),glass);
                    Part(mount,"Messingabschluss",new Vector3(.086f,-.083f,0),new Vector3(.084f,.018f,.089f),brass);
                    var point=new GameObject("Enger Lichtkegel").transform;
                    point.SetParent(mount,false);point.localPosition=new Vector3(.092f,-.083f,0);
                    point.localRotation=Quaternion.LookRotation(new Vector3(.16f,-.99f,0),Vector3.forward);
                    var light=point.gameObject.AddComponent<Light>();
                    light.type=LightType.Spot;light.spotAngle=47f;light.innerSpotAngle=29f;
                    light.intensity=.34f;light.range=1.48f;light.shadows=LightShadows.None;
                    light.useColorTemperature=true;light.colorTemperature=2450f;
                    var tap=mount.gameObject.AddComponent<BoxCollider>();tap.isTrigger=true;
                    tap.center=new Vector3(.101f,-.031f,0);tap.size=new Vector3(.105f,.215f,.160f);
                    var use=mount.gameObject.AddComponent<CanonicalShopLampRecoveryUse>();
                    use.TapTarget=tap;use.Light=light;use.Shade=shade;
                    // Keep the entire fixture and non-solid touch aid behind the capsule lane boundary.
                    foreach(var r in mount.GetComponentsInChildren<Renderer>(true))
                        if(r.bounds.max.x> -11.72f)throw new InvalidOperationException("Fixture intrudes into book aisle.");
                }
                return true;
            }
            catch(Exception e)
            {
                if(parent)Object.DestroyImmediate(parent);
                if(stored)AssetDatabase.DeleteAsset(dst);
                else if(glass)Object.DestroyImmediate(glass);
                Debug.LogWarning("Bücherwandleuchten nicht angebunden: "+e.Message);
                return false;
            }
        }

        static Renderer Part(Transform holder,string label,Vector3 at,Vector3 size,Material material)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name=label;obj.transform.SetParent(holder,false);
            obj.transform.localPosition=at;obj.transform.localScale=size;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            var renderer=obj.GetComponent<Renderer>();renderer.sharedMaterial=material;
            return renderer;
        }
    }
}
