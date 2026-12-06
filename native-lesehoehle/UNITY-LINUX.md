# Unity 6 / URP · aktueller Arbeitsstand

Verwende [den aktuellen Einstieg](README.md) mit `materialize_model.py --current` und Unity 6000.0.81f1. Nicht mit dem älteren Raumarchiv verwechseln. Die drei Editor-Aufnahmen dienen zur Sichtprüfung, nicht als Ersatz für den Gerätetest.

## Historische Hinweise (früherer Raumstand)

This is a local working source stage, not a Unity-tested app or signed iPhone build.
Keep the existing private 3D website unchanged. The native app uses embedded art,
not a hosted viewer. No account, payment, persistent server or uploads are needed
to retain or inspect this source stage.

1. On a supported Unity 6.0 Linux setup with an activated licence, use a Unity
   6.0 URP (Universal 3D) template. Unity Personal is free for eligible users;
   its first activation uses Unity Hub and your Unity account. Do not copy
   passwords or licence secrets into this repository.
2. Copy this package's Assets/Federfuchs folder into the URP project and add
   com.unity.cloud.gltfast version 6.10.3 in Package Manager. The supplied
   manifest documents the dependencies; do not overwrite a working template's
   manifest or its graphics settings. Keep the template's default URP asset.
3. Set Player > Active Input Handling to Input Manager (Old) or Both. Call
   Federfuchs > Create Offline Reading Room and then enter Play mode. Compile
   logs and glTFast material import are first gates. Preserve the MainCamera
   tag and model root transform. No interactive asset behaviors are taken
   from the GLB itself.
4. Actual graphics: check the whole room, then move around the sofa, near
   floor/walls, and try pinch and rotation. Record Frame Debugger/Profiler
   figures before choosing optimisation. Key art note: no baked GI included
   yet, and existing procedural art should not be claimed photoreal.
5. Export/build/sign locally on macOS with Xcode for the physical iPhone test.
   A free Apple Personal Team provisioning profile expires after seven days;
   that is a temporary device test, not permanent distribution.

Current cloud Linux: Debian 13, no Unity Editor, no verified supported graphical
Unity session, no activated licence. Blender-rendered model proofs are not Unity
screenshots. Batchmode only checks import/build: it cannot prove mobile
appearance or performance.

Model source: assets/lesehoehle.glb. tools/prepare_unity_glb.py preserves model
geometry and transforms while replacing embedded WebP with standard glTF PNG.
No external image URL is referenced by the Unity asset.

## Reference-first room (development candidate)

Use **Federfuchs > Create Reference-First Reading Room** for the independently
rebuilt room. Its GLB is separate from the earlier converted web model. Open
ReferenceFirst.unity, walk behind the sofa, and check the fire and record
panel. This lane carries six local test tracks and animated platter and fire
controls as Unity source. Verify stylus contact and baked material/light
differences in the real renderer rather than treating the Blender art preview
as a player test.

## Warm-finish candidate checks

The lighting photograph is from a Blender scene, not an exported set of
Unity lightmaps. URP supplies runtime lights separately. The room export
includes more portable textile, wood and surface maps. Each fire mesh has
its own base pivot: in Unity, vary vertical scale separately from width
and depth so the tips flicker without the bases leaving the logs. Inspect
closely in a running player before comparing this to the reference.
The console's portable wood textures and door pivots are not proof that
its interaction has been run in the target engine.

## GitHub-Branch · Layoutfassung

Vor dem Öffnen des Editors `python native-lesehoehle/materialize_model.py` im Repo-Stamm ausführen. Der Menüpunkt **Federfuchs > Create Reference-First Reading Room** in dieser Fassung verwendet `Art/reference-layout-correction.glb`, nicht die früheren Studien. Die älteren Modellnamen oben sind Meilensteine, nicht Teil dieses Branches.
