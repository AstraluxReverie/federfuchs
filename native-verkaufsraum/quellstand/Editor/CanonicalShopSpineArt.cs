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
    internal static class CanonicalShopSpineArt
    {
        internal const string Name="Westregal · 36 gealterte Rücken";
        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))
                return false;
            var shelf=furnishings.Find("eg-shop-west-bookshelf");
            if(!shelf||Quaternion.Angle(shelf.rotation,Quaternion.identity)>.01f||
                Vector3.Distance(shelf.lossyScale,Vector3.one)>.001f||shelf.Find(Name))return false;
            var spine=shelf.GetComponentsInChildren<MeshRenderer>(false).Where(r=>r.name=="Buchrücken")
                .OrderBy(r=>r.transform.localPosition.y).ThenBy(r=>r.transform.localPosition.z).ToArray();
            var solids=shelf.GetComponentsInChildren<BoxCollider>(false).Where(c=>c.enabled&&!c.isTrigger).ToArray();
            if(spine.Length!=36||solids.Length!=1)return false;
            var dir=Path.GetDirectoryName(furnishings.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(dir))return false;
            var ap=dir+"/Westregal aged spine atlas.asset";
            var mp=dir+"/Westregal aged spine surface.mat";
            var gp=dir+"/Westregal aged spine batch.asset";
            if(AssetDatabase.LoadMainAssetAtPath(ap)||AssetDatabase.LoadMainAssetAtPath(mp)||AssetDatabase.LoadMainAssetAtPath(gp))return false;
            const int W=256,H=512,TW=32,TH=64;
            var pixels=new Color32[W*H];var v=new List<Vector3>(144);var uv=new List<Vector2>(144);var idx=new List<int>(216);
            Color[] leather={new(.225f,.116f,.074f),new(.245f,.097f,.101f),new(.084f,.126f,.173f),
                new(.124f,.152f,.095f),new(.259f,.187f,.104f),new(.158f,.100f,.125f)};
            for(int i=0;i<spine.Length;i++)
            {
                var part=spine[i].transform;
                if(!spine[i].enabled||part.GetComponent<Collider>()||Quaternion.Angle(part.rotation,Quaternion.identity)>.01f||
                    !part.TryGetComponent<MeshFilter>(out var filter)||!filter.sharedMesh||
                    Vector3.Distance(filter.sharedMesh.bounds.size,Vector3.one)>.001f||
                    filter.sharedMesh.bounds.center.sqrMagnitude>.000001f)return false;
                var lo=shelf.InverseTransformPoint(part.TransformPoint(-Vector3.one*.5f));
                var hi=shelf.InverseTransformPoint(part.TransformPoint(Vector3.one*.5f));
                if(lo.x>=hi.x||lo.y>=hi.y||lo.z>=hi.z||hi.x>.188f||Mathf.Max(-lo.z,hi.z)>1.020f)return false;
                float x=hi.x+.0008f, y0=lo.y+.001f,y1=hi.y-.001f,z0=lo.z+.001f,z1=hi.z-.001f;
                int t=v.Count;
                var corners=new[]{new Vector3(x,y0,z0),new Vector3(x,y0,z1),new Vector3(x,y1,z1),new Vector3(x,y1,z0)};
                foreach(var c in corners)if(!solids[0].bounds.Contains(shelf.TransformPoint(c)))return false;
                v.AddRange(corners);idx.AddRange(new[]{t,t+2,t+1,t,t+3,t+2});
                int bx=i%8*TW,by=i/8*TH;
                float a=(bx+3f)/W,b=(bx+TW-3f)/W,c0=(by+3f)/H,d=(by+TH-3f)/H;
                uv.AddRange(new[]{new Vector2(a,c0),new Vector2(b,c0),new Vector2(b,d),new Vector2(a,d)});
                var random=new System.Random(2141+7919*i);var cover=leather[(i*5+i/4)%leather.Length];
                var gold=new Color(.53f,.36f,.15f);float grain=i%5==1?.065f:.031f;
                int first=8+i%6,last=49-i%5,labelY=29+i%7;
                for(int j=0;j<TH;j++)for(int k=0;k<TW;k++)
                {
                    int u=Mathf.Clamp(k,3,TW-4),s=Mathf.Clamp(j,3,TH-4),edge=Mathf.Min(u-3,TW-4-u);
                    float wear=(float)random.NextDouble();
                    float strands=i%5==1?(u%2==0?.017f:-.012f)+(s%3==0?.009f:0):0;
                    var ink=Color.Lerp(cover,new Color(.41f,.252f,.17f),Mathf.Clamp01((4-edge)*.073f+wear*.068f));
                    ink*=1+(wear-.5f)*grain+strands;
                    bool rib=(Mathf.Abs(s-first)<=1||Mathf.Abs(s-last)<=1)&&(i%6!=3);
                    bool label=u>=8&&u<=23&&s>=labelY-4&&s<=labelY+4&&(i%5!=4);
                    if(label)ink=Color.Lerp(ink,new Color(.084f,.062f,.044f),.57f);
                    bool rule=(rib&&u>5&&u<26)||(label&&((s==labelY-4||s==labelY+4)&&i%3!=0||s==labelY&&Mathf.Abs(u-15)<=2));
                    if(rule&&wear>.15f)ink=Color.Lerp(ink,gold,rib?.53f:.37f);
                    ink.a=1;pixels[(by+j)*W+bx+k]=ink;
                }
            }
            var texture=new Texture2D(W,H,TextureFormat.RGBA32,true,false){name=Name,wrapMode=TextureWrapMode.Clamp,anisoLevel=2};
            var mesh=new Mesh{name=Name};var mat=new Material(palette.shader){name=Name,color=Color.white};
            GameObject mounted=null;
            try
            {
                texture.SetPixels32(pixels);texture.Apply(true,false);AssetDatabase.CreateAsset(texture,ap);
                mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(idx,0);mesh.RecalculateNormals();
                mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,gp);
                mat.SetTexture("_BaseMap",texture);mat.SetFloat("_Smoothness",.25f);mat.SetFloat("_Metallic",0f);
                AssetDatabase.CreateAsset(mat,mp);
                if(!AssetDatabase.Contains(texture)||!AssetDatabase.Contains(mesh)||!AssetDatabase.Contains(mat))
                    throw new InvalidOperationException("Book-spine variants were not saved.");
                mounted=new GameObject(Name);mounted.transform.SetParent(shelf,false);
                mounted.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=mounted.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                return true;
            }
            catch(Exception)
            {
                if(mounted)Object.DestroyImmediate(mounted);
                Drop(texture,ap);Drop(mesh,gp);Drop(mat,mp);
                return false;
            }
            void Drop(Object o,string p){if(AssetDatabase.Contains(o))AssetDatabase.DeleteAsset(p);else Object.DestroyImmediate(o);}
        }
    }
}
