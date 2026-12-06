using UnityEngine;
namespace Federfuchs.Native
{
    [DisallowMultipleComponent]
    public sealed class RoomSeatInteraction : MonoBehaviour
    {
        public TouchWalk Walk; public Camera View;
        public Transform RoomOrigin, RoomRight, RoomDepth;
        public int ActiveSeat {get; private set;} = -1;
        public string Status {get; private set;}="";
        static readonly Vector3[] Eyes={new(-1.597f,2.55f,1.21f),new(-.95f,5.90f,1.26f),new(.65f,4.55f,1.20f),new(1.37f,.94f,1.34f)};
        static readonly Vector3[] Aims={new(.48f,2.57f,.88f),new(-.32f,3.55f,.91f),new(2.346f,5.59f,1.15f),new(.67f,3.8f,1.05f)};
        Vector3 home; Quaternion pose; bool walkWasEnabled;
        public void Toggle(int index)
        {
            if(index<0||index>=Eyes.Length||!View||!Walk||!RoomOrigin||!RoomRight||!RoomDepth)return;
            if(ActiveSeat>=0){if(ActiveSeat==index)Stand();else Status="Erst aufstehen.";return;}
            var origin=RoomOrigin.position;var right=RoomRight.position-origin;var depth=RoomDepth.position-origin;
            Vector3 Point(Vector3 p)=>origin+right*p.x+depth*p.y+Vector3.up*p.z;
            var eye=Point(Eyes[index]);var aim=Point(Aims[index]);var view=View.transform;
            if(Vector3.ProjectOnPlane(Walk.transform.position-eye,Vector3.up).sqrMagnitude>1.35f*1.35f){Status="Geh zum Sitzplatz.";return;}
            if(!view.IsChildOf(Walk.transform))return;
            Physics.SyncTransforms();
            float t=Mathf.Tan(View.fieldOfView*Mathf.Deg2Rad*.5f);
            float radius=Mathf.Max(.078f,View.nearClipPlane*Mathf.Sqrt(1+t*t*(1+View.aspect*View.aspect))+.007f);
            bool Block(Collider c)=>c&&!c.transform.IsChildOf(Walk.transform)&&c.transform!=Walk.transform;
            foreach(var c in Physics.OverlapSphere(eye,radius,~0,QueryTriggerInteraction.Ignore))if(Block(c)){Status="Platz belegt.";return;}
            Vector3 dir=eye-view.position;
            if(dir.magnitude>.001f)
                foreach(var h in Physics.SphereCastAll(view.position,radius,dir.normalized,dir.magnitude,~0,QueryTriggerInteraction.Ignore))
                    if(Block(h.collider)){Status="Geh ein Stück zur Seite.";return;}
            home=view.localPosition;pose=view.localRotation;walkWasEnabled=Walk.enabled;
            ActiveSeat=index;Walk.enabled=false;view.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye,Vector3.up));
            Status="Sitzansicht geöffnet.";
        }
        public void Stand(){if(ActiveSeat<0)return;ActiveSeat=-1;if(View){View.transform.localPosition=home;View.transform.localRotation=pose;}if(Walk)Walk.enabled=walkWasEnabled;Status="Aufgestanden.";}
        void OnDisable()=>Stand();
    }
}
