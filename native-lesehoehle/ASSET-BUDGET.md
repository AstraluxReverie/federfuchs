# Lesehöhle model and mobile gates

Measured GLB: 5,913 flat root nodes, 329 mesh definitions, 153 materials,
168,972 instantiated triangles and 17 embedded textures. Bookwall: 4,243
separate instances. Basket weave: 502. The draw overhead is a risk before raw
triangle count. No animations, rig or active lighting is in this GLB. The
window's embedded WebP has a lossless PNG replacement in the Unity copy.

Next optimisation: combine static bookwall/basket meshes by material and local
sector without losing culling; leave the doors, record platter, tonearm and
anything that needs a pivot independently addressable. Do not optimise by
removing furniture or narrowing the bookshelf aisle. Preserve the source.
Use simple collision shapes for fixtures (not per-book mesh colliders).

On-device qualification: 30 FPS sustained as a starting goal (p95 under
33.3ms); profile expensive views, load spikes, and thermal impact over a 10
minute walk. Test offline on real hardware in iPhone landscape and after
rotation, pinch, background/resume, fireplace and path around sofa. The
numbers above are static file metrics, not performance observations.
