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
    // Private near street names only. Real world-space depth seen through the
    // existing glazing; neither a wallpaper plane nor another playable space.
    internal static class CanonicalShopVistaForeground
    {
        internal const string Name="Buchhaim · Pflaster und Gassenlaternen";
        const float NearZ=11.85f,FarZ=14.32f,Left=-14.6f,Right=14.4f,Ground=.06f;
        const int Dark=0,Stone=1,Pale=2,Moss=3,Iron=4,Glass=5;

        internal static bool TryMount(Transform world,Material palette)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||!world||!palette||
               !palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
               !PrivateVeroQualia.SceneEligible(world.gameObject.scene))return false;
            var street=world.Find(CanonicalShopStreetRecovery.ObjectName);
            var deck=world.Find("Street approach · temporary audit/Temporary street footing (not exterior art)");
            var store=world.Find("Erdgeschoss");
            if(!street||street.Find(Name)||!deck||!deck.TryGetComponent<BoxCollider>(out var slab)||
               !slab.enabled||slab.bounds.max.z+.20f>NearZ||!store||
               Vector3.Distance(street.localScale,Vector3.one)>.001f||
               street.localPosition.sqrMagnitude>1e-8f||
               Quaternion.Angle(street.localRotation,Quaternion.identity)>.01f)return false;
            var guards=store.GetComponentsInChildren<Transform>(true);
            if(!Enumerable.Range(0,5).All(i=>guards.Count(g=>g.name.StartsWith(
                "Audit guard · window/1/front/"+i+" · ",StringComparison.Ordinal))==1))return false;
            var folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;

            var saved=new List<(string path,Object asset)>();
            GameObject root=null;
            try
            {
                var stage=new Stage();
                stage.Build();
                var mesh=stage.Finish();
                Keep(mesh,folder+"/Shop vista foreground.asset");
                var colors=new[]{
                    new Color(.20f,.172f,.142f),new Color(.31f,.265f,.209f),new Color(.39f,.342f,.27f),
                    new Color(.178f,.206f,.121f),new Color(.105f,.091f,.063f),new Color(.61f,.353f,.145f)
                };
                var materials=new Material[colors.Length];
                for(int i=0;i<colors.Length;i++)
                {
                    var mat=new Material(palette.shader){name="Buchhaim · Pflaster/Laterne "+i,color=colors[i]};
                    mat.SetFloat("_Metallic",i==Iron?.62f:0);
                    mat.SetFloat("_Smoothness",i==Iron?.34f:i==Glass?.26f:.19f);
                    if(i==Glass)
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor",new Color(.22f,.092f,.018f));
                    }
                    Keep(mat,folder+"/Shop vista foreground "+i+".mat");
                    materials[i]=mat;
                }
                root=new GameObject(Name);
                root.transform.SetParent(street,false); // same dollhouse visibility filter when the street is hidden
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=root.AddComponent<MeshRenderer>();r.sharedMaterials=materials;
                r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;
                return true;
            }
            catch(Exception e)
            {
                if(root)Object.DestroyImmediate(root);
                for(int i=saved.Count-1;i>=0;i--)
                {
                    var v=saved[i];
                    if(AssetDatabase.Contains(v.asset))AssetDatabase.DeleteAsset(v.path);
                    else if(v.asset)Object.DestroyImmediate(v.asset);
                }
                Debug.LogWarning("Buchhaim-Nahstaffel nicht montiert: "+e.Message);
                return false;
            }

            void Keep(Object o,string path)
            {
                if(AssetDatabase.LoadMainAssetAtPath(path))
                {Object.DestroyImmediate(o);throw new InvalidOperationException("Vordergrund-Studienpfad schon belegt.");}
                saved.Add((path,o));
                AssetDatabase.CreateAsset(o,path);
                if(!AssetDatabase.Contains(o))throw new InvalidOperationException("Privates Asset nicht gespeichert.");
            }
        }

        sealed class Stage
        {
            readonly List<Vector3> v=new();
            readonly List<Vector2> uv=new();
            readonly List<int>[] idx={new(),new(),new(),new(),new(),new()};
            uint seed=56827;
            float Random01()
            {
                seed=unchecked(seed*1664525u+1013904223u);
                return (seed>>8)/16777216f;
            }

            internal void Build()
            {
                Flat(Left,Right,NearZ,FarZ,Ground-.015f,Dark);
                for(int row=0;row<6;row++)
                {
                    float nz=NearZ+row*.40f;
                    for(float x=Left-(row%2)*.24f; x<Right;)
                    {
                        float w=.37f+Random01()*.34f,next=x+w;
                        float x0=Mathf.Max(Left,x+.008f),x1=Mathf.Min(Right,next-.008f);
                        if(x1-x0>.045f)
                        {
                            float shade=Random01(),y=Ground+Random01()*.004f;
                            int m=shade<.045f?Moss:shade<.24f?Pale:shade<.85f?Stone:Dark;
                            Flat(x0,x1,nz+.012f,nz+.386f,y,m);
                        }
                        x=next;
                    }
                }
                // Gutter band, not a blocking raised curb.
                for(int i=0;i<12;i++)
                {
                    float a=Left+(Right-Left)*i/12,b=Left+(Right-Left)*(i+1)/12;
                    Flat(a+.009f,b-.009f,14.265f,14.32f,Ground+.003f,i%4==0?Moss:Pale);
                }
                // Uneven placement: narrow silhouettes that don't fill the window openings.
                Lantern(-11.82f,12.81f,2.52f);
                Lantern(-4.28f,13.43f,2.39f);
                Lantern(5.52f,12.57f,2.68f);
                Lantern(12.54f,13.39f,2.43f);
            }

            void Flat(float a,float b,float z0,float z1,float y,int m) =>
                Quad(new(a,y,z0),new(a,y,z1),new(b,y,z1),new(b,y,z0),Vector3.up,m);

            void Lantern(float x,float z,float h)
            {
                float y=Ground+.003f,top=y+h;
                Tube(x,z,y,y+.16f,.127f,.108f,Stone);
                Tube(x,z,y+.15f,y+.33f,.081f,.059f,Iron);
                Tube(x,z,y+.32f,top-.40f,.041f,.029f,Iron);
                Tube(x,z,top-.42f,top-.37f,.060f,.116f,Iron);
                Tube(x,z,top-.37f,top-.12f,.115f,.080f,Glass);
                Tube(x,z,top-.12f,top-.075f,.104f,.104f,Iron);
                Tube(x,z,top-.075f,top,.104f,.020f,Iron);
                Tube(x,z,top,top+.035f,.023f,.018f,Iron);
                foreach(var k in new[]{new Vector2(1,0),new Vector2(-1,0),new Vector2(0,1),new Vector2(0,-1)})
                    Tube(x+k.x*.088f,z+k.y*.088f,top-.37f,top-.10f,.008f,.009f,Iron);
            }

            void Tube(float x,float z,float y0,float y1,float r0,float r1,int m)
            {
                const int n=6;
                for(int i=0;i<n;i++)
                {
                    float a=i*2*Mathf.PI/n,b=(i+1)*2*Mathf.PI/n;
                    var u=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var w=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                    var lo=new Vector3(x,y0,z);var hi=new Vector3(x,y1,z);
                    Quad(lo+u*r0,hi+u*r1,hi+w*r1,lo+w*r0,u+w,m);
                    Tri(hi,hi+u*r1,hi+w*r1,Vector3.up,m);
                }
            }

            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 direction,int m)
            {Tri(a,b,c,direction,m);Tri(a,c,d,direction,m);}
            void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 direction,int m)
            {
                if(Vector3.Dot(Vector3.Cross(b-a,c-a),direction)<0){var q=b;b=c;c=q;}
                int i=v.Count;
                foreach(var p in new[]{a,b,c}){v.Add(p);uv.Add(new Vector2(p.x*.4f,p.z*.4f+p.y*.15f));}
                idx[m].AddRange(new[]{i,i+1,i+2});
            }

            internal Mesh Finish()
            {
                if(v.Count<1000||v.Count>5600||idx.Any(a=>a.Count==0)||
                   v.Any(p=>p.x<Left-.001f||p.x>Right+.001f||p.z<NearZ-.001f||
                       p.z>FarZ+.001f||p.y<0||p.y>2.8f))
                    throw new InvalidOperationException("Vordergrund-Hülle oder Mobilbudget überschritten.");
                var mesh=new Mesh{name="Buchhaim · echte Nahstaffel"};
                mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.subMeshCount=idx.Length;
                for(int i=0;i<idx.Length;i++)mesh.SetTriangles(idx[i],i);
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
