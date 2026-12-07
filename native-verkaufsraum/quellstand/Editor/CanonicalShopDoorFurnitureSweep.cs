using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Federfuchs.Native.Editor
{
    // Saved-scene geometry audit only. Collision checks against people still run during play.
    internal static class CanonicalShopDoorFurnitureSweep
    {
        internal static bool Clear(Scene scene,CanonicalPortal p,Transform furnishings,out string issue)
        {
            issue="invalid portal, hinge or scene";
            if(!scene.isLoaded||!p||!furnishings||p.gameObject.scene!=scene||furnishings.gameObject.scene!=scene||
                !p.Leaf||!p.LeafCollider||!p.LeafCollider.enabled||p.LeafCollider.isTrigger||
                !p.LeafCollider.transform.IsChildOf(p.Leaf)||!float.IsFinite(p.OpenAngleDegrees)||
                Quaternion.Angle(p.Leaf.localRotation,Quaternion.identity)>.01f)return false;
            var physics=scene.GetPhysicsScene();
            if(!physics.IsValid())return false;
            Physics.SyncTransforms();
            var t=p.LeafCollider.transform;
            var hinge=p.Leaf;
            var scale=t.lossyScale;
            var offset=t.TransformPoint(p.LeafCollider.center)-hinge.position;
            var initial=t.rotation;
            var radius=new Vector2(offset.x,offset.z).magnitude+
                .5f*new Vector2(p.LeafCollider.size.x*scale.x,p.LeafCollider.size.z*scale.z).magnitude;
            const float arcDegrees=1f;
            // Expand by a one-degree full edge displacement to cover the intervals, not just snapshots.
            float margin=.003f+2f*radius*Mathf.Sin(arcDegrees*Mathf.Deg2Rad*.5f);
            var half=Vector3.Scale(p.LeafCollider.size,new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)))*.5f;
            half+=Vector3.one*margin;
            int samples=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(p.OpenAngleDegrees)/arcDegrees));
            var hits=new Collider[64];
            for(int i=0;i<=samples;i++)
            {
                float angle=p.OpenAngleDegrees*i/samples;
                var delta=Quaternion.AngleAxis(angle,hinge.up);
                int count=physics.OverlapBox(hinge.position+delta*offset,half,hits,delta*initial,~0,QueryTriggerInteraction.Ignore);
                if(count>=hits.Length){issue="collision buffer overflow";return false;}
                for(int h=0;h<count;h++)
                {
                    var c=hits[h];
                    if(!c||!c.transform.IsChildOf(furnishings)||c.transform.IsChildOf(p.transform))continue;
                    issue=c.name+" near "+angle.ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+"°";
                    return false;
                }
            }
            issue=null;return true;
        }
    }
}
