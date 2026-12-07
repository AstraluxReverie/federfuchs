using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Private low woven rug beneath the original entrance-side display. Its visible
    // top is raised by 4 mm physically; it is not a second floor or collider.
    internal static class CanonicalShopDyeWovenRug
    {
        internal const string MountName="Verkaufsraum · Bordeaux-Teppich am Büchertisch";
        static readonly Vector3 Centre=new(-7.50f,.179f,4.52f);
        const float HalfWidth=1.20f,HalfDepth=.946f,Fringe=.032f;
        const int W=512,H=416;

        internal static bool TryMount(Transform world,Transform furnishings,Material palette)
        {
            if(!world||!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||
                !PrivateVeroQualia.SceneEligible(world.gameObject.scene)||world.Find(MountName))return false;
            var ground=world.Find("Erdgeschoss");
            var slab=ground?ground.Find("EG · Bodenplatte"):null;
            var table=furnishings.Find("rough-shop-display/Provisorisch · Büchertisch");
            var chair=furnishings.Find("eg-shop-left-reading-chair");
            if(!slab||!table||!chair||!table.Find("Tischplatte")||
                !slab.TryGetComponent<MeshCollider>(out var solid)||!solid.enabled||solid.isTrigger||
                !table.TryGetComponent<BoxCollider>(out var tableBox)||!tableBox.enabled||tableBox.isTrigger||
                Vector3.Distance(table.position,new Vector3(-7.50f,.175f,4.55f))>.008f||
                Vector3.Distance(chair.position,new Vector3(-7.5f,.175f,2.95f))>.008f)return false;
            for(int i=0;i<5;i++)for(int j=0;j<5;j++)
            {
                var point=Centre+new Vector3(Mathf.Lerp(-HalfWidth,HalfWidth,i/4f),.014f,
                    Mathf.Lerp(-HalfDepth-Fringe,HalfDepth+Fringe,j/4f));
                if(!solid.Raycast(new Ray(point,Vector3.down),out var hit,.031f)||Mathf.Abs(hit.point.y-.175f)>.001f||
                    Vector3.Dot(hit.normal,Vector3.up)<.99f)return false;
                const float navClearance=.085f;
                if(point.z<chair.position.z+.39f+navClearance)return false;
            }
            var folder=Path.GetDirectoryName(world.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var saved=new List<string>();
            GameObject holder=null;
            try
            {
                var texture=Dye();Save(texture,"Shop woven burgundy dye.asset");
                var mat=new Material(palette.shader){name="Bordeaux · gewebte Wolle",color=Color.white};
                mat.SetTexture("_BaseMap",texture);mat.SetFloat("_Smoothness",.19f);mat.SetFloat("_Metallic",0f);
                Save(mat,"Shop woven burgundy.mat");
                var mesh=Build();Save(mesh,"Shop woven burgundy geometry.asset");
                holder=new GameObject(MountName);
                holder.transform.SetParent(world,false);holder.transform.SetPositionAndRotation(Centre,Quaternion.identity);
                holder.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=holder.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;
                return true;
            }
            catch(Exception e)
            {
                if(holder)UnityEngine.Object.DestroyImmediate(holder);
                foreach(var path in saved)AssetDatabase.DeleteAsset(path);
                Debug.LogWarning("Federfuchs: Teppich nicht montiert: "+e.Message);return false;
            }
            void Save(UnityEngine.Object asset,string label)
            {
                var path=folder+"/"+label;
                if(AssetDatabase.LoadMainAssetAtPath(path))
                {UnityEngine.Object.DestroyImmediate(asset);throw new InvalidOperationException("Woven rug asset already exists.");}
                AssetDatabase.CreateAsset(asset,path);saved.Add(path);
            }
        }

        static Mesh Build()
        {
            var v=new List<Vector3>();var indices=new List<int>();var uv=new List<Vector2>();
            void Quad(float x0,float x1,float za,float zb,float t0,float t1,float y)
            {
                int i=v.Count;
                v.AddRange(new[]{new Vector3(x0,y,za),new Vector3(x0,y,zb),new Vector3(x1,y,zb),new Vector3(x1,y,za)});
                float ux0=Mathf.InverseLerp(-HalfWidth,HalfWidth,x0),ux1=Mathf.InverseLerp(-HalfWidth,HalfWidth,x1);
                uv.AddRange(new[]{new Vector2(ux0,t0),new Vector2(ux0,t1),new Vector2(ux1,t1),new Vector2(ux1,t0)});
                indices.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            Quad(-HalfWidth,HalfWidth,-HalfDepth,HalfDepth,.024f,.976f,0f);
            for(int i=1;i<72;i++)
            {
                float x=-HalfWidth+HalfWidth*2*i/72f;
                float reach=Fringe*(.78f+.044f*((i*19)%6));
                Quad(x-.0062f,x+.0062f,-HalfDepth-reach,-HalfDepth,.005f,.0235f,-.0007f);
                Quad(x-.0062f,x+.0062f,HalfDepth,HalfDepth+reach,.9765f,.995f,-.0007f);
            }
            var m=new Mesh{name="Wollteppich mit zwei gesäumten Fransenreihen"};
            m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }

        static Texture2D Dye()
        {
            var tx=new Texture2D(W,H,TextureFormat.RGBA32,true,false){name="Wollbindung · Bordeaux, Indigo, Ocker",
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            var p=new Color32[W*H];
            var garnet=new Color(.275f,.050f,.058f);var softRed=new Color(.45f,.104f,.090f);
            var navy=new Color(.064f,.072f,.095f);var wheat=new Color(.59f,.406f,.225f);
            var ivory=new Color(.63f,.535f,.361f);var faded=new Color(.271f,.239f,.148f);
            for(int y=0;y<H;y++)for(int x=0;x<W;x++)
            {
                float u=(x+.5f)/W,v=((y+.5f)/H-.024f)/.952f;
                float a=Mathf.Abs(2*u-1),b=Mathf.Abs(2*v-1);
                float edge=Mathf.Max(a,b);
                Color c=garnet;
                if(edge>.997f)c=Color.Lerp(ivory,faded,.23f+((x*13)%17)*.018f);
                else if(edge>.958f)c=wheat;
                else if(edge>.777f)
                {
                    float longt=a>b?v:u, r=edge-.868f;
                    float t=(Mathf.Repeat(longt*16,1)-.5f)*.39f, d=Mathf.Abs(t)+Mathf.Abs(r)*1.02f;
                    c=d<.040f?softRed:d<.063f?wheat:d<.080f?navy:
                        edge>.933f||edge<.803f?ivory:Color.Lerp(navy,softRed,.12f);
                }
                else
                {
                    float sx=(u-.5f)*1.14f,sy=(v-.5f);
                    float t=Mathf.Atan2(sy,sx);
                    float d=Mathf.Sqrt(sx*sx+sy*sy)*(1+.13f*Mathf.Cos(8*t)+.06f*Mathf.Cos(16*t));
                    if(d<.047f)c=ivory;
                    else if(d<.092f)c=navy;
                    else if(d<.108f)c=wheat;
                    else if(d<.167f)c=softRed;
                    else if(d<.179f)c=ivory;
                    else if(d<.197f)c=navy;
                    else
                    {
                        float gx=(Mathf.Repeat(u*15+.5f*(Mathf.Floor(v*14)%2),1)-.5f);
                        float gy=(Mathf.Repeat(v*14,1)-.5f);
                        float flower=Mathf.Abs(gx)+Mathf.Abs(gy);
                        if(flower<.095f)c=ivory;
                        else if(flower<.15f)c=wheat;
                        else if(flower<.22f&&Mathf.Min(Mathf.Abs(gx),Mathf.Abs(gy))<.055f)c=faded;
                        else c=Color.Lerp(garnet,softRed,.30f+.14f*Mathf.Sin(53*u)*Mathf.Cos(47*v));
                    }
                }
                uint hash=unchecked((uint)(x*2246822519u)^(uint)(y*3266489917u));
                hash^=hash>>13;hash*=668265263u;hash^=hash>>16;
                float fiber=.94f+((hash&31)*.0034f)+.031f*((x+y)%2);
                c.r*=fiber;c.g*=fiber;c.b*=fiber;c.a=1;
                p[y*W+x]=c;
            }
            tx.SetPixels32(p);tx.Apply(true,false);return tx;
        }
    }
}
