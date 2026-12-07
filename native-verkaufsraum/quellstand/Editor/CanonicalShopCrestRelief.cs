using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Hand-traced from the reference, not a separately supplied approved asset.
    internal static class CanonicalShopCrestRelief
    {
        internal const string Name="Federfuchs · mattgoldene Referenzlinie";
        const string Data="Assets/Federfuchs/Art/PrivateCanonical/CanonicalShopCrestRibbons.txt";
        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))
                return false;
            var checkout=furnishings.Find("eg-checkout");
            if(!checkout||!checkout.TryGetComponent<BoxCollider>(out var hull)||!hull.enabled||hull.isTrigger)return false;
            var socket=checkout.Find(CanonicalShopCrestMount.SocketName);
            var front=checkout.Find("Verkaufsraum · geschwungener Tresen");
            var paths=AssetDatabase.LoadAssetAtPath<TextAsset>(Data);
            if(!socket||socket.childCount!=15||socket.Find(Name)||!front||!paths)return false;
            var rows=paths.text.Trim().Split('\n');if(rows.Length!=17)return false;
            var v=new List<Vector3>(1104);var tris=new List<int>();
            foreach(var row in rows)
            {
                var nums=row.Trim().Split(' ');if(nums.Length<8||nums.Length%4!=0)return false;
                int origin=v.Count;
                for(int j=0;j<nums.Length;j+=2)
                {
                    if(!float.TryParse(nums[j],NumberStyles.Float,CultureInfo.InvariantCulture,out float x)||
                       !float.TryParse(nums[j+1],NumberStyles.Float,CultureInfo.InvariantCulture,out float y)||
                       !Project(x,y,out var z))return false;
                    v.Add(new Vector3(x,y,z));
                }
                for(int i=origin;i<v.Count-2;i+=2)
                {
                    var mean=(v[i]+v[i+1]+v[i+2]+v[i+3])*.25f;
                    if(!Project(mean.x,mean.y,out float z)||Mathf.Abs(z-mean.z)>.0005f||
                       (v[i]-v[i+2]).sqrMagnitude>.000064f||(v[i+1]-v[i+3]).sqrMagnitude>.000064f)return false;
                    Triangle(i,i+1,i+2);Triangle(i+1,i+3,i+2);
                }
            }
            if(v.Count!=1104||tris.Count==0)return false;
            var folder=Path.GetDirectoryName(furnishings.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            string meshPath=folder+"/Crest conforming reference relief.asset",matPath=folder+"/Crest muted gold.mat";
            if(AssetDatabase.LoadMainAssetAtPath(meshPath)||AssetDatabase.LoadMainAssetAtPath(matPath))return false;
            var mesh=new Mesh{name=Name};
            var mat=new Material(palette.shader){name="Crest muted gold",color=new Color(.58f,.39f,.17f)};
            mat.SetFloat("_Metallic",.65f);mat.SetFloat("_Smoothness",.37f);
            GameObject root=null;
            try
            {
                mesh.SetVertices(v);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,meshPath);AssetDatabase.CreateAsset(mat,matPath);
                if(!AssetDatabase.Contains(mesh)||!AssetDatabase.Contains(mat))
                    throw new System.InvalidOperationException("The private crest assets were not persisted.");
                root=new GameObject(Name);root.transform.SetParent(socket,false);root.transform.localPosition=-socket.localPosition;
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=root.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                return true;
            }
            catch(System.Exception)
            {
                if(root)Object.DestroyImmediate(root);
                if(AssetDatabase.Contains(mesh))AssetDatabase.DeleteAsset(meshPath);else Object.DestroyImmediate(mesh);
                if(AssetDatabase.Contains(mat))AssetDatabase.DeleteAsset(matPath);else Object.DestroyImmediate(mat);
                return false;
            }

            bool Project(float x,float y,out float z)
            {
                z=0f;
                if(!float.IsFinite(x)||!float.IsFinite(y)||Mathf.Abs(x)>CanonicalShopCrestMount.HalfWidth||
                    Mathf.Abs(y-CanonicalShopCrestMount.CenterY)>CanonicalShopCrestMount.HalfHeight||
                    !CanonicalShopCrestMount.TryFrontDepth(front,checkout,x,y,out float depth)||depth<.399f||depth>.432f)
                    return false;
                z=depth+.0015f;
                return z<hull.center.z+hull.size.z*.5f&&hull.bounds.Contains(checkout.TransformPoint(new Vector3(x,y,z)));
            }

            void Triangle(int a,int b,int c)
            {
                float nz=Vector3.Cross(v[b]-v[a],v[c]-v[a]).z;
                if(Mathf.Abs(nz)<1e-10f)return;
                tris.Add(a);tris.Add(nz>0?b:c);tris.Add(nz>0?c:b);
            }
        }
    }
}
