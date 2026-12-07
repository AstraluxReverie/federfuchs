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
    // Elevated built-in trim inspired by the source gallery, not a walkable mezzanine.
    internal static class CanonicalShopHighShelfCrown
    {
        internal const string Name="Westregal · nussbaumfarbene Hochfächer";
        const float Height=1.09f;
        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))
                return false;
            var anchor=furnishings.Find("eg-shop-west-bookshelf");
            var cabinet=anchor?anchor.Find("Provisorisch · Westregal"):null;
            var top=cabinet?cabinet.Find("Gerundete Bekrönung"):null;
            if(!anchor||!cabinet||!top||cabinet.Find(Name)||Quaternion.Angle(cabinet.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(cabinet.position,new Vector3(-12.1f,.175f,5.20f))>.006f||
                Vector3.Distance(cabinet.lossyScale,Vector3.one)>.001f||
                !top.TryGetComponent<MeshRenderer>(out var roof)||!roof.enabled||roof.forceRenderingOff||
                !cabinet.TryGetComponent<BoxCollider>(out var caseHull)||!caseHull.enabled||caseHull.isTrigger)
                return false;
            float y=roof.bounds.max.y;
            if(Mathf.Abs(y-2.455f)>.006f||Mathf.Abs(caseHull.bounds.max.y-y)>.005f||
                roof.bounds.size.x<.42f||roof.bounds.size.z<2.33f)return false;
            var scene=furnishings.gameObject.scene.GetPhysicsScene();
            Physics.SyncTransforms();
            var checks=new Collider[20];
            var cen=new Vector3(cabinet.position.x,y+.02f+Height*.5f,cabinet.position.z);
            if(!scene.IsValid())return false;
            int n=scene.OverlapBox(cen,new Vector3(.213f,Height*.5f,.116f+1.03f),checks,
                Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
            if(n>=checks.Length||checks.Take(n).Any(c=>c&&c!=caseHull))return false;
            string folder=Path.GetDirectoryName(furnishings.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var walnut=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Shop profile walnut.mat");
            if(!walnut||walnut.shader!=palette.shader)return false;
            var saved=new List<string>();GameObject root=null,source=null;
            try
            {
                source=GameObject.CreatePrimitive(PrimitiveType.Cube);
                var cube=source.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(source);source=null;
                var indigo=Tint("High shelf navy",new Color(.036f,.065f,.090f),0);
                var brass=Tint("High shelf cognac patina",new Color(.31f,.205f,.098f),.68f);
                var bindings=new[]{Tint("High shelf bordeaux leather",new Color(.201f,.061f,.063f),0),
                    Tint("High shelf olive linen",new Color(.124f,.154f,.080f),0),
                    Tint("High shelf ochre calfskin",new Color(.237f,.149f,.077f),0)};
                var layers=new[]{new List<CombineInstance>(),new List<CombineInstance>(),new List<CombineInstance>(),
                    new List<CombineInstance>(),new List<CombineInstance>(),new List<CombineInstance>()};
                Part(1,-.169f,.526f,0,.043f,1.052f,2.24f);
                Part(0,.007f,.028f,0,.383f,.056f,2.25f);
                Part(0,.007f,.52f,0,.362f,.041f,2.25f);
                Part(1,.007f,1.04f,0,.374f,.074f,2.30f);
                Part(0,.04f,1.074f,0,.34f,.023f,2.30f);
                foreach(float z in new[]{-1.10f,-.37f,.37f,1.10f})Part(0,-.002f,.52f,z,.351f,1.012f,.056f);
                foreach(float z in new[]{-.735f,0,.735f})
                {
                    Part(2,.185f,.543f,z,.012f,.009f,.62f);
                    for(int row=0;row<2;row++)for(int k=0;k<8;k++)
                    {
                        if((k+row+(z>0?1:0))%9==8)continue;
                        float h=.156f+((k*3+row*2)%7)*.034f;
                        float baseY=row==0?.056f:.5405f;
                        int g=3+(k+row+(int)Mathf.Abs(z*10))%3;
                        Part(g,.034f,baseY+h*.5f,z+.078f*(k-3.5f),.231f,h,.045f+((k+row)%3)*.008f);
                        if(k%3==0)Part(2,.151f,baseY+h*.72f,z+.078f*(k-3.5f),.004f,.007f,.033f);
                    }
                }
                root=new GameObject(Name);root.transform.SetParent(cabinet,false);
                root.transform.localPosition=new Vector3(0,y-cabinet.position.y,0);
                var materials=new[]{walnut,indigo,brass,bindings[0],bindings[1],bindings[2]};
                var sub=new List<CombineInstance>();
                for(int i=0;i<layers.Length;i++)
                {
                    if(layers[i].Count==0)continue;
                    var m=new Mesh();m.CombineMeshes(layers[i].ToArray(),true,true);
                    sub.Add(new CombineInstance{mesh=m,transform=Matrix4x4.identity});
                }
                var mesh=new Mesh{name="Hochregal mit drei Buchnischen",indexFormat=IndexFormat.UInt16};
                try{mesh.CombineMeshes(sub.ToArray(),false,true);}
                finally{foreach(var part in sub)Object.DestroyImmediate(part.mesh);}
                mesh.RecalculateBounds();
                var b=mesh.bounds;
                if(mesh.subMeshCount!=6||mesh.vertexCount>2400||b.min.y<-.001f||b.max.y>Height+.002f||
                    Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x))>.214f||Mathf.Max(Mathf.Abs(b.min.z),Mathf.Abs(b.max.z))>1.151f)
                {Object.DestroyImmediate(mesh);throw new InvalidOperationException("The upper shelf exceeded its measured envelope.");}
                Save(mesh,"Shop high shelves combined.asset");
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                root.AddComponent<MeshRenderer>().sharedMaterials=materials;
                return true;

                void Part(int i,float x,float yy,float z,float w,float h,float d)
                {
                    var matrix=Matrix4x4.TRS(new Vector3(x,yy,z),Quaternion.identity,new Vector3(w,h,d));
                    layers[i].Add(new CombineInstance{mesh=cube,transform=matrix});
                }
                Material Tint(string name,Color color,float metal)
                {
                    var a=new Material(palette.shader){name=name,color=color};
                    a.SetFloat("_Metallic",metal);a.SetFloat("_Smoothness",.27f);Save(a,name+".mat");return a;
                }
                void Save(Object a,string label)
                {
                    var dst=folder+"/"+label;
                    if(AssetDatabase.LoadMainAssetAtPath(dst)){Object.DestroyImmediate(a);throw new InvalidOperationException(label);}
                    AssetDatabase.CreateAsset(a,dst);
                    if(!AssetDatabase.Contains(a)){Object.DestroyImmediate(a);throw new InvalidOperationException(label);}
                    saved.Add(dst);
                }
            }
            catch(Exception e)
            {
                if(source)Object.DestroyImmediate(source);
                if(root)Object.DestroyImmediate(root);
                foreach(var path in saved)AssetDatabase.DeleteAsset(path);
                Debug.LogWarning("Hochfächer nicht montiert: "+e.Message);
                return false;
            }
        }
    }
}
