using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;
using Object=UnityEngine.Object;

namespace Federfuchs.Native.Editor
{
    internal static class CanonicalShopRegisterMount
    {
        internal const string Name="Tresen · historische Registrierkasse";
        const float Top=1.170f, HalfX=.086f, HalfZ=.119f, Height=.184f;
        static readonly Vector3 Station=new(.578f,Top,0f);
        static readonly string[] Finishes={"Ebonisiertes Walnussholz","Gussmessing","Schwarze Emaille","Elfenbeinfarbenes Zelluloid"};
        static readonly Color[] Colors={new(.092f,.051f,.031f),new(.43f,.27f,.10f),new(.035f,.043f,.044f),new(.67f,.54f,.34f)};

        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))return false;
            var checkout=furnishings.Find("eg-checkout");
            if(!checkout||checkout.Find(Name)||Quaternion.Angle(checkout.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(checkout.lossyScale,Vector3.one)>.001f)return false;
            var mounted=checkout.Find(CanonicalShopCheckoutRecovery.Name);
            var prefab=mounted?PrefabUtility.GetCorrespondingObjectFromSource(mounted.gameObject):null;
            if(!prefab||!CanonicalShopCheckoutRecovery.IsPinnedSourcePath(AssetDatabase.GetAssetPath(prefab))||
                !TopSupported(checkout,mounted))return false;
            var envelope=new Bounds(checkout.TransformPoint(Station+Vector3.up*(Height*.5f+.002f)),
                new Vector3(2f*(HalfX+.008f),Height-.002f,2f*(HalfZ+.008f)));
            if(checkout.GetComponentsInChildren<Renderer>(false).Any(r=>r.enabled&&!r.forceRenderingOff&&
                !r.transform.IsChildOf(mounted)&&r.bounds.Intersects(envelope)))return false;
            Physics.SyncTransforms();
            if(checkout.GetComponentsInChildren<Collider>(false).Any(c=>c.enabled&&c.isTrigger&&c.bounds.Intersects(envelope)))
                return false;
            string folder=Path.GetDirectoryName(checkout.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var paths=new List<string>();
            var owned=new List<Object>();
            GameObject holder=null;
            try
            {
                var shell=BuildShell();owned.Add(shell);
                if(shell.bounds.min.x<-HalfX||shell.bounds.max.x>HalfX||shell.bounds.min.z<-HalfZ||
                    shell.bounds.max.z>HalfZ||shell.bounds.min.y<-.001f||shell.bounds.max.y>Height||shell.vertexCount>3400)
                    throw new InvalidOperationException("Vorgegebener Kassenplatz überschritten.");
                Save(shell,"Shop historic register geometry.asset");
                var mats=new Material[Finishes.Length];
                for(int i=0;i<mats.Length;i++)
                {
                    var mat=new Material(palette.shader){name="Kasse · "+Finishes[i],color=Colors[i]};
                    owned.Add(mat);mat.SetFloat("_Metallic",i==1?.68f:0f);mat.SetFloat("_Smoothness",i==2?.4f:.26f);
                    Save(mat,"Shop historic register "+i+".mat");mats[i]=mat;
                }
                holder=new GameObject(Name);holder.layer=checkout.gameObject.layer;
                holder.transform.SetParent(checkout,false);holder.transform.localPosition=Station;
                holder.AddComponent<MeshFilter>().sharedMesh=shell;
                holder.AddComponent<MeshRenderer>().sharedMaterials=mats;
                var key=GameObject.CreatePrimitive(PrimitiveType.Cube);
                key.name="Elfenbeinfarbene Prüftaste";key.layer=holder.layer;
                key.transform.SetParent(holder.transform,false);
                key.transform.localPosition=new Vector3(0f,.074f,-.070f);
                key.transform.localScale=new Vector3(.018f,.007f,.017f);
                Object.DestroyImmediate(key.GetComponent<Collider>());
                key.GetComponent<MeshRenderer>().sharedMaterial=mats[3];
                var tap=holder.AddComponent<BoxCollider>();tap.isTrigger=true;
                tap.center=new Vector3(0f,.087f,-.065f);tap.size=new Vector3(.090f,.057f,.066f);
                var use=holder.AddComponent<CanonicalShopRegisterUse>();use.TapTarget=tap;use.Key=key.transform;
                return true;
            }
            catch(Exception e)
            {
                if(holder)Object.DestroyImmediate(holder);
                foreach(var path in paths)AssetDatabase.DeleteAsset(path);
                foreach(var asset in owned)if(asset&&!AssetDatabase.Contains(asset))Object.DestroyImmediate(asset);
                Debug.LogWarning("Historische Registrierkasse wurde nicht montiert: "+e.Message);
                return false;
            }
            void Save(Object item,string label)
            {
                var path=folder+"/"+label;
                if(AssetDatabase.LoadMainAssetAtPath(path))throw new InvalidOperationException(label);
                AssetDatabase.CreateAsset(item,path);
                if(!AssetDatabase.Contains(item))throw new InvalidOperationException(label);
                paths.Add(path);
            }
        }

        static bool TopSupported(Transform checkout,Transform view)
        {
            var points=(from x in new[]{-HalfX,0f,HalfX} from z in new[]{-HalfZ,0f,HalfZ}
                select new Vector2(Station.x+x,Station.z+z)).ToArray();
            var found=new bool[points.Length];
            foreach(var filter in view.GetComponentsInChildren<MeshFilter>(false))
            {
                if(!filter.name.StartsWith("04",StringComparison.Ordinal)||!filter.sharedMesh||!filter.sharedMesh.isReadable||
                    !filter.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||r.forceRenderingOff)continue;
                var matrix=checkout.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                var v=filter.sharedMesh.vertices;var t=filter.sharedMesh.triangles;
                for(int i=0;i<t.Length;i+=3)
                {
                    var a=matrix.MultiplyPoint3x4(v[t[i]]);var b=matrix.MultiplyPoint3x4(v[t[i+1]]);var c=matrix.MultiplyPoint3x4(v[t[i+2]]);
                    if(Mathf.Abs(a.y-Top)>.001f||Mathf.Abs(b.y-Top)>.001f||Mathf.Abs(c.y-Top)>.001f||
                        Vector3.Cross(b-a,c-a).y<.000001f)continue;
                    var aa=new Vector2(a.x,a.z);var bb=new Vector2(b.x,b.z);var cc=new Vector2(c.x,c.z);
                    for(int j=0;j<points.Length;j++)
                        if(!found[j]&&Side(aa,bb,points[j])<=.000001f&&Side(bb,cc,points[j])<=.000001f&&
                            Side(cc,aa,points[j])<=.000001f)found[j]=true;
                }
            }
            return found.All(x=>x);
        }
        static float Side(Vector2 a,Vector2 b,Vector2 p)=>(b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);

        static Mesh BuildShell()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();
            var ix=new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()};
            Box(0,0,.013f,0,.166f,.026f,.232f);
            Box(1,0,.027f,0,.165f,.004f,.223f);
            Box(0,0,.043f,.010f,.146f,.023f,.191f);
            // Tiered registrar drum, sliding-money-drawer moulding and inclined keyboard at staff side (-Z).
            Box(1,0,.108f,.041f,.154f,.110f,.093f);
            Box(0,0,.122f,.042f,.142f,.098f,.079f);
            Box(1,0,.171f,.041f,.150f,.022f,.075f);
            Box(2,0,.125f,-.001f,.118f,.032f,.009f);
            Box(1,0,.111f,-.006f,.128f,.004f,.006f);
            Box(1,0,.051f,-.060f,.149f,.022f,.105f,-10f);
            Box(2,0,.057f,-.061f,.134f,.014f,.094f,-10f);
            Box(2,0,.045f,-.104f,.099f,.018f,.012f);
            Box(1,0,.042f,-.112f,.039f,.006f,.006f);
            for(int col=-2;col<=2;col++)
            for(int row=0;row<3;row++)
            {
                if(col==0&&row==1)continue;
                Box(row==0?1:3,col*.024f,.070f+row*.003f,-.094f+row*.024f,.016f,.007f,.014f);
            }
            // Slim numbers on the black glass and small return capitals flank each side.
            for(int i=-2;i<=2;i++)
            {
                Box(3,i*.019f,.125f,-.006f,.004f,.013f,.003f);
                Box(3,i*.019f+.0035f,.120f,-.006f,.007f,.003f,.003f);
            }
            foreach(int side in new[]{-1,1})
            {
                Box(1,side*.074f,.112f,.041f,.009f,.087f,.048f);
                Box(2,side*.079f,.112f,.041f,.004f,.068f,.033f);
                Box(1,side*.082f,.112f,.041f,.002f,.021f,.020f);
            }

            var mesh=new Mesh{name=Name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.subMeshCount=ix.Length;
            for(int i=0;i<ix.Length;i++)mesh.SetTriangles(ix[i],i,false);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;

            void Box(int material,float x,float y,float z,float w,float h,float d,float roll=0)
            {
                var a=new Vector3(w,h,d)*.5f;
                var c=new Vector3(x,y,z);
                var rot=Quaternion.Euler(roll,0,0);
                Vector3 P(int xx,int yy,int zz)=>c+rot*Vector3.Scale(a,new Vector3(xx,yy,zz));
                Quad(P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1));
                Quad(P(1,-1,1),P(1,1,1),P(-1,1,1),P(-1,-1,1));
                Quad(P(-1,-1,1),P(-1,1,1),P(-1,1,-1),P(-1,-1,-1));
                Quad(P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1));
                Quad(P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1));
                Quad(P(-1,-1,1),P(-1,-1,-1),P(1,-1,-1),P(1,-1,1));
                void Quad(Vector3 a0,Vector3 a1,Vector3 a2,Vector3 a3)
                {
                    int n=v.Count;v.AddRange(new[]{a0,a1,a2,a3});
                    uv.AddRange(new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)});
                    ix[material].AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                }
            }
        }
    }
}
