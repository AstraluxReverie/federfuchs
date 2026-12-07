using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native
{
    // Private local tap; no persisted event or remote actor action.
    [DisallowMultipleComponent]
    public sealed class CanonicalShopBellRecoveryUse : MonoBehaviour
    {
        public BoxCollider TapTarget;
        public Transform Plunger;
        public AudioSource Source;
        AudioClip ring;
        float start=-5;
        Vector3 rest;
        bool ready;

        void Awake()
        {
            if(!Plunger||!Source||!TapTarget||!TapTarget.isTrigger||
                !PrivateVeroQualia.SceneEligible(gameObject.scene))return;
            rest=Plunger.localPosition;
            const int sampleRate=24000;
            var wave=new float[7200];
            for(int i=0;i<wave.Length;i++)
            {
                float t=i/(float)sampleRate;
                float fade=Mathf.Min(1,t/.002f)*Mathf.Clamp01((.30f-t)/.03f);
                wave[i]=fade*(.39f*Mathf.Sin(2*Mathf.PI*1460*t)*Mathf.Exp(-11*t)+
                    .16f*Mathf.Sin(2*Mathf.PI*2189*t)*Mathf.Exp(-27*t)+
                    .08f*Mathf.Sin(2*Mathf.PI*3196*t)*Mathf.Exp(-39*t));
            }
            ring=AudioClip.Create("Federfuchs · synthetische Messingklingel",wave.Length,1,sampleRate,false);
            if(!ring.SetData(wave,0)){Destroy(ring);ring=null;return;}
            ready=true;
        }

        public bool TryUse(TouchWalk walk,Collider touched)
        {
            if(!ready||!Application.isPlaying||!isActiveAndEnabled||!walk||!walk.isActiveAndEnabled||
                !walk.View||!walk.View.isActiveAndEnabled||walk.View.orthographic||
                walk.gameObject.scene!=gameObject.scene||!TapTarget||touched!=TapTarget||
                !Plunger||!Source||!ring||Time.unscaledTime-start<.34f||
                (walk.View.transform.position-TapTarget.bounds.center).sqrMagnitude>4f)return false;
            start=Time.unscaledTime;
            Source.PlayOneShot(ring);
            return true;
        }

        void Update()
        {
            if(!ready||!Plunger)return;
            float elapsed=Time.unscaledTime-start;
            float press=Mathf.Max(0,1-Mathf.Abs(elapsed-.052f)/.052f);
            Plunger.localPosition=rest-Vector3.up*(press*.012f);
        }
        void OnDisable(){if(Application.isPlaying&&ready&&Plunger)Plunger.localPosition=rest;}
        void OnDestroy(){if(ring)Destroy(ring);}
    }
}
