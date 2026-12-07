using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native
{
    // A visual observer of the existing Salon leaf. It has no interaction,
    // collision, portal permission, remote authority or animation timer of its own.
    [DisallowMultipleComponent]
    public sealed class CanonicalShopSalonDoorDrapes : MonoBehaviour
    {
        public CanonicalPortal Portal;
        public Transform SouthCloth, NorthCloth;
        [SerializeField] Quaternion closedLeaf=Quaternion.identity;
        const float Gather=.18f;
        float last=-1f;

        public bool Bind(CanonicalPortal portal,Transform south,Transform north)
        {
            if(Application.isPlaying||Portal||!Expected(portal)||!south||!north||south==north||
                south.parent!=transform||north.parent!=transform||south.gameObject.scene!=gameObject.scene||
                north.gameObject.scene!=gameObject.scene||Quaternion.Angle(portal.Leaf.localRotation,Quaternion.identity)>.01f)
                return false;
            Portal=portal;SouthCloth=south;NorthCloth=north;closedLeaf=portal.Leaf.localRotation;
            return SynchronizePose();
        }

        bool Expected(CanonicalPortal door) => door&&door.PortalId=="salon"&&!door.Sealed&&
            door.gameObject.scene==gameObject.scene&&door.Leaf&&door.LeafCollider&&
            door.LeafCollider.enabled&&!door.LeafCollider.isTrigger&&Mathf.Abs(door.OpenAngleDegrees+90f)<.1f;

        // Also called explicitly by private editor evidence after posing and restoring the real hinge.
        // No ExecuteAlways and no acquisition of an input controller.
        public bool SynchronizePose()
        {
            if(!isActiveAndEnabled||!Expected(Portal)||
                !SouthCloth||!NorthCloth||SouthCloth.parent!=transform||NorthCloth.parent!=transform)
                return false;
            float angle=Quaternion.Angle(closedLeaf,Portal.Leaf.localRotation);
            if(!float.IsFinite(angle)||angle>91f)return false;
            float width=Mathf.Lerp(1f,Gather,Mathf.SmoothStep(0f,1f,angle/90f));
            // No transform updates at rest; renderer bounds scale with the panel, not the door.
            if(Mathf.Abs(width-last)>.00001f)
            {
                if(!PrivateVeroQualia.SceneEligible(gameObject.scene))return false;
                SouthCloth.localScale=new Vector3(1f,1f,width);
                NorthCloth.localScale=new Vector3(1f,1f,width);
                last=width;
            }
            return true;
        }

        void LateUpdate()
        {
            if(Application.isPlaying)SynchronizePose();
        }
    }
}
