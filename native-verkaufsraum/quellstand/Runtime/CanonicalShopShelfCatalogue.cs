using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native
{
    [DisallowMultipleComponent]
    public sealed class CanonicalShopShelfCatalogue:MonoBehaviour
    {
        public BoxCollider[] Entries;
        static readonly string[] Notes={"Der Gassenkartograf","Lichter über Buchhaim","Briefe aus dem Innenhof"};
        public bool TrySelect(TouchWalk walk,Collider picked,out string note)
        {
            note=null;
            if(!Application.isPlaying||!isActiveAndEnabled||!PrivateVeroQualia.SceneEligible(gameObject.scene)||
                Entries==null||Entries.Length!=Notes.Length||!walk||!walk.isActiveAndEnabled||
                walk.gameObject.scene!=gameObject.scene||!walk.View||!walk.View.isActiveAndEnabled||walk.View.orthographic||!picked)
                return false;
            foreach(var e in Entries)if(!e||!e.enabled||!e.isTrigger||e.transform.parent!=transform)return false;
            for(int i=0;i<Entries.Length;i++)
            {
                var hit=Entries[i];if(picked!=hit)continue;
                var d=walk.View.transform.position-hit.bounds.center;
                if(d.x<.23f||d.sqrMagnitude>1.7f*1.7f)return false;
                note=Notes[i];return true;
            }
            return false;
        }
    }
}
