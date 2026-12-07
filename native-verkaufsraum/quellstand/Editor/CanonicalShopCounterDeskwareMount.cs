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
    // A compact prepared work surface, not a writing/grab action.
    internal static class CanonicalShopCounterDeskwareMount
    {
        internal const string Name="Tresen · Schreibzeug und Packpapier";
        const float Top=1.170f;
        const float MinX=.680f, MaxX=.853f, MinZ=-.166f, MaxZ=.125f;
        static readonly string[] Names={"Olivleder","Büttenpapier","Kraftpapier","Schwarze Tinte","Gealtertes Messing"};
        static readonly Color[] Tone={new(.110f,.132f,.061f),new(.67f,.57f,.42f),new(.43f,.28f,.15f),
            new(.035f,.055f,.069f),new(.52f,.34f,.13f)};

        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))
                return false;
            var checkout=furnishings.Find("eg-checkout");
            if(!checkout||checkout.Find(Name)||Quaternion.Angle(checkout.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(checkout.lossyScale,Vector3.one)>.001f)return false;
            var mounted=checkout.Find(CanonicalShopCheckoutRecovery.Name);
            var prefab=mounted?PrefabUtility.GetCorrespondingObjectFromSource(mounted.gameObject):null;
            if(!prefab||!CanonicalShopCheckoutRecovery.IsPinnedSourcePath(AssetDatabase.GetAssetPath(prefab))||
                !TopSupported(checkout,mounted))return false;
            // Keep this footprint out of the expanded rest area, including possible future cushion.
            var zone=new Bounds(new Vector3((MinX+MaxX)*.5f,Top+.057f,(MinZ+MaxZ)*.5f),
                new Vector3(MaxX-MinX,.108f,MaxZ-MinZ));
            var extWorld=new Bounds(checkout.TransformPoint(zone.center),zone.size+new Vector3(.016f,0f,.016f));
            var neighbours=checkout.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled&&!r.forceRenderingOff&&
                !r.transform.IsChildOf(mounted)).ToArray();
            if(neighbours.Any(r=>r.bounds.Intersects(extWorld)))return false;
            if(checkout.GetComponentsInChildren<BoxCollider>(true).Any(c=>c.enabled&&c.isTrigger&&c.bounds.Intersects(extWorld)))
                return false;
            var folder=Path.GetDirectoryName(checkout.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var assets=new List<string>();
            var primitives=new List<GameObject>();
            GameObject holder=null;
            try
            {
                Mesh cube=Source(PrimitiveType.Cube),round=Source(PrimitiveType.Cylinder);
                var batches=Enumerable.Range(0,Names.Length).Select(i=>new List<CombineInstance>()).ToArray();
                // Three individually modelled paper heights; envelope is well behind the bell.
                Part(cube,2,.761f,.006f,-.088f,.148f,.012f,.120f,-3f);
                Part(cube,0,.756f,.016f,-.091f,.123f,.008f,.104f,-8f);
                Part(cube,1,.756f,.026f,-.091f,.115f,.014f,.097f,-8f);
                Part(cube,0,.756f,.037f,-.091f,.124f,.008f,.105f,-8f);
                Part(cube,2,.769f,.042f,-.077f,.062f,.002f,.044f,-14f);
                Part(cube,1,.761f,.043f,-.079f,.043f,.001f,.032f,11f);
                // Square glass stopper bottle and solid inset cap with brass rim.
                Part(cube,3,.761f,.025f,.077f,.049f,.050f,.050f,11f);
                Part(round,3,.761f,.055f,.077f,.038f,.005f,.038f);
                Part(round,4,.761f,.064f,.077f,.047f,.005f,.047f);
                Part(round,3,.761f,.072f,.077f,.034f,.003f,.034f);
                // Slim writing instrument lies on the actual tabletop, beside the parcel.
                Part(cube,3,.846f,.0045f,-.020f,.009f,.009f,.100f);
                Part(cube,4,.846f,.005f,-.072f,.011f,.010f,.012f);
                Part(cube,4,.846f,.0045f,.032f,.009f,.009f,.009f);

                holder=new GameObject(Name);
                holder.transform.SetParent(checkout,false);
                var visualMaterial=new Material[Names.Length];
                var combinedParts=new CombineInstance[Names.Length];
                var transient=new List<Mesh>();
                try
                {
                    for(int i=0;i<Names.Length;i++)
                    {
                        var mesh=new Mesh{name="Tresen-Schreibzeug · "+Names[i]};
                        transient.Add(mesh);mesh.CombineMeshes(batches[i].ToArray(),true,true);
                        combinedParts[i]=new CombineInstance{mesh=mesh};
                        var m=new Material(palette.shader){name=Names[i],color=Tone[i]};
                        m.SetFloat("_Metallic",i==4?.64f:0f);m.SetFloat("_Smoothness",i==3?.6f:.26f);
                        Save(m,"Shop deskware "+i+".mat");visualMaterial[i]=m;
                    }
                    var result=new Mesh{name=Name};result.CombineMeshes(combinedParts,false,false);
                    result.RecalculateBounds();
                    if(result.vertexCount>2400||result.bounds.min.x<MinX||result.bounds.max.x>MaxX||
                        result.bounds.min.z<MinZ||result.bounds.max.z>MaxZ||result.bounds.max.y>Top+.090f)
                    {
                        Object.DestroyImmediate(result);
                        throw new InvalidOperationException("Deskware exceeds the approved envelope or mesh budget.");
                    }
                    Save(result,"Shop deskware arrangement.asset");
                    holder.AddComponent<MeshFilter>().sharedMesh=result;
                    holder.AddComponent<MeshRenderer>().sharedMaterials=visualMaterial;
                }
                finally{foreach(var m in transient)Object.DestroyImmediate(m);}
                return true;

                Mesh Source(PrimitiveType kind)
                {
                    var g=GameObject.CreatePrimitive(kind);primitives.Add(g);g.hideFlags=HideFlags.HideAndDontSave;
                    return g.GetComponent<MeshFilter>().sharedMesh;
                }
                void Part(Mesh mesh,int mat,float x,float y,float z,float w,float h,float d,float yaw=0)
                    =>batches[mat].Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(new Vector3(x,Top+y,z),
                        Quaternion.Euler(0,yaw,0),new Vector3(w,h,d))});
            }
            catch(Exception e)
            {
                if(holder)Object.DestroyImmediate(holder);
                foreach(var path in assets)AssetDatabase.DeleteAsset(path);
                Debug.LogWarning("Tresen-Schreibzeug nicht montiert: "+e.Message);
                return false;
            }
            finally{foreach(var g in primitives)if(g)Object.DestroyImmediate(g);}

            void Save(Object item,string label)
            {
                var path=folder+"/"+label;
                if(AssetDatabase.LoadMainAssetAtPath(path)){Object.DestroyImmediate(item);throw new InvalidOperationException(label);}
                AssetDatabase.CreateAsset(item,path);
                if(!AssetDatabase.Contains(item)){Object.DestroyImmediate(item);throw new InvalidOperationException(label);}
                assets.Add(path);
            }
        }

        static bool TopSupported(Transform checkout,Transform view)
        {
            var probes=new List<Vector2>();
            foreach(float x in new[]{MinX,(MinX+MaxX)*.5f,MaxX})
            foreach(float z in new[]{MinZ,(MinZ+MaxZ)*.5f,MaxZ})probes.Add(new Vector2(x,z));
            var found=new bool[probes.Count];
            foreach(var filter in view.GetComponentsInChildren<MeshFilter>())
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
                    for(int j=0;j<probes.Count;j++)
                        if(!found[j]&&Side(aa,bb,probes[j])<=.000001f&&Side(bb,cc,probes[j])<=.000001f&&
                           Side(cc,aa,probes[j])<=.000001f)found[j]=true;
                }
            }
            return found.All(x=>x);
        }
        static float Side(Vector2 a,Vector2 b,Vector2 p)=>(b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);
    }
}
