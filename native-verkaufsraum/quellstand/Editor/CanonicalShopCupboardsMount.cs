using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;
using Object=UnityEngine.Object;

namespace Federfuchs.Native.Editor
{
    // Authoring-only mount, tied to the measured cupboard model. The inherited front tray and counter hull remain.
    internal static class CanonicalShopCupboardsMount
    {
        internal static bool TryMount(Transform checkout,Transform view,BoxCollider shell)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||!checkout||!view||view.parent!=checkout||
                !PrivateVeroQualia.SceneEligible(checkout.gameObject.scene)||checkout.GetComponent<CanonicalShopCupboardsUse>()||
                !shell||!shell.enabled||shell.isTrigger||shell.transform!=checkout||
                Vector3.Distance(shell.size,new Vector3(1.87f,1.17f,.98f))>.005f||
                Quaternion.Angle(checkout.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(checkout.lossyScale,Vector3.one)>.001f)return false;
            var source=PrefabUtility.GetCorrespondingObjectFromSource(view.gameObject);
            if(!source)return false;
            var path=AssetDatabase.GetAssetPath(source);
            if(!CanonicalShopCheckoutRecovery.IsCupboardSourcePath(path))return false;
            var mesh=view.GetComponentsInChildren<MeshFilter>(true);
            var expectedX=new[]{-.545f,-.185f,.185f,.545f};
            var measured=new List<(Transform panel,Transform handle,Bounds union,float x)>();
            for(int i=1;i<=4;i++)
            {
                if(!Exact("Personal · Fach "+i,out var panel,out var p)||
                    !Exact("Personal · Griff Fach "+i,out var handle,out var h)||
                    Vector3.Distance(p.size,new Vector3(.316f,.653f,.031f))>.004f||
                    Vector3.Distance(h.size,new Vector3(.105f,.017f,.014f))>.004f||
                    Mathf.Abs(p.center.y-.547f)>.003f||Mathf.Abs(p.center.z+.373f)>.003f||
                    Mathf.Abs(h.center.y-.782f)>.003f||Mathf.Abs(h.center.z+.394f)>.003f||
                    Mathf.Abs(h.center.x-p.center.x)>.003f)return false;
                p.Encapsulate(h);measured.Add((panel,handle,p,p.center.x));
            }
            measured.Sort((a,b)=>a.x.CompareTo(b.x));
            for(int i=0;i<4;i++)if(Mathf.Abs(measured[i].x-expectedX[i])>.004f)return false;

            var created=new List<GameObject>();
            CanonicalShopCupboardsUse use=null;
            bool mounted=false;
            try
            {
                var doors=new CanonicalShopCupboardsUse.Door[4];
                for(int i=0;i<doors.Length;i++)
                {
                    var (panel,handle,solidBounds,x)=measured[i];
                    // Same-side hinges retain positive clearance between adjacent full sweeps.
                    const float hingeSide=-1f;
                    var hinge=Node("Tresen · Schrankband "+(i+1),checkout,new Vector3(x+hingeSide*.158f,.547f,-.3885f));
                    var body=Node("Tresen · physischer Schrankflügel",hinge,solidBounds.center-hinge.localPosition);
                    var solid=body.gameObject.AddComponent<BoxCollider>();solid.size=solidBounds.size;
                    float staffFace=shell.center.z-shell.size.z*.5f;
                    var clickZone=Node("Tresen · Schrankgriff antippen "+(i+1),checkout,new Vector3(x,.779f,staffFace-.023f));
                    var tap=clickZone.gameObject.AddComponent<BoxCollider>();
                    tap.isTrigger=true;tap.size=new Vector3(.227f,.096f,.051f);
                    doors[i]=new CanonicalShopCupboardsUse.Door{Hinge=hinge,Hull=solid,Tap=tap,
                        OpenDegrees=-hingeSide*65f,Pieces=new[]{panel,handle}};
                }
                use=checkout.gameObject.AddComponent<CanonicalShopCupboardsUse>();
                use.Checkout=shell;use.Doors=doors;mounted=true;
                return true;
            }
            catch(Exception e)
            {
                Debug.LogWarning("Schrankfächer blieben deaktiviert: "+e.Message);
                return false;
            }
            finally
            {
                if(!mounted)
                {
                    if(use)Object.DestroyImmediate(use);
                    for(int i=created.Count-1;i>=0;i--)if(created[i])Object.DestroyImmediate(created[i]);
                }
            }

            Transform Node(string label,Transform parent,Vector3 point)
            {
                var o=new GameObject(label);created.Add(o);
                o.transform.SetParent(parent,false);o.transform.localPosition=point;
                return o.transform;
            }

            bool Exact(string label,out Transform part,out Bounds shape)
            {
                part=null;shape=default;
                var all=mesh.Where(m=>m.name==label).ToArray();
                if(all.Length!=1||!all[0].sharedMesh||!all[0].TryGetComponent<MeshRenderer>(out var r)||
                    !r.enabled||r.forceRenderingOff||!r.gameObject.activeInHierarchy)return false;
                part=r.transform;
                var bounds=all[0].sharedMesh.bounds;
                var matrix=checkout.worldToLocalMatrix*part.localToWorldMatrix;
                bool first=true;
                foreach(float x in new[]{bounds.min.x,bounds.max.x})
                foreach(float y in new[]{bounds.min.y,bounds.max.y})
                foreach(float z in new[]{bounds.min.z,bounds.max.z})
                {
                    var point=matrix.MultiplyPoint3x4(new Vector3(x,y,z));
                    if(!float.IsFinite(point.x)||!float.IsFinite(point.y)||!float.IsFinite(point.z))return false;
                    if(first){shape=new Bounds(point,Vector3.zero);first=false;}else shape.Encapsulate(point);
                }
                return true;
            }
        }
    }
}
