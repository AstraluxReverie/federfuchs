using System;
using System.Collections.Generic;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native
{
    // Private local identity for the exact existing touch colliders, not a command interface.
    [DisallowMultipleComponent]
    public sealed class CanonicalShopObjectAnchors : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            public string Id;
            public Collider[] Targets;
        }
        public Entry[] Entries=Array.Empty<Entry>();

        public bool ValidateBindings()
        {
            if(!isActiveAndEnabled||!PrivateVeroQualia.SceneEligible(gameObject.scene)||Entries==null||Entries.Length==0)
                return false;
            var ids=new HashSet<string>(StringComparer.Ordinal);
            var colliders=new HashSet<Collider>();
            foreach(var e in Entries)
            {
                if(e==null||string.IsNullOrEmpty(e.Id)||!e.Id.StartsWith("eg.shop.",StringComparison.Ordinal)||
                    !ids.Add(e.Id)||e.Targets==null||e.Targets.Length==0)return false;
                foreach(var c in e.Targets)
                    if(!c||!c.enabled||!c.gameObject.activeInHierarchy||c.gameObject.scene!=gameObject.scene||
                        !c.transform.IsChildOf(transform)||!colliders.Add(c))return false;
            }
            return true;
        }

        public bool TryIdentify(Collider localHit,out string id)
        {
            id=null;
            if(!Application.isPlaying||!localHit||!localHit.enabled||!localHit.gameObject.activeInHierarchy||
                localHit.gameObject.scene!=gameObject.scene||!isActiveAndEnabled||
                !PrivateVeroQualia.SceneEligible(gameObject.scene)||Entries==null)return false;
            foreach(var e in Entries)
                if(e!=null&&e.Targets!=null&&Array.IndexOf(e.Targets,localHit)>=0)
                {
                    if(id!=null){id=null;return false;}
                    id=e.Id;
                }
            return !string.IsNullOrEmpty(id);
        }
    }
}
