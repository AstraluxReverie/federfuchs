using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native
{
    // A real shelf book, pulled into a nearby reading position and returned in reverse. No avatar hand claim.
    [DisallowMultipleComponent]
    public sealed class CanonicalShopBookUse : MonoBehaviour
    {
        public const string WeatherId="weather",AtlasId="atlas";
        // Blank/old serialized instances remain invalid unless explicitly authored.
        public string BookId;
        public BoxCollider TapTarget;
        // Metre-based geometry shared with the authored shelf clearance check.
        public const float ShelfInwardX=.110f,ReadOutwardX=.0775f,ReadLiftY=.031f,
            CoverAngle=46f,PageAngle=32f,MaxOutwardX=.198f;
        public Transform Volume,Cover,PageLeaf;
        public string Status=>reader?"Das Buch wird aus dem Regal gezogen.":"Das Buch wird zurückgestellt.";
        Vector3 home;
        Quaternion shelfRotation,closed,pageHome;
        float phase,pagePhase,next;
        bool ready,secondPage;
        TouchWalk reader;
        static CanonicalShopBookUse active;
        static readonly string[] WeatherPages={
            "Die Gasse roch nach Regen und nach Büchern, die trocken bleiben wollten. In einem Fenster brannte noch Licht.",
            "Unter dem Vordach trocknete ein Stapel Briefe. Der oberste trug keine Adresse, nur den Abdruck einer kleinen Feder."
        };
        static readonly string[] AtlasPages={
            "Hinter dem schmalsten Tor der Stadt beginnt die Faltgasse. Buchhaims Kartografen zeichnen sie zweimal: einmal für die Füße und einmal für die Fantasie.",
            "Am Ende der Gasse steht eine Laterne mit blauem Glas. Wenn Nebel aufzieht, weist sie den kürzesten Weg zurück zum Federfuchs."
        };
        string Title=>BookId==AtlasId?"Der Gassenatlas von Buchhaim":"Das Wetter am Federfuchs";
        string[] Pages=>BookId==AtlasId?AtlasPages:WeatherPages;

        void Awake()
        {
            ready=(BookId==WeatherId||BookId==AtlasId)&&Volume&&Volume.parent==transform&&Cover&&Cover.parent==Volume&&
                PageLeaf&&PageLeaf.parent==Volume&&TapTarget&&TapTarget.transform==transform&&TapTarget.isTrigger;
            if(!ready){if(TapTarget)TapTarget.enabled=false;return;}
            home=Volume.localPosition;shelfRotation=Volume.localRotation;
            closed=Cover.localRotation;pageHome=PageLeaf.localRotation;
        }

        bool Eligible(TouchWalk walk)
        {
            if(!Application.isPlaying||!ready||!walk||!walk.isActiveAndEnabled||
                !walk.View||!walk.View.isActiveAndEnabled||walk.View.orthographic||
                walk.gameObject.scene!=gameObject.scene||!PrivateVeroQualia.SceneEligible(gameObject.scene))return false;
            var delta=walk.View.transform.position-transform.position;
            return delta.x>=.45f&&delta.sqrMagnitude<=1.65f*1.65f;
        }

        public bool TryUse(TouchWalk walk,Collider touched)
        {
            if(!isActiveAndEnabled||!TapTarget||!TapTarget.enabled||touched!=TapTarget||
                !Eligible(walk)||Time.unscaledTime<next||(reader&&reader!=walk)||(active&&active!=this))return false;
            if(reader)Close();
            else {reader=walk;active=this;next=Time.unscaledTime+.26f;}
            return true;
        }

        public static void CloseFor(TouchWalk walk)
        {
            if(active&&walk&&active.reader==walk)active.Close();
        }

        public static bool ConsumesOverlay(TouchWalk walk,Vector2 point)
        {
            return active&&walk&&active.reader==walk&&active.Eligible(walk)&&active.phase>=.92f&&
                Panel(out var box,out _,out _)&&box.Contains(TopLeft(point));
        }

        // Input dispatch operates on both gesture endpoints. Crossing the panel boundary
        // does not activate the book or pass through it to a world object.
        public static bool HandleOverlay(TouchWalk walk,Vector2 start,Vector2 end)
        {
            if(!active||!walk||active.reader!=walk||!active.Eligible(walk)||active.phase<.92f||
                !Panel(out var box,out var page,out var close))return false;
            var a=TopLeft(start);var b=TopLeft(end);
            if(!box.Contains(a)&&!box.Contains(b))return false;
            if(Time.unscaledTime>=active.next)
            {
                if(close.Contains(a)&&close.Contains(b)){active.Close();return true;}
                if(page.Contains(a)&&page.Contains(b))
                {active.secondPage=!active.secondPage;active.next=Time.unscaledTime+.28f;}
            }
            return true;
        }

        void Close()
        {
            reader=null;next=Time.unscaledTime+.26f;
            // Keep the reservation until fully parked. The next book cannot
            // begin moving while this book is still on its homeward path.
            if(active==this&&phase<=0f)active=null;
        }

        void OnApplicationFocus(bool value){if(!value)Close();}
        void OnApplicationPause(bool value){if(value)Close();}

        void Update()
        {
            if(!ready||!Volume||!Cover||!PageLeaf){Close();return;}
            if(reader&&!Eligible(reader))Close();
            float dt=Mathf.Min(Time.unscaledDeltaTime,.04f);
            phase=Mathf.MoveTowards(phase,reader?1:0,dt*1.72f);
            pagePhase=Mathf.MoveTowards(pagePhase,secondPage?1:0,dt*3.2f);
            if(phase<=0){ResetPose();if(active==this)active=null;return;}
            // Lift → withdraw closed → turn outwards → open. Returning retraces
            // these stages, so a partly open cover can never enter the shelf.
            var lift=Stage(phase,0f,.12f);
            var draw=Stage(phase,.12f,.51f);
            var yaw=Stage(phase,.51f,.72f);
            var t=Stage(phase,.72f,1f);
            Volume.localPosition=home+new Vector3((ShelfInwardX+ReadOutwardX)*draw,ReadLiftY*lift,0f);
            Volume.localRotation=shelfRotation*Quaternion.Euler(0,-90f*yaw,0);
            Cover.localRotation=closed*Quaternion.Euler(0,CoverAngle*t,0);
            PageLeaf.localRotation=pageHome*Quaternion.Euler(0,PageAngle*t*Mathf.SmoothStep(0,1,pagePhase),0);
        }

        static float Stage(float progress,float start,float end)=>
            Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(start,end,progress));

        void ResetPose()
        {
            secondPage=false;pagePhase=0;
            if(ready&&Volume&&Cover&&PageLeaf)
            {Volume.localPosition=home;Volume.localRotation=shelfRotation;Cover.localRotation=closed;PageLeaf.localRotation=pageHome;}
        }

        void OnDisable()
        {
            if(!Application.isPlaying)return;
            Close();phase=0;ResetPose();if(active==this)active=null;
        }

        static Vector2 TopLeft(Vector2 p)=>new Vector2(p.x,Screen.height-p.y);
        static bool Panel(out Rect panel,out Rect page,out Rect close)
        {
            panel=page=close=default;
            var screen=Screen.safeArea;
            float shorter=Mathf.Min(screen.width,screen.height);
            float scale=Screen.dpi>0?Screen.dpi/160f:Mathf.Max(1f,shorter/440f);
            float row=Mathf.Clamp(44f*scale,44f,Mathf.Max(44f,shorter*.18f));
            float margin=row*.20f;
            float w=Mathf.Min(screen.width-2f*margin,row*10.4f);
            float h=Mathf.Min(screen.height-2f*margin,row*3.75f);
            if(w<row*3.8f||h<row*2.85f)return false;
            panel=new Rect(screen.center.x-w*.5f,Screen.height-screen.yMax+row*1.05f,w,h);
            if(panel.yMax>Screen.height-screen.yMin-margin)panel.y=Screen.height-screen.yMin-margin-h;
            var col=(w-3f*margin)*.5f;
            page=new Rect(panel.x+margin,panel.yMax-margin-row,col,row);
            close=new Rect(panel.xMax-margin-col,panel.yMax-margin-row,col,row);
            return true;
        }

        void OnGUI()
        {
            if(!reader||phase<.92f||!Panel(out var box,out var page,out var close))return;
            if(Event.current.type!=EventType.Repaint)return;
            GUI.Box(box,"");
            float row=page.height,margin=row*.20f;
            var style=new GUIStyle(GUI.skin.label)
                {wordWrap=true,fontSize=Mathf.RoundToInt(row*.30f),alignment=TextAnchor.UpperLeft};
            var button=new GUIStyle(GUI.skin.button)
                {fontSize=Mathf.RoundToInt(row*.26f),wordWrap=false};
            bool showingSecond=pagePhase>=.5f;
            GUI.Label(new Rect(box.x+margin,box.y+margin,box.width-2f*margin,page.y-box.y-2f*margin),
                Title+" · "+(showingSecond?"2":"1")+"/2\n"+Pages[showingSecond?1:0],style);
            GUI.Box(page,secondPage?"Zurückblättern":"Umblättern",button);
            GUI.Box(close,"Zurückstellen",button);
        }
    }
}
