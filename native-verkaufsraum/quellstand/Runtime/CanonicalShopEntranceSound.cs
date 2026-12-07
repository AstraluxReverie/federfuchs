using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native
{
    // Observe actual leaf motion; never request a door action or play on failed touch.
    [DisallowMultipleComponent]
    public sealed class CanonicalShopEntranceSound:MonoBehaviour
    {
        public CanonicalPortalPair Pair;
        public AudioSource Source;
        public AudioClip Latch,Catch;
        Quaternion closedLeft,closedRight;
        bool ready,cycleOpen,sounded;
        float last=-10f;

        void Awake()
        {
            ready=Application.isPlaying&&PrivateVeroQualia.SceneEligible(gameObject.scene)&&Pair&&Pair.First&&Pair.Second&&
                Pair.First.PortalId=="street-left"&&Pair.Second.PortalId=="street-right"&&!Pair.First.Sealed&&!Pair.Second.Sealed&&
                Pair.First.Leaf&&Pair.Second.Leaf&&Source&&Latch&&Catch&&!Source.playOnAwake;
            if(!ready)return;
            closedLeft=Pair.First.Leaf.localRotation;closedRight=Pair.Second.Leaf.localRotation;
        }

        void LateUpdate()
        {
            if(!ready||!Pair||!Pair.First||!Pair.Second||!Pair.First.Leaf||!Pair.Second.Leaf||!Source||
                !PrivateVeroQualia.SceneEligible(gameObject.scene))return;
            float a=Quaternion.Angle(closedLeft,Pair.First.Leaf.localRotation);
            float b=Quaternion.Angle(closedRight,Pair.Second.Leaf.localRotation);
            if(!sounded&&Pair.IsOpening&&Mathf.Min(a,b)>2f)
            {
                sounded=true;Play(Latch,.58f);
            }
            if(Pair.IsOpen)cycleOpen=true;
            if(Pair.IsMoving||Pair.IsOpen||Mathf.Max(a,b)>.1f)return;
            if(cycleOpen)Play(Catch,.64f);
            cycleOpen=false;sounded=false;
        }

        void Play(AudioClip clip,float volume)
        {
            if(!clip||Time.unscaledTime-last<.12f)return;
            last=Time.unscaledTime;
            Source.PlayOneShot(clip,volume);
        }
    }
}
