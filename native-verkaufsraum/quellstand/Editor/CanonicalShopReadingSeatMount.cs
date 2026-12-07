using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // One visitor eye position on the existing olive chair. Not a Lio/Vero animation.
    internal static class CanonicalShopReadingSeatMount
    {
        internal const string Chair="eg-shop-left-reading-chair/Provisorisch · Olivgrüner Lesesessel";
        internal const string EyeName="Leseinsel · sitzende Blickposition";
        static readonly Vector3 LocalEye=new(0,1.235f,.022f),LocalApproach=new(0,0,.785f);
        const float BodyRadius=.22f,EyeSweep=.105f;

        internal static bool TryMount(Transform furnishings)
        {
            if(!furnishings||!PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene)||
               EditorApplication.isPlayingOrWillChangePlaymode)return false;
            var chair=furnishings.Find(Chair);
            var table=furnishings.Find("rough-shop-display/Provisorisch · Büchertisch");
            if(!chair||!table||chair.GetComponent<CanonicalSalonSeat>()||chair.Find(EyeName)||
               Vector3.Distance(chair.position,new Vector3(-7.50f,.175f,2.95f))>.005f||
               Vector3.Distance(chair.lossyScale,Vector3.one)>.001f||
               Quaternion.Angle(chair.rotation,Quaternion.identity)>.01f||
               !chair.TryGetComponent<BoxCollider>(out var solid)||!solid.enabled||solid.isTrigger||
               Vector3.Distance(solid.size,new Vector3(.81f,.92f,.772f))>.006f||
               !chair.Find("Abgerundetes Sitzkissen")||!chair.Find("Abgerundete Rückenpolsterung")||
               !table.TryGetComponent<BoxCollider>(out var tableHull)||!tableHull.enabled||tableHull.isTrigger)return false;
            var stage=furnishings.gameObject.scene.GetPhysicsScene();
            Physics.SyncTransforms();
            var step=chair.TransformPoint(LocalApproach);
            if(!stage.IsValid()||
               step.z-solid.bounds.max.z<BodyRadius+.065f||
               tableHull.bounds.min.z-step.z<BodyRadius+.065f)return false;
            var hits=new Collider[20];
            int count=stage.OverlapCapsule(step+Vector3.up*(BodyRadius+.015f),step+Vector3.up*(1.65f-BodyRadius+.015f),
                BodyRadius,hits,~0,QueryTriggerInteraction.Ignore);
            if(count>=hits.Length||hits.Take(count).Any(c=>c))return false;
            var a=step+Vector3.up*1.53f;
            var b=chair.TransformPoint(LocalEye);
            var offset=b-a;
            if(stage.SphereCast(a,EyeSweep,offset.normalized,out _,offset.magnitude,~0,QueryTriggerInteraction.Ignore)||
               b.y-solid.bounds.max.y<EyeSweep+.1f)return false;
            var gaze=new GameObject(EyeName).transform;gaze.SetParent(chair,false);
            var look=(table.position+Vector3.up*.92f)-b;
            gaze.SetLocalPositionAndRotation(LocalEye,Quaternion.LookRotation(look,Vector3.up));
            var seat=chair.gameObject.AddComponent<CanonicalSalonSeat>();
            seat.SeatCollider=solid;seat.EyeAnchor=gaze;seat.ReachMeters=1.10f;
            return true;
        }
    }
}
