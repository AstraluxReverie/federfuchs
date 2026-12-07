using System;
using System.Linq;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Small URP authoring pass, neither baked GI nor a device performance witness.
    internal static class CanonicalShopLightingRecovery
    {
        internal static bool TryMount(Transform world,Transform furnishings,Material palette)
        {
            if(!world||!furnishings||!palette||!PrivateVeroQualia.SceneEligible(world.gameObject.scene)||
                world.Find("Shop Lighting · Day")||world.Find("Shop Lighting · Evening"))return false;
            var ground=world.Find("Erdgeschoss");
            if(!ground)return false;
            var boundaries=ground.GetComponentsInChildren<Transform>(true);
            if(!boundaries.Any(t=>t.name.StartsWith("Audit guard · window/1/front/0 · ",StringComparison.Ordinal))||
               !boundaries.Any(t=>t.name.StartsWith("Audit guard · window/1/front/1 · ",StringComparison.Ordinal)))return false;
            var checkout=furnishings.Find("eg-checkout");
            if(!checkout||!checkout.Find("Verkaufsraum · geschwungener Tresen")||
                checkout.Find("Lio · Messingleselampe")||
                !checkout.TryGetComponent<BoxCollider>(out var hull)||!hull.enabled||hull.isTrigger||
                Mathf.Abs(hull.bounds.max.y-checkout.position.y-1.17f)>.005f)return false;
            // The original fox can fail separately. The brass task light is mounted on
            // the measured surface, never on a bone or substitute resident.
            var station=new Vector3(.56f,1.17f,-.27f);
            Physics.SyncTransforms();
            for(int i=0;i<9;i++)
            {
                float angle=i*Mathf.PI/4f;
                var offset=i==0?Vector3.zero:new Vector3(Mathf.Cos(angle)*.083f,0f,Mathf.Sin(angle)*.074f);
                var from=checkout.TransformPoint(station+offset+Vector3.up*.015f);
                if(!hull.Raycast(new Ray(from,Vector3.down),out var contact,.03f)||
                    Mathf.Abs(contact.point.y-checkout.TransformPoint(station).y)>.006f||
                    Vector3.Dot(contact.normal,Vector3.up)<.99f)return false;
            }
            var lamp=Node(checkout,"Lio · Messingleselampe");
            lamp.localPosition=station;
            Part(lamp,"Messingfuß",PrimitiveType.Cylinder,.013f,new Vector3(.165f,.013f,.147f),palette);
            Part(lamp,"Schaft",PrimitiveType.Cylinder,.14f,new Vector3(.029f,.12f,.029f),palette);
            Part(lamp,"Schirm",PrimitiveType.Sphere,.278f,new Vector3(.196f,.075f,.164f),palette);
            var bulb=Part(lamp,"Warmer Schirminnenrand",PrimitiveType.Sphere,.247f,new Vector3(.152f,.027f,.131f),palette);
            var fill=Node(lamp,"Enger Leselichtkreis").gameObject.AddComponent<Light>();
            fill.transform.localPosition=Vector3.up*.244f;fill.type=LightType.Point;
            fill.range=.83f;fill.color=new Color(1f,.77f,.51f);fill.intensity=.35f;
            fill.shadows=LightShadows.None;
            var box=lamp.gameObject.AddComponent<BoxCollider>();box.center=Vector3.up*.16f;
            box.size=new Vector3(.21f,.31f,.21f);box.isTrigger=true;
            var use=lamp.gameObject.AddComponent<CanonicalShopLampRecoveryUse>();
            use.TapTarget=box;use.Light=fill;use.Shade=bulb;
            var day=Node(world,"Shop Lighting · Day");var night=Node(world,"Shop Lighting · Evening");
            Spot(day,"Fensterlicht links",new Vector3(-10.0692f,2.38f,7.16f),new Vector3(-9.45f,.40f,4.3f),new Color(.83f,.90f,1f),.50f,5.1f,47f);
            Spot(day,"Fensterlicht Verkaufsfläche",new Vector3(-5.44472f,2.38f,7.16f),new Vector3(-5.8f,.42f,4.8f),new Color(.90f,.94f,1f),.43f,4.6f,45f);
            Spot(night,"Warmer Lichtkreis Lesebereich",new Vector3(-7.65f,2.77f,3.55f),new Vector3(-7.48f,.65f,3.0f),new Color(1f,.76f,.53f),.53f,3.45f,64f);
            Spot(night,"Wärme am Salonrahmen",new Vector3(5.96f,2.8f,2.62f),new Vector3(5.44f,.56f,2.66f),new Color(1f,.70f,.45f),.39f,2.7f,54f);
            night.gameObject.SetActive(false);
            var walkers=world.GetComponentsInChildren<TouchWalk>(true);
            if(walkers.Length==1&&walkers[0].GetComponent<CanonicalTourInput>())
            {
                var lightingMode=world.gameObject.AddComponent<CanonicalShopLightingMode>();
                lightingMode.Day=day.gameObject;lightingMode.Evening=night.gameObject;
                lightingMode.Checkout=checkout;lightingMode.Walk=walkers[0];
            }
            return true;
        }

        static Transform Node(Transform p,string name){var t=new GameObject(name).transform;t.SetParent(p,false);return t;}
        static Renderer Part(Transform lamp,string name,PrimitiveType type,float y,Vector3 scale,Material material)
        {
            var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(lamp,false);
            g.transform.localPosition=Vector3.up*y;g.transform.localScale=scale;
            UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
            var r=g.GetComponent<Renderer>();r.sharedMaterial=material;return r;
        }

        static void Spot(Transform parent,string label,Vector3 from,Vector3 to,Color tint,float amount,float range,float angle)
        {
            var t=Node(parent,label);t.SetPositionAndRotation(from,Quaternion.LookRotation(to-from,Vector3.up));
            var l=t.gameObject.AddComponent<Light>();l.type=LightType.Spot;l.color=tint;l.intensity=amount;
            l.range=range;l.spotAngle=angle;l.innerSpotAngle=angle*.60f;l.shadows=LightShadows.None;
        }
    }
}
