using UnityEngine;
namespace Federfuchs.Native
{
    // Temporary, accessible local proof UI. No messages, service, or external data.
    public sealed class RoomControls : MonoBehaviour
    {
        public RoomLighting Lighting;
        bool expanded;
        float Scale => Mathf.Clamp(Mathf.Min(Screen.width, Screen.height)/440f,.8f,2.4f);
        void OnGUI()
        {
            if (!Lighting) return;
            Rect safe=Screen.safeArea;
            float top=Screen.height-safe.yMax+8*Scale, left=safe.x+8*Scale;
            const int height=48;
            float w=156*Scale, step=54*Scale;
            var style=new GUIStyle(GUI.skin.button){fontSize=Mathf.RoundToInt(17*Scale)};
            if(GUI.Button(new Rect(left,top,w,height*Scale),expanded?"Schließen":"Licht & Ofen",style)) expanded=!expanded;
            if(!expanded) return;
            Draw(1,"Deckenlampe",Lighting.ToggleCeiling);
            Draw(2,"Sofalampe",Lighting.ToggleSofa);
            Draw(3,"Fensterlampe",Lighting.ToggleWindow);
            Draw(4,"Holz nachlegen",Lighting.AddWood);
            Draw(5,Lighting.Mode==RoomLighting.HearthMode.Flame?"Ofen aus":"Ofen an",
                 Lighting.Mode==RoomLighting.HearthMode.Flame?(System.Action)Lighting.Extinguish:Lighting.Ignite);
            void Draw(int i,string text,System.Action action)
            {
                if(GUI.Button(new Rect(left,top+i*step,w,height*Scale),text,style)) action();
            }
        }
        public bool Consumes(Vector2 screen)
        {
            Rect safe=Screen.safeArea;
            return screen.x>=safe.x&&screen.x<=safe.x+164*Scale&&screen.y>=safe.yMax-(expanded?326:56)*Scale;
        }
    }
}
