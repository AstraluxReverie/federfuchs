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
    // A solid, shaped wall cornice. Not an accessible gallery, shelf, platform, or collider.
    internal static class CanonicalShopSalonCrown
    {
        internal const string Name="Salon · geschwungenes Nachtblau-Gesims";
        const string Arch="Salon · Bogen und gebundene Vorhänge/Gewölbter Holzkranz";
        const string Wall="partition/1/14/";
        const float Face=6.18325035f, Mid=2.61629509f, Span=1.87f, TopLimit=3.68f;
        const int Segments=64;
        
        internal static bool TryMount(Transform world,Material palette)
        {
            if(!world||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||
                !PrivateVeroQualia.SceneEligible(world.gameObject.scene)||world.Find(Name)||
                world.position.sqrMagnitude>1e-8f||Quaternion.Angle(world.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(world.lossyScale,Vector3.one)>.001f)return false;
            var ground=world.Find("Erdgeschoss");
            var arch=world.Find(Arch);
            var archMesh=arch?arch.GetComponent<MeshRenderer>():null;
            if(!ground||!archMesh||!archMesh.enabled||archMesh.bounds.max.y>2.73f)return false;
            Physics.SyncTransforms();
            var backing=ground.GetComponentsInChildren<BoxCollider>(false).Where(c=>
                c.enabled&&!c.isTrigger&&c.name.StartsWith(Wall,StringComparison.Ordinal)).ToArray();
            if(backing.Length!=3||backing.Any(c=>Mathf.Abs(c.bounds.min.x-Face)>.004f||c.bounds.max.y<TopLimit))return false;
            // Each sampled station bears directly on a real piece of the shop-side solid partition.
            for(int i=0;i<=Segments;i++)
            {
                float u=2f*i/Segments-1f, z=Mid+Span*u, y=Rise(u)+3.165f;
                var ray=new Ray(new Vector3(Face-.086f,y,z),Vector3.right);
                if(!backing.Any(c=>c.Raycast(ray,out var hit,.09f)&&Mathf.Abs(hit.distance-.086f)<.004f))return false;
            }
            var scene=world.gameObject.scene.GetPhysicsScene();
            if(!scene.IsValid())return false;
            var hits=new Collider[32];
            int count=scene.OverlapBox(new Vector3((Face+5.88f)*.5f,3.305f,Mid),
                new Vector3((Face-5.88f)*.5f,.375f,Span),hits,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
            if(count>=hits.Length||hits.Take(count).Any(c=>c&&!backing.Contains(c)))return false;
            // The new piece can only sit above, not overpaint, the existing greenery, sign and doorway.
            var occupied=new Bounds(new Vector3((Face+5.88f)*.5f,3.305f,Mid),
                new Vector3(Face-5.88f,.75f,2*Span));
            foreach(string path in new[]{CanonicalShopHighIvy.MountName,CanonicalShopInteriorSign.Name,Arch})
            {
                var old=world.Find(path);
                if(!old)continue;
                foreach(var renderer in old.GetComponentsInChildren<MeshRenderer>())
                {
                    if(!renderer.enabled||!renderer.bounds.Intersects(occupied))continue;
                    // Ivy uses one mesh with two distant clusters; its aggregate bounds are not solid.
                    if(!renderer.TryGetComponent<MeshFilter>(out var filter)||!filter.sharedMesh||!filter.sharedMesh.isReadable)
                        return false;
                    var vertices=filter.sharedMesh.vertices.Select(renderer.transform.TransformPoint).ToArray();
                    var triangles=filter.sharedMesh.triangles;
                    for(int t=0;t<triangles.Length;t+=3)
                    {
                        var leaf=new Bounds(vertices[triangles[t]],Vector3.zero);
                        leaf.Encapsulate(vertices[triangles[t+1]]);leaf.Encapsulate(vertices[triangles[t+2]]);
                        if(leaf.Intersects(occupied))return false;
                    }
                }
            }

            var folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var walnut=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Shop profile walnut.mat");
            if(!walnut||walnut.shader!=palette.shader)return false;
            var saved=new List<string>();
            var owned=new List<Object>();
            GameObject holder=null;
            try
            {
                var indigo=Coat("Shop cornice matte midnight lacquer",new Color(.031f,.057f,.089f),.27f,0f);
                var brass=Coat("Shop cornice old brass inlay",new Color(.40f,.260f,.127f),.29f,.65f);
                var mesh=Build();
                owned.Add(mesh);
                var b=mesh.bounds;
                if(b.min.x<5.88f||b.max.x>Face+.003f||b.min.y<2.93f||b.max.y>TopLimit||
                    b.min.z<Mid-Span-.001f||b.max.z>Mid+Span+.001f||mesh.subMeshCount!=3||mesh.vertexCount>4800)
                    throw new InvalidOperationException("Das Gesims überschreitet sein geprüftes Wandvolumen.");
                Save(mesh,"Shop Salon wall cornice.asset");
                holder=new GameObject(Name);holder.transform.SetParent(world,false);
                holder.AddComponent<MeshFilter>().sharedMesh=mesh;
                holder.AddComponent<MeshRenderer>().sharedMaterials=new[]{indigo,walnut,brass};
                return true;
            }
            catch(Exception e)
            {
                if(holder)Object.DestroyImmediate(holder);
                foreach(var path in saved)AssetDatabase.DeleteAsset(path);
                foreach(var asset in owned)if(asset&&!AssetDatabase.Contains(asset))Object.DestroyImmediate(asset);
                Debug.LogWarning("Verkaufsraum: Das Gesims blieb unverändert. "+e.Message);
                return false;
            }

            Material Coat(string name,Color color,float smooth,float metal)
            {
                var mat=new Material(palette.shader){name=name,color=color};
                owned.Add(mat);mat.SetFloat("_Smoothness",smooth);mat.SetFloat("_Metallic",metal);
                Save(mat,name+".mat");return mat;
            }
            void Save(Object obj,string label)
            {
                var dst=folder+"/"+label;
                if(AssetDatabase.LoadMainAssetAtPath(dst))throw new InvalidOperationException(label);
                AssetDatabase.CreateAsset(obj,dst);
                if(!AssetDatabase.Contains(obj))throw new InvalidOperationException(label);
                saved.Add(dst);
            }
        }

        static float Rise(float u)=>.193f*Mathf.Pow(1f-u*u,2f)+.036f*Mathf.Sin(Mathf.PI*u);
        static Mesh Build()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();
            var ix=new[]{new List<int>(),new List<int>(),new List<int>()};

            // Profiles counterclockwise in (depth, height) starting at the wall; three wood/metal render slots.
            // Depth tapers gracefully at the returned ends rather than extending a rectangular shelf.
            var profiles=new[]{
                new[]{new Vector2(-.001f,3.024f),new Vector2(.125f,3.024f),new Vector2(.169f,3.041f),
                    new Vector2(.181f,3.068f),new Vector2(.166f,3.103f),new Vector2(.145f,3.143f),
                    new Vector2(.149f,3.192f),new Vector2(.182f,3.228f),new Vector2(.182f,3.249f),new Vector2(-.001f,3.249f)},
                new[]{new Vector2(-.002f,3.241f),new Vector2(.189f,3.241f),new Vector2(.213f,3.251f),
                    new Vector2(.224f,3.268f),new Vector2(.224f,3.288f),new Vector2(.208f,3.309f),
                    new Vector2(.177f,3.320f),new Vector2(-.002f,3.320f)},
                new[]{new Vector2(.141f,3.152f),new Vector2(.154f,3.152f),new Vector2(.159f,3.156f),
                    new Vector2(.159f,3.165f),new Vector2(.154f,3.169f),new Vector2(.141f,3.169f)}
            };
            Vector3 Point(Vector2 p,int s)
            {
                float u=2f*s/Segments-1f;
                float scale=.49f+.61f*Mathf.Pow(1f-u*u,2f);
                return new Vector3(Face-p.x*scale,p.y+Rise(u),Mid+Span*u);
            }
            for(int material=0;material<profiles.Length;material++)
            {
                var profile=profiles[material];
                for(int e=0;e<profile.Length;e++)
                {
                    int start=v.Count;
                    int next=(e+1)%profile.Length;
                    for(int s=0;s<=Segments;s++)
                    {
                        v.Add(Point(profile[e],s));v.Add(Point(profile[next],s));
                        uv.Add(new Vector2(2*Span*s/Segments,0));
                        uv.Add(new Vector2(2*Span*s/Segments,Vector2.Distance(profile[e],profile[next])));
                        if(s==Segments)continue;
                        int k=start+2*s;
                        ix[material].AddRange(new[]{k,k+2,k+3,k,k+3,k+1});
                    }
                }
                // A triangulated end profile.
                // Re-entrant fascia/roll sections terminate against the original wall.
                foreach(int s in new[]{0,Segments})
                {
                    int start=v.Count;
                    foreach(var p in profile){v.Add(Point(p,s));uv.Add(p);}
                    // Ear clipping maintains non-overlapping caps on the intentionally concave moulding.
                    var remaining=Enumerable.Range(0,profile.Length).ToList();
                    while(remaining.Count>2)
                    {
                        bool found=false;
                        for(int i=0;i<remaining.Count;i++)
                        {
                            int a=remaining[(i+remaining.Count-1)%remaining.Count], b=remaining[i], c=remaining[(i+1)%remaining.Count];
                            if(Cross(profile[a],profile[b],profile[c])<=1e-8f||
                                remaining.Any(j=>j!=a&&j!=b&&j!=c&&Inside(profile[j],profile[a],profile[b],profile[c])))continue;
                            ix[material].AddRange(s==0?new[]{start+a,start+b,start+c}:new[]{start+a,start+c,start+b});
                            remaining.RemoveAt(i);found=true;break;
                        }
                        if(!found)throw new InvalidOperationException("Ungültiges Stirnprofil.");
                    }
                }
            }
            var mesh=new Mesh{name="Nachtblaues Salon-Gesims · Walnusskranz und Messingader",subMeshCount=3};
            mesh.SetVertices(v);mesh.SetUVs(0,uv);
            for(int i=0;i<ix.Length;i++)mesh.SetTriangles(ix[i],i);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            return mesh;
        }

        static float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
        static bool Inside(Vector2 p,Vector2 a,Vector2 b,Vector2 c)=>
            Cross(a,b,p)>=-1e-8f&&Cross(b,c,p)>=-1e-8f&&Cross(c,a,p)>=-1e-8f;
    }
}
