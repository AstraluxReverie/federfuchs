using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Federfuchs.Native.VeroQualia;
using Object=UnityEngine.Object;

namespace Federfuchs.Native.Editor
{
    // Volumetric bays attached to the existing first terrace, not added walk space.
    internal static class CanonicalShopStreetBookfronts
    {
        internal const string Name="Buchhaim · sechs Buchhändlerfronten";
        const int Iron=0,Oak=1,Limestone=2,Ink=3,Copper=4,Honey=5;
        static readonly (float x,float y,float z,float width,int motif)[] Shops=
        {
            (-12.4f,0f,14.4f,4.0f,0),(-7.3f,0f,17.1f,3.0f,1),
            (-2.8f,.05f,19.1f,3.6f,2),(4.9f,.3f,16.9f,3.5f,3),
            (9.4f,.55f,19.4f,4.1f,4),(14.55f,.5f,17.4f,3.55f,5)
        };

        internal static bool TryMount(Transform world,Material palette)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||!world||!palette||!palette.shader||
                palette.shader.name!="Universal Render Pipeline/Lit"||!PrivateVeroQualia.SceneEligible(world.gameObject.scene))
                return false;
            var street=world.Find(CanonicalShopStreetRecovery.ObjectName);
            var ground=world.Find("Erdgeschoss");
            if(!street||!ground||!street.Find(CanonicalShopVistaForeground.Name)||street.Find(Name)||
                street.localPosition.sqrMagnitude>1e-8f||Quaternion.Angle(street.localRotation,Quaternion.identity)>.01f||
                Vector3.Distance(street.localScale,Vector3.one)>.001f||
                !street.TryGetComponent<MeshFilter>(out var skyline)||!skyline.sharedMesh||!skyline.sharedMesh.isReadable)
                return false;
            var guards=ground.GetComponentsInChildren<Transform>(true);
            if(!Enumerable.Range(0,5).All(i=>guards.Count(g=>g.name.StartsWith("Audit guard · window/1/front/"+i+" · ",
                StringComparison.Ordinal))==1))return false;
            var roof=skyline.sharedMesh;
            var points=roof.vertices;
            // Each bay is attached to a real existing street-facing wall plane, not a floating screen.
            foreach(var s in Shops)
                if(points.Count(p=>Mathf.Abs(p.z-s.z)<.001f&&Mathf.Abs(p.x-s.x)<=s.width*.5f+.001f&&
                    Mathf.Abs(p.y-s.y)<.001f)<2)return false;
            var folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;

            var saved=new List<(string,Object)>();
            GameObject holder=null;
            try
            {
                var stage=new Stage();
                for(int i=0;i<Shops.Length;i++)
                {
                    var (x,y,z,w,m)=Shops[i];
                    stage.Bay(x,y,z,w,m);
                }
                var mesh=stage.Finish();
                Keep(mesh,"Bookhaim shopfronts.asset");
                var colors=new[]{
                    new Color(.115f,.080f,.056f),new Color(.31f,.158f,.085f),new Color(.42f,.353f,.265f),
                    new Color(.092f,.127f,.112f),new Color(.29f,.19f,.095f),new Color(.62f,.34f,.106f)
                };
                var mat=new Material[colors.Length];
                for(int i=0;i<colors.Length;i++)
                {
                    var m=new Material(palette.shader){name="Buchhaim · Läden "+i,color=colors[i]};
                    m.SetFloat("_Metallic",i==Copper?.52f:i==Iron?.18f:0f);
                    m.SetFloat("_Smoothness",i==Copper?.30f:.22f);
                    if(i==Honey)
                    {
                        m.SetColor("_EmissionColor",new Color(.13f,.051f,.012f,1f));
                        m.EnableKeyword("_EMISSION");
                    }
                    Keep(m,"Bookhaim shopfront "+i+".mat");mat[i]=m;
                }
                holder=new GameObject(Name);holder.transform.SetParent(street,false);
                holder.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=holder.AddComponent<MeshRenderer>();r.sharedMaterials=mat;
                r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;
                return true;
            }
            catch(Exception e)
            {
                if(holder)Object.DestroyImmediate(holder);
                for(int i=saved.Count-1;i>=0;i--)
                {
                    var (p,o)=saved[i];if(AssetDatabase.Contains(o))AssetDatabase.DeleteAsset(p);else if(o)Object.DestroyImmediate(o);
                }
                Debug.LogWarning("Buchhaimer Läden nicht montiert: "+e.Message);return false;
            }

