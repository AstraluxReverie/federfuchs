using UnityEngine;
namespace Federfuchs.Native
{
    // One room, offline. References are bound in the Unity editor by name.
    public sealed class ReferenceRoomControls : MonoBehaviour
    {
        public Light Ceiling, Sofa, Window, Hearth;
        public Transform Platter, ToneArm, Needle, CabinetDoorLeft, CabinetDoorRight;
        public Transform[] Flames;
        public AudioSource Music;
        public AudioClip[] Tracks;
        public RecordLidInteraction Lid;
        private const int SelectableRecords = 5;
        private const float RecordSurface = .0048f; // actual exported disc top is platter + .004 m
        private const float NeedleLift = .013f;
        public string[] Titles = {"Foxtrott","Gleiten","Jazz","Morgen","Nacht","Walzer"};
        bool expanded, burning=true, playing, doorsOpen=true;
        float fuel=1f, ember=.20f, cue;
        int track;
        bool audioPaused;
        float platterSpeed;
        Quaternion rest, leftOpen, rightOpen; Vector3[] scale;
        Vector3 restStylusOffset;
        bool hasStylusGeometry;
        void Awake()
        {
            if(!Lid)Lid=GetComponent<RecordLidInteraction>();
            if(ToneArm)
            {
                rest=ToneArm.rotation;
                if(Needle&&Platter)
                {
                    restStylusOffset=Needle.position-ToneArm.position;
                    hasStylusGeometry=Vector3.ProjectOnPlane(restStylusOffset,Vector3.up).sqrMagnitude>.0001f;
                }
            }
            if(CabinetDoorLeft)leftOpen=CabinetDoorLeft.localRotation;
            if(CabinetDoorRight)rightOpen=CabinetDoorRight.localRotation;
            if(Flames==null)Flames=new Transform[0];
            scale=new Vector3[Flames.Length];
            for(int i=0;i<Flames.Length;i++)if(Flames[i])scale[i]=Flames[i].localScale;
            if(!HasTrack(track))track=FindNextTrack(-1);
            PoseNeedle(0f);
        }
        void Update()
        {
            float t=Time.time,dt=Time.deltaTime;
            if(CabinetDoorLeft)CabinetDoorLeft.localRotation=Quaternion.RotateTowards(CabinetDoorLeft.localRotation,doorsOpen?leftOpen:Quaternion.identity,120f*dt);
            if(CabinetDoorRight)CabinetDoorRight.localRotation=Quaternion.RotateTowards(CabinetDoorRight.localRotation,doorsOpen?rightOpen:Quaternion.identity,120f*dt);
            if(burning){fuel=Mathf.Max(0,fuel-dt*.005f);if(fuel<=0){burning=false;ember=.34f;}}
            else ember=Mathf.MoveTowards(ember,0,dt*.025f);
            float strength=burning?(.63f+.24f*fuel)*(.88f+.09f*Mathf.Sin(t*10)+.03f*Mathf.Sin(t*21)):ember*.25f;
            if(Hearth){Hearth.intensity=2.8f*strength;Hearth.enabled=strength>.008f;}
            for(int i=0;i<Flames.Length;i++)
            {
                var f=Flames[i];if(!f)continue;
                if(f.gameObject.activeSelf!=burning)f.gameObject.SetActive(burning);
                if(burning)
                {
                    float tip=1f+.19f*Mathf.Sin(t*(7f+(i%5)*.51f)+i*2.39f)
                                +.07f*Mathf.Sin(t*14.1f+i*.41f);
                    var baseScale=scale[i];
                    f.localScale=new Vector3(baseScale.x*(.97f+.07f*Mathf.Sin(t*7.7f+i)),baseScale.y*tip,baseScale.z);
                }
            }
            // 33⅓ rpm = 200°/s, with a brief motor ramp rather than a step.
            platterSpeed=Mathf.MoveTowards(platterSpeed,playing?200f:0f,(playing?480f:640f)*dt);
            if(Platter&&platterSpeed>.001f)Platter.Rotate(Vector3.up,-platterSpeed*dt,Space.World);
            cue=Mathf.MoveTowards(cue,playing?1:0,dt*1.65f);
            PoseNeedle(Mathf.SmoothStep(0f,1f,cue));
        }

        void PoseNeedle(float progress)
        {
            if(!ToneArm)return;
            var yaw=Quaternion.AngleAxis(7f*progress,Vector3.up);
            if(!hasStylusGeometry||!Needle||!Platter){ToneArm.rotation=yaw*rest;return;}
            var swung=yaw*restStylusOffset;
            var horizontal=Vector3.ProjectOnPlane(swung,Vector3.up);
            if(horizontal.sqrMagnitude<.0001f){ToneArm.rotation=yaw*rest;return;}

            // Solve pitch from the true stylus position and platter plane.
            // Cross(up,needle) with a positive angle lowers the tip; the
            // previous inverse sign raised it further during playback.
            float length=swung.magnitude, angle=Mathf.Atan2(swung.y,horizontal.magnitude);
            float desiredY=Platter.position.y+RecordSurface+NeedleLift*(1f-progress)-ToneArm.position.y;
            float target=Mathf.Asin(Mathf.Clamp(desiredY/length,-1f,1f));
            float pitch=Mathf.Clamp((angle-target)*Mathf.Rad2Deg,-10f,10f);
            var tilt=Quaternion.AngleAxis(pitch,Vector3.Cross(Vector3.up,horizontal).normalized);
            ToneArm.rotation=tilt*yaw*rest;
        }

