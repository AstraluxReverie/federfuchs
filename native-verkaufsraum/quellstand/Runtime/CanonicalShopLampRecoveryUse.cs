using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native
{
    public sealed class CanonicalShopLampRecoveryUse : MonoBehaviour
    {
        public BoxCollider TapTarget;
        public Light Light;
        public Renderer Shade;
        public string Status=>Light&&Light.enabled?"Leselampe an.":"Leselampe aus.";
        static readonly int Emission=Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        Color litColor;
        bool prepared;
        float next;

        void Awake()
        {
            if(!Light||!Shade||!Shade.sharedMaterial||!Shade.sharedMaterial.HasProperty(Emission))return;
            block=new MaterialPropertyBlock();
            Shade.GetPropertyBlock(block);
            litColor=Shade.sharedMaterial.GetColor(Emission);
            prepared=true;
            ApplyEmission();
        }

        void ApplyEmission()
        {
            if(!prepared||!Shade)return;
            Shade.GetPropertyBlock(block);
            block.SetColor(Emission,Light&&Light.enabled?litColor:Color.black);
            Shade.SetPropertyBlock(block);
        }
        public bool TryUse(TouchWalk walk,Collider touched)
        {
            if(!Application.isPlaying||!isActiveAndEnabled||!walk||!walk.isActiveAndEnabled||!walk.View||
                walk.gameObject.scene!=gameObject.scene||!PrivateVeroQualia.SceneEligible(gameObject.scene)||
                !TapTarget||!TapTarget.isTrigger||touched!=TapTarget||!Light||!Shade||
                Time.unscaledTime<next||(walk.View.transform.position-TapTarget.bounds.center).sqrMagnitude>4f)return false;
            next=Time.unscaledTime+.2f;
            Light.enabled=!Light.enabled;
            ApplyEmission();
            return true;
        }
    }
}
