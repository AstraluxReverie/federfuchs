using System;
using System.Collections.Generic;
using UnityEngine;
using Federfuchs.Native.VeroQualia;
using Object=UnityEngine.Object;

namespace Federfuchs.Native
{
    // Private local touch interaction. No storage, remote action, or avatar grip.
    [DisallowMultipleComponent]
    public sealed class CanonicalShopCupboardsUse:MonoBehaviour
    {
        const float Reach=1.65f,Padding=.004f,Step=2f,Speed=110f;
        [Serializable] public sealed class Door
        {
            public Transform Hinge;
            public BoxCollider Hull,Tap;
            public Transform[] Pieces;
            public float OpenDegrees;
            [NonSerialized] internal Quaternion Rest;
            [NonSerialized] internal Vector3[] VisualPos;
            [NonSerialized] internal Quaternion[] VisualRot;
            [NonSerialized] internal float Angle;
            [NonSerialized] internal bool Open,Paused;
        }
        public BoxCollider Checkout;
        public Door[] Doors;
        public string Status{get;private set;}="";
        readonly Collider[] hits=new Collider[32];
        bool ready;
        static bool Unit(Transform x)=>x&&(x.lossyScale-Vector3.one).sqrMagnitude<1e-6f;
        static bool Finite(Vector3 x)=>float.IsFinite(x.x)&&float.IsFinite(x.y)&&float.IsFinite(x.z);
        bool Eligible()=>Application.isPlaying&&PrivateVeroQualia.SceneEligible(gameObject.scene)&&Checkout&&
            Checkout.enabled&&!Checkout.isTrigger&&Checkout.transform==transform&&Unit(transform);

        void Awake()
        {
            if(!Eligible()||Doors==null||Doors.Length!=4)return;
            var ids=new HashSet<Object>();
            foreach(var d in Doors)
            {
                if(d==null||!Unit(d.Hinge)||d.Hinge.parent!=transform||!d.Hull||!d.Tap||d.Hull==Checkout||d.Hull==d.Tap||
                    !d.Hull.enabled||!d.Tap.enabled||d.Hull.isTrigger||!d.Tap.isTrigger||d.Hull.transform==d.Hinge||
                    !d.Hull.transform.IsChildOf(d.Hinge)||!d.Tap.transform.IsChildOf(transform)||!Unit(d.Hull.transform)||
                    !float.IsFinite(d.OpenDegrees)||Mathf.Abs(Mathf.Abs(d.OpenDegrees)-65f)>.01f||
                    !Finite(d.Hull.size)||!Finite(d.Hull.center)||d.Hull.size.x<=0||d.Hull.size.y<=0||d.Hull.size.z<=0||
                    !ids.Add(d.Hinge)||!ids.Add(d.Hull)||!ids.Add(d.Tap)||d.Pieces==null||d.Pieces.Length!=2)return;
                d.Rest=d.Hinge.localRotation;d.VisualPos=new Vector3[2];d.VisualRot=new Quaternion[2];
                for(int i=0;i<2;i++)
                {
                    var p=d.Pieces[i];
                    if(!p||!p.IsChildOf(transform)||p.IsChildOf(d.Hinge)||!ids.Add(p))return;
                    d.VisualPos[i]=d.Hinge.InverseTransformPoint(p.position);
                    d.VisualRot[i]=Quaternion.Inverse(d.Hinge.rotation)*p.rotation;
                }
            }
            ready=true;
        }

        public bool TryUse(TouchWalk walk,Collider touched)
        {
            if(!ready||!isActiveAndEnabled||!Eligible()||!walk||!walk.isActiveAndEnabled||!walk.View||
                !walk.View.isActiveAndEnabled||walk.View.orthographic||walk.gameObject.scene!=gameObject.scene||!touched)return false;
            Vector3 eye=walk.View.transform.position;
            if(transform.InverseTransformPoint(eye).z>=Checkout.center.z-Checkout.size.z*.5f)return false;
            foreach(var d in Doors)
            {
                if(touched!=d.Tap&&touched!=d.Hull)continue;
                if(!d.Tap||!d.Tap.enabled||(touched.bounds.ClosestPoint(eye)-eye).sqrMagnitude>Reach*Reach)return false;
                bool opening=d.Paused?d.Open:!d.Open;
                if(!Clear(d,opening?d.OpenDegrees:0f)){Status="Bitte den Schwenkbereich freimachen.";return true;}
                d.Open=opening;d.Paused=false;Status=opening?"Schranktür öffnet.":"Schranktür schließt.";return true;
            }
            return false;
        }

        void Update()
        {
            if(!ready||!Eligible())return;
            foreach(var d in Doors)
            {
                float goal=d.Open?d.OpenDegrees:0f;
                if(d.Paused||d.Angle==goal)continue;
                float next=Mathf.MoveTowards(d.Angle,goal,Speed*Mathf.Min(Time.deltaTime,.04f));
                if(next==d.Angle)continue;
                // Tap preflights the full arc. Each motion tick still checks its own padded swept interval.
                if(!Clear(d,next)){d.Paused=true;Status="Angehalten. Platz machen und erneut antippen.";continue;}
                d.Angle=next;
                d.Hinge.localRotation=d.Rest*Quaternion.AngleAxis(d.Angle,Vector3.up);
                for(int i=0;i<2;i++)
                    d.Pieces[i].SetPositionAndRotation(d.Hinge.TransformPoint(d.VisualPos[i]),d.Hinge.rotation*d.VisualRot[i]);
                Physics.SyncTransforms();
                if(d.Angle==goal)Status=d.Open?"Schranktür geöffnet.":"Schranktür geschlossen.";
            }
        }

        bool Clear(Door d,float goal)
        {
            if(!Unit(d.Hinge)||!d.Hull||!d.Hull.enabled||d.Hull.isTrigger||!Unit(d.Hull.transform)||
                d.Pieces==null||d.Pieces.Length!=2||!d.Pieces[0]||!d.Pieces[1])return false;
            var stage=gameObject.scene.GetPhysicsScene();if(!stage.IsValid())return false;
            Physics.SyncTransforms();
            Vector3 center=d.Hull.transform.TransformPoint(d.Hull.center),half=d.Hull.size*.5f;
            float radius=(center-d.Hinge.position).magnitude+half.magnitude;
            int n=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(goal-d.Angle)/Step));
            half+=Vector3.one*(Padding+radius*Mathf.Deg2Rad*Mathf.Abs(goal-d.Angle)/(2*n));
            for(int i=0;i<=n;i++)
            {
                var wanted=transform.rotation*d.Rest*Quaternion.AngleAxis(Mathf.Lerp(d.Angle,goal,i/(float)n),Vector3.up);
                var delta=wanted*Quaternion.Inverse(d.Hinge.rotation);
                int count=stage.OverlapBox(d.Hinge.position+delta*(center-d.Hinge.position),half,hits,
                    delta*d.Hull.transform.rotation,~0,QueryTriggerInteraction.Ignore);
                if(count>=hits.Length)return false;
                // Only the measured main cabinet proxy and this door's own moving solid are expected intersections.
                for(int j=0;j<count;j++)if(hits[j]&&hits[j]!=d.Hull&&hits[j]!=Checkout)return false;
            }
            return true;
        }

        void PauseMoving(){if(ready)foreach(var d in Doors)if(d.Angle!=(d.Open?d.OpenDegrees:0f))d.Paused=true;}
        void OnDisable()=>PauseMoving();
        void OnApplicationFocus(bool focus){if(!focus)PauseMoving();}
        void OnApplicationPause(bool paused){if(paused)PauseMoving();}
    }
}
