using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Reconstructed private assembly. Not the older unavailable byte-identical
    // checkpoint, not a showcase scene and not evidence of Play Mode.
    internal static class CanonicalShopRecoveryAssembly
    {
        internal static void TryMount(Transform world,Transform furnishings,Material palette)
        {
            if(!world||!furnishings||!palette||furnishings.parent!=world||
                !PrivateVeroQualia.SceneEligible(world.gameObject.scene))return;
            bool counter=CanonicalShopCheckoutRecovery.TryMount(furnishings,palette);
            bool west=CanonicalShopWestRecovery.TryMount(furnishings,palette);
            bool spine=west&&CanonicalShopSpineArt.TryMount(furnishings,palette);
            bool pier=CanonicalShopPierRecovery.TryMount(world,palette);
            bool salon=CanonicalShopSalonRecovery.TryMount(world,palette);
            bool drapes=salon&&CanonicalShopSalonDoorDrapesMount.TryMount(world);
            bool ivy=pier&&salon&&CanonicalShopHighIvy.TryMount(world,palette);
            bool sign=salon&&CanonicalShopInteriorSign.TryMount(world,palette);
            bool street=CanonicalShopStreetRecovery.TryMount(world,palette);
            bool finish=counter&&CanonicalShopFinishRecovery.TryBind(world,furnishings,palette);
            bool cornice=salon&&finish&&CanonicalShopSalonCrown.TryMount(world,palette);
            bool salonIdentity=cornice&&CanonicalShopSalonIdentityMount.TryMount(world,palette);
            bool sconces=west&&finish&&CanonicalShopShelfSconces.TryMount(furnishings,palette);
            bool joinery=CanonicalShopEntranceJoinery.TryMount(world,palette);
            bool entranceSound=joinery&&CanonicalShopEntranceSoundMount.TryMount(world);
            bool vista=street&&CanonicalShopVistaForeground.TryMount(world,palette);
            bool bookfronts=street&&vista&&CanonicalShopStreetBookfronts.TryMount(world,palette);
            bool light=counter&&CanonicalShopLightingRecovery.TryMount(world,furnishings,palette);
            bool lampFinish=light&&CanonicalShopLampFinishPass.TryMount(furnishings,palette);
            bool bell=counter&&CanonicalShopBellRecoveryMount.TryMount(furnishings,palette);
            bool deskware=counter&&CanonicalShopCounterDeskwareMount.TryMount(furnishings,palette);
            bool register=counter&&light&&bell&&deskware&&CanonicalShopRegisterMount.TryMount(furnishings,palette);
            bool pierFinish=pier&&CanonicalShopPierMaterialPass.TryMount(world,palette);
            bool oval=CanonicalShopOvalDisplay.TryMount(furnishings,palette);
            bool readingDecor=west&&CanonicalShopReadingDecor.TryMount(furnishings,palette);
            bool readingSeat=west&&CanonicalShopReadingSeatMount.TryMount(furnishings);
            // Existing furniture has already been assembled; guards remain
            // optional and leave original surfaces and interactions in place on failure.
            CanonicalShopSecondPass.TryMount(world,furnishings,palette);
            bool arrivalTags=CanonicalShopArrivalTags.TryMount(furnishings,palette);
            bool catalogue=west&&CanonicalShopCatalogueMount.TryMount(furnishings,palette);
            bool plaques=CanonicalShopRecommendationPlaques.TryMount(furnishings,palette);
            bool lanterns=west&&CanonicalShopBookcaseLanterns.TryMount(furnishings,palette);
            bool entranceRug=west&&CanonicalShopDyeWovenRug.TryMount(world,furnishings,palette);
            bool highShelf=west&&finish&&CanonicalShopHighShelfCrown.TryMount(furnishings,palette);
            bool frontTable=finish&&CanonicalShopFrontRoundTable.TryMount(world,furnishings,palette);
            bool vitrine=frontTable&&CanonicalShopRaritiesVitrine.TryMount(furnishings,palette);
            bool armillary=oval&&CanonicalShopArmillary.TryMount(furnishings,palette);
            bool readingLamp=readingSeat&&oval&&CanonicalShopReadingLampMount.TryMount(furnishings,palette);
            bool botanicals=CanonicalShopBotanicalMount.TryMount(world,palette);
            bool windows=finish&&CanonicalShopFrontWindowFittings.TryMount(world,palette);
            bool anchors=CanonicalShopObjectAnchorMount.TryMount(world,furnishings);
            Debug.Log($"FEDERFUCHS_PRIVATE_RECOVERY_SOURCE counter={counter} joinery={joinery} entranceSound={entranceSound} sconces={sconces} west={west} spine={spine} pier={pier} salon={salon} drapes={drapes} ivy={ivy} sign={sign} cornice={cornice} salonIdentity={salonIdentity} street={street} vista={vista} bookfronts={bookfronts} finish={finish} light={light} lampFinish={lampFinish} bell={bell} deskware={deskware} register={register} pierFinish={pierFinish} oval={oval} readingDecor={readingDecor} readingSeat={readingSeat} armillary={armillary} readingLamp={readingLamp} botanicals={botanicals} windows={windows} plaques={plaques} lanterns={lanterns} entranceRug={entranceRug} frontTable={frontTable} vitrine={vitrine} highShelf={highShelf} catalogue={catalogue} arrivalTags={arrivalTags} anchors={anchors}; not render or device evidence.");
        }
    }
}
