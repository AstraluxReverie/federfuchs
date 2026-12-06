using UnityEngine;
namespace Federfuchs.Native
{
    [DisallowMultipleComponent]
    public sealed class RoomObjectTouch : MonoBehaviour
    {
        public Camera View; public RoomActionRouter Router;
        public ReferenceRoomControls Controls; public RoomReadingInteraction Reader;
        const float Reach=3.4f, OcclusionTolerance=.12f;
        readonly RaycastHit[] rayBuffer=new RaycastHit[32];
        RoomHotspot picked; string hint; float hintUntil;
        Vector3 pickedLocal;
        Vector2 start; int finger=-1; bool dragging, mouseArmed;
        Vector2Int size;
        Rect lastSafe;
        float Unit=>Mathf.Clamp(Mathf.Min(Screen.width,Screen.height)/465f,.82f,2.4f);
        Rect Panel(){
            var s=Screen.safeArea;float u=Unit;
            float w=Mathf.Max(1f,Mathf.Min(s.width-24*u,372*u));
            return new Rect(s.center.x-w*.5f,Screen.height-s.yMin-68*u,w,58*u);
        }
        public bool Consumes(Vector2 p)=> (Reader && Reader.IsOpen) || ((picked || Router&&Router.Seat&&Router.Seat.ActiveSeat>=0) && Panel().Contains(new Vector2(p.x,Screen.height-p.y)));
        bool Blocked(Vector2 p)=>!Screen.safeArea.Contains(p)||Consumes(p)||(Controls&&Controls.Consumes(p));
        void ClearGesture(){finger=-1;dragging=false;mouseArmed=false;}
        void OnDisable(){picked=null;ClearGesture();}
        void OnApplicationFocus(bool focus){if(!focus)ClearGesture();}
        void OnApplicationPause(bool paused){if(paused)ClearGesture();}
        bool Self(Collider c)=>c.transform==transform||c.transform.IsChildOf(transform);
        void Select(Vector2 pt)
        {
            if (!View || !Router || Blocked(pt)) return;
            var ray=View.ScreenPointToRay(pt);
            var hits=rayBuffer;
            int count=Physics.RaycastNonAlloc(ray,hits,Reach,~0,QueryTriggerInteraction.Collide);
            if(count==hits.Length){hits=Physics.RaycastAll(ray,Reach,~0,QueryTriggerInteraction.Collide);count=hits.Length;}
            float solid=Reach,nearest=Reach,tightness=float.PositiveInfinity;
            RoomHotspot target=null;Vector3 location=Vector3.zero;
            for(int i=0;i<count;i++){
                var c=hits[i].collider;
                if(c&&!Self(c)&&!c.isTrigger)solid=Mathf.Min(solid,hits[i].distance);
            }
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];var c=hit.collider;
                if(!c||Self(c)||!c.isTrigger||hit.distance>solid+OcclusionTolerance)continue;
                var candidate=c.GetComponentInParent<RoomHotspot>();
                if (!candidate||!candidate.isActiveAndEnabled)continue;
                var extent=c.bounds.extents;
                float scale=extent.sqrMagnitude;
                float difference=hit.distance-nearest;
                // Prefer a small prop only when its hit is essentially tied
                // with a broad nearby furniture trigger, never through it.
                if(difference>.045f||(target&&Mathf.Abs(difference)<=.045f&&scale>=tightness))continue;
                target=candidate;nearest=hit.distance;tightness=scale;location=hit.point;
            }
            picked=target;
            if(picked)pickedLocal=picked.transform.InverseTransformPoint(location);
        }
        void Update()
        {
            var dimensions=new Vector2Int(Screen.width,Screen.height);var safe=Screen.safeArea;
            if(dimensions!=size||safe!=lastSafe){size=dimensions;lastSafe=safe;ClearGesture();}
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Reader && Reader.IsOpen) {ClearGesture();return;}
            if (Input.touchCount>1){ClearGesture();return;}
            if (Input.touchCount==1)
            {
                var t=Input.GetTouch(0);
                if (t.phase==TouchPhase.Began){finger=Blocked(t.position)?-1:t.fingerId;start=t.position;dragging=false;}
                if(t.fingerId!=finger)return;
                if(Vector2.Distance(start,t.position)>14*Unit)dragging=true;
                if (t.phase==TouchPhase.Ended){if(!dragging) Select(t.position); finger=-1;}
                if (t.phase==TouchPhase.Canceled) finger=-1;
            }
            else if(!Application.isMobilePlatform)
            {
                if (Input.GetMouseButtonDown(0)){start=Input.mousePosition;mouseArmed=!Blocked(start);dragging=false;}
                if(mouseArmed&&Vector2.Distance(start,(Vector2)Input.mousePosition)>14*Unit)dragging=true;
                if(Input.GetMouseButtonUp(0)){
                    if(mouseArmed&&!dragging) Select(Input.mousePosition);
                    mouseArmed=false;
                }
            }
#endif
            if(picked&&View){
                Vector3 world=picked.transform.TransformPoint(pickedLocal);
                Vector3 screen=View.WorldToViewportPoint(world);
                if(screen.z<=0f||screen.x<-.02f||screen.x>1.02f||screen.y<-.02f||screen.y>1.02f
                   ||(world-View.transform.position).sqrMagnitude>(Reach+.25f)*(Reach+.25f))picked=null;
            }
        }
        void Action(string action){if(Router){Router.Execute(action);hint=Router.LastStatus;hintUntil=Time.unscaledTime+3f;}picked=null;}
        void OnGUI()
        {
            if (Reader&&Reader.IsOpen)return;
            var r=Panel();var style=new GUIStyle(GUI.skin.button){wordWrap=true,fontSize=Mathf.RoundToInt(15*Unit)};
            if(picked)
            {
                if(string.IsNullOrEmpty(picked.ExtraAction))
                {if(GUI.Button(r,picked.Label,style)){Action(picked.Action);return;}}
                else
                {
                    float w=(r.width-4*Unit)*.5f;
                    if(GUI.Button(new Rect(r.x,r.y,w,r.height),picked.Label,style)){Action(picked.Action);return;}
                    if(GUI.Button(new Rect(r.xMax-w,r.y,w,r.height),picked.ExtraLabel,style)){Action(picked.ExtraAction);return;}
                }
            }
            else if(Router&&Router.Seat&&Router.Seat.ActiveSeat>=0){if(GUI.Button(r,"Aufstehen",style))Action("seat.stand");}
            else if(Time.unscaledTime<hintUntil&&!string.IsNullOrEmpty(hint))GUI.Label(r,hint);
        }
    }
}
