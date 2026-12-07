using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    internal static class CanonicalShopDrawersMount
    {
        const string ViewName="Verkaufsraum · geschwungener Tresen";

        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||EditorApplication.isPlayingOrWillChangePlaymode||
                !PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))return false;
            var checkout=furnishings.Find("eg-checkout");
            if(!checkout||checkout.GetComponent<CanonicalShopDrawersUse>()||
                !checkout.TryGetComponent<BoxCollider>(out var shell)||!shell.enabled||shell.isTrigger||
                (shell.size-new Vector3(1.87f,1.17f,.98f)).sqrMagnitude>.000025f||
                Quaternion.Angle(checkout.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(checkout.lossyScale,Vector3.one)>.001f)return false;
            var view=checkout.Find(ViewName);
            var source=view?PrefabUtility.GetCorrespondingObjectFromSource(view.gameObject):null;
            if(!source)return false;
            var sourceAsset=AssetDatabase.GetAssetPath(source);
            if(!CanonicalShopCheckoutRecovery.IsPinnedSourcePath(sourceAsset))return false;
            if(!CanonicalShopJoineryParts.HasAuthoredGroups(view))return false;
            var pieces=new Transform[4][];
            var boxes=new Bounds[4];
            for(int i=0;i<4;i++)
            {
                if(!CanonicalShopJoineryParts.TryMeasure(view,"Personal · Lade "+(i+1),checkout,out var panel,out var p)||
                   !CanonicalShopJoineryParts.TryMeasure(view,"Personal · Griff "+(i+1),checkout,out var handle,out var h)||
                   Vector3.Distance(p.size,new Vector3(.326f,.147f,.098f))>.006f||
                   Vector3.Distance(h.size,new Vector3(.105f,.017f,.014f))>.006f||
                   Mathf.Abs(p.center.y-.99f)>.004f||Mathf.Abs(h.center.x-p.center.x)>.004f||
                   p.min.z>-.38f||Mathf.Abs(p.max.z+.2905f)>.004f||h.max.z>=p.min.z+.005f)return false;
                // Keep actual tray and handle within the unchanged outer hull even
                // at full extension. Exact geometry pin belongs to the checkout mount.
                if(Mathf.Min(p.min.z,h.min.z)-CanonicalShopDrawersUse.Travel<
                    shell.center.z-shell.size.z*.5f+.004f)return false;
                pieces[i]=new[]{panel,handle};
                boxes[i]=p; boxes[i].Encapsulate(h);
            }
            for(int i=0;i<4;i++)for(int j=i+1;j<4;j++)
                if(Mathf.Abs(boxes[i].center.x-boxes[j].center.x)-
                    (boxes[i].extents.x+boxes[j].extents.x)<.035f)return false;

            var fronts=new CanonicalShopDrawersUse.Front[4];
            for(int i=0;i<4;i++)
            {
                var physical=new GameObject("Tresen · flache Schubladenfront "+(i+1)).transform;
                physical.SetParent(checkout,false);
                physical.localPosition=boxes[i].center;
                var solid=physical.gameObject.AddComponent<BoxCollider>();solid.size=boxes[i].size;
                var aim=new GameObject("Tresen · Schubladengriff antippen").transform;
                aim.SetParent(checkout,false);
                // The old hull remains a little deeper than the rounded mesh;
                // Keep the touch surface stationary just beyond it on the staff side only.
                // A moving invisible trigger can otherwise obscure the lower cabinet tap.
                aim.localPosition=new Vector3(boxes[i].center.x,boxes[i].center.y,shell.center.z-shell.size.z*.5f-.020f);
                var tap=aim.gameObject.AddComponent<BoxCollider>();tap.isTrigger=true;
                tap.size=new Vector3(.30f,.11f,.052f);
                fronts[i]=new CanonicalShopDrawersUse.Front{Pieces=pieces[i],Hull=solid,Tap=tap};
            }
            var use=checkout.gameObject.AddComponent<CanonicalShopDrawersUse>();
            use.Checkout=shell;use.Fronts=fronts;
            return true;
        }

    }
}
