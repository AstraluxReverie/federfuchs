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
    // Private authoring pass: replace only the two cube renderers.
    // The existing CanonicalPortalPair, hinges, sweep, and colliders remain the authority.
    internal static class CanonicalShopEntranceJoinery
    {
        internal const string MountName="Doppeltür · Nussbaum, Glas und Messing";
        internal static bool TryMount(Transform world,Material palette)
        {
            if(!world||!palette||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||
                !PrivateVeroQualia.SceneEligible(world.gameObject.scene))return false;
            var pairs=world.GetComponentsInChildren<CanonicalPortalPair>(true);
            if(pairs.Length!=1)return false;
            var pair=pairs[0];
            var left=pair.First;var right=pair.Second;
            if(!Valid(left,"street-left",90f)||!Valid(right,"street-right",-90f)||left==right)return false;
            string folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var sources=new[]{left.LeafCollider.GetComponent<MeshRenderer>(),right.LeafCollider.GetComponent<MeshRenderer>()};
            if(sources.Any(r=>!r||!r.enabled||r.name!="Physical audit leaf"||r.transform.Find(MountName)))return false;
            var created=new List<string>();
            var mounts=new List<GameObject>();
            try
            {
                var oak=Save(new Material(palette.shader){name="Dark stained entrance walnut",color=new Color(.18f,.082f,.043f)},"Dark stained entrance walnut.mat");
                oak.SetFloat("_Smoothness",.30f);
                var profile=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Shop profile walnut.mat");
                if(profile)
                {
                    oak.CopyPropertiesFromMaterial(profile);
                    oak.SetColor("_BaseColor",new Color(.72f,.60f,.53f));
                    oak.SetTextureScale("_BaseMap",new Vector2(1f,2f));
                }
                var edge=Save(new Material(palette.shader){name="Hand worn walnut molding",color=new Color(.265f,.129f,.068f)},"Hand worn walnut molding.mat");
                edge.SetFloat("_Smoothness",.36f);
                var brass=Save(new Material(palette.shader){name="Patinated entrance brass",color=new Color(.52f,.305f,.11f)},"Patinated entrance brass.mat");
                brass.SetFloat("_Smoothness",.46f);brass.SetFloat("_Metallic",.72f);
                var brassProfile=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Shop profile matt-brass.mat");
                if(brassProfile)brass.CopyPropertiesFromMaterial(brassProfile);
                var glass=Save(new Material(palette.shader){name="Old clear entrance glass",color=new Color(.78f,.84f,.78f,.16f)},"Old clear entrance glass.mat");
                glass.SetOverrideTag("RenderType","Transparent");
                glass.SetFloat("_Surface",1f);glass.SetFloat("_Blend",0f);glass.SetFloat("_ZWrite",0f);
                glass.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                glass.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);glass.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
                glass.SetFloat("_Cull",0f);glass.SetFloat("_Smoothness",.80f);
                glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");glass.renderQueue=(int)RenderQueue.Transparent;
                glass.SetShaderPassEnabled("ShadowCaster",false);
                for(int i=0;i<2;i++)
                {
                    var mesh=Save(Build(i==0?1f:-1f),i==0?"Walnut entrance left.asset":"Walnut entrance right.asset");
                    var mount=new GameObject(MountName);mounts.Add(mount);
                    mount.transform.SetParent(sources[i].transform,false);
                    mount.AddComponent<MeshFilter>().sharedMesh=mesh;
                    mount.AddComponent<MeshRenderer>().sharedMaterials=new[]{oak,edge,brass,glass};
                }
                foreach(var source in sources)source.enabled=false;
                foreach(var asset in new Object[]{oak,edge,brass,glass})EditorUtility.SetDirty(asset);
                return true;
            }
            catch(Exception e)
            {
                foreach(var source in sources)if(source)source.enabled=true;
                foreach(var mount in mounts)if(mount)Object.DestroyImmediate(mount);
                foreach(var path in created)AssetDatabase.DeleteAsset(path);
                Debug.LogWarning("Die geprüften Doppeltürflügel bleiben erhalten: "+e.Message);
                return false;
            }

            T Save<T>(T asset,string name) where T:Object
            {
                string path=folder+"/"+name;
                if(AssetDatabase.LoadMainAssetAtPath(path)){Object.DestroyImmediate(asset);throw new InvalidOperationException(name);}
                AssetDatabase.CreateAsset(asset,path);created.Add(path);return asset;
            }

            bool Valid(CanonicalPortal p,string id,float angle) =>
                p&&p.transform.IsChildOf(pair.transform)&&p.PortalId==id&&!p.Sealed&&p.Leaf&&p.LeafCollider&&
                p.LeafCollider.enabled&&!p.LeafCollider.isTrigger&&p.LeafCollider.transform.IsChildOf(p.Leaf)&&
                Mathf.Abs(p.OpenAngleDegrees-angle)<.1f&&
                Quaternion.Angle(p.Leaf.localRotation,Quaternion.identity)<.01f&&
                Vector3.Distance(p.LeafCollider.center,Vector3.zero)<.001f&&Vector3.Distance(p.LeafCollider.size,Vector3.one)<.001f&&
                Mathf.Abs(p.LeafCollider.transform.localScale.x-.593f)<.015f&&
                Mathf.Abs(p.LeafCollider.transform.localScale.z-.076f)<.002f;
        }

        static Mesh Build(float latch)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()};
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat)
            {
                int i=v.Count;v.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
                ix[mat].AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            void Box(float x0,float x1,float y0,float y1,float z0,float z1,int mat)
            {
                var a=new Vector3(x0,y0,z0);var b=new Vector3(x1,y0,z0);
                var c=new Vector3(x1,y1,z0);var d=new Vector3(x0,y1,z0);
                var e=new Vector3(x0,y0,z1);var f=new Vector3(x1,y0,z1);
                var g=new Vector3(x1,y1,z1);var h=new Vector3(x0,y1,z1);
                Quad(d,c,b,a,mat);Quad(e,f,g,h,mat);Quad(a,e,h,d,mat);
                Quad(f,b,c,g,mat);Quad(b,f,e,a,mat);Quad(c,d,h,g,mat);
            }
            // Normalized to the footprint of the intact physical leaf.
            Box(-.5f,-.37f,-.5f,.5f,-.49f,.49f,0);Box(.37f,.5f,-.5f,.5f,-.49f,.49f,0);
            Box(-.37f,.37f,-.5f,-.13f,-.46f,.46f,0);
            Box(-.37f,.37f,.45f,.5f,-.49f,.49f,0);
            Box(-.026f,.026f,-.13f,.45f,-.34f,.34f,1);
            foreach(float y in new[]{.054f,.256f})Box(-.37f,.37f,y-.013f,y+.013f,-.35f,.35f,1);
            foreach(float z in new[]{-.45f,.45f})
            {
                float inner=z>0?z-.025f:z,outer=z>0?z:z+.025f;
                Box(-.32f,.32f,-.46f,-.44f,inner,outer,1);Box(-.32f,.32f,-.20f,-.18f,inner,outer,1);
                Box(-.32f,-.29f,-.44f,-.20f,inner,outer,1);Box(.29f,.32f,-.44f,-.20f,inner,outer,1);
            }
            // Actual openings: six pane surfaces, no opaque backing.
            foreach(var x in new[]{(-.367f,-.027f),(.027f,.367f)})
                foreach(var y in new[]{(-.127f,.040f),(.068f,.242f),(.270f,.447f)})
                    Quad(new Vector3(x.Item1,y.Item1,0),new Vector3(x.Item2,y.Item1,0),
                        new Vector3(x.Item2,y.Item2,0),new Vector3(x.Item1,y.Item2,0),3);
            // Longer curved pulls close to the inner stile on both sides.
            float hx=latch*.424f;
            foreach(float side in new[]{-1f,1f})
            {
                float near=side*.49f;
                for(int s=0;s<14;s++)
                {
                    float t=s/14f,u=(s+1)/14f;
                    Vector3 a=Pull(t),b=Pull(u);var edge=new Vector3(.0125f,0,0);
                    var depth=new Vector3(0,0,.048f*side);
                    Quad(a-edge,b-edge,b+edge,a+edge,2);Quad(a+edge,b+edge,b+edge-depth,a+edge-depth,2);
                    Quad(b-edge,a-edge,a-edge-depth,b-edge-depth,2);
                    Vector3 Pull(float p)=>new Vector3(hx,-.090f+.105f*p,near+side*(.04f+.39f*Mathf.Sin(Mathf.PI*p)));
                }
                foreach(float y in new[]{-.093f,.017f})
                    Box(hx-.026f,hx+.026f,y-.006f,y+.006f,Mathf.Min(near,side*.56f),Mathf.Max(near,side*.56f),2);
            }
            var m=new Mesh{name="Shaped walnut joinery with divided glass"};
            m.SetVertices(v);m.SetUVs(0,uv);m.subMeshCount=ix.Length;
            for(int i=0;i<ix.Length;i++)m.SetTriangles(ix[i],i);
            m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
        }
    }
}
