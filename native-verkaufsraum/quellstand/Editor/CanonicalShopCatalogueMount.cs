using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;
using Object=UnityEngine.Object;

namespace Federfuchs.Native.Editor
{
    internal static class CanonicalShopCatalogueMount
    {
        internal const string Label="Westregal · Drei Lesehinweise";
        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))
                return false;
            var shelf=furnishings.Find("eg-shop-west-bookshelf");
            if(!shelf||shelf.Find(Label)||Vector3.Distance(shelf.position,new Vector3(-12.1f,.175f,5.2f))>.005f||
                Quaternion.Angle(shelf.rotation,Quaternion.identity)>.01f||Vector3.Distance(shelf.lossyScale,Vector3.one)>.001f)
                return false;
            var hull=shelf.GetComponentsInChildren<BoxCollider>(false).Where(c=>c.enabled&&!c.isTrigger&&
                Mathf.Abs(c.bounds.max.x+11.8775f)<.005f&&c.bounds.size.z>2f).ToArray();
            if(hull.Length!=1)return false;
            var picked=new Renderer[3];var z=new[]{-.875f,-.769f,-.557f};
            for(int i=0;i<z.Length;i++)
            {
                var book=shelf.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name=="Buchrücken"&&r.enabled&&!r.forceRenderingOff&&
                    Mathf.Abs(shelf.InverseTransformPoint(r.bounds.center).z-z[i])<.001f&&
                    Mathf.Abs(r.bounds.min.y-(shelf.position.y+.693f))<.002f).ToArray();
                if(book.Length!=1||book[0].bounds.max.x>hull[0].bounds.max.x-.030f||book[0].bounds.max.y>1.13f)return false;
                picked[i]=book[0];
            }
            var folder=Path.GetDirectoryName(furnishings.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var file=folder+"/Westregal catalogue brass.mat";if(AssetDatabase.LoadMainAssetAtPath(file))return false;
            var brass=new Material(palette.shader){name="Westregal · Messingmarken",color=new Color(.57f,.37f,.14f)};
            brass.SetFloat("_Metallic",.67f);brass.SetFloat("_Smoothness",.32f);
            GameObject holder=null;
            try
            {
                AssetDatabase.CreateAsset(brass,file);
                if(!AssetDatabase.Contains(brass))throw new InvalidOperationException("Book label asset missing.");
                holder=new GameObject(Label);holder.transform.SetParent(shelf,false);
                var use=holder.AddComponent<CanonicalShopShelfCatalogue>();use.Entries=new BoxCollider[picked.Length];
                for(int i=0;i<picked.Length;i++)
                {
                    var b=picked[i].bounds;var zone=new GameObject("Lesehinweis "+(i+1));zone.transform.SetParent(holder.transform,false);
                    zone.transform.position=new Vector3(hull[0].bounds.max.x+.034f,b.center.y+.062f,b.center.z);
                    var t=zone.AddComponent<BoxCollider>();t.size=new Vector3(.040f,.220f,.024f);t.isTrigger=true;use.Entries[i]=t;
                    for(int k=0;k<=i;k++)
                    {
                        var mark=GameObject.CreatePrimitive(PrimitiveType.Cube);mark.name="Messingmarke";mark.transform.SetParent(zone.transform,false);
                        mark.transform.position=new Vector3(b.max.x+.0026f,b.center.y+.010f-k*.012f,b.center.z);
                        mark.transform.localScale=new Vector3(.002f,.0038f,.024f);
                        Object.DestroyImmediate(mark.GetComponent<Collider>());
                        mark.GetComponent<Renderer>().sharedMaterial=brass;
                    }
                }
                return true;
            }
            catch(Exception e)
            {
                if(holder)Object.DestroyImmediate(holder);
                if(AssetDatabase.Contains(brass))AssetDatabase.DeleteAsset(file);else Object.DestroyImmediate(brass);
                Debug.LogWarning("Regal-Lesehinweise nicht montiert: "+e.Message);return false;
            }
        }
    }
}
