using UnityEngine;
namespace Federfuchs.Native
{
    [DisallowMultipleComponent]
    public sealed class RoomReadingInteraction : MonoBehaviour
    {
        static readonly string[] Titles={"Die Kunst, Regen zu lesen","Die Tasse am Rand","Das Fenster nach Westen"};
        static readonly string[][] Pages={
          new[]{"Jeder Regenschauer hat Absätze. Die ersten Tropfen lassen Platz. Später schreibt der Himmel so dicht, dass selbst die Fensterbank still zu lesen beginnt.","Auf Schiefer klingt der Regen anders als auf Blättern. Eine gute Leserin lässt beide erzählen."},
          new[]{"Auf dem kleinen Tisch stand eine Tasse, die niemand weggeräumt hatte. Unter ihr zeichnete sich ein heller Ring im Holz ab.","Als der Kamin leiser wurde, stellte jemand eine zweite Tasse dazu. Mehr geschah an diesem Abend nicht. Aber der Tisch sah anders aus."},
          new[]{"Im Rundfenster hing der Abend zwischen den Ästen. Die Bäume hatten alles Lose abgelegt, nur ihre Schatten nicht.","Auf der Fensterbank war es warm genug, um die letzte Seite noch einmal zu lesen. Draußen rührte sich etwas."}
        };
        int source=-1,book,page; Vector2 scroll;
        public bool IsOpen=>source>=0;
        public bool Consumes(Vector2 p)=>IsOpen;
        public string CurrentPage=>IsOpen?Pages[book][page]:"";
        public void Open(int index){if(index<0||index>=Pages.Length||!isActiveAndEnabled)return;source=index;Select(index);}
        public void Close(){source=-1;scroll=Vector2.zero;}
        void OnDisable()=>Close();
        void Select(int index){book=index;page=0;scroll=Vector2.zero;}
        public bool Turn(int step){if(!IsOpen)return false;int next=Mathf.Clamp(page+step,0,Pages[book].Length-1);if(next==page)return false;page=next;scroll=Vector2.zero;return true;}
        void OnGUI()
        {
            if(!IsOpen)return;
            Rect s=Screen.safeArea;float u=Mathf.Clamp(Mathf.Min(s.width,s.height)/465f,.80f,2.2f);
            float w=Mathf.Min(620*u,s.width-20*u),h=Mathf.Min(390*u,s.height-20*u);
            Rect r=new Rect(s.center.x-w*.5f,Screen.height-s.center.y-h*.5f,w,h);
            var but=new GUIStyle(GUI.skin.button){wordWrap=true,fontSize=Mathf.RoundToInt(15*u)};
            var label=new GUIStyle(GUI.skin.label){wordWrap=true,fontSize=Mathf.RoundToInt(19*u)};
            int old=GUI.depth;
            GUI.depth=-100;GUI.Box(r,GUIContent.none);
            float edge=12*u,row=Mathf.Max(44,48*u),y=r.y+edge;
            GUI.Label(new Rect(r.x+edge,y,w-118*u,row),Titles[book],label);
            if(GUI.Button(new Rect(r.xMax-100*u,y,90*u,row),"Schließen",but)){Close();GUI.depth=old;return;}
            y+=row+4*u;
            if(source==0)
            {
                string[] tabs={"Regen","Tasse","Fenster"}; float tab=(w-2*edge)/3;
                for(int i=0;i<3;i++)if(GUI.Button(new Rect(r.x+edge+i*tab,y,tab-3*u,row),tabs[i],but))Select(i);
                y+=row+4*u;
            }
            float end=r.yMax-row-edge,tw=w-4*edge;
            if(end>y+8){
                float th=label.CalcHeight(new GUIContent(CurrentPage),tw)+8;
                scroll=GUI.BeginScrollView(new Rect(r.x+edge,y,w-2*edge,end-y-4),scroll,new Rect(0,0,tw,Mathf.Max(th,end-y-4)));
                GUI.Label(new Rect(0,0,tw,th),CurrentPage,label);GUI.EndScrollView();
            }
            if(GUI.Button(new Rect(r.x+edge,end,w*.32f,row),"Zurück",but))Turn(-1);
            if(GUI.Button(new Rect(r.xMax-edge-w*.32f,end,w*.32f,row),"Weiter",but))Turn(1);
            GUI.Label(new Rect(r.center.x-24*u,end,65*u,row),(page+1)+" / "+Pages[book].Length);
            GUI.depth=old;
        }
    }
}
