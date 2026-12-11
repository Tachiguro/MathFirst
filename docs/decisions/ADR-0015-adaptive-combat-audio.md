# ADR-0015 Adaptive Combat Audio

## Status

Proposed for independent Gate C review within the [approved Audio MVP](https://github.com/Tachiguro/MathFirst/issues/145#issuecomment-7568519695).

## Date

2026-12-10

## Context

Cyber Defense needs original offline background music and more distinct combat feedback. Audio is optional throughout answer submission, persistence, combat progression and acknowledgement. Music starts Off. The supported native minimums are Android API 24 and Windows build 17763.

## Decision

- The Application mixer produces mono signed 16-bit PCM at 24,000 Hz. A fixed seed and a 64-bit window index vary a recurring harmonic phrase. The renderer holds one four-second window and plays a pad, a sparse arpeggio and a low pulse. The boss intensity ramps over 200 ms. A fresh boss-completion receipt can add a 600 ms three-note phrase. The score advances by rendered samples.
- The combat coordinator projects ambience from the run's current opponent kind. A matching newly applied receipt remains the only source of effects and victory phrases. Home publishes eligibility from practice, foreground and surface transitions. It stops both lanes on pause, background, an ineligible surface, the Upgrade Terminal, or disposal. Victory audio never delays the recap or its Continue action.
- There is one output worker, one active native stream, one replaceable effect lease and one current music command. The worker renders blocks of at most 480 frames. The steady application queue targets 960 frames. Native buffers above 6,000 frames are rejected. Older Android versions may need to fill the negotiated buffer at startup or after an underrun. One cue peaks at 38% of full scale, music at under 17%, and the mix ducks music by up to 55% while a cue is active. The longest effect is 401 ms and the 750 ms deadline covers missed or stalled playback.
- Android streams through `AudioTrack` with game usage and one non-delayed audio focus request. Cue-only output uses sonification content and transient may-duck focus. Output with an enabled music lane uses music content and continuous gain, including while a cue overlaps. The worker releases the old track and abandons its focus before opening a stream for the new mode. API levels 24 and 25 use legacy focus on the music stream, and API 26 and later use `AudioFocusRequest`. Focus loss, the noisy-route broadcast, and a changed or unavailable routed device stop playback.
- Across supported Android versions, the adapter requires an unmuted music stream with positive volume before requesting focus, after acquiring it, and approximately every 100 ms during playback. Silent and vibrate ringer modes and Do Not Disturb do not independently veto media. Android enforces its system media policy on the native game track. The stream check cannot establish that output is audible under all policies. The receiver listens only for the noisy-route broadcast. Observable media ineligibility interrupts the lease and follows the existing fresh-entry rules. [Android audio attributes](https://developer.android.com/reference/android/media/AudioAttributes#USAGE_GAME) · [Android music-stream mute state](https://developer.android.com/reference/android/media/AudioManager#isStreamMute(int))
- Windows uses shared-mode WASAPI with one nonpersistent audio session. Default-device changes and invalid render endpoints invalidate the stream. Endpoint and session mute and volume are checked before playback and approximately every 100 ms. Windows notification suppression is left to the OS.
- Music Off advances a music invalidation generation and the native queue revision. Even if rendering sees only the next Music On, the mixer discards the old victory phrase and restarts the ambience entry envelope. Stale render blocks are rejected, and the next eligible cue sample stays independent of the music command.
- A focus-mode change retains the mixer cursor, discards buffered native audio and opens at most the latest pending mode. A continuing cue advances from its next unrendered sample. Invalidation from the retiring owner can still cancel a pending replacement during teardown. Once teardown completes, callbacks from the old owner cannot stop the replacement. Focus denial or loss drops the affected playback and suppresses ambience until an explicit eligible re-entry. If focus release fails, the adapter stops requesting focus because ownership is uncertain. Native work and teardown run outside application locks.

## Consequences

The shared mixer adds no packages or audio assets. The only new persisted value is the local boolean Music preference. The `USER_DATA` classification, existing backup rules and independent sound and haptic defaults continue to apply. The native worker wakes to refill buffers while audio is active. OS scheduling, Bluetooth latency, output compatibility, perceived sound quality and battery impact require physical device evidence. Listening and physical device acceptance are `NOT_RUN`.

## Alternatives

- **Web Audio synthesis and scheduling** would still need native Android focus and interruption mediation. It also introduces WebView startup and lifecycle behavior alongside native state. A shared PCM engine provides one sample clock and a headless test path.
- **Reuse the static Android track and Windows WAV player** fits short effects. Continuous adaptation would require clip handoffs or multiple players, making seamless transitions, shared focus and gain limits harder to enforce.
- **Native streaming with shared PCM** keeps output policy on each host and gives both hosts one mixed stream. The platform-specific adapter cost is limited to streaming, cancellation, policy and release.
