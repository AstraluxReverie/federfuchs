using System;
using System.Linq;
using UnityEngine;

namespace Federfuchs.Native.Editor
{
    // glTF node identity is stable; importers may unpack multi-material trays into submeshes or child renderers.
    internal static class CanonicalShopJoineryParts
    {
        static readonly string[] Names=new[]{"01 · umlaufender Sockel","02 · geschwungener Korpus","03 · Korpusabschluss",
            "04 · durchgehende Platte","05 · schmale Frontleiste"}.Concat(Enumerable.Range(1,4).SelectMany(i=>
            new[]{"Personal · Lade "+i,"Personal · Griff "+i,"Personal · Fach "+i,"Personal · Griff Fach "+i})).ToArray();

        internal static bool HasAuthoredGroups(Transform view)
        {
            if(!view)return false;
            var parts=view.GetComponentsInChildren<MeshFilter>(false);
            if(parts.Length<21||parts.Length>41)return false;
            foreach(string name in Names)if(!Owner(view,name))return false;
            foreach(var filter in parts)
            {
                if(!filter||!filter.sharedMesh||!filter.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||r.forceRenderingOff)
                    return false;
                var t=filter.transform;
                while(t&&t!=view&&!Names.Contains(t.name,StringComparer.Ordinal))t=t.parent;
                if(!t||t==view)return false;
            }
            return true;
        }

        static Transform Owner(Transform view,string key)
        {
            var matches=view.GetComponentsInChildren<Transform>(false).Where(t=>t.name==key&&
                t.GetComponentsInChildren<MeshFilter>(false).Length>0).ToArray();
            if(matches.Length==1)return matches[0];
            // If one importer repeats a name on a primitive child, choose only its common named ancestor.
            var roots=matches.Where(t=>matches.All(o=>o==t||o.IsChildOf(t))).ToArray();
            return roots.Length==1?roots[0]:null;
        }

        internal static bool TryMeasure(Transform view,string key,Transform basis,out Transform part,out Bounds shape)
        {
            part=Owner(view,key);shape=default;
            if(!part)return false;
            bool first=true;
            foreach(var filter in part.GetComponentsInChildren<MeshFilter>(false))
            {
                if(!filter.sharedMesh||!filter.TryGetComponent<MeshRenderer>(out var renderer)||
                    !renderer.enabled||renderer.forceRenderingOff)return false;
                var b=filter.sharedMesh.bounds;
                var matrix=basis.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                foreach(float x in new[]{b.min.x,b.max.x})
                foreach(float y in new[]{b.min.y,b.max.y})
                foreach(float z in new[]{b.min.z,b.max.z})
                {
                    var q=matrix.MultiplyPoint3x4(new Vector3(x,y,z));
                    if(!float.IsFinite(q.x)||!float.IsFinite(q.y)||!float.IsFinite(q.z))return false;
                    if(first){shape=new Bounds(q,Vector3.zero);first=false;}else shape.Encapsulate(q);
                }
            }
            return !first;
        }
    }
}
