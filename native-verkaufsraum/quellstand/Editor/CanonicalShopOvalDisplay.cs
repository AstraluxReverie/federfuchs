using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Private two-tier form study. Keep the existing tabletop name, fit, floor footprint,
    // support height and conservative collider; use a broad oval to support real decor.
    internal static class CanonicalShopOvalDisplay
    {
        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||!furnishings||!palette||
               !PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))return false;
            var anchor=furnishings.Find("rough-shop-display");
            if(!anchor||!Near(anchor.position,new(-7.50f,.175f,4.55f),.005f)||!Near(anchor.lossyScale,Vector3.one,.001f)||
               Quaternion.Angle(anchor.rotation,Quaternion.identity)>.01f)return false;
            var table=anchor.Find("Provisorisch · Büchertisch");
            if(!table||!table.TryGetComponent<BoxCollider>(out var solid)||!solid.enabled||solid.isTrigger||
               solid.size.x>1.482f||solid.size.z>.852f||Mathf.Abs(solid.bounds.max.y-.975f)>.007f)return false;
            var top=table.Find("Tischplatte");var apron=table.Find("Tischzarge");var lower=table.Find("Büchertisch-Ablage");
            if(!Fit(top,new(1.4504f,.08f,.799f),new(0,.76f,0),out var topMesh)||
               !Fit(apron,new(1.3172f,.104f,.68f),new(0,.68f,0),out var apronMesh)||
               !Fit(lower,new(1.258f,.0552f,.6375f),new(0,.208f,.085f),out var bottomMesh))return false;
            var feet=table.Cast<Transform>().Where(t=>t.name=="Fuß").ToArray();
            if(feet.Length!=4||feet.Any(t=>!Near(t.localScale,new(.148f,.728f,.085f),.005f)||
                Mathf.Abs(Mathf.Abs(t.localPosition.x)-.5624f)>.005f||
                Mathf.Abs(Mathf.Abs(t.localPosition.z)-.2975f)>.005f))return false;

            var ring=MakeRing();
            // The decorator's entire reserved rectangular footprint, plus 2 mm on
            // each edge, must lie under the polygon's actual top triangulation.
            if(!CornersFit(top.localScale,ring,.612f,.292f)||
               !CornersFit(lower.localScale,ring,.504f,.2525f))return false;
            var folder=Path.GetDirectoryName(table.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            string asset=folder+"/Shop display oval fitted profile.asset";
            if(AssetDatabase.LoadMainAssetAtPath(asset))return false;
            var mesh=BuildMesh(ring);
            AssetDatabase.CreateAsset(mesh,asset);
            if(!AssetDatabase.Contains(mesh)){Object.DestroyImmediate(mesh);return false;}
            topMesh.sharedMesh=mesh;apronMesh.sharedMesh=mesh;bottomMesh.sharedMesh=mesh;
            lower.localPosition=new Vector3(0,lower.localPosition.y,0);
            foreach(var leg in feet)
            {
                var old=leg.localPosition;
                leg.localPosition=new Vector3(Mathf.Sign(old.x)*.428f,old.y,Mathf.Sign(old.z)*.210f);
            }
            return true;
        }

        static bool Near(Vector3 a,Vector3 b,float margin)=>Vector3.Distance(a,b)<margin;
        static bool Fit(Transform part,Vector3 size,Vector3 center,out MeshFilter filter)
        {
            filter=null;
            return part&&part.TryGetComponent<MeshFilter>(out filter)&&filter.sharedMesh&&
                part.TryGetComponent<MeshRenderer>(out var r)&&r.enabled&&!r.forceRenderingOff&&
                Quaternion.Angle(part.localRotation,Quaternion.identity)<.01f&&
                Near(part.localScale,size,.005f)&&Near(part.localPosition,center,.005f);
        }

        static Vector2[] MakeRing()
        {
            var ring=new Vector2[72];
            const float m=.625f; // 2 / 3.2; softer than a rectangle, wider than an ellipse.
            for(int i=0;i<ring.Length;i++)
            {
                var t=i*2*Mathf.PI/ring.Length;
                float c=Mathf.Cos(t),s=Mathf.Sin(t);
                if(Mathf.Abs(c)<.00001f)c=0;
                if(Mathf.Abs(s)<.00001f)s=0;
                ring[i]=new Vector2(Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),m)*.5f,
                    Mathf.Sign(s)*Mathf.Pow(Mathf.Abs(s),m)*.5f);
            }
            return ring;
        }

        static bool CornersFit(Vector3 size,Vector2[] ring,float x,float z)
        {
            foreach(var sx in new[]{-1f,1f})foreach(var sz in new[]{-1f,1f})
            {
                var p=new Vector2(sx*x/size.x,sz*z/size.z);
                for(int i=0;i<ring.Length;i++)
                {
                    var a=ring[i];var b=ring[(i+1)%ring.Length];
                    if((b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x)<0)return false;
                }
            }
            return true;
        }

        static Mesh BuildMesh(Vector2[] ring)
        {
            int n=ring.Length;
            var vertices=new List<Vector3>();var indices=new List<int>();var uv=new List<Vector2>();
            void V(Vector3 p,Vector2 tex){vertices.Add(p);uv.Add(tex);}
            // Hard seam at rims, smooth shaded side, and separate perimeter UVs.
            for(int j=0;j<=n;j++)
            {
                var p=ring[j%n];
                V(new Vector3(p.x,-.5f,p.y),new Vector2(j/(float)n,0));
                V(new Vector3(p.x,.5f,p.y),new Vector2(j/(float)n,1));
                if(j<n)indices.AddRange(new[]{2*j,2*j+1,2*j+3,2*j,2*j+3,2*j+2});
            }
            foreach(float y in new[]{-.5f,.5f})
            {
                int center=vertices.Count;
                V(new Vector3(0,y,0),new Vector2(.5f,.5f));
                foreach(var p in ring)V(new Vector3(p.x,y,p.y),p+Vector2.one*.5f);
                for(int i=0;i<n;i++)
                {
                    int a=center+1+i,b=center+1+(i+1)%n;
                    indices.AddRange(y<0?new[]{center,a,b}:new[]{center,b,a});
                }
            }
            var mesh=new Mesh{name="Büchertisch · weiches Oval"};
            mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.SetUVs(0,uv);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }
    }
}
