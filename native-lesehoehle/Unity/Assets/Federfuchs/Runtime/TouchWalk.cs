using UnityEngine;
namespace Federfuchs.Native
{
    [RequireComponent(typeof(CharacterController)), DisallowMultipleComponent]
    public sealed class TouchWalk : MonoBehaviour
    {
        public Camera View;
        public RoomControls Controls;
        public ReferenceRoomControls ReferenceControls;
        CharacterController body;
        int walk = -1, look = -1, second = -1;
        Vector2 start, previous;
        float gap, pitch, fall;
        bool wide, rightMouse;
        void Awake(){ body=GetComponent<CharacterController>(); wide=Screen.width>Screen.height; if(View) pitch=Mathf.DeltaAngle(0f,View.transform.localEulerAngles.x); }
        void Clear(){ walk=look=second=-1; rightMouse=false; gap=0f; }
        void OnDisable()=>Clear();
        void OnApplicationFocus(bool focus){ if(!focus) Clear(); }
        void OnApplicationPause(bool paused){ if(paused) Clear(); }
        void Aim(Vector2 delta)
        {
            transform.Rotate(0,delta.x*.13f,0,Space.Self);
            pitch=Mathf.Clamp(pitch-delta.y*.13f,-72,72);
            if(View) View.transform.localRotation=Quaternion.Euler(pitch,0,0);
        }
        void Zoom(float step){ if(View) View.fieldOfView=Mathf.Clamp(View.fieldOfView-step,36,74); }
#if ENABLE_LEGACY_INPUT_MANAGER
        static bool Active(int id,out Touch touch)
        {
            for(int i=0;id>=0&&i<Input.touchCount;i++)
            {
                var t=Input.GetTouch(i);
                if(t.fingerId==id&&t.phase!=TouchPhase.Ended&&t.phase!=TouchPhase.Canceled){ touch=t; return true; }
            }
            touch=default; return false;
        }
        Vector2 Mobile()
        {
            if(!Active(walk,out _)) walk=-1;
            if(!Active(look,out _))
            {
                if(Active(second,out var remaining)){ look=second; previous=remaining.position; }
                else look=-1;
                second=-1; gap=0;
            }
            bool pinchEnded=second>=0&&!Active(second,out _);
            if(pinchEnded){ second=-1; gap=0; }
            for(int i=0;i<Input.touchCount;i++)
            {
                var t=Input.GetTouch(i);
                if(t.phase!=TouchPhase.Began||(Controls&&Controls.Consumes(t.position))||(ReferenceControls&&ReferenceControls.Consumes(t.position))) continue;
                if(t.position.x<Screen.width*.48f){ if(walk<0){ walk=t.fingerId; start=t.position; } }
                else if(look<0){ look=t.fingerId; previous=t.position; }
                else if(second<0) second=t.fingerId;
            }
            if(Active(look,out var a))
            {
                if(Active(second,out var b))
                {
                    float d=Vector2.Distance(a.position,b.position);
                    if(gap>8f&&d>8f) Zoom(Mathf.Log(d/gap)*42f);
                    gap=d;
                }
                else if(!pinchEnded&&a.phase==TouchPhase.Moved) Aim(a.position-previous);
                previous=a.position;
            }
            if(!Active(walk,out var move)) return Vector2.zero;
            var stick=Vector2.ClampMagnitude((move.position-start)/Mathf.Max(48,Screen.height*.15f),1);
            return stick.magnitude<.12f?Vector2.zero:stick;
        }
        Vector2 Desktop()
        {
            var mouse=(Vector2)Input.mousePosition;
            bool next=Input.GetMouseButton(1);
            if(next&&rightMouse) Aim(mouse-previous);
            rightMouse=next; previous=mouse;
            Zoom(Input.mouseScrollDelta.y*2.7f);
            float x=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
            float y=(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0);
            return Vector2.ClampMagnitude(new Vector2(x,y),1);
        }
#endif
        void Update()
        {
            bool landscape=Screen.width>Screen.height;
            if(landscape!=wide){ wide=landscape; Clear(); return; }
            Vector2 v=Vector2.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
            if(Input.touchCount>0){ rightMouse=false; v=Mobile(); }
            else { walk=look=second=-1; gap=0; v=Desktop(); }
#endif
            float total=Mathf.Min(Time.deltaTime,.06f);
            int steps=Mathf.Clamp(Mathf.CeilToInt(total/.012f),1,5);
            float dt=total/steps;
            Vector3 flat=(transform.right*v.x+transform.forward*v.y)*2.3f;
            for(int i=0;i<steps;i++)
            {
                fall=body.isGrounded&&fall<0?-1.6f:Mathf.Max(-24,fall+Physics.gravity.y*dt);
                body.Move((flat+Vector3.up*fall)*dt);
            }
        }
    }
}
