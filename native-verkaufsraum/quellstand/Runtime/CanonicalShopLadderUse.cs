using UnityEngine;
using UnityEngine.SceneManagement;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native
{
    // Private local decorative ladder slide; does not provide climb, access or an avatar action.
    [DisallowMultipleComponent]
    public sealed class CanonicalShopLadderUse : MonoBehaviour
    {
        public BoxCollider Solid, TapTarget;
        public const float Travel=.38f;
        const float Speed=.56f, Padding=.004f, LookAhead=.042f;
        readonly Collider[] hits=new Collider[32];
        Vector3 home;
        float position,goal;
        bool ready,paused;
        public string Status {get;private set;}="";

        void Awake()
        {
            ready=Application.isPlaying&&PrivateVeroQualia.SceneEligible(gameObject.scene)&&
                Solid&&Solid.transform==transform&&!Solid.isTrigger&&Solid.enabled&&!Solid.attachedRigidbody&&
                TapTarget&&TapTarget.transform.parent==transform&&TapTarget.enabled&&TapTarget.isTrigger&&
                Vector3.Distance(transform.lossyScale,Vector3.one)<.001f&&
                Quaternion.Angle(transform.rotation,Quaternion.identity)<.01f;
            home=transform.localPosition;
            if(!ready&&TapTarget)TapTarget.enabled=false;
        }

        public bool TryUse(TouchWalk walk,Collider touched)
        {
            if(!ready||!isActiveAndEnabled||!walk||!walk.isActiveAndEnabled||!walk.View||
                !walk.View.isActiveAndEnabled||walk.View.orthographic||walk.gameObject.scene!=gameObject.scene||
                !TapTarget||!TapTarget.enabled||!TapTarget.isTrigger||(touched!=TapTarget&&touched!=Solid)||
                (walk.View.transform.position-TapTarget.ClosestPoint(walk.View.transform.position)).sqrMagnitude>3.61f)
                return false;
            float next=paused?goal:(goal==0f?Travel:0f);
            if(!ClearSweep(next))
            {
                // A late obstruction can block the parking side but leave the return side free.
                // Never force either direction into an occupied swept volume.
                float retreat=next==0f?Travel:0f;
                if(!paused||Mathf.Approximately(position,retreat)||!ClearSweep(retreat))
                {Status="Platz vor dem Regal machen.";return true;}
                next=retreat;
            }
            goal=next;paused=false;
            Status=goal>position?"Die Regalleiter gleitet zur Seite.":"Die Regalleiter gleitet zum ersten Anschlag.";
            return true;
        }

        void Update()
        {
            if(!ready||paused||position==goal)return;
            float step=Speed*Mathf.Min(Time.deltaTime,.04f);
            // Guard continuously just beyond the next step so a person entering the far end
            // of the aisle does not freeze a ladder that is still safely well away.
            if(!ClearSweep(Mathf.MoveTowards(position,goal,Mathf.Max(step,LookAhead))))
            {
                paused=true;Status="Leiter angehalten. Platz machen oder zum Zurückfahren erneut antippen.";return;
            }
            position=Mathf.MoveTowards(position,goal,step);
            transform.localPosition=home+Vector3.forward*position;
            Physics.SyncTransforms();
            if(position==goal)Status=goal>0f?"Regalleiter seitlich geparkt.":"Regalleiter am ersten Anschlag.";
        }

        bool ClearSweep(float next)
        {
            Physics.SyncTransforms();
            var scene=gameObject.scene.GetPhysicsScene();
            if(!scene.IsValid()||!Solid||!Solid.enabled||Solid.isTrigger||Solid.attachedRigidbody||
                Vector3.Distance(transform.lossyScale,Vector3.one)>.001f||
                Quaternion.Angle(transform.rotation,Quaternion.identity)>.01f)return false;
            // Box contains the entire slanted model; union spans every pose to the intended stop.
            var center=transform.TransformPoint(Solid.center)+Vector3.forward*((next-position)*.5f);
            var extent=Solid.size*.5f+Vector3.one*Padding+Vector3.forward*(Mathf.Abs(next-position)*.5f);
            int count=scene.OverlapBox(center,extent,hits,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
            if(count>=hits.Length)return false;
            for(int i=0;i<count;i++)if(hits[i]&&hits[i]!=Solid)return false;
            return true;
        }

        void OnDisable(){if(position!=goal)paused=true;}
        void OnApplicationPause(bool value){if(value&&position!=goal)paused=true;}
        void OnApplicationFocus(bool value){if(!value&&position!=goal)paused=true;}
    }
}
