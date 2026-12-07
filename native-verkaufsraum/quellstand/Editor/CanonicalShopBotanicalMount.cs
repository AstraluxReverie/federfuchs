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
    // Private low-relief botanical plates on the unbroken lower part of the window pier.
    internal static class CanonicalShopBotanicalMount
    {
        internal const string Name="Verkaufsraum · Farn- und Salbeidruck";
        const string Pier="facade/1/front/3";
        const float Height=.405f, Width=.296f, CenterY=1.65f, Depth=.027f;
        static readonly float[] Centers={-8.086f,-7.714f};
        static readonly Vector3 PierCenter=new(-7.756961f,2.25f,7.424621f),PierSize=new(3.364478f,4.5f,.35f);
        internal static bool TryMount(Transform world,Material palette)
        {
            if(!world||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(world.gameObject.scene))
                return false;
            var ground=world.Find("Erdgeschoss");
            if(!ground||ground.Find(Name))return false;
            var parts=ground.GetComponentsInChildren<BoxCollider>(false).Where(c=>c.name==Pier).ToArray();
            if(parts.Length!=1)return false;
            var wall=parts[0];
            Physics.SyncTransforms();
            var b=wall.bounds;
            if(!wall.enabled||wall.isTrigger||Vector3.Distance(b.center,PierCenter)>.003f||
                Vector3.Distance(b.size,PierSize)>.003f||!wall.TryGetComponent<MeshRenderer>(out var surface)||
                !surface.enabled||surface.forceRenderingOff)return false;
            if(CenterY+Height*.5f>2.08f-.12f||b.min.z-Depth<7.177134f)return false;
            var scene=world.gameObject.scene.GetPhysicsScene();
            if(!scene.IsValid())return false;
            var hits=new Collider[16];
            var regions=new List<Bounds>();
            foreach(float center in Centers)
            {
                if(center-Width*.5f<b.min.x+.03f||center+Width*.5f>b.max.x-.03f)return false;
                foreach(float x in new[]{-Width*.48f,0f,Width*.48f})
                foreach(float y in new[]{-Height*.48f,0f,Height*.48f})
                {
                    var p=new Vector3(center+x,CenterY+y,b.min.z-.045f);
                    if(!wall.Raycast(new Ray(p,Vector3.forward),out var hit,.049f)||
                        Mathf.Abs(hit.distance-.045f)>.003f||Vector3.Dot(hit.normal,Vector3.back)<.99f)return false;
                }
                var region=new Bounds(new Vector3(center,CenterY,b.min.z-Depth*.51f),
                    new Vector3(Width,Height,Depth*.98f));
                if(scene.OverlapBox(region.center,region.extents,hits,Quaternion.identity,~0,QueryTriggerInteraction.Ignore)>0)
                    return false;
                regions.Add(region);
            }
            // Existing visual objects may not have colliders: check the whole mount area before adding art.
            foreach(var r in world.GetComponentsInChildren<MeshRenderer>(false))
            {
                if(r==surface||!r.enabled||r.forceRenderingOff||!regions.Any(p=>p.Intersects(r.bounds)))continue;
                // Combined trim bounds can span two distant components; reject only actual
                // triangles in front of this wall, or a mesh with no safe way to inspect it.
                if(!r.TryGetComponent<MeshFilter>(out var filter)||!filter.sharedMesh||!filter.sharedMesh.isReadable)
                    return false;
                var mesh=filter.sharedMesh;
                var vertices=mesh.vertices.Select(r.transform.TransformPoint).ToArray();
                var triangles=mesh.triangles;
                for(int i=0;i<triangles.Length;i+=3)
                {
                    var triangle=new Bounds(vertices[triangles[i]],Vector3.zero);
                    triangle.Encapsulate(vertices[triangles[i+1]]);
                    triangle.Encapsulate(vertices[triangles[i+2]]);
                    if(regions.Any(p=>p.Intersects(triangle)))return false;
                }
            }

            string directory=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(directory))return false;
            var products=new List<string>();
            var owned=new List<Object>();
            GameObject root=null,primitive=null;
            try
            {
                primitive=GameObject.CreatePrimitive(PrimitiveType.Cube);
                var cube=primitive.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(primitive);primitive=null;
                if(!cube)return false;
                var inks=new[]{M("walnut",new Color(.163f,.085f,.044f),.26f,0),
                    M("old brass",new Color(.383f,.275f,.147f),.30f,.43f),
                    M("cream paper",new Color(.613f,.513f,.353f),.22f,0),
                    M("sepia ink",new Color(.125f,.083f,.043f),.25f,0),
                    M("olive ink",new Color(.226f,.263f,.135f),.26f,0)};
                root=new GameObject(Name);root.transform.SetParent(ground,false);
                for(int i=0;i<Centers.Length;i++)
                {
                    var mesh=Build(cube,i);
                    Save(mesh,"plate "+i+".asset");
                    var plate=new GameObject(i==0?"Herbarium · Farn":"Herbarium · Salbei");
                    plate.transform.SetParent(root.transform,false);
                    plate.transform.position=new Vector3(Centers[i],CenterY,b.min.z);
                    plate.AddComponent<MeshFilter>().sharedMesh=mesh;
                    plate.AddComponent<MeshRenderer>().sharedMaterials=inks;
                }
                return true;
            }
            catch(Exception e)
            {
                if(primitive)Object.DestroyImmediate(primitive);
                if(root)Object.DestroyImmediate(root);
                foreach(var path in products)AssetDatabase.DeleteAsset(path);
                foreach(var x in owned)if(x&&!AssetDatabase.Contains(x))Object.DestroyImmediate(x);
                Debug.LogWarning("Botanische Drucke nicht montiert: "+e.Message);
                return false;
            }
            Material M(string label,Color c,float rough,float metal)
            {
                var m=new Material(palette.shader){name="Shop herbarium "+label,color=c};
                m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",rough);
                Save(m,label+".mat");return m;
            }
            void Save(Object asset,string name)
            {
                owned.Add(asset);
                var p=directory+"/Shop herbarium "+name;
                if(AssetDatabase.LoadMainAssetAtPath(p))throw new InvalidOperationException(p);
                AssetDatabase.CreateAsset(asset,p);
                if(!AssetDatabase.Contains(asset))throw new InvalidOperationException(p);
                products.Add(p);
            }
        }

        static Mesh Build(Mesh cube,int variant)
        {
            var groups=new[]{new List<CombineInstance>(),new List<CombineInstance>(),new List<CombineInstance>(),
                new List<CombineInstance>(),new List<CombineInstance>()};
            Box(0,0,-.008f,Width-.001f,Height-.001f,.014f,0);
            Box(0,0,-.017f,.245f,.354f,.004f,2);
            foreach(float x in new[]{-.132f,.132f})
            {
                Box(x,0,-.017f,.025f,.402f,.015f,0);
                Box(x-Mathf.Sign(x)*.010f,0,-.023f,.002f,.379f,.003f,1);
            }
            foreach(float y in new[]{-.190f,.190f})
            {
                Box(0,y,-.017f,.245f,.023f,.015f,0);
                Box(0,y-Mathf.Sign(y)*.011f,-.023f,.246f,.002f,.003f,1);
            }
            Vector2 Core(float t)=>new((variant==0?.019f:-.014f)*Mathf.Sin(t*2.7f)-.005f,-.122f+t*.271f);
            for(int j=0;j<13;j++)
            {
                float t=j/13f;Line(Core(t),Core((j+1)/13f),Mathf.Lerp(.0036f,.0015f,t),3,-.0205f);
            }
            for(int j=0;j<(variant==0?10:5);j++)
            {
                float t=variant==0?.13f+j*.084f:.21f+j*.155f;
                var from=Core(t);
                foreach(int dir in new[]{-1,1})
                {
                    float spread=(variant==0?.084f:.073f)*Mathf.Sin((t+.1f)*Mathf.PI);
                    var tip=from+new Vector2(spread*dir,variant==0?.022f:.041f);
                    Line(from,tip,.0023f,3,-.0215f);
                    if(variant==0)
                        for(int k=1;k<=5;k++)
                        {
                            var p=Vector2.Lerp(from,tip,k/6f);
                            float s=.013f*(1-k/8f);
                            Line(p,p+new Vector2(s*.44f*dir,s),.0021f,4,-.0200f);
                            Line(p,p+new Vector2(s*.42f*dir,-s*.55f),.0019f,4,-.0200f);
                        }
                    else
                    {
                        var cross=new Vector2(-(tip.y-from.y),tip.x-from.x).normalized*.010f;
                        Line(from+cross,tip,.010f,4,-.0196f);
                        Line(from-cross,tip,.010f,4,-.0196f);
                    }
                }
            }
            // Quiet specimen number, rule and proportional bar. No opaque text overlay.
            Line(new Vector2(-.076f,-.146f),new Vector2(.076f,-.146f),.0014f,3,-.0195f);
            for(int i=0;i<=variant;i++)
            {
                float x=-.009f+i*.014f;
                Line(new Vector2(x,-.166f),new Vector2(x+.003f,-.154f),.002f,3,-.0195f);
            }
            for(int i=0;i<6;i++)Box(-.088f+i*.006f,-.164f,-.0196f,.0025f,.006f-(i%2)*.002f,.002f,3);
            var intermediates=new List<Mesh>();
            try
            {
                var merged=new List<CombineInstance>();
                foreach(var list in groups)
                {
                    var mesh=new Mesh();intermediates.Add(mesh);mesh.CombineMeshes(list.ToArray(),true,true);
                    merged.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.identity});
                }
                var result=new Mesh{name="Gerahmte botanische Druckgrafik "+variant};
                result.CombineMeshes(merged.ToArray(),false,true);result.RecalculateBounds();
                if(result.bounds.min.z< -Depth||result.bounds.max.z>.0001f||
                    result.bounds.size.x>Width+.0001f||result.bounds.size.y>Height+.0001f||result.vertexCount>4800)
                {Object.DestroyImmediate(result);throw new InvalidOperationException("Botanischer Druck verlässt die sichere Hülle.");}
                return result;
            }
            finally{foreach(var m in intermediates)Object.DestroyImmediate(m);}

            void Box(float x,float y,float z,float w,float h,float d,int material)
                =>groups[material].Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(
                    new Vector3(x,y,z),Quaternion.identity,new Vector3(w,h,d))});
            void Line(Vector2 a,Vector2 b,float thickness,int material,float depth)
            {
                var p=(a+b)*.5f;var d=b-a;
                groups[material].Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(
                    new Vector3(p.x,p.y,depth),Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),
                    new Vector3(d.magnitude,thickness,.001f))});
            }
        }
    }
}
