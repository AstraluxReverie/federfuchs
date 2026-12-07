using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Private opaque upper-book relief. Not a mezzanine, an opening, or accessible furniture.
    internal static class CanonicalShopPierRecovery
    {
        internal const string Name="Verkaufsraum · opakes Buchrelief auf Fassadenpfeiler";
        const string Pier="facade/1/front/3";
        const float Center=-7.90f, Width=1.55f, Low=2.08f, High=3.58f, Depth=.035f;
        static readonly Vector3 KnownCenter=new(-7.756961f,2.25f,7.424621f);
        static readonly Vector3 KnownSize=new(3.364478f,4.5f,.35f);
        const float NearWalkBoundary=7.177134f;

        internal static bool TryMount(Transform world,Material palette)
        {
            if(!world||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
               EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(world.gameObject.scene))
                return false;
            var ground=world.Find("Erdgeschoss");
            if(!ground||ground.Find(Name))return false;
            var piers=ground.GetComponentsInChildren<BoxCollider>(true).Where(c=>c.name==Pier).ToArray();
            if(piers.Length!=1)return false;
            var pier=piers[0];
            if(!pier.enabled||pier.isTrigger||Vector3.Distance(pier.bounds.center,KnownCenter)>.003f||
               Vector3.Distance(pier.bounds.size,KnownSize)>.003f||
               !pier.TryGetComponent<MeshRenderer>(out var surface)||!surface.enabled)return false;
            var support=pier.bounds;
            float face=support.min.z;
            if(Center-Width*.5f<=support.min.x+.02f||Center+Width*.5f>=support.max.x-.02f||
               Low<=support.min.y+.02f||High>=support.max.y-.02f||face-Depth<=NearWalkBoundary)
                return false;
            var folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;

            var owned=new List<string>();
            var materials=new List<Material>();
            var meshes=new List<Mesh>();
            GameObject holder=null;
            GameObject source=null;
            try
            {
                source=GameObject.CreatePrimitive(PrimitiveType.Cube);
                var cube=source.GetComponent<MeshFilter>().sharedMesh;
                UnityEngine.Object.DestroyImmediate(source);source=null;
                if(!cube)return false;
                // Shared, deliberately subdued wood/paint and old paper palette, not metallic glitter.
                var navy=NewMaterial("Nachtblau",new Color(.066f,.100f,.138f),.21f);
                var walnut=NewMaterial("Walnuss",new Color(.236f,.139f,.083f),.25f);
                var page=NewMaterial("Papier",new Color(.46f,.367f,.251f),.20f);
                var burgundy=NewMaterial("Bordeaux",new Color(.248f,.088f,.101f),.18f);
                var moss=NewMaterial("Moosgrün",new Color(.223f,.246f,.136f),.17f);
                var kit=new Dictionary<Material,List<CombineInstance>>();
                void Part(Material m,float x,float y,float layer,float w,float h,float d)
                {
                    if(Mathf.Abs(x)+w*.5f>Width*.5f+.0001f||y-h*.5f<Low-.0001f||y+h*.5f>High+.0001f||
                       layer-d*.5f<.0005f||layer+d*.5f>Depth+.0001f)
                        throw new InvalidOperationException("Book relief cannot project beyond the measured opaque pier.");
                    if(!kit.TryGetValue(m,out var list)){list=new();kit.Add(m,list);}
                    var p=new Vector3(Center+x,y,face-layer);
                    list.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(p,Quaternion.identity,new Vector3(w,h,d))});
                }

                Part(navy,0,2.83f,.006f,1.55f,1.50f,.010f);
                Part(walnut,0,3.535f,.019f,1.54f,.090f,.030f);
                Part(walnut,0,2.145f,.018f,1.54f,.094f,.028f);
                foreach(float x in new[]{-.733f,0f,.733f})Part(walnut,x,2.841f,.019f,.044f,1.308f,.027f);
                foreach(float y in new[]{2.546f,2.991f})Part(walnut,0,y,.019f,1.44f,.039f,.028f);
                var covers=new[]{navy,walnut,burgundy,moss};
                for(int row=0;row<3;row++)
                {
                    float baseY=row==0?2.206f:row==1?2.574f:3.021f;
                    for(int side=0;side<2;side++)for(int book=0;book<8;book++)
                    {
                        if((book+row*2+side)%7==4)continue; // Some bare shelf space.
                        float x=(side==0?-.663f:.065f)+book*.083f;
                        float h=.116f+.021f*((book*3+row*2+side)%6);
                        float w=.044f+.006f*((book+row)%4);
                        Part(covers[(row+book+side*2)%covers.Length],x,baseY+h*.5f,.020f,w,h,.018f);
                        if((book+row)%3==0)
                            Part(page,x,baseY+h*.80f,.030f,w*.69f,.011f,.006f);
                    }
                }
                holder=new GameObject(Name);
                holder.transform.SetParent(ground,false);
                holder.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                for(int i=0;i<materials.Count;i++)
                {
                    if(!kit.TryGetValue(materials[i],out var list))continue;
                    var mesh=new Mesh{name="Volumenarmes Buchrelief "+i};
                    meshes.Add(mesh);mesh.CombineMeshes(list.ToArray(),true,true);
                    mesh.RecalculateBounds();
                    Save(mesh,folder+"/Shop pier relief "+i+".asset");
                    var badge=new GameObject("Darstellung · "+i);
                    badge.transform.SetParent(holder.transform,false);
                    badge.AddComponent<MeshFilter>().sharedMesh=mesh;
                    badge.AddComponent<MeshRenderer>().sharedMaterial=materials[i];
                }
                return true;
            }
            catch(Exception e)
            {
                if(source)UnityEngine.Object.DestroyImmediate(source);
                if(holder)UnityEngine.Object.DestroyImmediate(holder);
                foreach(string p in owned)AssetDatabase.DeleteAsset(p);
                foreach(var m in materials)if(m&&!AssetDatabase.Contains(m))UnityEngine.Object.DestroyImmediate(m);
                foreach(var m in meshes)if(m&&!AssetDatabase.Contains(m))UnityEngine.Object.DestroyImmediate(m);
                Debug.LogWarning("Verkaufsraum-Relief nicht montiert: "+e.Message);
                return false;
            }

            Material NewMaterial(string label,Color shade,float smoothness)
            {
                var m=new Material(palette.shader){name="Verkaufsraum-Relief · "+label,color=shade};
                materials.Add(m);m.SetFloat("_Smoothness",smoothness);
                Save(m,folder+"/Shop pier relief "+materials.Count+".mat");
                return m;
            }
            void Save(UnityEngine.Object asset,string path)
            {
                if(AssetDatabase.LoadMainAssetAtPath(path))throw new InvalidOperationException("Isolated relief asset path already exists.");
                AssetDatabase.CreateAsset(asset,path);
                if(!AssetDatabase.Contains(asset))throw new InvalidOperationException("Relief artifact did not save.");
                owned.Add(path);
            }
        }
    }
}
