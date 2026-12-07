using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Segments the existing visible ground slab, without overlay planes or collision changes.
    internal static class CanonicalShopFloorFinishMount
    {
        const float Height = .175f;
        const float Eps = .00001f;
        const string NavSha="6c472a629841b403eee30fcdf51f0c7419edd46a1d044f0f86d49a147c9bd816";
        const string PlateSha="b43f8d158b62ba8e5a35360418386f1e2ff5db37b53cec0a6d27289855c8362e";
        // Unity JsonUtility does not deserialize nested arrays; the rectangles below are
        // the pinned source coordinates verified by shop-floor-finish.test.mjs.

        static readonly Rect Shop=Rect.MinMaxRect(-12.480435f,-7.177134f,12.480435f,7.177134f);
        static readonly Rect[] Exclusions={
            Rect.MinMaxRect(1.484924f,-7.177134f,10.111627f,-3.747666f), // Hinterraum
            Rect.MinMaxRect(10.111627f,-7.177134f,12.480435f,-3.747666f), // Personal-WC
            Rect.MinMaxRect(6.293250f,-3.747666f,12.480435f,7.177134f), // Salon
            Rect.MinMaxRect(-3.181981f,-7.177134f,1.484924f,.282843f), // Treppenkern
        };

        internal static bool TryMount(Transform world,Material palette)
        {
            if(!world||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
               EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(world.gameObject.scene))
                return false;
            if(!Matches("CanonicalNavigation",NavSha)||!Matches("FloorPlates",PlateSha))return false;
            var ground=world.Find("Erdgeschoss");
            var slab=ground?ground.Find("EG · Bodenplatte"):null;
            if(!slab||Vector3.Distance(slab.position,Vector3.zero)>Eps||
               Vector3.Distance(slab.lossyScale,Vector3.one)>Eps||Quaternion.Angle(slab.rotation,Quaternion.identity)>.01f||
               !slab.TryGetComponent<MeshFilter>(out var filter)||!slab.TryGetComponent<MeshRenderer>(out var renderer)||
               !slab.TryGetComponent<MeshCollider>(out var solid))return false;
            var mesh=filter.sharedMesh;
            if(!mesh||!mesh.isReadable||mesh!=solid.sharedMesh||mesh.subMeshCount!=1||
               renderer.sharedMaterials.Length!=1||Mathf.Abs(mesh.bounds.max.y-Height)>Eps)return false;
            var material=renderer.sharedMaterial;
            if(!material)return false;
            var folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            string woodPath=folder+"/Shop floor worn wood.mat", texturePath=folder+"/Shop floor plank swatch.asset",
                   meshPath=folder+"/Shop floor material partition.asset",
                   normalPath=folder+"/Shop floor plank normal.asset",
                   glossPath=folder+"/Shop floor plank smoothness.asset";
            if(AssetDatabase.LoadMainAssetAtPath(woodPath)||AssetDatabase.LoadMainAssetAtPath(texturePath)||
               AssetDatabase.LoadMainAssetAtPath(meshPath)||AssetDatabase.LoadMainAssetAtPath(normalPath)||
               AssetDatabase.LoadMainAssetAtPath(glossPath))return false;

            var source=mesh.vertices;
            var triangles=mesh.triangles;
            if(source.Length>2048||triangles.Length%3!=0)return false;
            var vertices=new List<Vector3>(420);
            var original=new List<int>(420);
            var wood=new List<int>(360);
            var uv=new List<Vector2>(420);
            var sourceUV=mesh.uv;
            var cutRects=Exclusions.Append(Shop).ToArray();
            var xcuts=cutRects.SelectMany(r=>new[]{r.xMin,r.xMax}).Distinct().OrderBy(v=>v).ToArray();
            var zcuts=cutRects.SelectMany(r=>new[]{r.yMin,r.yMax}).Distinct().OrderBy(v=>v).ToArray();
            float topArea=0, partitionArea=0, woodArea=0;
            void Emit(Vector3 a,Vector3 b,Vector3 c,bool plank,Vector2 u,Vector2 v,Vector2 w)
            {
                var idx=vertices.Count;
                vertices.AddRange(new[]{a,b,c});
                uv.AddRange(new[]{u,v,w});
                (plank?wood:original).AddRange(new[]{idx,idx+1,idx+2});
            }
            Vector2 OriginalUv(int i)=>sourceUV.Length==source.Length?sourceUV[i]:Vector2.zero;
            Vector2 PlankUv(Vector3 v)=>new Vector2(v.x/7.2f,v.z/3.2f);
            for(int i=0;i<triangles.Length;i+=3)
            {
                var aa=triangles[i];var bb=triangles[i+1];var cc=triangles[i+2];
                var a=source[aa];var b=source[bb];var c=source[cc];
                if(Mathf.Abs(a.y-Height)>Eps||Mathf.Abs(b.y-Height)>Eps||Mathf.Abs(c.y-Height)>Eps)
                {
                    Emit(a,b,c,false,OriginalUv(aa),OriginalUv(bb),OriginalUv(cc));
                    continue;
                }
                var cross=Vector3.Cross(b-a,c-a);
                if(cross.y<=Eps||Mathf.Abs(cross.x)>Eps||Mathf.Abs(cross.z)>Eps)return false;
                topArea+=cross.y*.5f;
                var parts=new List<List<Vector3>>{new(){a,b,c}};
                foreach(float x in xcuts)Subdivide(parts,0,x);
                foreach(float z in zcuts)Subdivide(parts,2,z);
                foreach(var ring in parts)
                {
                    var avg=Vector3.zero;
                    foreach(var p in ring)avg+=p;
                    avg/=ring.Count;
                    var point=new Vector2(avg.x,avg.z);
                    bool plank=Shop.Contains(point)&&!Exclusions.Any(rect=>rect.Contains(point));
                    for(int j=1;j+1<ring.Count;j++)
                    {
                        var u=ring[0];var v=ring[j];var w=ring[j+1];
                        float area=.5f*Vector3.Cross(v-u,w-u).y;
                        if(area<=.0000001f)continue;
                        partitionArea+=area;
                        if(plank)woodArea+=area;
                        // The canonical slab is untextured; retained UVs are interpolated if present.
                        Vector2 Retain(Vector3 p)
                        {
                            float e=Vector3.Cross(p-a,c-a).y/cross.y;
                            float f=Vector3.Cross(b-a,p-a).y/cross.y;
                            return OriginalUv(aa)*(1-e-f)+OriginalUv(bb)*e+OriginalUv(cc)*f;
                        }
                        Emit(u,v,w,plank,plank?PlankUv(u):Retain(u),plank?PlankUv(v):Retain(v),plank?PlankUv(w):Retain(w));
                    }
                }
            }
            if(vertices.Count>6000||wood.Count==0||woodArea<100f||woodArea>240f||Mathf.Abs(partitionArea-topArea)>.005f)
                return false;

            var owned=new List<string>();
            Mesh renderCopy=null;
            Material finish=null;
            Texture2D texture=null,normal=null,gloss=null;
            try
            {
                renderCopy=new Mesh{name="Verkaufsraum · koplanare Materialteilung der EG-Platte"};
                renderCopy.SetVertices(vertices);renderCopy.SetUVs(0,uv);renderCopy.subMeshCount=2;
                renderCopy.SetTriangles(original,0);renderCopy.SetTriangles(wood,1);
                renderCopy.RecalculateNormals();renderCopy.RecalculateTangents();renderCopy.RecalculateBounds();
                (texture,normal,gloss)=BuildTextures();
                finish=new Material(palette.shader){name="Verkaufsraum · warme Holzdielen",color=Color.white};
                finish.SetTexture("_BaseMap",texture);
                finish.SetFloat("_Metallic",0);
                // URP uses tangent-space RGB (or RG with alpha 1), and smoothness in
                // the metallic map alpha. Its red channel remains zero for wood.
                finish.SetTexture("_BumpMap",normal);
                finish.SetFloat("_BumpScale",1f);
                finish.EnableKeyword("_NORMALMAP");
                finish.SetTexture("_MetallicGlossMap",gloss);
                finish.SetFloat("_Smoothness",1f);
                finish.EnableKeyword("_METALLICSPECGLOSSMAP");
                Save(texture,texturePath);Save(normal,normalPath);Save(gloss,glossPath);Save(finish,woodPath);Save(renderCopy,meshPath);
                filter.sharedMesh=renderCopy;
                renderer.sharedMaterials=new[]{material,finish};
                return true;
            }
            catch(Exception e)
            {
                filter.sharedMesh=mesh;
                renderer.sharedMaterial=material;
                foreach(string p in owned)AssetDatabase.DeleteAsset(p);
                if(renderCopy&&!AssetDatabase.Contains(renderCopy))UnityEngine.Object.DestroyImmediate(renderCopy);
                if(finish&&!AssetDatabase.Contains(finish))UnityEngine.Object.DestroyImmediate(finish);
                if(texture&&!AssetDatabase.Contains(texture))UnityEngine.Object.DestroyImmediate(texture);
                if(normal&&!AssetDatabase.Contains(normal))UnityEngine.Object.DestroyImmediate(normal);
                if(gloss&&!AssetDatabase.Contains(gloss))UnityEngine.Object.DestroyImmediate(gloss);
                Debug.LogWarning("Verkaufsraum-Holzfinish nicht gebunden: "+e.Message);
                return false;
            }
            void Save(UnityEngine.Object asset,string path)
            {
                AssetDatabase.CreateAsset(asset,path);
                if(!AssetDatabase.Contains(asset))throw new InvalidOperationException("Asset konnte nicht gespeichert werden");
                owned.Add(path);
            }
        }

        static bool Matches(string resource,string digest)
        {
            var a=Resources.Load<TextAsset>("Federfuchs/"+resource);
            if(!a)return false;
            using var sha=SHA256.Create();
            return string.Equals(BitConverter.ToString(sha.ComputeHash(a.bytes)).Replace("-",""),
                digest,StringComparison.OrdinalIgnoreCase);
        }

        static void Subdivide(List<List<Vector3>> parts,int axis,float cut)
        {
            // Keep each fragment on one side of every zone boundary.
            for(int i=parts.Count-1;i>=0;i--)
            {
                var face=parts[i];
                float lo=face.Min(v=>v[axis]),hi=face.Max(v=>v[axis]);
                if(lo>=cut-Eps||hi<=cut+Eps)continue;
                parts[i]=Clip(face,axis,cut,true);
                parts.Add(Clip(face,axis,cut,false));
            }
        }

        static List<Vector3> Clip(List<Vector3> face,int axis,float cut,bool less)
        {
            bool Inside(Vector3 p)=>less?p[axis]<=cut:p[axis]>=cut;
            var result=new List<Vector3>(8);
            Vector3 a=face[^1];
            foreach(var b in face)
            {
                bool was=Inside(a),now=Inside(b);
                if(was!=now)
                {
                    var p=Vector3.LerpUnclamped(a,b,(cut-a[axis])/(b[axis]-a[axis]));
                    p[axis]=cut;
                    result.Add(p);
                }
                if(now)result.Add(b);
                a=b;
            }
            return result;
        }

        static (Texture2D, Texture2D, Texture2D) BuildTextures()
        {
            // The maps share the existing 7.2 x 3.2 m UV swatch. One strip is a
            // 20-cm board, staggered across three lengths with asymmetric grain.
            const int w=512,h=512;
            const float dx=7.2f/w,dz=3.2f/h,tau=Mathf.PI*2;
            var albedo=new Color32[w*h];
            var bumps=new Color32[w*h];
            var sheen=new Color32[w*h];
            var surface=new float[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                float u=(x+.5f)/w,v=(y+.5f)/h*16;
                int row=Mathf.FloorToInt(v);
                float t=v-row;
                float place=u*3+Hash(row,2)*.92f;
                int col=Mathf.FloorToInt(place)%3;
                float end=place-Mathf.Floor(place);
                float seed=Hash(row,col+5);
                float warp=.26f*Mathf.Sin(tau*(u+seed))+.13f*Mathf.Sin(tau*(u*2+seed));
                float early=Mathf.Sin(tau*(t*2.7f+seed+warp));
                float late=Mathf.Sin(tau*(t*7.6f+seed+warp*.9f));
                float fine=Mathf.Cos(tau*(t*13.9f+warp+seed));
                float grain=.041f*early+.016f*late+.009f*fine;
                float wear=.025f*Mathf.Sin(tau*(u*2+t*.7f+seed));
                float edge=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(
                    Mathf.Min(Mathf.Min(t,1-t)*24f,Mathf.Min(end,1-end)*80f)));
                float value=(.89f+seed*.24f+grain+wear)*Mathf.Lerp(.70f,1f,edge);
                int i=y*w+x;
                albedo[i]=new Color(value*.49f,value*.327f,value*.211f,1f);
                surface[i]=.0011f*edge + (.00018f*early+.00008f*late+.00005f*fine)*edge;
                // Worn peaks are slightly smoother; recessed seams never shine.
                sheen[i]=new Color(0f,0f,0f,Mathf.Lerp(.13f,.29f+.032f*early+.035f*wear/.025f,edge));
            }
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                float du=(surface[y*w+(x+1)%w]-surface[y*w+(x+w-1)%w])/(2*dx);
                float dv=(surface[((y+1)%h)*w+x]-surface[((y+h-1)%h)*w+x])/(2*dz);
                var n=new Vector3(-du,-dv,1f).normalized;
                bumps[y*w+x]=new Color(.5f+.5f*n.x,.5f+.5f*n.y,.5f+.5f*n.z,1f);
            }
            Texture2D Make(Color32[] pixels,string name,TextureFormat format,bool linear)
            {
                var tex=new Texture2D(w,h,format,true,linear){name=name,
                    wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
                tex.SetPixels32(pixels);tex.Apply(true,false);return tex;
            }
            return(Make(albedo,"Warm grain · aged floor / albedo",TextureFormat.RGB24,false),
                Make(bumps,"Warm grain · aged floor / tangent normal",TextureFormat.RGB24,true),
                Make(sheen,"Warm grain · aged floor / no metal, varied sheen",TextureFormat.RGBA32,true));
        }

        static float Hash(int a,int b)
        {
            unchecked
            {
                uint x=(uint)(a*374761393+b*668265263);
                x=(x^(x>>13))*1274126177u;
                return (x^(x>>16))/(float)uint.MaxValue;
            }
        }
    }
}
