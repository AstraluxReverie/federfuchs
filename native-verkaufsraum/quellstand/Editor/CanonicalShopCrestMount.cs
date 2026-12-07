using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Geometry-qualified mounting socket only. No graphic is bound without a verified crest.
    internal static class CanonicalShopCrestMount
    {
        internal const string SocketName="Federfuchs-Inlay · geprüfter Sockel ohne Wappen";
        const string FrontName="Verkaufsraum · geschwungener Tresen";
        internal const float HalfWidth=.2175f, HalfHeight=.135f, CenterY=.621f;
        const float Relief=.0015f, ExpectedBack=.399f, ExpectedFront=.432f;

        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !furnishings || !palette || !palette.shader ||
               palette.shader.name!="Universal Render Pipeline/Lit" ||
               !PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))
                return false;
            var checkout=furnishings.Find("eg-checkout");
            if(!checkout || checkout.Find(SocketName) || Vector3.Distance(checkout.position,new Vector3(3.11127f,.175f,3.04056f))>.005f ||
               Quaternion.Angle(checkout.rotation,Quaternion.identity)>.01f ||
               Vector3.Distance(checkout.lossyScale,Vector3.one)>.001f ||
               !checkout.TryGetComponent<BoxCollider>(out var hull) || hull.isTrigger || !hull.enabled)
                return false;
            var front=checkout.Find(FrontName);
            if(!front||front.GetComponentsInChildren<Collider>(true).Length!=0)return false;

            // Prove the curved support, not only the old rectangular physics hull.
            // Five horizontally paired rails + three vertical levels; the min/max
            // values also prevent embedding into or projecting past the old hull.
            var spans=new Vector3[15];
            int i=0;
            float maxDepth=float.NegativeInfinity,minDepth=float.PositiveInfinity;
            foreach(float y in new[]{ CenterY-HalfHeight, CenterY, CenterY+HalfHeight })
            foreach(float x in new[]{-HalfWidth,-HalfWidth*.5f,0,HalfWidth*.5f,HalfWidth})
            {
                if(!TryFrontDepth(front,checkout,x,y,out var z) ||
                   z<ExpectedBack||z>ExpectedFront||z+Relief>=hull.center.z+hull.size.z*.5f)
                    return false;
                var point=new Vector3(x,y,z+Relief);
                if(!hull.bounds.Contains(checkout.TransformPoint(point)))return false;
                spans[i++]=point;
                maxDepth=Mathf.Max(maxDepth,z);
                minDepth=Mathf.Min(minDepth,z);
            }
            if(maxDepth-minDepth<.001f || maxDepth-minDepth>.018f ||
               Mathf.Abs(spans[0].z-spans[4].z)>.002f||
               Mathf.Abs(spans[5].z-spans[9].z)>.002f||
               Mathf.Abs(spans[10].z-spans[14].z)>.002f)
                return false;
            var root=new GameObject(SocketName).transform;
            root.SetParent(checkout,false);
            root.localPosition=spans[7];
            // Transform-only samples form the actual conformed attachment basis;
            // no collider, visible placeholder, drawing, light, or active effect.
            for(i=0;i<spans.Length;i++)
            {
                var socket=new GameObject($"Inlay rail {i/5}:{i%5}").transform;
                socket.SetParent(root,false);
                socket.localPosition=spans[i]-root.localPosition;
            }
            Debug.Log("Federfuchs checkout crest socket qualified only. No approved crest was installed.");
            return true;
        }

        internal static bool TryFrontDepth(Transform part,Transform checkout,float x,float y,out float depth)
        {
            depth=float.NegativeInfinity;
            Vector2 point=new(x,y);
            foreach(var filter in part.GetComponentsInChildren<MeshFilter>(false))
            {
                if(!filter.TryGetComponent<MeshRenderer>(out var renderer)||
                   !renderer.enabled||renderer.forceRenderingOff||!filter.sharedMesh||!filter.sharedMesh.isReadable)
                    continue;
                var matrix=checkout.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                var v=filter.sharedMesh.vertices;
                var t=filter.sharedMesh.triangles;
                for(int i=0;i<t.Length;i+=3)
                {
                    var a=matrix.MultiplyPoint3x4(v[t[i]]);
                    var b=matrix.MultiplyPoint3x4(v[t[i+1]]);
                    var c=matrix.MultiplyPoint3x4(v[t[i+2]]);
                    // Only outward-facing triangles that cover the exact XY.
                    if(Vector3.Cross(b-a,c-a).z<=.000001f)continue;
                    var aa=new Vector2(a.x,a.y);
                    var ab=new Vector2(b.x-a.x,b.y-a.y);
                    var ac=new Vector2(c.x-a.x,c.y-a.y);
                    var ap=point-aa;
                    float det=Cross(ab,ac);
                    if(det<=.000001f)continue;
                    float u=Cross(ap,ac)/det,w=Cross(ab,ap)/det;
                    if(u<-.00001f||w<-.00001f||u+w>1.00001f)continue;
                    var z=a.z+u*(b.z-a.z)+w*(c.z-a.z);
                    if(float.IsFinite(z))depth=Mathf.Max(depth,z);
                }
            }
            return float.IsFinite(depth);
        }

        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
    }
}
