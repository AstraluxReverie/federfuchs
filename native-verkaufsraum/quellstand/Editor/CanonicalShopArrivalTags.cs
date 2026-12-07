using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Bounded atmospheric detail on existing static display art, never a transaction or gameplay target.
    internal static class CanonicalShopArrivalTags
    {
        internal const string Name="Büchertisch · Angebot und Leinenband";
        const string Table="rough-shop-display/Provisorisch · Büchertisch";
        const string Display="Büchertisch · Einbände und Fundstücke";
        static readonly Vector3 CardAt=new(-.478f,.053f,-.182f),CardSize=new(.102f,.078f,.008f);
        static readonly Vector3 UpperBoard=new(.20f,.042f,.105f),BoardSize=new(.26f,.008f,.17f);
        static readonly Quaternion CardAngle=Quaternion.Euler(12,0,0),BookAngle=Quaternion.Euler(0,8,0);
        static readonly Dictionary<char,string> Script=new()
        {
            ['F']="02 00 20/01 11", ['U']="00 02 22 20", ['N']="02 00 22 20", ['D']="02 00 10 21 12 02",
            ['4']="10 01 21/20 22", ['T']="00 20/10 12", ['A']="02 10 22/01 21",
            ['L']="00 02 22", ['E']="20 00 02 22/01 11", ['R']="02 00 21 01 22"
        };

        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||!furnishings||!palette||
               !palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
               !PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))return false;
            var table=furnishings.Find(Table);
            var decor=table?table.Find(Display):null;
            if(!decor||decor.Find(Name)||Vector3.Distance(decor.localPosition,Vector3.up*.80f)>.001f||
                Quaternion.Angle(decor.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(decor.lossyScale,Vector3.one)>.001f)return false;
            // Do not float text or ribbon over a renamed, replaced, or absent display.
            if(!HasAuthoredCube(decor.Find("Materialgruppe 3"),CardAt,CardAngle,CardSize)||
               !HasAuthoredCube(decor.Find("Materialgruppe 0"),UpperBoard,BookAngle,BoardSize))return false;

            string folder=Path.GetDirectoryName(table.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var saved=new List<string>();var owned=new List<UnityEngine.Object>();GameObject root=null;
            try
            {
                var ink=Paint("Büchertisch · Sepiatinte",new Color(.085f,.039f,.021f),.19f);
                var linen=Paint("Büchertisch · Bordeauxleinen",new Color(.235f,.059f,.071f),.30f);
                var thread=Paint("Büchertisch · heller Webfaden",new Color(.405f,.222f,.182f),.26f);
                var lettering=Letters();
                var band=Ribbon();
                Save(lettering,"Shop slanted offer ink.asset");
                Save(band,"Shop closed volume linen.asset");
                root=new GameObject(Name);root.transform.SetParent(decor,false);
                Mount("Handschrift · Fund und Preis",lettering,ink);
                Mount("Lesezeichen · Leinen und Webkante",band,linen,thread);
                return true;

                void Mount(string label,Mesh mesh,params Material[] materials)
                {
                    var n=new GameObject(label);n.transform.SetParent(root.transform,false);
                    n.AddComponent<MeshFilter>().sharedMesh=mesh;
                    n.AddComponent<MeshRenderer>().sharedMaterials=materials;
                }
                Material Paint(string label,Color c,float roughness)
                {
                    var m=new Material(palette.shader){name=label,color=c};
                    m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",roughness);
                    Save(m,"Shop display "+label.Substring(label.IndexOf(" · ",StringComparison.Ordinal)+3)+".mat");
                    return m;
                }
                void Save(UnityEngine.Object asset,string label)
                {
                    owned.Add(asset);
                    string path=folder+"/"+label;
                    if(AssetDatabase.LoadMainAssetAtPath(path))throw new InvalidOperationException(label);
                    AssetDatabase.CreateAsset(asset,path);
                    if(!AssetDatabase.Contains(asset))throw new InvalidOperationException(label);
                    saved.Add(path);
                }
            }
            catch(Exception e)
            {
                if(root)UnityEngine.Object.DestroyImmediate(root);
                foreach(var path in saved)AssetDatabase.DeleteAsset(path);
                foreach(var a in owned)if(a&&!AssetDatabase.Contains(a))UnityEngine.Object.DestroyImmediate(a);
                Debug.LogWarning("Kleine Büchertischdetails nicht montiert: "+e.Message);
                return false;
            }
        }

        static bool HasAuthoredCube(Transform group,Vector3 center,Quaternion rotation,Vector3 size)
        {
            if(!group||!group.gameObject.activeInHierarchy||
               Vector3.Distance(group.localPosition,Vector3.zero)>.0001f||
               Vector3.Distance(group.localScale,Vector3.one)>.0001f||
               Quaternion.Angle(group.localRotation,Quaternion.identity)>.01f||
               !group.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||r.forceRenderingOff||
               !group.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh||!f.sharedMesh.isReadable)
                return false;
            var vertices=f.sharedMesh.vertices;
            foreach(float x in new[]{-.5f,.5f})foreach(float y in new[]{-.5f,.5f})foreach(float z in new[]{-.5f,.5f})
            {
                var corner=center+rotation*Vector3.Scale(size,new Vector3(x,y,z));
                if(!vertices.Any(v=>(v-corner).sqrMagnitude<.00000016f))return false;
            }
            return true;
        }

        static Mesh Letters()
        {
            var v=new List<Vector3>();var idx=new List<int>();
            foreach(float side in new[]{-1f,1f})
            {
                Row("FUND",.0185f,.014f,.0128f);
                Row("4 TALER",-.013f,.0095f,.0105f);
                Ink(new(-.035f,-.003f),new(.035f,-.0038f),.00042f);
                void Row(string line,float y,float advance,float height)
                {
                    for(int i=0;i<line.Length;i++)if(line[i]!=' ')
                    {
                        float x=(i-(line.Length-1)*.5f)*advance;
                        foreach(var trace in Script[line[i]].Split('/'))
                        {
                            var p=trace.Split(' ');
                            for(int k=1;k<p.Length;k++)Ink(P(p[k-1]),P(p[k]),.00068f);
                        }
                        Vector2 P(string pt)=>new(x+(pt[0]-'1')*height*.3f+
                            (pt[1]-'1')*height*.065f,y-(pt[1]-'1')*height*.5f+height*.035f*Mathf.Sin(i*2.15f));
                    }
                }
                void Ink(Vector2 a,Vector2 b,float radius)
                {
                    var d=(b-a).normalized;var e=new Vector2(-d.y,d.x)*radius;
                    int first=v.Count;
                    foreach(var p in new[]{a-d*radius+e,a-d*radius-e,b+d*radius-e,b+d*radius+e})
                        v.Add(CardAt+CardAngle*new Vector3(-side*p.x,p.y,side*.00435f));
                    idx.AddRange(new[]{first,first+2,first+1,first,first+3,first+2});
                }
            }
            return Build("Büchertisch · geometrische Tinte",v,idx);
        }

        static Mesh Ribbon()
        {
            // Fibred ribbon emerges over the positive Z board edge and falls to the tabletop,
            // staying within the known decor support rectangle. No new solid or query layer.
            var profile=new[]{new Vector2(.013f,.0466f),new Vector2(.053f,.0468f),new Vector2(.0855f,.047f),
                new Vector2(.090f,.043f),new Vector2(.094f,.030f),new Vector2(.102f,.013f),
                new Vector2(.119f,.002f),new Vector2(.145f,.0015f)};
            var v=new List<Vector3>();
            var cloth=new List<int>();var edges=new List<int>();
            Span(-.049f,-.031f,0,cloth);
            Span(-.0487f,-.0481f,.00049f,edges);
            Span(-.032f,-.0314f,.00049f,edges);
            return Build("Büchertisch · gefaltetes Leseband",v,cloth,edges);

            void Span(float l,float r,float extra,List<int> idx)
            {
                int baseId=v.Count;
                for(int i=0;i<profile.Length;i++)
                {
                    var y=profile[i].y+extra;var z=profile[i].x;
                    v.Add(new Vector3(UpperBoard.x,0,UpperBoard.z)+BookAngle*new Vector3(l,y,z));
                    v.Add(new Vector3(UpperBoard.x,0,UpperBoard.z)+BookAngle*new Vector3(r,y+.00022f*Mathf.Sin(i*1.6f),z));
                    if(i==0)continue;
                    int a=baseId+(i-1)*2,b=a+1,c=a+2,d2=a+3;
                    idx.AddRange(new[]{a,c,b,b,c,d2});
                }
            }
        }

        static Mesh Build(string name,List<Vector3> v,params List<int>[] slots)
        {
            var m=new Mesh{name=name,subMeshCount=slots.Length};
            m.SetVertices(v);
            for(int i=0;i<slots.Length;i++)m.SetTriangles(slots[i],i);
            // Ribbon front should retain a continuous upward normal even on its falling edge.
            m.SetUVs(0,v.Select(q=>new Vector2(q.x,q.z)).ToList());
            m.RecalculateBounds();m.RecalculateNormals();
            return m;
        }
    }
}
