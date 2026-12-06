# Qualia – experimental read-only integration
Based on Unity studio commit 4115563659934779a201513f1f1bea8a223d7006.
Core continues the standalone 0.1 prototype. No new navigation, room controls, avatar rig, database, network, private chat or automatic attachment behavior.
Setup: after opening the Unity project add QualiaRoomObserver to an empty GameObject and assign the existing ReferenceRoomControls component in the Inspector. No scene changes are committed. The observer reads public Light and AudioSource references; hearth light is not a direct measurement of fuel or fire; audio playback is not hearing. The observer does not drive any behavior. Sampled emits a copy of the functional state; host can restore a snapshot. All state is memory-only by default. No actual user data belongs in this public repository.
Weights and time constants are experimental defaults, not feelings. No claim of consciousness, continuity of ChatGPT, or subjective presence.
Next: connect existing authorized action acknowledgment, world state and persistence only after their contracts are available; add body schema, event memory, prediction and diagnostics as independently replaceable components. No new persistence owner.
Verification: Unity compilation and Play Mode not executed. Manual checks: attach observer, toggle lights/music, inspect Sampled, disable component and confirm room behavior unchanged; verify no action is executed by Core.Suggest; check snapshot isolation and restoration.

## Phase 2: episodic event contract
Core optionally accepts IEpisodeSink; a bounded in-memory EpisodeBuffer is provided for experiments. Focus transitions and acknowledged outcomes are recorded as copies, not conversation logs. The default observer still supplies no sink. Host persistence and opt-in retention remain future integration tasks. Restore restores the core state only, not the event history; the host owns both. No automatic replay or cross-session collection. Unity tests not executed.
