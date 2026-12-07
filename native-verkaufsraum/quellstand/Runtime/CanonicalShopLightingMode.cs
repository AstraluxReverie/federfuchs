using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native
{
    // Private accent-light controls. Never changes the sky, global daylight,
    // individually switched lamps, saves, the bridge, or lighting beyond these roots.
    [DisallowMultipleComponent]
    public sealed class CanonicalShopLightingMode : MonoBehaviour
    {
        public GameObject Day;
        public GameObject Evening;
        public Transform Checkout;
        public TouchWalk Walk;
        public string Status=>Evening&&Evening.activeSelf?"Verkaufsraum: warmes Abendlicht.":"Verkaufsraum: kühleres Tageslicht.";
        const float Reach=2.15f;
        CanonicalTourInput tour;
        GUIStyle style;
        float next;

        void Awake(){if(Walk)tour=Walk.GetComponent<CanonicalTourInput>();}

        bool TryRect(out Rect rect)
        {
            rect=default;
            if(!Application.isPlaying||!isActiveAndEnabled||!Day||!Evening||Day==Evening||
                Day.transform.parent!=transform||Evening.transform.parent!=transform||
                Day.name!="Shop Lighting · Day"||Evening.name!="Shop Lighting · Evening"||
                Day.activeSelf==Evening.activeSelf||!Checkout||!Checkout.IsChildOf(transform)||
                Checkout.name!="eg-checkout"||!Walk||!Walk.isActiveAndEnabled||!Walk.View||
                !Walk.View.isActiveAndEnabled||Walk.View.orthographic||Walk.gameObject.scene!=gameObject.scene||
                !PrivateVeroQualia.SceneEligible(gameObject.scene)||!tour||
                (tour.Dollhouse&&tour.Dollhouse.Active))return false;
            Vector3 offset=Walk.View.transform.position-Checkout.position;
            if(offset.y<1.17f||offset.y>2.25f||offset.x*offset.x+offset.z*offset.z>Reach*Reach)return false;
            var safe=Screen.safeArea;
            float shorter=Mathf.Min(safe.width,safe.height);
            if(shorter<220f)return false;
            float dpi=Screen.dpi>0?Screen.dpi/160f:Mathf.Max(1f,shorter/500f);
            float h=Mathf.Clamp(44f*dpi,44f,Mathf.Max(44f,shorter*.18f));
            float w=Mathf.Min(1.75f*h,safe.width*.38f);
            float edge=Mathf.Max(10f,h*.19f);
            rect=new Rect(safe.xMax-w-edge,safe.yMin+edge,w,h);
            return true;
        }

        static CanonicalShopLightingMode For(TouchWalk walk)
        {
            if(!walk)return null;
            var mode=walk.GetComponentInParent<CanonicalShopLightingMode>();
            return mode&&mode.Walk==walk?mode:null;
        }

        public static bool Consumes(TouchWalk walk,Vector2 point)
        {
            var mode=For(walk);
            return mode&&mode.TryRect(out var r)&&r.Contains(point);
        }

        public static bool HandleTap(TouchWalk walk,Vector2 start,Vector2 end)
        {
            var mode=For(walk);
            return mode&&mode.TryHandle(start,end);
        }

        // False means no control overlap; true also claims a crossing drag or
        // repeated tap, so it cannot fall through to a lamp, door or seat.
        bool TryHandle(Vector2 start,Vector2 end)
        {
            if(!TryRect(out var r))return false;
            bool began=r.Contains(start),ended=r.Contains(end);
            if(!began&&!ended)return false;
            if(!began||!ended||Time.unscaledTime<next)return true;
            bool toEvening=Day.activeSelf;
            if(toEvening){Day.SetActive(false);Evening.SetActive(true);}
            else {Evening.SetActive(false);Day.SetActive(true);}
            next=Time.unscaledTime+.25f;
            return true;
        }

        void OnGUI()
        {
            if(!TryRect(out var r))return;
            style??=new GUIStyle(GUI.skin.box){alignment=TextAnchor.MiddleCenter};
            style.fontSize=Mathf.Max(12,Mathf.RoundToInt(r.height*.24f));
            var gui=new Rect(r.x,Screen.height-r.yMax,r.width,r.height);
            GUI.Box(gui,Day.activeSelf?"Abendlicht":"Tageslicht",style);
        }
    }
}
