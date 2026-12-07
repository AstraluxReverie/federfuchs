using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native
{
    // One purely local mechanical demonstration, never a cash transaction.
    [DisallowMultipleComponent]
    public sealed class CanonicalShopRegisterUse : MonoBehaviour
    {
        public BoxCollider TapTarget;
        public Transform Key;
        public string Status => "Die alte Kassentaste federt zurück.";
        Vector3 home;
        float started = -2f;
        bool ready;
        const float Duration = .24f, Stroke = .0038f;

        void Awake()
        {
            ready = Key && Key.parent == transform && TapTarget && TapTarget.transform == transform &&
                TapTarget.isTrigger && PrivateVeroQualia.SceneEligible(gameObject.scene);
            if (ready) home = Key.localPosition;
            else if (TapTarget) TapTarget.enabled = false;
        }

        public bool TryUse(TouchWalk walk, Collider touched)
        {
            if (!Application.isPlaying || !ready || !isActiveAndEnabled || !walk || !walk.isActiveAndEnabled ||
                !walk.View || !walk.View.isActiveAndEnabled || walk.View.orthographic || walk.gameObject.scene != gameObject.scene ||
                !TapTarget || !TapTarget.enabled || touched != TapTarget ||
                (walk.View.transform.position - TapTarget.bounds.center).sqrMagnitude > 1.55f * 1.55f) return false;
            if (Time.unscaledTime - started >= Duration) started = Time.unscaledTime;
            return true;
        }

        void Update()
        {
            if (!ready || !Key) return;
            float fraction = Mathf.Clamp01((Time.unscaledTime - started) / Duration);
            float motion = fraction < .29f ? Mathf.SmoothStep(0f,1f,fraction / .29f) :
                1f - Mathf.SmoothStep(0f,1f,(fraction - .29f) / .71f);
            Key.localPosition = home + Vector3.down * (Stroke * motion);
        }

        void OnDisable()
        {
            if (ready && Key) Key.localPosition = home;
            started = -2f;
        }
    }
}
