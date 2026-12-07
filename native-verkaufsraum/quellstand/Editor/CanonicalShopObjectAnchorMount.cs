using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    internal static class CanonicalShopObjectAnchorMount
    {
        internal const int RequiredCore=24;
        internal static bool TryMount(Transform world,Transform furnishings)
        {
            if(!world||!furnishings||furnishings.parent!=world||
                !PrivateVeroQualia.SceneEligible(world.gameObject.scene)||world.GetComponent<CanonicalShopObjectAnchors>())
                return false;
            var list=new List<CanonicalShopObjectAnchors.Entry>();
            void Add(string id,params Collider[] colliders)
            {
                if(colliders.Length==0||colliders.Any(c=>!c))return;
                list.Add(new CanonicalShopObjectAnchors.Entry{Id="eg.shop."+id,Targets=colliders});
            }
            var entrance=Unique(world.GetComponentsInChildren<CanonicalPortalPair>());
            if(entrance&&entrance.First&&entrance.First.PortalId=="street-left"&&
                entrance.Second&&entrance.Second.PortalId=="street-right")
                Add("entry.double",entrance.First.LeafCollider,entrance.Second.LeafCollider);
            var salon=Unique(world.GetComponentsInChildren<CanonicalPortal>().Where(p=>p.PortalId=="salon").ToArray());
            if(salon&&!salon.Sealed)Add("salon.portal",salon.LeafCollider);
            var ladder=Unique(furnishings.GetComponentsInChildren<CanonicalShopLadderUse>());
            if(ladder)Add("west.ladder",ladder.TapTarget,ladder.Solid);
            var books=furnishings.GetComponentsInChildren<CanonicalShopBookUse>();
            var weather=Unique(books.Where(b=>b.BookId==CanonicalShopBookUse.WeatherId).ToArray());
            var atlas=Unique(books.Where(b=>b.BookId==CanonicalShopBookUse.AtlasId).ToArray());
            if(weather)Add("west.book.weather",weather.TapTarget);
            if(atlas)Add("west.book.atlas",atlas.TapTarget);
            var catalogue=Unique(furnishings.GetComponentsInChildren<CanonicalShopShelfCatalogue>());
            if(catalogue&&catalogue.Entries?.Length==3)
                for(int i=0;i<3;i++)Add("west.catalogue."+(i+1),catalogue.Entries[i]);
            var bell=Unique(furnishings.GetComponentsInChildren<CanonicalShopBellRecoveryUse>());
            if(bell)Add("counter.bell",bell.TapTarget);
            var register=Unique(furnishings.GetComponentsInChildren<CanonicalShopRegisterUse>());
            if(register)Add("counter.register",register.TapTarget);
            var drawers=Unique(furnishings.GetComponentsInChildren<CanonicalShopDrawersUse>());
            if(drawers&&drawers.Fronts?.Length==4)
                for(int i=0;i<4;i++)if(drawers.Fronts[i]!=null)Add("counter.drawer."+(i+1),drawers.Fronts[i].Tap,drawers.Fronts[i].Hull);
            var cupboards=Unique(furnishings.GetComponentsInChildren<CanonicalShopCupboardsUse>());
            if(cupboards&&cupboards.Doors?.Length==4)
                for(int i=0;i<4;i++)if(cupboards.Doors[i]!=null)Add("counter.cupboard."+(i+1),cupboards.Doors[i].Tap,cupboards.Doors[i].Hull);
            var vitrine=Unique(furnishings.GetComponentsInChildren<CanonicalShopVitrineUse>());
            if(vitrine)Add("display.vitrine",vitrine.TapTarget);
            var chair=furnishings.Find(CanonicalShopReadingSeatMount.Chair);
            if(chair&&chair.TryGetComponent<CanonicalSalonSeat>(out var seat))Add("reading.chair",seat.SeatCollider);
            var lamps=furnishings.GetComponentsInChildren<CanonicalShopLampRecoveryUse>();
            foreach(var lamp in lamps)
                switch(lamp.name)
                {
                    case "Lio · Messingleselampe": Add("counter.lamp",lamp.TapTarget);break;
                    case "eg-shop-shelf-lamp-south": Add("west.lamp.south",lamp.TapTarget);break;
                    case "eg-shop-shelf-lamp-north": Add("west.lamp.north",lamp.TapTarget);break;
                    case CanonicalShopReadingLampMount.Name: Add("reading.lamp",lamp.TapTarget);break;
                }
            if(list.Count!=RequiredCore)return false;
            var anchors=world.gameObject.AddComponent<CanonicalShopObjectAnchors>();
            anchors.Entries=list.OrderBy(e=>e.Id,StringComparer.Ordinal).ToArray();
            if(anchors.ValidateBindings())return true;
            UnityEngine.Object.DestroyImmediate(anchors);
            return false;
        }
        static T Unique<T>(T[] items) where T:Component=>items.Length==1?items[0]:null;
    }
}
