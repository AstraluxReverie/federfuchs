using System;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native
{
    // Shallow employee-side trays only. No item gripping or persistent storage.
    [DisallowMultipleComponent]
    public sealed class CanonicalShopDrawersUse : MonoBehaviour
    {
        public const float Travel=.080f;
        const float Duration=.32f, Reach=1.65f, Padding=.004f;
        [Serializable] public sealed class Front
        {
            public BoxCollider Hull, Tap;
            public Transform[] Pieces;
            [NonSerialized] internal Vector3 Closed;
            [NonSerialized] internal Vector3[] Rest;
            [NonSerialized] internal float Value;
            [NonSerialized] internal bool Reveal, Paused;
        }
        public BoxCollider Checkout;
        public Front[] Fronts;
        readonly Collider[] buffer=new Collider[32];
        bool ready;
        public string Status{get;private set;}="";

        void Awake()
        {
            ready=Application.isPlaying&&PrivateVeroQualia.SceneEligible(gameObject.scene)&&Checkout&&
                Checkout.enabled&&!Checkout.isTrigger&&Checkout.transform==transform&&
                Vector3.Distance(transform.lossyScale,Vector3.one)<.001f&&Fronts!=null&&Fronts.Length==4;
            if(ready)foreach(var f in Fronts)
            {
                if(f==null||!f.Hull||!f.Tap||f.Hull.isTrigger||!f.Tap.isTrigger||
                    f.Hull.transform.parent!=transform||f.Tap.transform.parent!=transform||f.Tap.transform==f.Hull.transform||
                    f.Pieces==null||f.Pieces.Length!=2)
                {ready=false;break;}
                f.Closed=f.Hull.transform.localPosition;
                f.Rest=new Vector3[f.Pieces.Length];
                for(int i=0;i<f.Pieces.Length;i++)
                {
                    if(!f.Pieces[i]||!f.Pieces[i].IsChildOf(transform)){ready=false;break;}
                    f.Rest[i]=f.Pieces[i].localPosition;
                }
                if(!ready)break;
            }
            if(!ready&&Fronts!=null)foreach(var f in Fronts)
            {
                if(f!=null&&f.Hull)f.Hull.enabled=false;
                if(f!=null&&f.Tap)f.Tap.enabled=false;
            }
        }

        public bool TryUse(TouchWalk walk,Collider touched)
        {
            if(!ready||!isActiveAndEnabled||!walk||!walk.isActiveAndEnabled||!walk.View||
                !walk.View.isActiveAndEnabled||walk.View.orthographic||walk.gameObject.scene!=gameObject.scene||
                !touched||transform.InverseTransformPoint(walk.View.transform.position).z>=-.49f)return false;
            foreach(var f in Fronts)
            {
                if(touched!=f.Tap&&touched!=f.Hull)continue;
                if((walk.View.transform.position-f.Tap.bounds.center).sqrMagnitude>Reach*Reach)return false;
                var next=f.Paused?f.Reveal:!f.Reveal;
                if(!ClearSweep(f,next?Travel:0)){Status="Platz hinter dem Tresen machen.";return true;}
                f.Reveal=next;f.Paused=false;
                Status=next?"Flache Schublade fährt aus.":"Flache Schublade fährt zurück.";
                return true;
            }
            return false;
        }

        void Update()
        {
            if(!ready)return;
            foreach(var f in Fronts)
            {
                float goal=f.Reveal?Travel:0;
                if(f.Paused||f.Value==goal)continue;
                if(!ClearSweep(f,goal))
                {f.Paused=true;Status="Angehalten. Platz machen und erneut antippen.";continue;}
                f.Value=Mathf.MoveTowards(f.Value,goal,Travel*Mathf.Min(Time.deltaTime,.04f)/Duration);
                float travelled=Travel*Mathf.SmoothStep(0,1,f.Value/Travel);
                var localShift=Vector3.back*travelled;
                var worldShift=transform.TransformVector(localShift);
                f.Hull.transform.localPosition=f.Closed+localShift;
                for(int i=0;i<f.Pieces.Length;i++)
                    f.Pieces[i].localPosition=f.Rest[i]+f.Pieces[i].parent.InverseTransformVector(worldShift);
                Physics.SyncTransforms();
                if(f.Value==goal)Status=f.Reveal?"Flache Schublade ausgezogen.":"Flache Schublade geschlossen.";
            }
        }

        bool ClearSweep(Front f,float goal)
        {
            Physics.SyncTransforms();
            var scene=gameObject.scene.GetPhysicsScene();
            if(!scene.IsValid())return false;
            float p=Travel*Mathf.SmoothStep(0,1,f.Value/Travel);
            var center=f.Closed+f.Hull.center+Vector3.back*((p+goal)*.5f);
            var half=f.Hull.size*.5f+Vector3.one*Padding+Vector3.forward*(Mathf.Abs(goal-p)*.5f);
            int count=scene.OverlapBox(transform.TransformPoint(center),half,buffer,transform.rotation,~0,QueryTriggerInteraction.Ignore);
            if(count>=buffer.Length)return false;
            // Keep the unchanged original broad counter proxy. Only this known hull
            // and the selected front are exempt; other fronts/people remain blockers.
            for(int i=0;i<count;i++)if(buffer[i]&&buffer[i]!=f.Hull&&buffer[i]!=Checkout)return false;
            return true;
        }

        void PauseMoving()
        {
            if(ready)foreach(var f in Fronts)if(f.Value!=(f.Reveal?Travel:0))f.Paused=true;
        }
        void OnDisable()=>PauseMoving();
        void OnApplicationFocus(bool focused){if(!focused)PauseMoving();}
        void OnApplicationPause(bool paused){if(paused)PauseMoving();}
    }
}