            void Keep(Object obj,string label)
            {
                string path=folder+"/"+label;
                if(AssetDatabase.LoadMainAssetAtPath(path)){Object.DestroyImmediate(obj);throw new InvalidOperationException(label);}
                saved.Add((path,obj));AssetDatabase.CreateAsset(obj,path);
                if(!AssetDatabase.Contains(obj))throw new InvalidOperationException(label+" wurde nicht gespeichert.");
            }
        }

        sealed class Stage
        {
            readonly List<Vector3> v=new();
            readonly List<int>[] ix={new(),new(),new(),new(),new(),new()};
            internal void Bay(float x,float y,float z,float w,int n)
            {
                float door=x+(n%2==0?-.25f:.25f)*w,show=x+(n%2==0?.21f:-.21f)*w;
                int wood=n%3==0?Oak:n%3==1?Ink:Iron;
                // Thin recess backing offset from the old facade, then a clearly protruding jamb.
                Arch(door,y+.06f,z-.040f,.43f,1.66f,Iron,false);
                Arch(door,y+.06f,z-.116f,.48f,1.68f,Limestone,true);
                Box(door-.16f,y+.94f,z-.135f,.055f,.093f,.055f,Copper);
                Box(door,y+.05f,z-.130f,.94f,.065f,.26f,Limestone);
                float showWidth=w*.39f;
                Box(show,y+.90f,z-.064f,showWidth,1.25f,.076f,wood);
                Box(show,y+.91f,z-.109f,showWidth-.085f,1.09f,.033f,n%4==1?Ink:Honey);
                Box(show,y+.91f,z-.148f,.041f,1.10f,.057f,wood);
                Box(show,y+.86f,z-.158f,showWidth-.064f,.041f,.058f,wood);
                Box(show,y+.30f,z-.145f,showWidth+.18f,.064f,.19f,Limestone);
                // Closed colorful book silhouettes, separated widths and heights, inside visible lower bay.
                for(int i=0;i<5;i++)
                {
                    float q=show+(i-2)*showWidth*.147f;
                    float h=.21f+((i*3+n)%5)*.064f;
                    Box(q,y+.39f+h*.5f,z-.153f,showWidth*.090f,h,.035f,(n+i)%3==0?Oak:(n+i)%3==1?Ink:Copper);
                }
                if(n%2==0) // roofed bay, sloped away from the facade
                {
                    float d=.36f;float y0=y+1.53f;
                    for(int i=0;i<6;i++)
                    {
                        float a=show-showWidth*.55f+showWidth*1.10f*i/6f;
                        float b=a+showWidth*1.10f/6f;
                        Quad(new(a,y0,z-d),new(b,y0,z-d),new(b,y0+.20f,z-.025f),new(a,y0+.20f,z-.025f),Vector3.up,
                            i%2==0?Ink:Oak);
                    }
                }
                else Box(show,y+1.62f,z-.135f,showWidth+.11f,.075f,.22f,Limestone);
                // Hanging aprons with bookseller marks. No unsupported names/spelling at this distance.
                float s=x+(n%2==0?.115f:-.135f)*w,sy=y+2.35f+(n%3)*.10f;
                Box(s,sy+.28f,z-.09f,.061f,.062f,.22f,Iron);
                Box(s-.15f,sy+.19f,z-.205f,.019f,.17f,.028f,Iron);
                Box(s+.15f,sy+.19f,z-.205f,.019f,.17f,.028f,Iron);
                Box(s,sy,z-.202f,.54f,.36f,.063f,Iron);
                Box(s,sy,z-.245f,.49f,.31f,.034f,wood);
                Mark(s,sy,z-.267f,n%3);
            }

            void Mark(float x,float y,float z,int n)
            {
                var c=new Vector3(x,y,z);
                if(n==0)
                {
                    Ribbon(c+new Vector3(-.14f,.065f,0),c+new Vector3(-.14f,-.062f,0));
                    Ribbon(c+new Vector3(-.14f,-.062f,0),c+new Vector3(0,-.083f,0));
                    Ribbon(c+new Vector3(0,-.083f,0),c+new Vector3(.14f,-.062f,0));
                    Ribbon(c+new Vector3(.14f,-.062f,0),c+new Vector3(.14f,.065f,0));
                    Ribbon(c+new Vector3(-.14f,.065f,0),c+new Vector3(0,.042f,0));
                    Ribbon(c+new Vector3(0,.042f,0),c+new Vector3(.14f,.065f,0));
                    Ribbon(c+new Vector3(0,.042f,0),c+new Vector3(0,-.077f,0));return;
                }
                if(n==1)
                {
                    var a=c+new Vector3(-.12f,-.081f,0);var b=c+new Vector3(.13f,.08f,0);
                    Ribbon(a,b);
                    for(int i=1;i<5;i++)
                    {
                        var p=Vector3.Lerp(a,b,i/5f);
                        Ribbon(p,p+new Vector3(.018f,.05f,0));Ribbon(p,p+new Vector3(.064f,.006f,0));
                    }
                    return;
                }
                var old=c+Vector3.up*.101f;
                foreach(var p in new[]{c+Vector3.right*.101f,c+Vector3.down*.101f,c+Vector3.left*.101f,c+Vector3.up*.101f})
                {Ribbon(old,p);old=p;}
                Ribbon(c+new Vector3(-.06f,-.06f,0),c+new Vector3(.06f,.06f,0));
            }

            void Ribbon(Vector3 a,Vector3 b)
            {
                var t=(b-a).normalized;var r=new Vector3(-t.y,t.x,0)*.009f;
                Quad(a-r,b-r,b+r,a+r,Vector3.back,Copper);
            }
            void Arch(float x,float y,float z,float r,float legs,int mat,bool border)
            {
                if(border)
                {
                    Box(x-r+.028f,y+legs*.5f,z,.056f,legs,.125f,mat);
                    Box(x+r-.028f,y+legs*.5f,z,.056f,legs,.125f,mat);
                }
                else Box(x,y+legs*.5f,z,r*2f,legs,.051f,mat);
                const int seg=12;
                for(int i=0;i<seg;i++)
                {
                    float a=i*Mathf.PI/seg,b=(i+1)*Mathf.PI/seg;
                    var c=new Vector3(x,y+legs,z);var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                    var e=new Vector3(Mathf.Cos(b),Mathf.Sin(b),0);
                    if(border) Quad(c+d*r,c+e*r,c+e*(r-.06f),c+d*(r-.06f),Vector3.back,mat);
                    else Tri(c,c+d*r,c+e*r,Vector3.back,mat);
                }
            }

            void Box(float x,float y,float z,float w,float h,float d,int m)
            {
                float a=x-w*.5f,b=x+w*.5f,l=y-h*.5f,u=y+h*.5f,t=z+d;
                Vector3 A=new(a,l,z),B=new(b,l,z),C=new(b,l,t),D=new(a,l,t);
                Vector3 E=new(a,u,z),F=new(b,u,z),G=new(b,u,t),H=new(a,u,t);
                Quad(A,B,F,E,Vector3.back,m);Quad(B,C,G,F,Vector3.right,m);
                Quad(C,D,H,G,Vector3.forward,m);Quad(D,A,E,H,Vector3.left,m);
                Quad(E,F,G,H,Vector3.up,m);Quad(D,C,B,A,Vector3.down,m);
            }
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 face,int m)
            {Tri(a,b,c,face,m);Tri(a,c,d,face,m);}
            void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 face,int m)
            {
                var cross=Vector3.Cross(b-a,c-a);
                if(cross.sqrMagnitude<1e-12f)throw new InvalidOperationException("Degenerate book front.");
                if(Vector3.Dot(cross,face)<0)(b,c)=(c,b);
                int i=v.Count;v.Add(a);v.Add(b);v.Add(c);
                ix[m].AddRange(new[]{i,i+1,i+2});
            }

            internal Mesh Finish()
            {
                if(v.Count<2000||v.Count>6200||ix.Any(i=>i.Count==0)||
                    v.Any(p=>Mathf.Abs(p.x)>17f||p.y<0||p.y>4.5f||p.z<14.03f||p.z>19.65f))
                    throw new InvalidOperationException("Private bookfronts exceed fixed depth or mesh budget.");
                var mesh=new Mesh{name=Name};mesh.SetVertices(v);mesh.subMeshCount=ix.Length;
                for(int i=0;i<ix.Length;i++)mesh.SetTriangles(ix[i],i,false);
                mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
            }
        }
    }
}
