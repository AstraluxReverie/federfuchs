using UnityEngine;
using Federfuchs.Native.VeroQualia;

namespace Federfuchs.Native.Editor
{
    // Attach to the newer shop assembly only. A partial variant does not pass
    // the required visual/functional sign-off and is never published.
    internal static class CanonicalShopSecondPass
    {
        internal static void TryMount(Transform world,Transform furnishings,Material palette)
        {
            if(!world||!furnishings||!palette||!PrivateVeroQualia.SceneEligible(world.gameObject.scene))return;
            bool floor=CanonicalShopFloorFinishMount.TryMount(world,palette);
            bool decor=CanonicalShopDisplayDecorMount.TryMount(furnishings,palette);
            bool drawers=CanonicalShopDrawersMount.TryMount(furnishings,palette);
            bool ladder=CanonicalShopLadderMount.TryMount(furnishings,palette);
            bool book=CanonicalShopBookMount.TryMount(furnishings,palette);
            bool crestSocket=CanonicalShopCrestMount.TryMount(furnishings,palette);
            bool crest=crestSocket&&CanonicalShopCrestRelief.TryMount(furnishings,palette);
            Debug.Log($"FEDERFUCHS_SHOP_SECOND_PASS floor={floor} decor={decor} drawers={drawers} ladder={ladder} book={book} crestSocket={crestSocket} crest={crest}; not final art or runtime proof");
        }
    }
}
