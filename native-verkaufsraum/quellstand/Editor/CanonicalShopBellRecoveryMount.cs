using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;
using Object=UnityEngine.Object;

namespace Federfuchs.Native.Editor
{
    internal static class CanonicalShopBellRecoveryMount
    {
        const string Name="Tresenklingel · privat";
        const float Top=1.17f, Radius=.070f;
        static readonly Vector3 Local=new(.57f,Top,.22f);

        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||
                !PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))return false;
            var checkout=furnishings.Find("eg-checkout");
            if(!checkout||checkout.Find(Name)||Vector3.Distance(checkout.lossyScale,Vector3.one)>.001f||
                Quaternion.Angle(checkout.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(checkout.position,new Vector3(3.11127f,.175f,3.04056f))>.005f||
                !checkout.TryGetComponent<BoxCollider>(out var shell)||!shell.enabled||shell.isTrigger)return false;
            var view=checkout.Find(CanonicalShopCheckoutRecovery.Name);
            var prefab=view?PrefabUtility.GetCorrespondingObjectFromSource(view.gameObject):null;
            if(!prefab||!CanonicalShopCheckoutRecovery.IsPinnedSourcePath(AssetDatabase.GetAssetPath(prefab))||
                !HasVisibleTop(checkout,view))return false;

            var dir=Path.GetDirectoryName(checkout.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(dir))return false;
            var asset=dir+"/Shop recovery bell brass.mat";
            if(AssetDatabase.LoadMainAssetAtPath(asset))return false;
            Material brass=null;
            GameObject holder=null;
            bool materialSaved=false;
            try
            {
                brass=new Material(palette.shader){name="Tresenklingel · mattes Messing",color=new Color(.54f,.34f,.14f)};
                brass.SetFloat("_Metallic",.73f);brass.SetFloat("_Smoothness",.46f);
                AssetDatabase.CreateAsset(brass,asset);
                materialSaved=AssetDatabase.Contains(brass);
                if(!materialSaved)throw new InvalidOperationException("Bell material was not saved.");
                holder=new GameObject(Name);
                holder.transform.SetParent(checkout,false);
                holder.transform.localPosition=Local;
                holder.layer=checkout.gameObject.layer;
                Part("Fuß",PrimitiveType.Cylinder,.009f,new Vector3(.14f,.009f,.14f));
                Part("Klangkörper",PrimitiveType.Sphere,.032f,new Vector3(.118f,.048f,.118f));
                var plunger=Part("Drücker",PrimitiveType.Cylinder,.067f,new Vector3(.042f,.012f,.042f));
                var tap=holder.AddComponent<BoxCollider>();tap.center=Vector3.up*.039f;
                tap.size=new Vector3(.15f,.082f,.15f);tap.isTrigger=true;
                var audio=holder.AddComponent<AudioSource>();audio.playOnAwake=false;
                audio.spatialBlend=.84f;audio.minDistance=.5f;audio.maxDistance=4f;audio.rolloffMode=AudioRolloffMode.Linear;
                var use=holder.AddComponent<CanonicalShopBellRecoveryUse>();
                use.Source=audio;use.TapTarget=tap;use.Plunger=plunger;
                return true;
            }
            catch(Exception e)
            {
                if(holder)Object.DestroyImmediate(holder);
                if(materialSaved)AssetDatabase.DeleteAsset(asset);
                else if(brass)Object.DestroyImmediate(brass);
                Debug.LogWarning("Private Messingklingel nicht eingebaut: "+e.Message);
                return false;
            }

            Transform Part(string label,PrimitiveType type,float y,Vector3 scale)
            {
                var part=GameObject.CreatePrimitive(type);
                part.name=label;part.layer=holder.layer;part.transform.SetParent(holder.transform,false);
                part.transform.localPosition=Vector3.up*y;part.transform.localScale=scale;
                Object.DestroyImmediate(part.GetComponent<Collider>());
                part.GetComponent<MeshRenderer>().sharedMaterial=brass;
                return part.transform;
            }
        }

        static bool HasVisibleTop(Transform checkout,Transform view)
        {
            var probes=new[]{
                new Vector2(Local.x,Local.z),new Vector2(Local.x-Radius,Local.z),
                new Vector2(Local.x+Radius,Local.z),new Vector2(Local.x,Local.z-Radius),
                new Vector2(Local.x,Local.z+Radius)};
            var found=new bool[probes.Length];
            foreach(var filter in view.GetComponentsInChildren<MeshFilter>())
            {
                if(!filter.name.StartsWith("04",StringComparison.Ordinal)||
                   !filter.sharedMesh||!filter.sharedMesh.isReadable||
                   !filter.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||r.forceRenderingOff)continue;
                var matrix=checkout.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                var v=filter.sharedMesh.vertices; var t=filter.sharedMesh.triangles;
                for(int i=0;i<t.Length;i+=3)
                {
                    var a=matrix.MultiplyPoint3x4(v[t[i]]);
                    var b=matrix.MultiplyPoint3x4(v[t[i+1]]);
                    var c=matrix.MultiplyPoint3x4(v[t[i+2]]);
                    if(Mathf.Abs(a.y-Top)>.001f||Mathf.Abs(b.y-Top)>.001f||Mathf.Abs(c.y-Top)>.001f||
                       Vector3.Cross(b-a,c-a).y<.000001f)continue;
                    var aa=new Vector2(a.x,a.z);var bb=new Vector2(b.x,b.z);var cc=new Vector2(c.x,c.z);
                    for(int j=0;j<probes.Length;j++)
                        if(!found[j]&&Side(aa,bb,probes[j])<=.000001f&&Side(bb,cc,probes[j])<=.000001f&&
                           Side(cc,aa,probes[j])<=.000001f)found[j]=true;
                }
            }
            foreach(bool present in found)if(!present)return false;
            return true;
        }

        static float Side(Vector2 a,Vector2 b,Vector2 p)=>(b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);
    }
}
