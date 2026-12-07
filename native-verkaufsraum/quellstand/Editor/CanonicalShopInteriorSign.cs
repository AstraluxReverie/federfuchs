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
    internal static class CanonicalShopInteriorSign
    {
        internal const string Name="Verkaufsraum · goldenes Innenschild";
        const string BackingWall="partition/1/14/2";
        const float X=6.18325035f,Y=2.28f,Z=4.06f;
        const string Alphabet="ACDEFHIMNQRSTUZÄ";
        static readonly string[] Glyph={"0E11111F111111","0E11101010110E","1E11111111111E","1F10101E10101F",
            "1F10101E101010","1111111F111111","0E04040404040E","111B1515111111","11191915131311","0E11111115120D",
            "1E11111E141211","0F10100E01011E","1F040404040404","1111111111110E","1F01020408101F","11000E111F1111"};
        internal static bool TryMount(Transform world,Material palette)
        {
            if(!world||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(world.gameObject.scene)||world.Find(Name))return false;
            var ground=world.Find("Erdgeschoss");
            if(!ground)return false;
            // Keep the slash-containing wall identifier as a literal, never a Transform.Find path.
            var solids=ground.GetComponentsInChildren<BoxCollider>(false).Where(b=>b.name==BackingWall&&b.enabled&&!b.isTrigger).ToArray();
            if(solids.Length!=1)return false;
            var solid=solids[0];Physics.SyncTransforms();var backing=solid.bounds;
            if(Mathf.Abs(backing.min.x-X)>.005f||Mathf.Abs(backing.min.z-3.27629509f)>.005f||
                Mathf.Abs(backing.max.z-7.17713383f)>.005f)return false;
            foreach(float u in new[]{-.440f,0f,.440f})foreach(float v in new[]{-.410f,0f,.410f})
                if(!solid.Raycast(new Ray(new Vector3(X-.040f,Y+v,Z+u),Vector3.right),out var hit,.048f)||
                    Vector3.Dot(hit.normal,Vector3.left)<.99f)return false;
            var folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var saved=new List<string>();GameObject root=null;
            try
            {
                var vertices=new List<Vector3>();var indices=new[]{new List<int>(),new List<int>(),new List<int>()};
                Quad(-.440f,-.410f,.440f,.410f,.013f,0);
                Quad(-.410f,-.379f,.410f,.379f,.019f,2);
                Quad(-.402f,-.371f,.402f,.371f,.022f,1);
                Line("ANTIQUARIAT",.180f,.008f);Line("ZUM TRÄUMENDEN",.025f,.0085f);Line("FEDERFUCHS",-.155f,.0115f);
                Quad(-.245f,-.259f,.245f,-.2575f,.024f,2);Quill();
                if(vertices.Count>4000)throw new InvalidOperationException("Sign geometry exceeds its local budget.");
                var mesh=new Mesh{name=Name};mesh.SetVertices(vertices);mesh.subMeshCount=3;
                for(int i=0;i<3;i++)mesh.SetTriangles(indices[i],i);
                mesh.RecalculateNormals();mesh.RecalculateBounds();Save(mesh,"Shop interior shopname.asset");
                var mats=new[]{Mat("Sign aged walnut",new Color(.153f,.075f,.036f),.08f),
                    Mat("Sign navy enamel",new Color(.022f,.062f,.087f),0f),Mat("Sign subdued gold",new Color(.60f,.37f,.14f),.58f)};
                root=new GameObject(Name);root.transform.SetParent(world,false);root.transform.position=new Vector3(X,Y,Z);
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                root.AddComponent<MeshRenderer>().sharedMaterials=mats;
                return true;

                void Quad(float x0,float y0,float x1,float y1,float depth,int mat)
                {
                    int i=vertices.Count;
                    vertices.AddRange(new[]{new Vector3(-depth,y0,x0),new Vector3(-depth,y0,x1),
                        new Vector3(-depth,y1,x1),new Vector3(-depth,y1,x0)});
                    indices[mat].AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
                }
                void Quill()
                {
                    var a=new Vector2(-.076f,-.346f);var b=new Vector2(.088f,-.294f);
                    var d=(b-a).normalized;var n=new Vector2(-d.y,d.x);
                    Ribbon(a,b,.0016f);
                    for(int k=1;k<=7;k++)
                    {
                        float t=k/8f;var foot=Vector2.Lerp(a,b,t);
                        float spread=.020f*Mathf.Sin(Mathf.PI*t);
                        Ribbon(foot,foot+d*.011f+n*spread,.00095f);
                        Ribbon(foot+d*.003f,foot+d*.019f-n*(spread*.77f),.00085f);
                    }
                }
                void Ribbon(Vector2 a,Vector2 b,float w)
                {
                    var d=(b-a).normalized;var n=new Vector2(-d.y,d.x)*w;
                    int i=vertices.Count;
                    foreach(var p in new[]{a-n,b-n,b+n,a+n})vertices.Add(new Vector3(-.025f,p.y,p.x));
                    indices[2].AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
                }
                void Line(string text,float pos,float cell)
                {
                    float x=-(text.Length*6-1)*cell*.5f;
                    foreach(char c in text)
                    {
                        if(c!=' ')
                        {
                            int glyph=Alphabet.IndexOf(c);
                            if(glyph<0)throw new InvalidOperationException("Unexpected original sign letter.");
                            var bits=Glyph[glyph];
                            for(int row=0;row<7;row++)
                            {
                                int line=Convert.ToInt32(bits.Substring(row*2,2),16);
                                for(int col=0;col<5;col++)if((line&(16>>col))!=0)
                                    Quad(x+col*cell,pos+(3-row)*cell,x+(col+1)*cell,pos+(4-row)*cell,.025f,2);
                            }
                        }
                        x+=6*cell;
                    }
                }
                Material Mat(string label,Color c,float metal)
                {
                    var m=new Material(palette.shader){name=label,color=c};
                    m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",.31f);Save(m,label+".mat");return m;
                }
                void Save(Object a,string label)
                {
                    var path=folder+"/"+label;
                    if(AssetDatabase.LoadMainAssetAtPath(path)){Object.DestroyImmediate(a);throw new InvalidOperationException("Shop sign artifact already exists.");}
                    AssetDatabase.CreateAsset(a,path);
                    if(!AssetDatabase.Contains(a)){Object.DestroyImmediate(a);throw new InvalidOperationException("Sign artifact not saved.");}
                    saved.Add(path);
                }
            }
            catch(Exception e)
            {
                if(root)Object.DestroyImmediate(root);
                foreach(var p in saved)AssetDatabase.DeleteAsset(p);
                Debug.LogWarning("Innenschild nicht montiert: "+e.Message);return false;
            }
        }
    }
}
