using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Private authoring reconstruction. Retains the collider, Lio and the prior rendering as fallback.
    internal static class CanonicalShopCheckoutRecovery
    {
        internal const string Name="Verkaufsraum · geschwungener Tresen";
        internal const string Asset="Assets/Federfuchs/Art/PrivateCanonical/CanonicalShopCheckout-WalnutShallowRecovery.glb";
        internal const string CupboardAsset="Assets/Federfuchs/Art/PrivateCanonical/CanonicalShopCheckout-WalnutCupboardsStudy.glb";
        internal const string GrainAsset="Assets/Federfuchs/Art/PrivateCanonical/CanonicalShopCheckout-WalnutCupboardsGrainStudy.glb";
        const string GrainDigest="a8f9be20ca3eb636d597b551cea70bf7163aa2219c4329cafac8d3e064b6fe45";
        const string CupboardDigest="d3c2cc095a55719e6eeae3bc1b246220f94c1f34889ccf305787ecd4391d8773";
        const string Digest="ee86fcc5b9aa5718ad97249670e7fe0d885d60ace1b57ef4ac554785066ef6b7";

        internal static bool IsPinnedSourcePath(string path)=>path==Asset||IsCupboardSourcePath(path);
        internal static bool IsCupboardSourcePath(string path)=>path==CupboardAsset||path==GrainAsset;

        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !furnishings || !palette || !palette.shader ||
                palette.shader.name!="Universal Render Pipeline/Lit" ||
                !PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))return false;
            var anchor=furnishings.Find("eg-checkout");
            if(!anchor || anchor.Find(Name) || !anchor.TryGetComponent<BoxCollider>(out var solid) ||
                !solid.enabled || solid.isTrigger || Quaternion.Angle(anchor.rotation,Quaternion.identity)>.01f ||
                Vector3.Distance(anchor.lossyScale,Vector3.one)>.001f ||
                Vector3.Distance(anchor.position,new Vector3(3.11127f,.175f,3.04056f))>.005f ||
                Vector3.Distance(solid.size,new Vector3(1.87f,1.17f,.98f))>.005f ||
                Vector3.Distance(solid.center,new Vector3(0f,.585f,0f))>.005f)return false;
            // A missing resident is not missing furniture. An existing resident is never moved,
            // removed, duplicated, or left on a replacement top that fails its clearance check.
            var residents=anchor.GetComponentsInChildren<LioResident>(true);
            if(residents.Length>1)return false;
            var resident=residents.SingleOrDefault();
            var old=anchor.Cast<Transform>().Where(t=>t.name.StartsWith("Checkout joinery ",StringComparison.Ordinal))
                .Select(t=>t.GetComponent<MeshRenderer>()).ToArray();
            if(old.Length<2||old.Any(r=>!r||!r.enabled||r.forceRenderingOff))return false;
            return TryMountPin(anchor,solid,resident,old,GrainAsset,GrainDigest,true)||
                TryMountPin(anchor,solid,resident,old,CupboardAsset,CupboardDigest,true)||
                TryMountPin(anchor,solid,resident,old,Asset,Digest,false);
        }

        static bool TryMountPin(Transform anchor,BoxCollider shell,LioResident resident,MeshRenderer[] old,string path,string digest,bool bindCupboards)
        {
            if(!File.Exists(path))return false;
            using(var sha=SHA256.Create())
            using(var bytes=File.OpenRead(path))
                if(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant()!=digest)return false;
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!prefab)return false;
            var instance=PrefabUtility.InstantiatePrefab(prefab,anchor) as GameObject;
            if(!instance)return false;
            var applied=false;
            try
            {
                instance.name=Name;
                instance.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                if(!CanonicalShopJoineryParts.HasAuthoredGroups(instance.transform)||
                   instance.GetComponentsInChildren<Collider>(true).Length!=0||
                   instance.GetComponentsInChildren<Animator>(true).Length!=0||
                   !LioTouchBounds.TryMeasure(instance.transform,out var box,2.50f))
                    return false;
                var expectedMin=new Vector3(-.915f,0,-.410f);
                var expectedMax=new Vector3(.915f,1.17f,.455f);
                if(!Near(box.min,expectedMin)||!Near(box.max,expectedMax))
                {
                    if(!Near(new Vector3(-box.max.x,box.min.y,-box.max.z),expectedMin)||
                       !Near(new Vector3(-box.min.x,box.max.y,-box.min.z),expectedMax))return false;
                    instance.transform.localRotation=Quaternion.Euler(0,180,0);
                }
                if(resident&&!SupportsExistingResident(anchor,instance.transform,resident))return false;
                if(bindCupboards&&!CanonicalShopCupboardsMount.TryMount(anchor,instance.transform,shell))return false;
                foreach(var renderer in old)renderer.forceRenderingOff=true;
                applied=true;
                return true;
            }
            finally
            {
                if(!applied)UnityEngine.Object.DestroyImmediate(instance);
            }
        }
        static bool SupportsExistingResident(Transform anchor,Transform view,LioResident resident)
        {
            if(resident.transform.parent!=anchor||resident.gameObject.scene!=anchor.gameObject.scene||
                !resident.gameObject.activeInHierarchy||
                Quaternion.Angle(resident.transform.localRotation,Quaternion.identity)>.01f||
                Vector3.Distance(resident.transform.localScale,Vector3.one)>.001f||
                !LioTouchBounds.TryMeasure(resident.transform,out var box))return false;
            box.center+=resident.transform.localPosition;
            const float top=1.17f;
            if(Mathf.Abs(box.min.y-top)>.008f)return false;
            // Conservatively require the original model and its attached book to still lie over
            // the actual timber top, not merely over the unchanged broad collision envelope.
            var probes=new Vector2[9];int count=0;
            foreach(float x in new[]{box.min.x,box.center.x,box.max.x})
            foreach(float z in new[]{box.min.z,box.center.z,box.max.z})
                probes[count++]=new Vector2(x,z);
            var found=new bool[probes.Length];
            foreach(var filter in view.GetComponentsInChildren<MeshFilter>(false))
            {
                if(!filter.name.StartsWith("04",StringComparison.Ordinal)||
                    !filter.sharedMesh||!filter.sharedMesh.isReadable||
                    !filter.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||r.forceRenderingOff)continue;
                var matrix=anchor.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                var v=filter.sharedMesh.vertices;var t=filter.sharedMesh.triangles;
                for(int i=0;i<t.Length;i+=3)
                {
                    var a=matrix.MultiplyPoint3x4(v[t[i]]);var b=matrix.MultiplyPoint3x4(v[t[i+1]]);var c=matrix.MultiplyPoint3x4(v[t[i+2]]);
                    if(Mathf.Abs(a.y-top)>.001f||Mathf.Abs(b.y-top)>.001f||Mathf.Abs(c.y-top)>.001f||
                        Vector3.Cross(b-a,c-a).y<.000001f)continue;
                    var aa=new Vector2(a.x,a.z);var bb=new Vector2(b.x,b.z);var cc=new Vector2(c.x,c.z);
                    for(int j=0;j<probes.Length;j++)
                        if(!found[j]&&Side(aa,bb,probes[j])<=.000001f&&Side(bb,cc,probes[j])<=.000001f&&
                            Side(cc,aa,probes[j])<=.000001f)found[j]=true;
                }
            }
            return found.All(x=>x);
        }
        static float Side(Vector2 a,Vector2 b,Vector2 p)=>(b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);
        static bool Near(Vector3 a,Vector3 b)=>Vector3.Distance(a,b)<.006f;
    }
}
