# Verification cases (not yet executed)
Use a host test runner or Unity Edit Mode test project; no new dependency is required by runtime.
- BodyModel rejects NaN, negative time, different body identity and stale/equal timestamps.
- Mutating input or returned snapshot must not mutate BodyModel.
- Clear removes previous identity and permits a new binding.
- Missing coordinates and posture remain unknown; never bind the player camera as the agent body.
- Baseline policy score matches previous formula; unavailable candidates cannot be selected.
- An injected policy cannot select an ID outside available input, even if it returns a high score.
- Empty inputs or all nonpositive scores produce no suggestion.
- Explain and Suggest do not execute actions or write episodes.
- Existing Core constructor calls and room observer continue to work.
- Compile and play-mode verification are required before merge.
