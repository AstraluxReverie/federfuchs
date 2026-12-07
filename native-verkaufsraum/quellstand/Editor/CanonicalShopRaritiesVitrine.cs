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
    // One small glazed display, nested over the exact existing entrance table.
    // No additional floor footprint, light, persistence or protected data.
    internal static class CanonicalShopRaritiesVitrine
    {
        internal const string Name="Eingangstisch · Glasvitrine für Raritäten";
        static readonly Vector3 TableWorld=new(-1.55f,.175f,4.75f);
        static readonly Vector3 Station=new(.160f,.780f,.130f);
        const float HalfX=.085f,HalfZ=.060f,Top=.149f,SupportedRadius=.329f;
        static readonly Vector3 Hinge=new(0f,.146f,-.056f);

        internal static bool TryMount(Transform furnishings,Material palette)
        {
            if(!furnishings||!palette||!palette.shader||palette.shader.name!="Universal Render Pipeline/Lit"||
                EditorApplication.isPlayingOrWillChangePlaymode||!PrivateVeroQualia.SceneEligible(furnishings.gameObject.scene))
                return false;
            var table=furnishings.Find(CanonicalShopFrontRoundTable.Name);
            if(!table||table.Find(Name)||Vector3.Distance(table.position,TableWorld)>.003f||
                Quaternion.Angle(table.rotation,Quaternion.identity)>.01f||Vector3.Distance(table.lossyScale,Vector3.one)>.002f||
                !table.TryGetComponent<BoxCollider>(out var slab)||!slab.enabled||slab.isTrigger||
                !table.TryGetComponent<MeshRenderer>(out var top)||!top.enabled||top.forceRenderingOff||
                !top.sharedMaterial||Mathf.Abs(slab.bounds.max.y-(table.position.y+Station.y))>.001f)
                return false;
            Physics.SyncTransforms();
            var centre=table.TransformPoint(Station);
            const float reserve=.008f;
            var occupied=new Bounds(centre+Vector3.up*(Top*.5f+.002f),new Vector3(
                2f*(HalfX+reserve),Top-.002f,2f*(HalfZ+reserve)));
            if(table.GetComponentsInChildren<MeshRenderer>(false).Any(r=>r!=top&&r.enabled&&
                !r.forceRenderingOff&&r.bounds.Intersects(occupied)))return false;
            foreach(float x in new[]{-HalfX,0f,HalfX})
            foreach(float z in new[]{-HalfZ,0f,HalfZ})
            {
                var radius=new Vector2(Station.x+x,Station.z+z);
                if(radius.magnitude+reserve>SupportedRadius)return false;
                var point=centre+new Vector3(x,.022f,z);
                if(!slab.Raycast(new Ray(point,Vector3.down),out var hit,.031f)||
                    Mathf.Abs(hit.point.y-centre.y)>.001f||Vector3.Dot(hit.normal,Vector3.up)<.99f)return false;
            }
            var scene=furnishings.gameObject.scene.GetPhysicsScene();
            var overlaps=new Collider[12];
            if(!scene.IsValid())return false;
            int count=scene.OverlapBox(occupied.center,occupied.extents,overlaps,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
            if(count>=overlaps.Length||overlaps.Take(count).Any(c=>c&&c!=slab))return false;
            string folder=Path.GetDirectoryName(furnishings.gameObject.scene.path)?.Replace('\\','/');
            if(string.IsNullOrEmpty(folder))return false;
            var saved=new List<string>();GameObject root=null;
            try
            {
                var mesh=Build(false);Save(mesh,"Shop rare book vitrine geometry.asset");
                var lidMesh=Build(true);Save(lidMesh,"Shop rare book vitrine hinged lid.asset");
                var wood=top.sharedMaterial;
                var brass=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Shop profile matt-brass.mat");
                if(!brass)brass=Mat("Patinated brass",new Color(.44f,.24f,.078f),.61f,.30f);
                var binding=Mat("Burgundy calfskin",new Color(.21f,.057f,.045f),0f,.26f);
                var parchment=Mat("Aged vellum",new Color(.65f,.50f,.29f),0f,.22f);
                var panes=new Material(palette.shader){name="Old glass vitrine",color=new Color(.69f,.83f,.78f,.13f)};
                panes.SetOverrideTag("RenderType","Transparent");
                panes.SetFloat("_Surface",1f);panes.SetFloat("_Blend",0f);panes.SetFloat("_ZWrite",0f);
                panes.SetFloat("_Cull",0f);panes.SetFloat("_Smoothness",.72f);
                panes.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                panes.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                panes.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);
                panes.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
                panes.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");panes.renderQueue=(int)RenderQueue.Transparent;
                panes.SetShaderPassEnabled("ShadowCaster",false);Save(panes,"Shop rare book vitrine glass.mat");
                root=new GameObject(Name);root.transform.SetParent(table,false);root.transform.localPosition=Station;
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                var materials=new[]{wood,brass,binding,parchment,panes};
                root.AddComponent<MeshRenderer>().sharedMaterials=materials;
                var lid=new GameObject("Vitrinenhaube · Scharnier");
                lid.transform.SetParent(root.transform,false);lid.transform.localPosition=Hinge;
                lid.AddComponent<MeshFilter>().sharedMesh=lidMesh;
                lid.AddComponent<MeshRenderer>().sharedMaterials=materials;
                var tap=new GameObject("Vitrinenriegel · Berührung");
                tap.transform.SetParent(root.transform,false);
                var target=tap.AddComponent<BoxCollider>();target.isTrigger=true;
                target.center=new Vector3(0f,.115f,.060f);target.size=new Vector3(.144f,.112f,.020f);
                var use=root.AddComponent<CanonicalShopVitrineUse>();use.Lid=lid.transform;use.TapTarget=target;
                // Refuse to mount into a solid or another authored display object's envelope.
                var sweep=CanonicalShopVitrineUse.SweepBounds;
                var worldSweep=new Bounds(root.transform.TransformPoint(sweep.center),sweep.size);
                count=scene.OverlapBox(worldSweep.center,worldSweep.extents,overlaps,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
                if(count>=overlaps.Length||overlaps.Take(count).Any(c=>c))
                    throw new InvalidOperationException("Vitrinenhaube: Schwenkraum belegt.");
                if(table.GetComponentsInChildren<MeshRenderer>(false).Any(r=>r!=top&&r.transform!=root.transform&&!r.transform.IsChildOf(root.transform)&&
                    r.enabled&&!r.forceRenderingOff&&r.bounds.Intersects(worldSweep)))
                    throw new InvalidOperationException("Vitrinenhaube: Exponat im Schwenkraum.");
                return true;

                Material Mat(string label,Color c,float metal,float smooth)
                {
                    var m=new Material(palette.shader){name=label,color=c};
                    m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
                    Save(m,"Shop rare book vitrine "+label+".mat");return m;
                }
                void Save(Object item,string label)
                {
                    var path=folder+"/"+label;
                    if(AssetDatabase.LoadMainAssetAtPath(path)){Object.DestroyImmediate(item);throw new InvalidOperationException(label);}
                    AssetDatabase.CreateAsset(item,path);
                    if(!AssetDatabase.Contains(item)){Object.DestroyImmediate(item);throw new InvalidOperationException(label);}
                    saved.Add(path);
                }
            }
            catch(Exception e)
            {
                if(root)Object.DestroyImmediate(root);
                foreach(var path in saved)AssetDatabase.DeleteAsset(path);
                Debug.LogWarning("Raritätenvitrine blieb unmontiert: "+e.Message);
                return false;
            }
        }

        static Mesh Build(bool lid)
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>[5];
            for(int i=0;i<ix.Length;i++)ix[i]=new List<int>();
            if(!lid)
            {
                Box(0,.006f,0,.170f,.012f,.120f,0);
                Box(0,.017f,0,.166f,.010f,.116f,1);
                // Bound manuscript on its angled cradle; the pale edge is its page block.
                Box(0,.026f,0,.123f,.008f,.080f,2,7f);
                Box(0,.034f,0,.115f,.008f,.072f,3,7f);
                Box(0,.042f,0,.123f,.008f,.080f,2,7f);
                Box(0,.047f,0,.067f,.002f,.041f,1,7f);
                Box(.037f,.047f,.025f,.012f,.002f,.012f,1,7f);
                foreach(float x in new[]{-.081f,.081f})
                foreach(float z in new[]{-.056f,.056f})
                    Box(x,.082f,z,.006f,.128f,.006f,1);
                Quad(new(-.081f,.022f,-.056f),new(.081f,.022f,-.056f),new(.081f,.143f,-.056f),new(-.081f,.143f,-.056f),4);
                Quad(new(-.081f,.022f,.056f),new(.081f,.022f,.056f),new(.081f,.143f,.056f),new(-.081f,.143f,.056f),4);
                Quad(new(-.081f,.022f,-.056f),new(-.081f,.022f,.056f),new(-.081f,.143f,.056f),new(-.081f,.143f,-.056f),4);
                Quad(new(.081f,.022f,-.056f),new(.081f,.022f,.056f),new(.081f,.143f,.056f),new(.081f,.143f,-.056f),4);
                Box(0,.117f,.057f,.024f,.013f,.005f,1);
            }
            else
            {
                foreach(float z in new[]{-.056f,.056f})Box(0,.146f,z,.170f,.006f,.006f,1);
                foreach(float x in new[]{-.081f,.081f})Box(x,.146f,0,.006f,.006f,.112f,1);

                Quad(new(-.081f,.143f,-.056f),new(-.081f,.143f,.056f),new(.081f,.143f,.056f),new(.081f,.143f,-.056f),4);
                Box(0,.144f,.056f,.023f,.004f,.007f,1);
                for(int i=0;i<v.Count;i++)v[i]-=Hinge;
            }

            var m=new Mesh{name=lid?"Verglaste Scharnierhaube":"Glas, Nussbaum, Messing und Vellum"};
            m.SetVertices(v);m.SetUVs(0,uv);m.subMeshCount=ix.Length;
            for(int i=0;i<ix.Length;i++)m.SetTriangles(ix[i],i);
            m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat)
            {
                int i=v.Count;v.AddRange(new[]{a,b,c,d});uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
                ix[mat].AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            void Box(float x,float y,float z,float w,float h,float depth,int mat,float yaw=0)
            {
                var t=new Vector3(x,y,z);var q=Quaternion.Euler(0,yaw,0);
                Vector3 P(int a,int b,int c)=>t+q*new Vector3(a*w*.5f,b*h*.5f,c*depth*.5f);
                Quad(P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1),mat);
                Quad(P(1,-1,-1),P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),mat);
                Quad(P(1,-1,1),P(1,-1,-1),P(1,1,-1),P(1,1,1),mat);
                Quad(P(-1,-1,-1),P(-1,-1,1),P(-1,1,1),P(-1,1,-1),mat);
                Quad(P(-1,1,1),P(1,1,1),P(1,1,-1),P(-1,1,-1),mat);
                Quad(P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),P(-1,-1,1),mat);
            }
        }
    }
}
