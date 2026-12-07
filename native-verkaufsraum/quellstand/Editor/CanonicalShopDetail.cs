using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Federfuchs.Native.Editor
{
    // Visual-only joinery. The checkout top and Lio's clearance stay unchanged.
    internal static class CanonicalShopDetail
    {
        internal const string AnchorId = "eg-checkout";

        internal static void Build(Transform anchor,string folder,CanonicalContentPass.Materials m,float w,float h,float d)
        {
            if(!anchor||anchor.name!=AnchorId||!m.unitCube||
               Mathf.Abs(w-1.83f)>.001f||Mathf.Abs(h-1.17f)>.001f||Mathf.Abs(d-.91f)>.001f)
                throw new InvalidOperationException("Checkout detail requires the canonical measurements.");
            var batches=new Dictionary<Material,List<CombineInstance>>();
            // Normalized local coordinates, kept entirely inside the original visual envelope.
            void Part(Material material,float x,float y,float z,float sx,float sy,float sz)
            {
                const float epsilon=.00001f;
                if(Mathf.Abs(x)+sx*.5f>.5f+epsilon||y-sy*.5f < -epsilon||
                   y+sy*.5f>1f+epsilon||Mathf.Abs(z)+sz*.5f>.5f+epsilon)
                    throw new InvalidOperationException("Checkout part outside approved envelope.");
                var center=new Vector3(x*w,y*h,z*d);
                var size=new Vector3(sx*w,sy*h,sz*d);
                if(!batches.TryGetValue(material,out var batch)){batch=new List<CombineInstance>();batches.Add(material,batch);}
                batch.Add(new CombineInstance{mesh=m.unitCube,transform=Matrix4x4.TRS(center,Quaternion.identity,size)});
            }

            Part(m.trim,0,.043f,0,.966f,.086f,.946f);  // Plinth
            Part(m.wood,0,.482f,0,.932f,.80f,.866f);   // Cabinet and solid back
            Part(m.trim,0,.914f,0,.975f,.065f,.938f);  // Apron
            Part(m.wood,0,.973f,0,1,.054f,1);         // Full continuous top
            Part(m.trim,0,.482f,.442f,.916f,.760f,.034f);  // Front field shadow
            for(int i=-1;i<=1;i++)
            {
                float x=i*.292f;
                Part(m.wood,x,.475f,.461f,.267f,.708f,.027f);
                Part(m.ochre,x,.476f,.479f,.209f,.552f,.019f);
                Part(m.trim,x,.476f,.488f,.183f,.490f,.013f);
            }
            Part(m.wood,0,.823f,.477f,.933f,.058f,.037f);
            Part(m.wood,0,.133f,.477f,.933f,.058f,.037f);
            for(int i=-1;i<=1;i+=2)
                Part(m.wood,i*.451f,.478f,.471f,.055f,.731f,.052f);

            int n=0;
            foreach(var pair in batches)
            {
                var mesh=new Mesh{name="Checkout joinery "+n};
                mesh.CombineMeshes(pair.Value.ToArray(),true,true);
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh,folder+"/Furnishing-"+AnchorId+"-detail-"+n++ +".asset");
                var visual=new GameObject(mesh.name);
                visual.transform.SetParent(anchor,false);
                visual.AddComponent<MeshFilter>().sharedMesh=mesh;
                visual.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
        }
    }
}
