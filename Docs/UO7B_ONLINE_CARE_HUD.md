# UO7B — Online quick care and organized HUD

Adds compact bottom-centre care for the selected server dragon and five drawer pages (Origin, Dragons, Eggs, Breed, Settings), replacing the long single list. Cooldown and egg buttons estimate remaining seconds from the confirmed snapshot and session monotonic elapsed time; the RPC always decides whether the action is accepted. Quick collect and care controls are disabled while disconnected, busy, or without sufficient snapshot data. No client-side economy mutations.

Care one-shots use the existing DragonVisualManager and only play after a 'cared' receipt followed by a successful fresh world snapshot. The receipt is consumed once; rejected/uncertain commands are not animated as success. A missing clip or unplaced dragon doesn't affect gameplay. Server status strings mapped to player-friendly Vietnamese. No new network polls and no new database requests for animation. No local GameSession.

Validation: pure NUnit cases added for timer rounding/clamping, accepted care receipt and player feedback. Real Unity compilation, game view layout, actual care animations, and newly unified Open Game scene generation require Windows Editor testing. Full CornerHud, world-click selection and movement/navigation remain to migrate; other unsupported gameplay is not unlocked by this PR. No server/schema/save changes.
