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
    // One small shop-side lintel sign, not an affordance, lamp or new passage.
    internal static class CanonicalShopSalonIdentityMount
    {
        internal const string Name="Salon · handgefasstes Richtungsschild";
        const string LintelId="partition/1/14/1";
        const string Arch="Salon · Bogen und gebundene Vorhänge/Gewölbter Holzkranz";
        const float Face=6.18325035f,Y=2.820f,Z=2.61629509f,HalfWidth=.390f,HalfHeight=.059f;
        const string Alphabet="AEILNORSTU";
        static readonly string[] Glyph={"0E11111F111111","1F10101E10101F","0E04040404040E","1010101010101F",
            "11191915131311","0E11111111110E","1E11111E141211","0F10100E01011E","1F040404040404","1111111111110E"};

        internal static bool TryMount(Transform world,Material palette)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||!world||!palette||
                !palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||world.Find(Name)||
                !PrivateVeroQualia.SceneEligible(world.gameObject.scene)||
                world.position.sqrMagnitude>1e-8f||Quaternion.Angle(world.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(world.lossyScale,Vector3.one)>.001f)return false;
            var ground=world.Find("Erdgeschoss");
            var arch=world.Find(Arch);
            var crown=world.Find(CanonicalShopSalonCrown.Name);
            if(!ground||!arch||!crown||!arch.TryGetComponent<MeshRenderer>(out var archVisual)||
               !crown.TryGetComponent<MeshRenderer>(out var crownVisual)||!archVisual.enabled||!crownVisual.enabled)
                return false;
            // Keep a physical band of wall between trim, board and upper moulding.
            if(Y-HalfHeight-archVisual.bounds.max.y<.024f||crownVisual.bounds.min.y-(Y+HalfHeight)<.024f)return false;
            var lintels=ground.GetComponentsInChildren<BoxCollider>(false)
                .Where(c=>c.enabled&&!c.isTrigger&&c.name==LintelId).ToArray();
            if(lintels.Length!=1)return false;
            var lintel=lintels[0];
            Physics.SyncTransforms();
            foreach(float u in new[]{-HalfWidth,0f,HalfWidth})
            foreach(float v in new[]{-HalfHeight,0f,HalfHeight})
            {
                var ray=new Ray(new Vector3(Face-.037f,Y+v,Z+u),Vector3.right);
                if(!lintel.Raycast(ray,out var hit,.044f)||Mathf.Abs(hit.distance-.037f)>.004f||
                   Vector3.Dot(hit.normal,Vector3.left)<.99f)return false;
            }
            // No clash with any solid other than the backing lintel. No new solid is added.
            var scene=world.gameObject.scene.GetPhysicsScene();
            if(!scene.IsValid())return false;
            var hits=new Collider[16];
            int count=scene.OverlapBox(new Vector3(Face-.015f,Y,Z),new Vector3(.016f,HalfHeight,HalfWidth),
                hits,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
            if(count>=hits.Length||hits.Take(count).Any(c=>c&&c!=lintel))return false;
            string folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;

            var saved=new List<string>();var owned=new List<Object>();GameObject root=null;
            try
            {
                var mesh=Build();owned.Add(mesh);Save(mesh,"Shop Salon direction plaque.asset");
                var mats=new[]{Mat("Salon plaque walnut",new Color(.168f,.088f,.049f),.08f),
                    Mat("Salon plaque burgundy",new Color(.119f,.028f,.044f),0f),
                    Mat("Salon plaque weathered brass",new Color(.57f,.36f,.15f),.46f)};
                root=new GameObject(Name);root.transform.SetParent(world,false);
                root.transform.localPosition=new Vector3(Face,Y,Z);
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                root.AddComponent<MeshRenderer>().sharedMaterials=mats;
                return true;

                Material Mat(string label,Color c,float metal)
                {
                    var m=new Material(palette.shader){name=label,color=c};owned.Add(m);
                    m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",.30f);
                    Save(m,"Shop "+label+".mat");return m;
                }
                void Save(Object item,string label)
                {
                    var path=folder+"/"+label;
                    if(AssetDatabase.LoadMainAssetAtPath(path))throw new InvalidOperationException(label);
                    AssetDatabase.CreateAsset(item,path);
                    if(!AssetDatabase.Contains(item))throw new InvalidOperationException(label);
                    saved.Add(path);
                }
            }
            catch(Exception e)
            {
                if(root)Object.DestroyImmediate(root);
                foreach(var path in saved)AssetDatabase.DeleteAsset(path);
                foreach(var item in owned)if(item&&!AssetDatabase.Contains(item))Object.DestroyImmediate(item);
                Debug.LogWarning("Salonschild blieb unverändert: "+e.Message);
                return false;
            }
        }

        static Mesh Build()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();
            var ix=new[]{new List<int>(),new List<int>(),new List<int>()};
            var outer=Outline(HalfWidth,HalfHeight,.019f);
            var over=Outline(.377f,.053f,.015f);
            FacePolygon(over,.013f,0);Bevel(outer,over,.001f,.013f,0);
            FacePolygon(Outline(.366f,.047f,.013f),.017f,2);
            FacePolygon(Outline(.351f,.041f,.011f),.020f,1);
            const string line="LITERATURSALON";
            const float cell=.0077f;
            float x=-(line.Length*6-1)*cell*.5f;
            foreach(char c in line)
            {
                var pattern=Glyph[Alphabet.IndexOf(c)];
                for(int row=0;row<7;row++)
                {
                    int bits=Convert.ToInt32(pattern.Substring(2*row,2),16);
                    for(int col=0;col<5;col++)
                    {
                        if((bits&(16>>col))==0)continue;
                        float xx=x+col*cell,yy=(3-row)*cell-.00385f;
                        FacePolygon(new[]{new Vector2(xx,yy),new Vector2(xx+cell,yy),
                            new Vector2(xx+cell,yy+cell),new Vector2(xx,yy+cell)},.023f,2);
                    }
                }
                x+=6*cell;
            }
            foreach(float side in new[]{-1f,1f})
                FacePolygon(Enumerable.Range(0,8).Select(i=>new Vector2(side*.332f+
                    .0057f*Mathf.Cos(i*Mathf.PI/4f),.0057f*Mathf.Sin(i*Mathf.PI/4f))).ToArray(),.023f,2);
            if(v.Count>1500)throw new InvalidOperationException("Salon plaque mesh budget exceeded.");
            var mesh=new Mesh{name=Name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.subMeshCount=3;
            for(int i=0;i<3;i++)mesh.SetTriangles(ix[i],i);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;

            void FacePolygon(Vector2[] p,float depth,int material)
            {
                int start=v.Count;foreach(var q in p)Add(q,depth);
                for(int i=1;i<p.Length-1;i++)ix[material].AddRange(new[]{start,start+i,start+i+1});
            }
            void Bevel(Vector2[] a,Vector2[] b,float da,float db,int material)
            {
                for(int i=0;i<a.Length;i++)
                {
                    int j=(i+1)%a.Length,k=v.Count;
                    Add(a[i],da);Add(a[j],da);Add(b[j],db);Add(b[i],db);
                    ix[material].AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
                }
            }
            void Add(Vector2 q,float depth)
            {
                v.Add(new Vector3(-depth,q.y,q.x));
                uv.Add(new Vector2(q.x/(2*HalfWidth)+.5f,q.y/(2*HalfHeight)+.5f));
            }
        }

        static Vector2[] Outline(float w,float h,float c)=>new[]{new Vector2(-w+c,-h),new Vector2(w-c,-h),
            new Vector2(w,-h+c),new Vector2(w,h-c),new Vector2(w-c,h),new Vector2(-w+c,h),new Vector2(-w,h-c),new Vector2(-w,-h+c)};
    }
}
