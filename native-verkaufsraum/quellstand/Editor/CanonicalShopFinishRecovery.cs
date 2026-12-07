using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Binds original procedural study maps to narrowly named material slots;
    // never modifies shared original scene materials or colors elsewhere.
    internal static class CanonicalShopFinishRecovery
    {
        const string Art="Assets/Federfuchs/Art/ShopFinishRecovery/";
        internal static bool TryBind(Transform world,Transform furnishings,Material palette)
        {
            if(!world||!furnishings||!palette||!palette.shader||
                !PrivateVeroQualia.SceneEligible(world.gameObject.scene))return false;
            var checkout=furnishings.Find("eg-checkout/Verkaufsraum · geschwungener Tresen");
            if(!checkout)return false;
            var dir=Path.GetDirectoryName(world.gameObject.scene.path).Replace('\\','/');
            var walnut=Build("walnut",dir,palette.shader);
            var velvet=Build("olive-velvet",dir,palette.shader);
            var brass=Build("matt-brass",dir,palette.shader);
            if(!walnut||!velvet||!brass)return false;
            var trim=CopyVariant(walnut,"dark walnut trim",dir,new Color(.47058824f,.42857143f,.40909091f,1f),true);
            var plainBody=CopyVariant(walnut,"walnut without tangent normal",dir,null,false);
            var plainTrim=trim?CopyVariant(trim,"dark walnut trim without tangent normal",dir,null,false):null;
            var plainBrass=CopyVariant(brass,"matt brass without tangent normal",dir,null,false);
            if(!trim||!plainBody||!plainTrim||!plainBrass)return false;
            bool matched=false;
            foreach(var r in checkout.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool hasTangents=r.TryGetComponent<MeshFilter>(out var filter)&&filter.sharedMesh&&
                    filter.sharedMesh.HasVertexAttribute(VertexAttribute.Tangent);
                var slots=r.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    if(!slots[i])continue;
                    var n=slots[i].name;
                    if(n.IndexOf("Dunkle Nussbaumleiste",StringComparison.OrdinalIgnoreCase)>=0)
                        slots[i]=hasTangents?trim:plainTrim;
                    else if(n.IndexOf("Nussbaum",StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("Walnut",StringComparison.OrdinalIgnoreCase)>=0)
                    {slots[i]=hasTangents?walnut:plainBody;matched=true;}
                    else if(n.IndexOf("Messing",StringComparison.OrdinalIgnoreCase)>=0)slots[i]=hasTangents?brass:plainBrass;
                }
                r.sharedMaterials=slots;
            }
            var chair=furnishings.Find(CanonicalShopReadingSeatMount.Chair);
            if(chair)
            {
                var upholstery=chair.GetComponentsInChildren<MeshRenderer>(false).Where(r=>
                    r.name=="Abgerundetes Sitzkissen"||r.name=="Abgerundete Rückenpolsterung"||r.name=="Armauflage").ToArray();
                if(upholstery.Length==4)
                {
                    var plainVelvet=CopyVariant(velvet,"olive velvet without tangent normal",dir,null,false);
                    if(plainVelvet)foreach(var r in upholstery)
                    {
                        bool tangent=r.TryGetComponent<MeshFilter>(out var filter)&&filter.sharedMesh&&
                            filter.sharedMesh.HasVertexAttribute(VertexAttribute.Tangent);
                        r.sharedMaterial=tangent?velvet:plainVelvet;
                    }
                }
            }
            return matched;
        }

        static Material CopyVariant(Material source,string name,string dir,Color? tint,bool normal)
        {
            var dst=dir+"/Shop profile "+name+".mat";
            if(AssetDatabase.LoadMainAssetAtPath(dst))return null;
            var m=new Material(source){name="Shop profile "+name};
            if(tint.HasValue)m.SetColor("_BaseColor",tint.Value);
            if(!normal)
            {
                m.SetTexture("_BumpMap",null);
                m.DisableKeyword("_NORMALMAP");
            }
            AssetDatabase.CreateAsset(m,dst);
            return AssetDatabase.Contains(m)?m:null;
        }

        static Material Build(string name,string dir,Shader shader)
        {
            var c=Tex(name+"-basecolor-srgb.png",true,false);
            var m=Tex(name+"-metallic-smoothness-linear.png",false,false);
            var n=Tex(name+"-normal-linear-gl.png",false,true);
            if(!c||!m||!n)return null;
            var dst=dir+"/Shop profile "+name+".mat";
            if(AssetDatabase.LoadMainAssetAtPath(dst))return null;
            var mat=new Material(shader){name="Shop profile "+name};
            mat.SetColor("_BaseColor",Color.white);
            mat.SetTexture("_BaseMap",c);
            mat.SetTexture("_MetallicGlossMap",m);
            mat.SetTexture("_BumpMap",n);
            mat.SetFloat("_Metallic",1f);
            mat.SetFloat("_Smoothness",1f);
            mat.SetFloat("_BumpScale",.8f);
            mat.SetFloat("_SmoothnessTextureChannel",0f);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.EnableKeyword("_NORMALMAP");
            AssetDatabase.CreateAsset(mat,dst);
            return AssetDatabase.Contains(mat)?mat:null;
        }

        static Texture2D Tex(string name,bool srgb,bool normal)
        {
            string path=Art+name;
            if(AssetImporter.GetAtPath(path) is not TextureImporter i)return null;
            var kind=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            if(i.textureType!=kind||i.sRGBTexture!=srgb||!i.mipmapEnabled||
                i.wrapMode!=TextureWrapMode.Repeat||i.alphaSource!=TextureImporterAlphaSource.FromInput)
            {
                i.textureType=kind;i.sRGBTexture=srgb;i.mipmapEnabled=true;i.wrapMode=TextureWrapMode.Repeat;
                i.alphaSource=TextureImporterAlphaSource.FromInput;i.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
