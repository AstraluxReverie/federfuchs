using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    internal static class CanonicalShopEntranceSoundMount
    {
        const string Art="Assets/Federfuchs/Art/ShopEntranceAudio/";
        internal static bool TryMount(Transform world)
        {
            if(!world||!PrivateVeroQualia.SceneEligible(world.gameObject.scene)||EditorApplication.isPlayingOrWillChangePlaymode)
                return false;
            var pairs=world.GetComponentsInChildren<CanonicalPortalPair>(true);
            if(pairs.Length!=1)return false;
            var pair=pairs[0];
            if(!pair.First||!pair.Second||pair.First.PortalId!="street-left"||pair.Second.PortalId!="street-right"||
                !pair.First.Leaf||!pair.Second.Leaf||pair.GetComponentInChildren<CanonicalShopEntranceSound>(true)||
                world.GetComponentsInChildren<AudioListener>(true).Count(l=>l.isActiveAndEnabled)!=1)
                return false;
            var latch=AssetDatabase.LoadAssetAtPath<AudioClip>(Art+"BrassLatch.wav");
            var close=AssetDatabase.LoadAssetAtPath<AudioClip>(Art+"WoodenCatch.wav");
            if(!latch||!close||latch.channels!=1||close.channels!=1||latch.length>.25f||close.length>.25f)return false;
            var node=new GameObject("Doppeltür · räumlicher Holz- und Riegelton");
            node.transform.SetParent(pair.transform,false);
            node.transform.position=(pair.First.Leaf.position+pair.Second.Leaf.position)*.5f+Vector3.up*.92f;
            var bus=node.AddComponent<AudioSource>();
            bus.playOnAwake=false;bus.loop=false;bus.spatialBlend=1f;bus.dopplerLevel=0f;
            bus.minDistance=.5f;bus.maxDistance=5.5f;bus.rolloffMode=AudioRolloffMode.Linear;
            var use=node.AddComponent<CanonicalShopEntranceSound>();use.Pair=pair;use.Source=bus;use.Latch=latch;use.Catch=close;
            return true;
        }
    }
}
