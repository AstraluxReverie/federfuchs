using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Federfuchs.Native.Editor
{
    // Private authoring branch of a saved tour. It is intentionally not named
    // CanonicalTour, so the existing iOS export guard won't accept this staging scene.
    internal static class MakeCanonicalInteriorCandidate
    {
        const string ParentFolder="Assets/Federfuchs";
        const string CanonicalStart=ParentFolder+"/GeneratedCanonical";
        const string ResultName="CanonicalInteriorCandidate.unity";
        const float TopFloor=5.275f;

        [MenuItem("Federfuchs/Create Private Interior Fit Candidate")]
        public static void Build()=>Build(false,false);

        [MenuItem("Federfuchs/Create Private Interior Fit Candidate with Round Window")]
        public static void BuildRoundWindow()=>Build(true,false);

        [MenuItem("Federfuchs/Create Private Shop Recovery Candidate")]
        public static void BuildShopRecovery()=>Build(true,true);

        static void Build(bool includeRoundWindow,bool includeShopRecovery)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open a saved canonical tour in Edit Mode.");
            CanonicalRenderSetup.RequireUrp();
            var source=EditorSceneManager.GetActiveScene();
            if(SceneManager.sceneCount!=1||!source.isLoaded||source.isDirty||string.IsNullOrEmpty(source.path)||
               !source.path.StartsWith(CanonicalStart,StringComparison.Ordinal)||
               Path.GetFileName(source.path)!="CanonicalTour.unity")
                throw new InvalidOperationException("Regenerate and save the canonical tour before creating the separate interior candidate.");
            var issues=CanonicalTourIntegrity.FindIssues(source);
            if(issues.Count>0)throw new InvalidOperationException(string.Join("\n",issues));
            string sourcePath=source.path;
            string sourceDir=Path.GetDirectoryName(sourcePath).Replace('\\','/');
            var oak=AssetDatabase.LoadAssetAtPath<Material>(sourceDir+"/Structural oak.mat");
            var backing=AssetDatabase.LoadAssetAtPath<Material>(sourceDir+"/Shell stone.mat");
            if(!oak||!backing)throw new InvalidOperationException("Missing the tour's authored material assets.");

            // This folder is new, even when there are earlier successful candidates.
            string candidateFolder=AssetDatabase.GenerateUniqueAssetPath(CanonicalStart+(includeRoundWindow?"InteriorCandidateRoundWindow":"InteriorCandidate"));
            var guid=AssetDatabase.CreateFolder(ParentFolder,Path.GetFileName(candidateFolder));
            candidateFolder=AssetDatabase.GUIDToAssetPath(guid);
            if(string.IsNullOrEmpty(candidateFolder))
                throw new InvalidOperationException("Could not isolate generated interior assets.");
            string candidatePath=candidateFolder+"/"+ResultName;
            try
            {
                if(!AssetDatabase.CopyAsset(sourcePath,candidatePath))
                    throw new InvalidOperationException("Could not copy the saved base tour.");
                var scene=EditorSceneManager.OpenScene(candidatePath,OpenSceneMode.Single);
                var root=scene.GetRootGameObjects().Single(x=>x.name=="Canonical structure (geometry checkpoint)").transform;
                var furnishings=root.Find("Canonical furnishings & authoring anchors");
                var level=root.Find("Wohnbereich");
                if(!furnishings||!CanonicalUpperCeilingCandidate.TryBuild(level,candidateFolder,oak,backing,out var overhead))
                    throw new InvalidOperationException("Private candidate ceiling geometry failed qualification.");
                if(!CanonicalNookHearthMount.TryMount(furnishings,overhead,TopFloor,candidateFolder+"/Nook hearth flue.asset"))
                    throw new InvalidOperationException("The private original hearth and flue failed their build-time checks.");
                if(!CanonicalNookRecordMount.TryMount(furnishings,TopFloor))
                    Debug.LogWarning("Original record cabinet did not qualify; ceiling and hearth candidate remain available.");
                else if(!CanonicalNookRecordTransportMount.TryMount(furnishings))
                    Debug.LogWarning("Original record motion did not qualify; static console remains.");
                else AttachLocalRecordPreview(root,furnishings);
                if(includeRoundWindow)
                {
                    if(!CanonicalRoundApertureCandidate.TryBuild(level,candidateFolder,out var guard))
                        throw new InvalidOperationException("Private round-window stage 1: opening or guard did not qualify.");
                    if(!CanonicalRoundFrameCandidate.TryMount(level,guard))
                        throw new InvalidOperationException("Private round-window stage 2: original frame did not qualify.");
                    if(!CanonicalRoundWindowSeamCandidate.TryBuild(level,guard,candidateFolder))
                        throw new InvalidOperationException("Private round-window stage 3: wall seam did not qualify.");
                    if(!CanonicalNookWindowSeatMount.TryMountInteriorCandidate(furnishings,guard,TopFloor))
                        throw new InvalidOperationException("Private round-window stage 4: window seat or route did not qualify.");
                    if(!CanonicalNookWindowLookUseMount.TryMount(level,guard,candidateFolder))
                        Debug.LogWarning("Window look action did not qualify; original window and guard are unchanged.");
                }
                if(!CanonicalNookDecorMount.TryMountRug(furnishings,TopFloor))
                    Debug.LogWarning("Original rug did not qualify; the existing walkable surface is untouched.");
                else if(!CanonicalNookDecorMount.TryMountCoffeeTable(furnishings,TopFloor))
                    Debug.LogWarning("Original coffee table did not qualify on the measured rug; no placeholder added.");
                else if(!CanonicalNookTableDecorMount.TryMount(furnishings))
                    Debug.LogWarning("Original table still life did not qualify; tabletop stays clear.");
                if(!CanonicalNookDecorMount.TryMountPouf(furnishings,TopFloor))
                    Debug.LogWarning("Original olive pouf did not qualify; no placeholder added.");
                if(!CanonicalNookOriginalAccentsMount.TryMountReadingChair(furnishings,TopFloor))
                    Debug.LogWarning("Original reading chair did not qualify; no stand-in added.");
                else
                {
                    if(!CanonicalNookOriginalAccentsMount.TryMountReadingTable(furnishings,TopFloor))
                        Debug.LogWarning("Original chair-side table did not qualify; no stand-in added.");
                    if(!CanonicalNookOriginalAccentsMount.TryMountWoodBasket(furnishings,TopFloor))
                        Debug.LogWarning("Original wood basket did not qualify; existing local hearth controls are unchanged.");
                }
                if(!CanonicalNookOriginalAccentsMount.TryFitWritingDeskBlocker(furnishings))
                    Debug.LogWarning("Writing desk collision did not qualify; existing visual study is unchanged.");
                else if(!CanonicalWritingDeskDrawerUseMount.TryMount(furnishings))
                    Debug.LogWarning("Writing desk drawers did not qualify for safe operation; the desk remains static.");
                if(!CanonicalKitchenTapUseMount.TryMount(furnishings,candidateFolder))
                    Debug.LogWarning("Kitchen tap did not qualify; existing sink remains unchanged.");
                if(!CanonicalNookOriginalAccentsMount.TryMountWallArt(furnishings,level))
                    Debug.LogWarning("Original fox and landscape frames did not qualify; wall openings remain unchanged.");
                if(!CanonicalNookBookshelfMount.TryMount(furnishings,TopFloor))
                    Debug.LogWarning("Original bookshelf did not qualify; shelf and ladder must face the measured aisle.");
                else
                {
                    AttachLocalShelfPreview(root,furnishings);
                    if(!CanonicalNookShelfLampsMount.TryMount(furnishings,candidateFolder))
                        Debug.LogWarning("Original brass lamps did not qualify with the ladder; no substitute fixtures added.");
                    else if(!CanonicalNookShelfLampTouchUseMount.TryMount(furnishings))
                        Debug.LogWarning("Individual brass lamp controls did not qualify; original group lighting remains.");
                }
                if(!CanonicalSalonStageOakCandidate.TryApply(furnishings,candidateFolder))
                    Debug.LogWarning("Original oak surface did not qualify; authored salon geometry remains intact.");
                var stageVisitors=root.GetComponentsInChildren<TouchWalk>();
                if(stageVisitors.Length!=1||!CanonicalSalonStageStepCandidate.TryMount(furnishings,stageVisitors[0]))
                    Debug.LogWarning("Salon step did not qualify; authored stage and visitor settings remain intact.");
                if(!CanonicalSalonLecternUseMount.TryMount(furnishings))
                    Debug.LogWarning("Salon curtain motion did not qualify; the existing fabric remains static.");
                AttachLocalHearthMenu(root);
                var roughCount=MountStaticPlaceholderRound(furnishings,oak);
                Debug.Log($"FEDERFUCHS_BLOCKOUT_BOUND_ONLY: {roughCount} static rough objects mounted; source envelopes also require native overlap validation.");
                if(includeShopRecovery)CanonicalShopRecoveryAssembly.TryMount(root,furnishings,oak);
                if(stageVisitors.Length==1&&stageVisitors[0].TryGetComponent<CanonicalTourInput>(out var tour))
                    tour.Dollhouse=CanonicalDollhouseMount.TryMount(root,stageVisitors[0]);
                if(!EditorSceneManager.SaveScene(scene,candidatePath))
                    throw new InvalidOperationException("Candidate scene could not be saved.");
                Debug.Log("FEDERFUCHS_INTERIOR_CANDIDATE_SAVED: separate private editor witness; not a runtime or device test.");
            }
            catch
            {
                // Never overwrite or save the source. Remove only this run's new
                // candidate directory and only once the source has been reopened.
                var reopened=EditorSceneManager.OpenScene(sourcePath,OpenSceneMode.Single);
                if(reopened.isLoaded&&reopened.path==sourcePath)AssetDatabase.DeleteAsset(candidateFolder);
                throw;
            }
        }

        static int MountStaticPlaceholderRound(Transform furnishings,Material palette)
        {
            int mounted=0;
            if(ProvisionalBookPress.TryMount(furnishings,palette))mounted++;
            if(ProvisionalVaultSafe.TryMount(furnishings,palette))mounted++;
            if(ProvisionalStorageCrate.TryMount(furnishings,palette))mounted++;
            if(ProvisionalBedroomBed.TryMount(furnishings,palette))mounted++;
            if(ProvisionalBathtub.TryMount(furnishings,palette))mounted++;
            if(ProvisionalStaffWc.TryMount(furnishings,palette))mounted++;
            return mounted+CanonicalProvisionalRooms.MountChecked(furnishings,palette);
        }

        static void AttachLocalRecordPreview(Transform root,Transform furnishings)
        {
            var visitors=root.GetComponentsInChildren<TouchWalk>();
            var console=furnishings.Find("og-nook-original-record-console");
            var meshes=console?console.GetComponentsInChildren<CanonicalNookRecordTransport>():Array.Empty<CanonicalNookRecordTransport>();
            var solid=console?console.GetComponent<BoxCollider>():null;
            if(visitors.Length!=1||!visitors[0].GetComponent<CanonicalTourInput>()||
               visitors[0].GetComponent<CanonicalNookRecordTouchMenu>()||
               !solid||!solid.enabled||solid.isTrigger||meshes.Length!=1)
                throw new InvalidOperationException("The private record preview requires one exact console and one local visitor.");
            var menu=visitors[0].gameObject.AddComponent<CanonicalNookRecordTouchMenu>();
            menu.Visitor=visitors[0];
            menu.Console=solid;
            menu.Transport=meshes[0];
            // Optional audio is all-or-nothing. The existing mechanical
            // preview remains available even if clip import did not qualify.
            if(CanonicalNookRecordAudioMount.TryMount(meshes[0],out var playback))menu.Audio=playback;
            else Debug.LogWarning("Offline cue bank did not qualify; record preview stays silent.");
        }

        static void AttachLocalShelfPreview(Transform root,Transform furnishings)
        {
            var visitors=root.GetComponentsInChildren<TouchWalk>();
            if(visitors.Length!=1||visitors[0].Reader||!visitors[0].TryGetComponent<CanonicalTourInput>(out var input))
                throw new InvalidOperationException("The private reading preview requires one unassigned local visitor.");
            var target=furnishings.Find("og-nook-original-bookshelf/og-nook-bookshelf-solid (conservative furniture envelope)");
            var box=target?target.GetComponent<BoxCollider>():null;
            if(!CanonicalNookShelfBookMount.TryBind(box))
            {Debug.LogWarning("Original bookshelf is present, but the touch reading preview did not qualify.");return;}
            visitors[0].Reader=target.GetComponent<RoomReadingInteraction>();
            input.ShelfBook=target.GetComponent<CanonicalNookShelfBook>();
        }

        static void AttachLocalHearthMenu(Transform root)
        {
            var fire=root.GetComponentsInChildren<CanonicalHearthFlame>(true);
            if(fire.Length==0)return; // Keep a static original if import names won't bind the controlled parts.
            var walk=root.GetComponentsInChildren<TouchWalk>();
            if(fire.Length!=1||walk.Length!=1||!walk[0].GetComponent<CanonicalTourInput>())
                throw new InvalidOperationException("The private scene must have exactly one local visitor and one bound hearth.");
            walk[0].gameObject.AddComponent<CanonicalHearthTouchMenu>().Visitor=walk[0];
        }
    }
}
