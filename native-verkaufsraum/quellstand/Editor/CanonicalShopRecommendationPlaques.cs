using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Private authoring accent fixed to the measured book-display edges; not an interactive UI.
    internal static class CanonicalShopRecommendationPlaques
    {
        internal const string MountName="Buchaufsteller · Empfehlungen und Neuankömmlinge";
        const int BaselineOffset=2;
        const int GlyphHeight=9;
        static readonly Dictionary<char,string> Glyphs=new()
        {
            ['A']="01110/10001/10001/11111/10001/10001/10001",['D']="11110/10001/10001/10001/10001/10001/11110",
            ['E']="11111/10000/10000/11110/10000/10000/11111",['F']="11111/10000/10000/11110/10000/10000/10000",
            ['G']="01111/10000/10000/10111/10001/10001/01111",['H']="10001/10001/10001/11111/10001/10001/10001",
            ['K']="10001/10010/10100/11000/10100/10010/10001",['L']="10000/10000/10000/10000/10000/10000/11111",
            ['M']="10001/11011/10101/10101/10001/10001/10001",['N']="10001/11001/10101/10011/10001/10001/10001",
            ['Ö']="01010/00000/01110/10001/10001/10001/10001/10001/01110",
            ['P']="11110/10001/10001/11110/10000/10000/10000",['U']="10001/10001/10001/10001/10001/10001/01110",
            ['I']="01110/00100/00100/00100/00100/00100/01110"
        };

        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||
                !PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))return false;
            var frame=furnishings.Find("rough-shop-stand/Provisorisch · Buchaufsteller");
            if(!frame||frame.Find(MountName)||Quaternion.Angle(frame.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(frame.lossyScale,Vector3.one)>.002f||
                Vector3.Distance(frame.position,new Vector3(-10.75f,.175f,2f))>.004f||
                !frame.TryGetComponent<BoxCollider>(out var solid)||!solid.enabled||solid.isTrigger)return false;
            var header=frame.Find("Oberboden");
            var rails=frame.Cast<Transform>().Where(t=>t.name=="Buchleiste").OrderBy(t=>t.localPosition.y).ToArray();
            if(!Fit(header,new(0,1.1387f,0),new(.776f,.0826f,.4836f))||rails.Length!=3||
                !Fit(rails[2],new(0,.8673f,-.1976f),new(.704f,.07788f,.0338f))||
                !Fit(rails[1],new(0,.5959f,-.1976f),new(.704f,.07788f,.0338f)))return false;
            var holder=new[]{("NEUANKÖMMLINGE",header,.455f,.064f,.00475f),
                ("EMPFEHLUNGEN",rails[2],.395f,.056f,.00465f),
                ("FUNDE",rails[1],.184f,.047f,.00410f)};
            var folder=Path.GetDirectoryName(frame.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var saved=new List<string>();
            GameObject root=null;
            try
            {
                var v=new List<Vector3>();var indices=new[]{new List<int>(),new List<int>(),new List<int>()};
                foreach(var (label,part,width,height,cell) in holder)
                {
                    float y=part.localPosition.y;
                    float z=part.localPosition.z-part.localScale.z*.5f;
                    if(((label.Length*6-1)*cell)>width-.038f || GlyphHeight*cell>height-.010f ||
                       z-.0058f<frame.InverseTransformPoint(solid.bounds.min).z-.006f||
                       width>part.localScale.x-.020f||height>part.localScale.y-.012f)
                        throw new InvalidOperationException("Book label no longer fits the measured front edge.");
                    float w=width*.5f,h=height*.5f;
                    Quad(-w,-h,w,h,y,z-.001f,0);
                    Quad(-w+.0045f,-h+.0045f,w-.0045f,h-.0045f,y,z-.0028f,1);
                    // Align the seven-row capitals to a shared baseline; Ö occupies
                    // two rows above that line of capitals, with a true accent gap.
                    int layoutRows=label.Contains('Ö')?GlyphHeight:GlyphHeight-BaselineOffset;
                    float px=-(label.Length*6-1)*cell*.5f;
                    foreach(char ch in label)
                    {
                        if(ch!=' ')
                        {
                            var rows=Glyphs[ch].Split('/');
                            int rowOffset=layoutRows-rows.Length;
                            for(int r=0;r<rows.Length;r++)
                            {
                                int c=0;
                                while(c<5)
                                {
                                    if(rows[r][c]!='1'){c++;continue;}
                                    int end=c;while(end<5&&rows[r][end]=='1')end++;
                                    float top=(layoutRows*.5f-rowOffset-r)*cell;
                                    Quad(px+c*cell,top-cell,px+end*cell,top,y,z-.0051f,2);
                                    c=end;
                                }
                            }
                        }
                        px+=6*cell;
                    }
                    Stud(-w+.011f,y,z-.0047f);
                    Stud(w-.011f,y,z-.0047f);
                }
                if(v.Count>1600)throw new InvalidOperationException("Sign mesh exceeds local budget.");
                var mesh=new Mesh{name="Messingrahmen und gesetzte Typografie",subMeshCount=3};
                mesh.SetVertices(v);
                for(int i=0;i<3;i++)mesh.SetTriangles(indices[i],i);
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                Save(mesh,"Shop recommendation plaques.asset");
                var mats=new[]{Mat("Dull brass lip",new(.40f,.25f,.095f),.65f),
                    Mat("Shop plaque night enamel",new(.035f,.055f,.074f),.04f),
                    Mat("Warm ivory letters",new(.92f,.86f,.68f),.0f)};
                root=new GameObject(MountName);root.transform.SetParent(frame,false);
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                root.AddComponent<MeshRenderer>().sharedMaterials=mats;
                return true;

                void Stud(float x,float y,float z)
                {
                    const int sides=8;
                    const float radius=.0027f;
                    int i=v.Count;
                    v.Add(new(x,y,z-.001f));
                    for(int j=0;j<sides;j++)
                    {
                        float a=-j*Mathf.PI*2f/sides;
                        v.Add(new(x+radius*Mathf.Cos(a),y+radius*Mathf.Sin(a),z));
                    }
                    for(int j=0;j<sides;j++)
                        indices[0].AddRange(new[]{i,i+j+1,i+(j+1)%sides+1});
                }

                void Quad(float x0,float y0,float x1,float y1,float y,float z,int material)
                {
                    int i=v.Count;
                    v.AddRange(new[]{new Vector3(x0,y+y0,z),new Vector3(x0,y+y1,z),
                        new Vector3(x1,y+y1,z),new Vector3(x1,y+y0,z)});
                    indices[material].AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
                }
            }
            catch(Exception e)
            {
                if(root)UnityEngine.Object.DestroyImmediate(root);
                foreach(var path in saved)AssetDatabase.DeleteAsset(path);
                Debug.LogWarning("Federfuchs: Buchaufsteller-Schilder nicht montiert: "+e.Message);return false;
            }
            Material Mat(string label,Color c,float metal)
            {
                var m=new Material(palette.shader){name=label,color=c};
                m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",.27f);
                Save(m,label+".mat");return m;
            }
            void Save(UnityEngine.Object asset,string label)
            {
                var path=folder+"/"+label;
                if(AssetDatabase.LoadMainAssetAtPath(path))
                {UnityEngine.Object.DestroyImmediate(asset);throw new InvalidOperationException("Book plaque asset already exists.");}
                AssetDatabase.CreateAsset(asset,path);saved.Add(path);
            }
        }

        static bool Fit(Transform t,Vector3 p,Vector3 s)=>t&&t.TryGetComponent<MeshRenderer>(out var r)&&
            r.enabled&&!r.forceRenderingOff&&Vector3.Distance(t.localPosition,p)<.003f&&
            Vector3.Distance(t.localScale,s)<.004f&&Quaternion.Angle(t.localRotation,Quaternion.identity)<.01f;
    }
}
