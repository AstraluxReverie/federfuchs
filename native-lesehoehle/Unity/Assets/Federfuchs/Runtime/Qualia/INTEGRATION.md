# Shared architecture decision — provisional
Reviewed Living Library public contract at 8ba8c2463ef8c053b70106c96c4c57d8b3b7f3f3 (README, IDEAS, ROADMAP, GUIDE, chapter-contract.mjs, tests, fixture). Private implementation unavailable (empty repository at review). Do not infer its internal APIs.

## Ownership
Living Library owns chapter identity, authorized media, playback position and literary/spoiler-aware retrieval. Unity owns scene, collision, avatar and confirmed world actions. Qualia owns experimental processing, attention and functional state. Existing IEpisodeSink is the extension point for a future shared memory provider; EpisodeBuffer remains an optional volatile test double, not a second production store. No new authentication, encryption, persistence, audio controller, voice parser or private bridge here.

## Integration sequence
1. Inspect private implementation and document actual storage/auth/event contracts.
2. Agree on an authorized read-only playback event adapter using bookId and chapterId, positionMs and durationMs from validated v1 records. Never change the strict seven-field chapter format; transport events must be separate and negotiated. Do not treat playback position alone as evidence of listened intervals.
3. Reuse existing memory service where appropriate, with explicit domain scopes, provenance, retention and revocation. No transcripts, actual private IDs, or credentials in public Git.
4. Feed acknowledged scene observations into Core; never infer completed actions from suggestions. No automatic chat memory synchronization.
5. Test duplicate delivery, out-of-order events, restart, permission revocation, spoiler boundaries and disconnected operation before enabling live integration.
6. Compile Unity and run play-mode tests. No merge until reviewed.

## Open decisions
Event envelope, source identity, clock semantics, deduplication, persistence ownership, access control, and private model connection await inspection of real interfaces. Functional state variables do not establish subjective experience. No claim of continuity of a hosted ChatGPT instance.
