using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Private authoring-only recovery when the pinned shelf source is unavailable.
    internal static class CanonicalShopWestRecovery
    {
        const string ShelfId="eg-shop-west-bookshelf", ChairId="eg-shop-left-reading-chair";
        static readonly Vector3 ShelfAt=new(-12.1f,.175f,5.20f), ShelfSize=new(.445f,2.28f,2.36f);
        static readonly Vector3 ChairAt=new(-7.50f,.175f,2.95f), ChairSize=new(.81f,.92f,.78f);
        static readonly Color Walnut=new(.24f,.13f,.069f), Shade=new(.126f,.071f,.043f),
            Brass=new(.47f,.33f,.175f), Olive=new(.235f,.285f,.137f), OliveTrim=new(.315f,.354f,.195f);
        static readonly Color[] Bindings={new(.147f,.20f,.265f),new(.36f,.118f,.092f),new(.39f,.294f,.16f),new(.14f,.22f,.122f)};

        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||!furnishings||!palette||
                !PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene)||
                Quaternion.Angle(furnishings.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(furnishings.lossyScale,Vector3.one)>.001f||
                furnishings.Find(ShelfId)||furnishings.Find(ChairId))return false;
            var shelf=AddAnchor(furnishings,ShelfId,ShelfAt);
            var chair=AddAnchor(furnishings,ChairId,ChairAt);
            bool result=false;
            try
            {
                if(!CanonicalProvisionalGeometry.BeginAt(shelf,ShelfSize,out var s)||
                   !BuildShelf(s,palette)||
                   !CanonicalProvisionalGeometry.Finish(s,null,Vector3.zero,Vector3.zero,"Westregal")||
                   !CanonicalProvisionalGeometry.BeginAt(chair,ChairSize,out var t)||
                   !BuildChair(t,palette)||
                   !CanonicalProvisionalGeometry.Finish(t,null,Vector3.zero,Vector3.zero,"Olivgrüner Lesesessel"))return false;
                result=true;
                return true;
            }
            finally
            {
                if(!result){CanonicalProvisionalGeometry.Remove(chair);CanonicalProvisionalGeometry.Remove(shelf);}
            }
        }

        static Transform AddAnchor(Transform root,string label,Vector3 at)
        {
            var a=new GameObject(label).transform;
            a.SetParent(root,false);
            a.SetPositionAndRotation(at,Quaternion.identity);
            return a;
        }

        static bool BuildShelf(Transform root,Material p)
        {
            bool ok=true;
            void B(string n,float x,float y,float z,float w,float h,float d,Color c)
            {
                if(!CanonicalProvisionalGeometry.Part(root,n,new Vector3(x,y,z),new Vector3(w,h,d),p,c))ok=false;
            }
            if(!Rounded(root,"Gerundeter Sockel","Shop recover shelf base.asset",.046f,
                new(0,.044f,0),new(.445f,.088f,2.36f),p,Shade)||
               !Rounded(root,"Gerundete Bekrönung","Shop recover shelf crown.asset",.051f,
                new(0,2.236f,0),new(.445f,.088f,2.36f),p,Walnut))return false;
            B("Rückwand",-.195f,1.14f,0,.043f,2.14f,2.29f,Shade);
            foreach(float z in new[]{-1.144f,-.385f,.385f,1.144f})
                B("Wange",-.008f,1.14f,z,.407f,2.145f,.052f,Walnut);
            for (int c=0;c<3;c++)
            {
                float z=(c-1)*.769f;
                B("Geschlossene Unterschrankfront",.188f,.355f,z,.033f,.524f,.708f,Walnut);
                B("Matter Messinggriff",.209f,.485f,z+.213f,.022f,.027f,.108f,Brass);
                B("Schrankfuge",.173f,.624f,z,.064f,.028f,.71f,Shade);
                for(int r=0;r<3;r++)
                {
                    float y=.672f+r*.491f;
                    B("Fachboden",-.004f,y,z,.421f,.040f,.72f,Walnut);
                    // Vary heights and depth; leave the active left-middle book position sparse.
                    for(int i=0;i<5;i++)
                    {
                        if((c==0&&r==1&&i>=2)||(i+c+2*r)%7==0)continue;
                        float h=.16f+((i*3+c*2+r)%5)*.032f;
                        B("Buchrücken",.07f+(i%3)*.008f,y+.021f+h*.5f,z+.106f*(i-2),
                            .203f,h,.064f+(i%2)*.012f,Bindings[(i+c+2*r)%Bindings.Length]);
                    }
                }
            }
            return ok;
        }

        static bool BuildChair(Transform root,Material p)
        {
            bool ok=true;
            void B(string n,float x,float y,float z,float w,float h,float d,Color c)
            {if(!CanonicalProvisionalGeometry.Part(root,n,new Vector3(x,y,z),new Vector3(w,h,d),p,c))ok=false;}
            foreach(float x in new[]{-.29f,.29f})foreach(float z in new[]{-.256f,.256f})
                B("Nussbaumfuß",x,.075f,z,.083f,.15f,.085f,Shade);
            B("Sesselzarge",0,.225f,0,.753f,.154f,.735f,Olive);
            if(!Rounded(root,"Abgerundetes Sitzkissen","Shop recover seat upholstery.asset",.085f,
                new(0,.365f,.065f),new(.616f,.147f,.645f),p,OliveTrim)||
               !Rounded(root,"Abgerundete Rückenpolsterung","Shop recover chair back.asset",.070f,
                new(0,.599f,-.282f),new(.736f,.642f,.205f),p,Olive))return false;
            foreach(float x in new[]{-.328f,.328f})
            {
                B("Armstütze",x,.403f,.038f,.143f,.276f,.599f,Olive);
                B("Armauflage",x,.559f,.040f,.154f,.057f,.620f,OliveTrim);
            }
            return ok;
        }

        // A closed rounded rectangle extruded vertically with shared UVs; only corner
        // samples and two triangular fans, as opposed to a stack of visible stepped boxes.
        static bool Rounded(Transform root,string label,string file,float radius,Vector3 center,
            Vector3 size,Material p,Color color)
        {
            var visual=CanonicalProvisionalGeometry.Part(root,label,center,size,p,color);
            if(!visual)return false;
            var folder=Path.GetDirectoryName(root.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var path=folder+"/"+file;
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh)
            {
                const int scales=5;
                var ring=new List<Vector2>();
                for(int q=0;q<4;q++)
                {
                    float a=q*Mathf.PI*.5f,b=(q+1)*Mathf.PI*.5f,mid=(a+b)*.5f;
                    var corner=new Vector2(Mathf.Sign(Mathf.Cos(mid))*(size.x*.5f-radius),
                        Mathf.Sign(Mathf.Sin(mid))*(size.z*.5f-radius));
                    for(int i=0;i<=scales;i++)
                    {
                        var t=Mathf.Lerp(a,b,i/(float)scales);
                        ring.Add(corner+radius*new Vector2(Mathf.Cos(t),Mathf.Sin(t)));
                    }
                }
                int n=ring.Count; var verts=new List<Vector3>();var inds=new List<int>();var uv=new List<Vector2>();
                void V(Vector3 v){verts.Add(v);uv.Add(new Vector2(v.x/size.x+.5f,v.z/size.z+.5f));}
                for(int y=0;y<2;y++)foreach(var q in ring)V(new Vector3(q.x,size.y*(y-.5f),q.y));
                V(Vector3.down*size.y*.5f);V(Vector3.up*size.y*.5f);
                for(int i=0;i<n;i++)
                {
                    int j=(i+1)%n;
                    inds.AddRange(new[]{2*n,i,j,2*n+1,j+n,i+n,i,i+n,j+n,i,j+n,j});
                }
                mesh=new Mesh{name=label};mesh.SetVertices(verts);mesh.SetTriangles(inds,0);mesh.SetUVs(0,uv);
                mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,path);
                if(!AssetDatabase.Contains(mesh)){Object.DestroyImmediate(mesh);return false;}
            }
            if(Vector3.Distance(mesh.bounds.size,size)>.001f)return false;
            visual.localScale=Vector3.one;visual.GetComponent<MeshFilter>().sharedMesh=mesh;
            return true;
        }
    }
}
