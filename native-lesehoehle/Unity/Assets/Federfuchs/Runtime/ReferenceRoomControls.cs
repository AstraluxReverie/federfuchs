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
        public string[] Titles = {"Foxtrott","Gleiten","Jazz","Morgen","Nacht","Walzer"};
        bool expanded, burning=true, playing, doorsOpen=true;
        float fuel=1f, ember=.20f, cue;
        int track;
        Quaternion rest, leftOpen, rightOpen; Vector3[] scale;
        void Awake()
        {
            if(ToneArm)rest=ToneArm.rotation;
            if(CabinetDoorLeft)leftOpen=CabinetDoorLeft.localRotation;
            if(CabinetDoorRight)rightOpen=CabinetDoorRight.localRotation;
            scale=new Vector3[Flames.Length];
            for(int i=0;i<Flames.Length;i++)scale[i]=Flames[i].localScale;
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
                var f=Flames[i];if(f.gameObject.activeSelf!=burning)f.gameObject.SetActive(burning);
                if(burning)
                {
                    float tip=1f+.19f*Mathf.Sin(t*(7f+(i%5)*.51f)+i*2.39f)
                                +.07f*Mathf.Sin(t*14.1f+i*.41f);
                    var baseScale=scale[i];
                    f.localScale=new Vector3(baseScale.x*(.97f+.07f*Mathf.Sin(t*7.7f+i)),baseScale.y*tip,baseScale.z);
                }
            }
            if(playing&&Platter)Platter.Rotate(Vector3.up,-200f*dt,Space.World);
            cue=Mathf.MoveTowards(cue,playing?1:0,dt*1.65f);
            if(ToneArm)
            {
                // Approximate approach curve, calibrated to visible tonearm pivot; no claim of measured stylus contact yet.
                var side=Needle?Vector3.Cross(Vector3.up,Needle.position-ToneArm.position).normalized:Vector3.right;
                ToneArm.rotation=Quaternion.AngleAxis(-3f*cue,side)*Quaternion.AngleAxis(7f*cue,Vector3.up)*rest;
            }
        }
        void Play()
        {
            playing=!playing;
            if(!Music||Tracks.Length==0)return;
            if(playing){if(Music.clip!=Tracks[track])Music.clip=Tracks[track];Music.Play();}
            else Music.Pause();
        }
        float Unit=>Mathf.Clamp(Mathf.Min(Screen.width,Screen.height)/465f,.82f,2.4f);
        public bool Consumes(Vector2 p)
        {
            Rect s=Screen.safeArea;
            return p.x>=s.x&&p.x<s.x+190*Unit&&p.y>s.yMax-(expanded?445:58)*Unit;
        }
        void OnGUI()
        {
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
            if(Button(6,playing?"Platte stoppen":"Platte auflegen"))Play();
            if(Button(8,doorsOpen?"Schrank schließen":"Schrank öffnen"))doorsOpen=!doorsOpen;
            if(Button(7,Tracks.Length>0?"Platte: "+Titles[track]:"Keine Testplatte")&&Tracks.Length>0)
            {track=(track+1)%Tracks.Length;if(playing&&Music){Music.clip=Tracks[track];Music.Play();}}
        }
    }
}
