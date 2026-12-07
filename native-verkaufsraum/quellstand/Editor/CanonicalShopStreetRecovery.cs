using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Private low-poly skyline proof. Neither a city access route nor finished exterior art.
    internal static class CanonicalShopStreetRecovery
    {
        internal const string ObjectName="Buchhaim · tiefe historische Gassenkulisse";
        internal const float MinZ=11.85f,MaxZ=55f;
        const int Capacity=2600;
        const int Plaster=0,Slate=1,Dark=2,Stone=3,Copper=4,Warm=5,HillLime=6,HillSlate=7;

        internal static bool TryMount(Transform world,Material palette)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !world || !palette || !palette.shader ||
               palette.shader.name!="Universal Render Pipeline/Lit" ||
               !PrivateVeroQualia.SceneEligible(world.gameObject.scene) || world.Find(ObjectName) ||
               world.position.sqrMagnitude>1e-8f || Quaternion.Angle(world.rotation,Quaternion.identity)>.01f ||
               Vector3.Distance(world.lossyScale,Vector3.one)>.001f)return false;
            var approach=world.Find("Street approach · temporary audit");
            var deck=approach?approach.Find("Temporary street footing (not exterior art)"):null;
            if(!approach||!deck||!deck.TryGetComponent<BoxCollider>(out var slab)||!slab.enabled||
               slab.bounds.max.z+.20f>MinZ)return false;
            var folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var paths=new List<string>();
            var saved=new List<UnityEngine.Object>();
            GameObject holder=null;
            try
            {
                var stage=new Stage();
                stage.Build();
                var colors=new[]{
                    new Color(.30f,.24f,.20f),new Color(.153f,.196f,.214f),new Color(.095f,.074f,.064f),
                    new Color(.35f,.34f,.31f),new Color(.20f,.30f,.27f),new Color(.59f,.43f,.28f),
                    // Atmospheric distance is material-local: do not wash out the store with global fog.
                    new Color(.41f,.369f,.315f),new Color(.282f,.319f,.330f)
                };
                var materials=new Material[colors.Length];
                for(int i=0;i<materials.Length;i++)
                {
                    var path=folder+"/ShopRecoveredSkyline-"+i+".mat";
                    if(AssetDatabase.LoadMainAssetAtPath(path))throw new InvalidOperationException("The private skyline path already exists.");
                    var mat=new Material(palette.shader){name="Buchhaim · Ton "+i,color=colors[i]};
                    mat.SetFloat("_Metallic",i==Copper?.17f:0f);
                    mat.SetFloat("_Smoothness",i==Slate?.26f:.19f);
                    if(i==HillLime||i==HillSlate)
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor",colors[i].linear*.085f);
                    }
                    Persist(mat,path);
                    materials[i]=mat;
                }
                var mesh=stage.ToMesh();
                Persist(mesh,folder+"/ShopRecoveredSkyline.asset");
                holder=new GameObject(ObjectName);
                holder.transform.SetParent(world,false);
                holder.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=holder.AddComponent<MeshRenderer>();
                renderer.sharedMaterials=materials;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=true;
                return true;
            }
            catch(Exception e)
            {
                if(holder)UnityEngine.Object.DestroyImmediate(holder);
                for(int i=saved.Count-1;i>=0;i--)
                {
                    if(AssetDatabase.Contains(saved[i]))AssetDatabase.DeleteAsset(paths[i]);
                    else if(saved[i])UnityEngine.Object.DestroyImmediate(saved[i]);
                }
                Debug.LogWarning("Private Buchhaim skyline left unmounted: "+e.Message);
                return false;
            }

            void Persist(UnityEngine.Object asset,string path)
            {
                if(AssetDatabase.LoadMainAssetAtPath(path)){UnityEngine.Object.DestroyImmediate(asset);throw new InvalidOperationException("Private skyline geometry path exists.");}
                saved.Add(asset);paths.Add(path);
                AssetDatabase.CreateAsset(asset,path);
                if(!AssetDatabase.Contains(asset))throw new InvalidOperationException("Could not save private skyline geometry.");
            }
        }

        sealed class Stage
        {
            readonly List<Vector3> vertices=new List<Vector3>(Capacity*2);
            readonly List<int>[] indices={new(),new(),new(),new(),new(),new(),new(),new()};

            internal void Build()
            {
                // Three aperiodic, rising terraces; nearer silhouettes leave long sight gaps.
                House(-12.4f,0,14.4f,4.0f,4.7f,3.8f,1.3f,0);
                House(-7.3f,0,17.1f,3.0f,5.3f,4.5f,1.4f,1);
                House(-2.8f,.05f,19.1f,3.6f,4.4f,4.1f,1.15f,2);
                House(4.9f,.3f,16.9f,3.5f,5.05f,3.8f,1.22f,3);
                House(9.4f,.55f,19.4f,4.1f,4.15f,4.4f,1.36f,4);
                House(14.55f,.5f,17.4f,3.55f,5.35f,4.1f,1.15f,5);
                House(-15.4f,3.6f,27.7f,5.0f,5.1f,4.1f,1.48f,6);
                House(-9.45f,4.8f,32.7f,4.0f,4.4f,4.2f,1.7f,7);
                House(.3f,4.2f,27.4f,4.0f,6.21f,4.0f,1.85f,8);
                House(5.15f,5f,30.4f,4.0f,5.75f,4.2f,1.3f,9);
                House(11.45f,5.2f,37.5f,4.4f,5.2f,4.2f,1.5f,10);
                House(18.9f,6.45f,38.8f,4.8f,5.2f,4.7f,1.7f,11);
                Tower(-6.3f,6.4f,33.4f,2.1f,5.8f,2.6f);
                Tower(7.0f,9.1f,46.8f,2.7f,6.9f,3.2f);
                Tower(-14.65f,10.15f,48.5f,3.55f,7.3f,3.4f);
                Tower(16.0f,7.9f,43.2f,2.8f,6.7f,2.85f);
                Bridge(-4.9f,1.8f,4.7f,26.8f,1.70f);
                Bridge(8.1f,17.0f,7.05f,38.1f,1.94f);

                // Upper silhouette projected through four real apertures. These are staggered
                // masonry volumes, not a second streetscape, backdrop plane or traversal route.
                // Keep low connectors behind the crest; retain alternating patches of sky.
                HillHouse(-18.1f,47.9f,4.0f,11.3f,15.4f,17.6f,3.8f);
                HillHouse(-13.0f,49.0f,4.4f,12.2f,16.0f,18.3f,4.0f);
                HillHouse(-8.8f,51f,3.20f,13.2f,17.95f,21.75f,3.4f);
                HillHouse(-5.4f,50.4f,2.50f,13.4f,16.7f,18.65f,3.5f);
                HillHouse(-2.3f,51f,3.25f,13.8f,18.35f,22.0f,3.2f);
                HillHouse(2.35f,51.25f,3.95f,12.5f,15.1f,18.0f,3.2f);
                HillHouse(6.7f,49.2f,3.8f,12.3f,15.7f,18.0f,4.0f);
                HillHouse(10.6f,51f,3.05f,13.7f,18.05f,22.2f,3.45f);
                HillHouse(15.2f,51f,3.70f,13.05f,18.15f,21.9f,3.25f);
                HillHouse(19.25f,49.75f,4.20f,11.8f,15.75f,18.5f,3.6f);
                // Open arch under the broken roof line and stepped masonry at the terrace feet.
                Bridge(11.98f,13.47f,15.1f,52.2f,1.04f,HillLime,HillSlate);
                HillFoot(-15.65f,48.05f,9.2f,12.25f,3.98f);
                HillFoot(-8.1f,49.12f,6.1f,13.43f,4.35f);
                HillFoot(-2.01f,50.43f,6.32f,14.05f,4.12f);
                HillFoot(4.35f,49.45f,6.9f,12.68f,4.43f);
                HillFoot(10.60f,50.8f,6.0f,13.92f,3.85f);
                HillFoot(16.70f,49.97f,8.35f,13.27f,4.60f);
                HillFoot(20.24f,49.95f,4.62f,12.0f,4.42f);
            }

            void HillFoot(float x,float z,float w,float y,float d)
            {
                // Three retaining terraces gradually rise rather than hanging over the hillside.
                float rise=(x+24f)*.018f;
                Box(x,0,z,w,4.6f+rise,d,HillSlate);
                Box(x,4.58f+rise,z+.14f,w-.19f,4.72f+rise,d-.14f,HillSlate);
                float shoulder=9.27f+rise*2f;
                Box(x,shoulder,z+.27f,w-.38f,y-shoulder,d-.27f,HillLime);
            }

            void HillHouse(float x,float z,float w,float y,float shoulders,float top,float d)
            {
                Box(x,y,z,w,shoulders-y,d,HillLime);
                Box(x,shoulders-.20f,z-.035f,w+.12f,.15f,d+.07f,HillSlate);
                // Two receding pitches form a more distinct outline than a duplicate near roof.
                float h=top-shoulders;
                var a=new Vector3(x-w*.5f,shoulders,z);
                var b=new Vector3(x+w*.5f,shoulders,z);
                var c=new Vector3(x-w*.31f,shoulders+h*.52f,z);
                var e=new Vector3(x+w*.24f,shoulders+h*.52f,z);
                var peak=new Vector3(x+.08f,top,z);
                Vector3 t=Vector3.forward*d;
                Quad(a,b,e,c,Vector3.back,HillLime);
                Quad(a+t,b+t,e+t,c+t,Vector3.forward,HillLime);
                Tri(c,e,peak,Vector3.back,HillLime);
                Tri(c+t,e+t,peak+t,Vector3.forward,HillLime);
                Quad(a,c,c+t,a+t,Vector3.left,HillSlate);
                Quad(c,peak,peak+t,c+t,Vector3.left,HillSlate);
                Quad(peak,e,e+t,peak+t,Vector3.right,HillSlate);
                Quad(e,b,b+t,e+t,Vector3.right,HillSlate);
                for(int i=-1;i<=1;i++)
                {
                    float px=x+i*w*.25f, s=shoulders-.87f;
                    Quad(new Vector3(px-.086f,s-.29f,z-.014f),new Vector3(px+.086f,s-.29f,z-.014f),
                        new Vector3(px+.086f,s+.29f,z-.014f),new Vector3(px-.086f,s+.29f,z-.014f),Vector3.back,HillSlate);
                }
            }

            void House(float x,float y,float z,float w,float h,float d,float rise,int n)
            {
                Box(x,y,z,w,h,d,n%4==0?Stone:Plaster);
                Roof(x,y+h,z,w+.22f,d+.22f,rise,n%5==1?Copper:Slate);
                // Repeated narrow inset shapes are intentionally missing on some faces.
                int count=n%3==0?3:2;
                for(int row=0;row<2;row++)
                for(int i=0;i<count;i++)
                {
                    float px=x+w*((i+1f)/(count+1f)-.5f), height=h*(.34f+row*.36f);
                    var style=(n+i+row*2)%7==1?Warm:Dark;
                    Quad(new Vector3(px-.135f,y+height-.28f,z-.008f),new Vector3(px+.135f,y+height-.28f,z-.008f),
                        new Vector3(px+.135f,y+height+.28f,z-.008f),new Vector3(px-.135f,y+height+.28f,z-.008f),Vector3.back,style);
                }
                if(n%3==1)Box(x+w*.16f,y+h*.51f,z-.265f,w*.31f,.85f,.28f,Dark);
                if(n%4==2)Box(x+w*.26f,y+h+rise*.45f,z+d*.46f,.36f,1.25f,.40f,Stone);
            }

            void Tower(float x,float y,float z,float w,float h,float spike)
            {
                Box(x,y,z,w,h,w,Stone);
                float y0=y+h, d=w*.57f, m=z+w*.5f;
                Vector3 a=new(x-d,y0,m-d),b=new(x+d,y0,m-d),c=new(x+d,y0,m+d),e=new(x-d,y0,m+d);
                var peak=new Vector3(x+w*.11f,y0+spike,m);
                Tri(a,b,peak,Vector3.back,Copper);Tri(b,c,peak,Vector3.right,Copper);
                Tri(c,e,peak,Vector3.forward,Copper);Tri(e,a,peak,Vector3.left,Copper);
                Box(x,y+h*.72f,z-.020f,w*.115f,.51f,.032f,Dark);
            }

            void Bridge(float a,float b,float y,float z,float rise,int body=Stone,int rail=Dark)
            {
                float w=b-a;
                Box((a+b)*.5f,y+rise+.12f,z,w,.19f,.8f,body);
                for(int i=0;i<8;i++)
                {
                    float x0=Mathf.Lerp(a,b,i/8f),x1=Mathf.Lerp(a,b,(i+1)/8f), top=y+rise+.13f;
                    float p0=y+rise*Mathf.Sin(Mathf.PI*i/8f),p1=y+rise*Mathf.Sin(Mathf.PI*(i+1)/8f);
                    Quad(new Vector3(x0,p0,z),new Vector3(x1,p1,z),new Vector3(x1,top,z),new Vector3(x0,top,z),Vector3.back,body);
                    Quad(new Vector3(x0,p0,z+.8f),new Vector3(x1,p1,z+.8f),new Vector3(x1,top,z+.8f),new Vector3(x0,top,z+.8f),Vector3.forward,body);
                    Quad(new Vector3(x0,p0,z),new Vector3(x1,p1,z),new Vector3(x1,p1,z+.8f),new Vector3(x0,p0,z+.8f),Vector3.down,body);
                }
                for(int i=0;i<10;i++)Box(a+w*(i+.5f)/10f,y+rise+.31f,z-.04f,.087f,.21f,.09f,rail);
                Box((a+b)*.5f,y+rise+.50f,z-.05f,w,.064f,.08f,rail);
            }

            void Roof(float x,float y,float z,float w,float d,float rise,int mat)
            {
                float a=x-w*.5f,b=x+w*.5f,f=z-.11f,t=z+d-.11f;
                var p=new Vector3(x+w*.065f,y+rise,f);var q=new Vector3(p.x,p.y,t);
                var fa=new Vector3(a,y,f);var fb=new Vector3(b,y,f);var ta=new Vector3(a,y,t);var tb=new Vector3(b,y,t);
                Tri(fa,fb,p,Vector3.back,Dark);Tri(ta,tb,q,Vector3.forward,Dark);
                Quad(fa,p,q,ta,Vector3.up,mat);Quad(p,fb,tb,q,Vector3.up,mat);
            }

            void Box(float x,float y,float z,float w,float h,float d,int mat)
            {
                float a=x-w*.5f,b=x+w*.5f,f=z,t=z+d,u=y+h;
                Vector3 A=new(a,y,f),B=new(b,y,f),C=new(b,y,t),D=new(a,y,t);
                Vector3 E=new(a,u,f),F=new(b,u,f),G=new(b,u,t),H=new(a,u,t);
                Quad(A,B,F,E,Vector3.back,mat);Quad(B,C,G,F,Vector3.right,mat);Quad(C,D,H,G,Vector3.forward,mat);
                Quad(D,A,E,H,Vector3.left,mat);Quad(E,F,G,H,Vector3.up,mat);Quad(D,C,B,A,Vector3.down,mat);
            }

            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal,int mat)
            { Tri(a,b,c,normal,mat);Tri(a,c,d,normal,mat); }

            void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 normal,int mat)
            {
                var cross=Vector3.Cross(b-a,c-a);
                if(cross.sqrMagnitude<1e-10f)throw new InvalidOperationException("Degenerate skyline triangle.");
                if(Vector3.Dot(cross,normal)<0){var swap=b;b=c;c=swap;}
                int i=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);
                indices[mat].Add(i);indices[mat].Add(i+1);indices[mat].Add(i+2);
            }

            internal Mesh ToMesh()
            {
                if(vertices.Count==0||vertices.Count/3>Capacity||
                   vertices.Exists(v=>!float.IsFinite(v.x)||!float.IsFinite(v.y)||!float.IsFinite(v.z)||
                       v.z<MinZ||v.z>MaxZ||Mathf.Abs(v.x)>24f||v.y<-.01f||v.y>23f))
                    throw new InvalidOperationException("Skyline exceeds its geometry or depth budget.");
                var mesh=new Mesh{name="Buchhaim · gestaffelte Altstadt"};
                mesh.SetVertices(vertices);mesh.subMeshCount=indices.Length;
                for(int i=0;i<indices.Length;i++)mesh.SetTriangles(indices[i],i,false);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
