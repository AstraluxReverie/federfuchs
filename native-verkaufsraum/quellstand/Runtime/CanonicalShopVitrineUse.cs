using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native
{
    // One local opening lid over a fixed manuscript. No pickup, persistence, or remote authority.
    [DisallowMultipleComponent]
    public sealed class CanonicalShopVitrineUse : MonoBehaviour
    {
        public BoxCollider TapTarget;
        public Transform Lid;
        public const float Angle=68f;
        const float Duration=.42f,Reach=1.55f;
        // Conservative envelope of every vertex through the 68-degree hinge arc, with guard.
        public static Bounds SweepBounds=>new Bounds(new Vector3(0f,.200f,0f),new Vector3(.180f,.132f,.132f));
        readonly Collider[] hits=new Collider[12];
        Quaternion rest;
        float phase;
        bool ready,open,paused;
        public string Status {get;private set;}="";

        void Awake()
        {
            ready=Application.isPlaying&&PrivateVeroQualia.SceneEligible(gameObject.scene)&&
                Lid&&Lid.parent==transform&&TapTarget&&TapTarget.transform.parent==transform&&
                TapTarget.isTrigger&&TapTarget.enabled&&
                Vector3.Distance(transform.lossyScale,Vector3.one)<.001f&&
                Quaternion.Angle(transform.rotation,Quaternion.identity)<.01f;
            if(ready)rest=Lid.localRotation;
            else if(TapTarget)TapTarget.enabled=false;
        }

        public bool TryUse(TouchWalk walk,Collider touched)
        {
            if(!ready||!isActiveAndEnabled||!walk||!walk.isActiveAndEnabled||!walk.View||
                !walk.View.isActiveAndEnabled||walk.View.orthographic||walk.gameObject.scene!=gameObject.scene||
                !TapTarget||!TapTarget.enabled||touched!=TapTarget||
                (walk.View.transform.position-TapTarget.bounds.center).sqrMagnitude>Reach*Reach)return false;
            if(!ClearSweep())
            {Status="Vor der Vitrine ist kein Platz zum Öffnen oder Schließen.";return true;}
            if(!paused)open=!open;
            paused=false;
            Status=open?"Die Glasvitrine öffnet sich.":"Die Glasvitrine schließt sich.";
            return true;
        }

        void Update()
        {
            float goal=open?1f:0f;
            if(!ready||paused||!Lid||phase==goal)return;
            if(!ClearSweep())
            {paused=true;Status="Vitrine angehalten. Platz machen und erneut antippen.";return;}
            phase=Mathf.MoveTowards(phase,goal,Mathf.Min(Time.deltaTime,.04f)/Duration);
            Lid.localRotation=rest*Quaternion.Euler(-Angle*Mathf.SmoothStep(0f,1f,phase),0f,0f);
            if(phase==goal)Status=open?"Raritätenvitrine geöffnet.":"Raritätenvitrine geschlossen.";
        }

        bool ClearSweep()
        {
            Physics.SyncTransforms();
            var scene=gameObject.scene.GetPhysicsScene();
            if(!scene.IsValid())return false;
            var bounds=SweepBounds;
            int count=scene.OverlapBox(transform.TransformPoint(bounds.center),bounds.extents,hits,
                transform.rotation,~0,QueryTriggerInteraction.Ignore);
            if(count>=hits.Length)return false;
            for(int i=0;i<count;i++)if(hits[i])return false;
            return true;
        }

        void OnDisable(){if(phase!=(open?1f:0f))paused=true;}
        void OnApplicationPause(bool value){if(value&&phase!=(open?1f:0f))paused=true;}
        void OnApplicationFocus(bool value){if(!value&&phase!=(open?1f:0f))paused=true;}
    }
}
