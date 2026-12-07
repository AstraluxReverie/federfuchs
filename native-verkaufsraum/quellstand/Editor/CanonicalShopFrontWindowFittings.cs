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
    // Five inside-only joinery sets. Guards, clear apertures and sightlines are retained.
    internal static class CanonicalShopFrontWindowFittings
    {
        internal const string Name="Verkaufsraum · Nussbaum-Fenstereinfassungen";
        const string WindowPrefix="Audit guard · window/1/front/";
        const string WallPrefix="facade/1/front/";
        const float Inner=7.2496212f, Bottom=1.615f, Top=3.025f;
        const float SillDepth=.072f, Joint=.004f, SideWidth=.047f, SideDepth=.033f;
        static readonly float[] Centers={-10.06920056f,-5.44472222f,3.25269119f,7.04278354f,10.66317026f};
        static readonly float[] Widths={1.26f,1.26f,1.05f,1.27f,1.26f};
        static readonly int[] LowerWall={1,4,9,12,15},UpperWall={2,5,10,13,16},LeftWall={0,3,8,11,14},RightWall={3,6,11,14,17};

        internal static bool TryMount(Transform world,Material palette)
        {
            if(!world||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(world.gameObject.scene))
                return false;
            var ground=world.Find("Erdgeschoss");
            if(!ground||ground.Find(Name))return false;
            var folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var wood=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Shop profile walnut.mat");
            var brass=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Shop profile matt-brass.mat");
            if(!wood||!brass||wood.shader!=palette.shader||brass.shader!=palette.shader)return false;
            var colliders=ground.GetComponentsInChildren<BoxCollider>(false);
            var solids=colliders.Where(c=>c.enabled&&!c.isTrigger&&c.name.StartsWith(WallPrefix,StringComparison.Ordinal)).ToArray();
            if(solids.Length!=18)return false;
            Physics.SyncTransforms();
            var scene=world.gameObject.scene.GetPhysicsScene();
            if(!scene.IsValid())return false;
            var hits=new Collider[20];var bounds=new List<Bounds>();
            for(int i=0;i<Centers.Length;i++)
            {
                var guard=colliders.Where(g=>g.name==WindowPrefix+i+" · non-traversable-window").ToArray();
                float cx=Centers[i],w=Widths[i],l=cx-w*.5f,r=cx+w*.5f;
                if(guard.Length!=1||!guard[0].enabled||guard[0].isTrigger||
                    Vector3.Distance(guard[0].bounds.center,new Vector3(cx,(Top+Bottom)*.5f,Inner+.175f))>.002f||
                    Vector3.Distance(guard[0].bounds.size,new Vector3(w,Top-Bottom,.35f))>.002f||
                    !guard[0].TryGetComponent<MeshRenderer>(out var old)||old.enabled)return false;
                var lower=Find(LowerWall[i]);var upper=Find(UpperWall[i]);
                var left=Find(LeftWall[i]);var right=Find(RightWall[i]);
                if(!lower||!upper||!left||!right||
                    Mathf.Abs(lower.bounds.max.y-Bottom)>.002f||Mathf.Abs(upper.bounds.min.y-Top)>.002f||
                    Mathf.Abs(left.bounds.max.x-l)>.002f||Mathf.Abs(right.bounds.min.x-r)>.002f)return false;
                for(int p=0;p<3;p++)
                {
                    float x=Mathf.Lerp(l+.02f,r-.02f,p*.5f);
                    float y=Mathf.Lerp(Bottom+.055f,Top-.055f,p*.5f);
                    if(!Supported(lower,x,Bottom-.030f)||!Supported(upper,x,Top+.029f)||
                        !Supported(left,l-.027f,y)||!Supported(right,r+.027f,y))return false;
                }
                // Validate exposed space only: the final .75mm penetration hides the backing seam.
                foreach(var b in new[]{
                    Space(cx,Bottom-.032f,w+.114f,.056f,SillDepth+.004f),
                    Space(cx,Top+.032f,w+.114f,.056f,SideDepth),
                    Space(l-Joint-SideWidth*.5f,(Bottom+Top)*.5f,SideWidth,Top-Bottom,SideDepth),
                    Space(r+Joint+SideWidth*.5f,(Bottom+Top)*.5f,SideWidth,Top-Bottom,SideDepth)})
                {
                    if(scene.OverlapBox(b.center,b.extents,hits,Quaternion.identity,~0,QueryTriggerInteraction.Ignore)>0)
                        return false;
                    bounds.Add(b);
                }
            }
            // A broad renderer can cover disconnected decoration. Check triangle bounds
            // rather than refusing a fitting simply because a batch AABB overlaps.
            foreach(var r in world.GetComponentsInChildren<MeshRenderer>(false))
            {
                if(!r.enabled||r.forceRenderingOff||!bounds.Any(b=>b.Intersects(r.bounds)))continue;
                if(!r.TryGetComponent<MeshFilter>(out var f)||!f.sharedMesh||!f.sharedMesh.isReadable)return false;
                var vertices=f.sharedMesh.vertices.Select(r.transform.TransformPoint).ToArray();
                var triangles=f.sharedMesh.triangles;
                for(int i=0;i<triangles.Length;i+=3)
                {
                    var overlap=new Bounds(vertices[triangles[i]],Vector3.zero);
                    overlap.Encapsulate(vertices[triangles[i+1]]);overlap.Encapsulate(vertices[triangles[i+2]]);
                    if(bounds.Any(b=>b.Intersects(overlap)))return false;
                }
            }
            GameObject holder=null;
            var paths=new List<string>();
            var owned=new List<Mesh>();
            try
            {
                holder=new GameObject(Name);holder.transform.SetParent(ground,false);
                if(Vector3.Distance(holder.transform.lossyScale,Vector3.one)>.001f||
                    holder.transform.position.sqrMagnitude>1e-8f||
                    Quaternion.Angle(holder.transform.rotation,Quaternion.identity)>.01f)
                    throw new InvalidOperationException("The private scene origin changed.");
                for(int i=0;i<Centers.Length;i++)
                {
                    var mesh=Build(i);owned.Add(mesh);
                    string path=folder+"/Shop fitted walnut window casing "+(i+1)+".asset";
                    if(AssetDatabase.LoadMainAssetAtPath(path))throw new InvalidOperationException("Existing asset "+path);
                    AssetDatabase.CreateAsset(mesh,path);
                    if(!AssetDatabase.Contains(mesh))throw new InvalidOperationException("Unsaved fitting.");
                    paths.Add(path);
                    // The dollhouse hides all front-window renderers by this prefix;
                    // there is no collider and no object carrying the actual guard's exact name.
                    var part=new GameObject(WindowPrefix+"fitting-"+i+" · Innenrahmen und Sohlbank");
                    part.transform.SetParent(holder.transform,false);
                    part.AddComponent<MeshFilter>().sharedMesh=mesh;
                    part.AddComponent<MeshRenderer>().sharedMaterials=new[]{wood,brass};
                }
                return true;
            }
            catch(Exception e)
            {
                if(holder)Object.DestroyImmediate(holder);
                foreach(var path in paths)AssetDatabase.DeleteAsset(path);
                foreach(var mesh in owned)if(mesh&&!AssetDatabase.Contains(mesh))Object.DestroyImmediate(mesh);
                Debug.LogWarning("Verkaufsraum-Fenstereinfassungen nicht montiert: "+e.Message);
                return false;
            }

            BoxCollider Find(int index)=>solids.SingleOrDefault(c=>c.name==WallPrefix+index);
        }

        static bool Supported(BoxCollider wall,float x,float y)
        {
            var p=new Vector3(x,y,Inner-.040f);
            return wall.Raycast(new Ray(p,Vector3.forward),out var h,.043f)&&
                Mathf.Abs(h.distance-.040f)<.002f&&Vector3.Dot(h.normal,Vector3.back)>.99f;
        }

        static Bounds Space(float x,float y,float width,float height,float depth)=>
            new(new Vector3(x,y,Inner-(depth+.001f)*.5f),
                new Vector3(width,height,depth-.001f));

        static Mesh Build(int i)
        {
            float cx=Centers[i],w=Widths[i],l=cx-w*.5f,r=cx+w*.5f;
            var vs=new List<Vector3>();var uv=new List<Vector2>();var ix=new[]{new List<int>(),new List<int>()};
            Profile(cx,Bottom-.033f,w+.108f,.053f,SillDepth,.009f,false,0);
            Profile(cx,Top+.032f,w+.108f,.053f,SideDepth,.006f,false,0);
            Profile(l-Joint-SideWidth*.5f,(Bottom+Top)*.5f,Top-Bottom-.006f,SideWidth,SideDepth,.006f,true,0);
            Profile(r+Joint+SideWidth*.5f,(Bottom+Top)*.5f,Top-Bottom-.006f,SideWidth,SideDepth,.006f,true,0);
            // Inlaid fastener heads below the opening, flush with the timber apron.
            foreach(float x in new[]{cx-w*.36f,cx+w*.36f})
                Profile(x,Bottom-.037f,.019f,.012f,.075f,.002f,false,1);
            var mesh=new Mesh{name="Walnut window casing "+(i+1)};
            mesh.SetVertices(vs);mesh.SetUVs(0,uv);mesh.subMeshCount=2;
            for(int j=0;j<2;j++)mesh.SetTriangles(ix[j],j);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            return mesh;

            void Profile(float x,float y,float length,float width,float depth,float bevel,bool alongY,int material)
            {
                float e=-depth,b=.00075f,h=width*.5f;
                var line=new[]{new Vector2(-h,b),new Vector2(-h,e+bevel),new Vector2(-h+bevel,e),
                    new Vector2(h-bevel,e),new Vector2(h,e+bevel),new Vector2(h,b)};
                Vector3 Point(float t,Vector2 q)=>alongY?new Vector3(x+q.x,y+t,Inner+q.y):
                    new Vector3(x+t,y+q.x,Inner+q.y);
                var center=Point(0,new Vector2(0,-depth*.5f));
                for(int j=0;j<line.Length;j++)
                {
                    int k=(j+1)%line.Length;
                    Quad(Point(-length*.5f,line[j]),Point(length*.5f,line[j]),Point(length*.5f,line[k]),
                        Point(-length*.5f,line[k]),new Vector2(length*2.7f,Vector2.Distance(line[j],line[k])*2.7f));
                }
                foreach(float t in new[]{-length*.5f,length*.5f})
                for(int j=1;j<line.Length-1;j++)
                {
                    int start=vs.Count;
                    var a=Point(t,line[0]);var d=Point(t,line[j]);var c=Point(t,line[j+1]);
                    vs.AddRange(new[]{a,d,c});
                    uv.AddRange(new[]{line[0]*2.7f,line[j]*2.7f,line[j+1]*2.7f});
                    bool outward=Vector3.Dot(Vector3.Cross(d-a,c-a),(a+d+c)/3f-center)>0;
                    ix[material].AddRange(outward?new[]{start,start+1,start+2}:new[]{start,start+2,start+1});
                }

                void Quad(Vector3 a,Vector3 d,Vector3 c,Vector3 b,Vector2 span)
                {
                    int start=vs.Count;vs.AddRange(new[]{a,d,c,b});
                    uv.AddRange(new[]{Vector2.zero,new Vector2(span.x,0f),span,new Vector2(0f,span.y)});
                    bool outward=Vector3.Dot(Vector3.Cross(d-a,c-a),(a+d+c+b)*.25f-center)>0;
                    ix[material].AddRange(outward?new[]{start,start+1,start+2,start,start+2,start+3}:
                        new[]{start,start+2,start+1,start,start+3,start+2});
                }
            }
        }
    }
}