        public bool CabinetSettled => CabinetDoorLeft&&CabinetDoorRight&&
            Quaternion.Angle(CabinetDoorLeft.localRotation,doorsOpen?leftOpen:Quaternion.identity)<.3f&&
            Quaternion.Angle(CabinetDoorRight.localRotation,doorsOpen?rightOpen:Quaternion.identity)<.3f;
        public bool IsPlaying => playing;
        private int TrackSlots=>Tracks==null?0:Mathf.Min(Tracks.Length,SelectableRecords);
        public int AvailableRecordCount
        {
            get
            {
                int playable=0;
                for(int i=0;i<TrackSlots;i++)if(HasTrack(i))playable++;
                return playable;
            }
        }
        public string CurrentTitle => !HasTrack(track)?"":
            Titles!=null&&track<Titles.Length&&!string.IsNullOrEmpty(Titles[track])?Titles[track]:
            Tracks[track].name;

        private bool HasTrack(int index)=>index>=0&&index<TrackSlots&&Tracks[index];

        private int FindNextTrack(int current)
        {
            for(int i=1,n=TrackSlots;i<=n;i++)
            {
                int next=(Mathf.Max(-1,current)+i)%n;
                if(HasTrack(next))return next;
            }
            return -1;
        }

        public bool TogglePlayback()
        {
            if(!Music)return false;
            if(playing)
            {
                Music.Pause();
                playing=false;
                audioPaused=true;
                return true;
            }
            if(!Lid)Lid=GetComponent<RecordLidInteraction>();
            if(Lid&&!Lid.IsOpenForPlayback)return false;
            if(!HasTrack(track))track=FindNextTrack(-1);
            if(!HasTrack(track))return false;
            var clip=Tracks[track];
            if(audioPaused&&Music.clip==clip)Music.UnPause();
            else
            {
                if(Music.clip!=clip)Music.clip=clip;
                Music.Play();
            }
            audioPaused=false;
            playing=true;
            return true;
        }

        public bool SelectRecord(int index)
        {
            if(!Music||!HasTrack(index)||index==track)return false;
            // Editing a paused playlist does not start it. Only changing
            // records clears the previously paused playhead.
            track=index;
            audioPaused=false;
            Music.Stop();
            Music.clip=Tracks[track];
            if(playing)Music.Play();
            return true;
        }

        public bool NextRecord()
        {
            int next=FindNextTrack(track);
            return next>=0&&SelectRecord(next);
        }
        public bool ToggleCabinet(){doorsOpen=!doorsOpen;return doorsOpen;}
        public bool AddWood(){if(fuel>=1.69f)return false;fuel=Mathf.Min(1.7f,fuel+.62f);return true;}
        public void SetFire(bool next){if(next==burning)return;burning=next;if(burning)fuel=Mathf.Max(.45f,fuel);else ember=.40f;}
        public bool ToggleFire(){SetFire(!burning);return burning;}
        public bool UseObjectControls;
        float Unit=>Mathf.Clamp(Mathf.Min(Screen.width,Screen.height)/465f,.82f,2.4f);
        public bool Consumes(Vector2 p)
        {
            if (UseObjectControls)return false;
            Rect s=Screen.safeArea;
            return p.x>=s.x&&p.x<s.x+190*Unit&&p.y>s.yMax-(expanded?445:58)*Unit;
        }
        void OnGUI()
        {
            if (UseObjectControls)return;
            var s=Screen.safeArea;float u=Unit,x=s.x+8*u,y=Screen.height-s.yMax+8*u;
            var style=new GUIStyle(GUI.skin.button){fontSize=Mathf.RoundToInt(16*u)};
            bool Button(int i,string title)=>GUI.Button(new Rect(x,y+i*49*u,173*u,44*u),title,style);
            if(Button(0,expanded?"Schließen":"Licht · Kamin · Musik"))expanded=!expanded;
            if(!expanded)return;
            if(Button(1,"Deckenlampe")&&Ceiling)Ceiling.enabled=!Ceiling.enabled;
            if(Button(2,"Sofalampe")&&Sofa)Sofa.enabled=!Sofa.enabled;
            if(Button(3,"Fensterlampe")&&Window)Window.enabled=!Window.enabled;
            if(Button(4,"Holz nachlegen"))fuel=Mathf.Min(1.7f,fuel+.62f);
            if(Button(5,burning?"Feuer aus":"Feuer an")){burning=!burning;if(burning)fuel=Mathf.Max(.45f,fuel);else ember=.40f;}
            if(Button(6,playing?"Platte pausieren":"Platte abspielen"))TogglePlayback();
            if(Button(8,doorsOpen?"Schrank schließen":"Schrank öffnen"))doorsOpen=!doorsOpen;
            if(Button(7,AvailableRecordCount>0?"Platte: "+CurrentTitle:"Keine Testplatte"))NextRecord();
        }
    }
}
