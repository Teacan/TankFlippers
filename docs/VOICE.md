# Voice chat

Players hear each other over the connection the game already has: no account, no voice server, works over LAN, Hamachi and
Tailscale like everything else. One wish decided every detail: **crisp and clean, no junk.** So there is no radio effect, no beep,
no crackle and no funny pitch, not even for shrunk players.

## For players
* **Hold [B]** and talk. The key can be changed (also to mouse button 4 or 5): Options, Voice.
* Or choose **Open mic**: you are heard whenever you speak, [B] turns the microphone off and on.
* **Microphone test** (Options, Voice): START records everything, however quiet. After a pause, after eight seconds or when you press PLAY BACK
  you hear it the way it arrives at your friends, loud enough even if the game is turned down. Then a line says what is wrong, if anything is.
* A chip next to the phone chip shows who is talking, and so do the marks round the name above their head.
* Phone, Crew: one volume and a mute button per friend (remembered by name).
* Gamepad: no button is free for talking, use the open mic.

| Setting | What it does |
|---|---|
| Voice chat | off = you hear nobody, nobody hears you, the microphone stays closed |
| Lower music for voices | music and radio go down to a third while somebody else speaks |
| Microphone | every device Windows knows; unplugged = the game goes on with the Windows default |
| Talking | hold a key, or open mic |
| Microphone volume | 20 to 300 % |
| Noise suppression | takes the fan, hiss and hum of the room out |
| Even out loudness | brings quiet and loud people to the same level (about -20 dB) |
| Microphone test | the level; with the open mic the knob on it says from which loudness on you are heard |
| Volume of the others | 0 to 200 %; the master volume only counts half (its square root), so friends stay audible in a game that is turned down |
| You hear them | everywhere at full volume, quieter far away (never below half), or only close by (nothing past 30 m) |

The microphone is open only while other people are in the game or a test runs. With [B] nothing leaves the PC unless it is held.

## The way of a word
```
microphone → VoiceClean → VoiceCodec.Encoder → NetPlayer.VoiceRpc (unreliable) → VoiceOut: Decoder → reserve → speaker
             rumble, noise,   48 kHz, 21 ms,                                          lost packets   55-220 ms
             level, limiter   ~90 kbit/s                                              are covered
```
`Assets/TankFlippers/Scripts/Runtime/Core/VoiceChat/`

* `VoiceChat.cs`: the microphone, the talk key, when a block goes out (with a moment from before the voice was noticed, faded in and
  out), the test, who is heard how loud, the music's `Duck`. No other class touches the microphone.
* `VoiceClean.cs`: 48 kHz, blocks of 512. High-pass at 75 Hz, then per tone: the room's noise is what stays when the quietest moment
  of the last second is followed, and the voice is let through by Ephraim and Malah's log spectral amplitude (it leaves no chirping).
  Then the even volume and a limiter that looks 5 ms ahead. In a quiet room the voice passes unchanged.
* `VoiceCodec.cs` / `VoiceTables.cs`: a small music codec (MDCT, 23 bands up to 16 kHz, range coder). Each band keeps its error 15 to
  24 dB below its own sound, more where the ear is picky. Every packet can be read by itself. The bits are read and written with whole
  numbers only, so two PCs can't disagree. **Changing a table changes the format: raise `NetBoot.Version`.**
* `VoiceOut.cs`: one per other player. A reserve against an uneven connection (as much as the frame rate needs, more after it ran dry,
  less again with every sentence without a gap), covers what got lost, catches up in silent moments. Both ears are worked out here (`Place`): Unity's own placing
  of a sound halves the loudness of one that has no place, and is applied before `OnAudioFilterRead`.
* `VoiceDsp.cs`: FFT, high-pass, resampler (any microphone rate to 48 kHz, 48 kHz to whatever the speakers want).

## Measuring the sound without the game
```bash
Tools/voice/bench.sh samples                     # speech samples with the voices Windows has, into files (plays nothing)
Tools/voice/bench.sh codec sp0 sp1               # kbit/s, error, name_out.wav to listen to, name_loss.wav with 5 % lost
python Tools/voice/hear.py sp0 sp1               # how much of the error could be heard (a small model of the ear)
python Tools/voice/noise.py make                 # voices in a room with a fan, hiss, hum
Tools/voice/bench.sh clean <the names it prints>
python Tools/voice/noise.py judge                # by how much the noise goes down, what the voice loses
python Tools/voice/alone.py sp0 low1             # a clean voice must come out unchanged
Tools/voice/bench.sh junk                        # broken packets must not crash the decoder
Tools/voice/bench.sh train sp0 sp1 low0 low1 high0 high1 | python Tools/voice/learn.py   # new tables (= a new format)
```
Results on 2026-12-25: error 25 dB below the voice and typically 10 dB below what can be heard, 65 to 110 kbit/s while somebody
talks (nothing otherwise), noise in pauses down by 26 to 32 dB, the voice itself by about 1 dB, clean voices by 0.4 dB at most; quiet, normal and
shouting voices all end within 2.5 dB of each other without a single clipped sample. Opus at 96 kbit/s in the same test: error 8 to 10 dB
below what can be heard.

## When somebody hears nothing
`Player.log` (`%USERPROFILE%\AppData\LocalLow\Tank Flippers Crew\Tank Flippers`) has two lines per microphone test: `[TF] Microphone test: <device>,
… loudest -23 dB … heard 121 of 413 blocks` (what came in) and `… played back: peak 0.44` (what went out). Loudest below -62 dB = the wrong
or a muted microphone; heard 0 = the knob of the open mic; no line at all = the test was never started. Before them, `[TF] Microphone: … open with 48000 Hz` says how it was opened;
`open, but no sound arrives` = the driver delivers nothing (the game then tries it by its name and with another rate).

## Tests
* `Tools/run.sh -tf_test voice`: codec in the game, a line that loses every tenth packet, the microphone test (up to the mix that leaves the game; quiet voice, wrong knob, dead microphone), the options tab, choosing a
  key (`vo*`): VOICE OK / FAIL. `-tf_what sound | pages`, `-tf_wav <file>` = this voice instead of the made-up one.
* `TF_MODE=voice Tools/lan.sh`: two players: key not held = nothing goes out, held = it arrives, from the right side, the open mic, mic off,
  mute (`vh*`, `vj*`, and what arrived as `*_heard.wav`): VOICEHOST OK, VOICEJOIN OK.
* Tests never open a real microphone (`VoiceChat.Listen`): they bring their own sound with `VoiceChat.FakeMic`.
