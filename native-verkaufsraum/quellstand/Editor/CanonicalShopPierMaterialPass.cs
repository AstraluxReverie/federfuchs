using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Private sample: finishes only the confirmed recovered book-relief, not the structural wall.
    internal static class CanonicalShopPierMaterialPass
    {
        const string Pins="Buchrelief · matte Messingstifte";
        const int Resolution=96;
        const float ReliefCX=-7.90f;
        const float ReliefFront=7.249621f;
        const float WalkLimit=7.177134f;
        const float PinZ=ReliefFront-.0348f;
        const float MinRadius=.008f;
        internal static bool TryMount(Transform world,Material palette)
        {
            if(!world||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(world.gameObject.scene))
                return false;
            var ground=world.Find("Erdgeschoss");
            var relief=ground?ground.Find(CanonicalShopPierRecovery.Name):null;
            if(!relief||relief.Find(Pins)||PinZ<=WalkLimit+.036f)return false;
            var surfaces=relief.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r=>r.sharedMaterial&&r.sharedMaterial.name=="Verkaufsraum-Relief · Nachtblau").ToArray();
            if(surfaces.Length!=1||!surfaces[0].enabled||surfaces[0].bounds.min.z<ReliefFront-.035f||
               Mathf.Abs(surfaces[0].bounds.center.x-ReliefCX)>.003f)return false;
            var blue=surfaces[0];
            var prior=blue.sharedMaterial;
            var folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var assets=new List<(string,UnityEngine.Object)>();
            var owned=new List<string>();
            GameObject holder=null;
            try
            {
                var night=CreateFinish("Shop relief private navy",false);
                var brass=CreateFinish("Shop relief private brass",true);
                var pinMesh=new Mesh{name="Vier kleine matte Messingstifte"};
                const int points=14;
                var verts=new List<Vector3>(60);
                var indices=new List<int>(168);
                var uv=new List<Vector2>(60);
                foreach(float off in new[]{-.733f,.733f})foreach(float y in new[]{2.145f,3.535f})
                {
                    int start=verts.Count;
                    verts.Add(new Vector3(ReliefCX+off,y,PinZ-.00012f));uv.Add(Vector2.one*.5f);
                    for(int i=0;i<points;i++)
                    {
                        float a=2*Mathf.PI*i/points;
                        var radial=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                        verts.Add(new Vector3(ReliefCX+off+MinRadius*radial.x,y+MinRadius*radial.y,PinZ));
                        uv.Add(Vector2.one*.5f+radial*.5f);
                        indices.Add(start);indices.Add(start+1+(i+1)%points);indices.Add(start+1+i);
                    }
                }
                pinMesh.SetVertices(verts);pinMesh.SetUVs(0,uv);pinMesh.SetTriangles(indices,0);
                pinMesh.RecalculateNormals();pinMesh.RecalculateBounds();
                Add("Shop relief private pin points.asset",pinMesh);
                if(assets.Any(p=>AssetDatabase.LoadMainAssetAtPath(p.Item1)))throw new InvalidOperationException("Private pier material path already exists.");
                foreach(var (path,asset) in assets)
                {
                    AssetDatabase.CreateAsset(asset,path);
                    if(!AssetDatabase.Contains(asset))throw new InvalidOperationException("Could not save procedural pier material.");
                    owned.Add(path);
                }

                holder=new GameObject(Pins);
                holder.transform.SetParent(relief,false);
                holder.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                holder.AddComponent<MeshFilter>().sharedMesh=pinMesh;
                holder.AddComponent<MeshRenderer>().sharedMaterial=brass;
                blue.sharedMaterial=night;
                return true;
            }
            catch(Exception e)
            {
                blue.sharedMaterial=prior;
                if(holder)UnityEngine.Object.DestroyImmediate(holder);
                foreach(string p in owned)AssetDatabase.DeleteAsset(p);
                foreach(var (_,a) in assets)if(a&&!AssetDatabase.Contains(a))UnityEngine.Object.DestroyImmediate(a);
                Debug.LogWarning("Pier material candidate was not mounted: "+e.Message);
                return false;
            }

            void Add(string name,UnityEngine.Object item)=>assets.Add((folder+"/"+name,item));

            Material CreateFinish(string name,bool metal)
            {
                var albedo=new Texture2D(Resolution,Resolution,TextureFormat.RGB24,true,false)
                    {name=name+" albedo",filterMode=FilterMode.Trilinear};
                var gloss=new Texture2D(Resolution,Resolution,TextureFormat.RGBA32,true,true)
                    {name=name+" metallic smoothness",filterMode=FilterMode.Trilinear};
                var rgb=new Color32[Resolution*Resolution];
                var packed=new Color32[rgb.Length];
                Color baseColor=metal?new Color(.43f,.282f,.123f):new Color(.069f,.107f,.152f);
                for(int y=0;y<Resolution;y++)for(int x=0;x<Resolution;x++)
                {
                    float u=(x+.5f)/Resolution,v=(y+.5f)/Resolution;
                    const float tau=2*Mathf.PI;
                    float haze=.54f*Mathf.Sin(tau*(u*2+v*3))+
                        .29f*Mathf.Sin(tau*(u*3-v*5)+.6f)+.17f*Mathf.Cos(tau*(u*11+v*7));
                    float grain=.65f*haze+.35f*(Noise(x,y,metal?31:73)*2-1);
                    float value=1+grain*(metal?.19f:.11f);
                    float metallic=metal?.68f+grain*.10f:0;
                    float smoothness=(metal?.31f:.20f)+grain*(metal?.079f:.040f);
                    rgb[y*Resolution+x]=new Color(baseColor.r*value,baseColor.g*value,baseColor.b*value,1);
                    packed[y*Resolution+x]=new Color(metallic,0,0,smoothness);
                }
                albedo.SetPixels32(rgb);albedo.Apply(true,false);
                gloss.SetPixels32(packed);gloss.Apply(true,false);
                var m=new Material(palette.shader){name=name,color=Color.white};
                m.SetTexture("_BaseMap",albedo);
                m.SetTexture("_MetallicGlossMap",gloss);
                m.SetFloat("_Smoothness",1f); // Actual bounded roughness lives in packed alpha.
                m.SetFloat("_SmoothnessTextureChannel",0f);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                Add(name+" pigment.asset",albedo);Add(name+" reflectance.asset",gloss);Add(name+".mat",m);
                return m;
            }
        }

        static float Noise(int x,int y,int seed)
        {
            unchecked
            {
                uint h=(uint)(x*1836311903+y*297121507+seed*196613);
                h=(h^(h>>13))*1274126177u;
                return (h^(h>>16))/(float)uint.MaxValue;
            }
        }
    }
}
