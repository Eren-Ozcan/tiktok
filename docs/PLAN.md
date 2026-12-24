# Mavi Kırmızı Savaş: Plan
Last updated: 2026-12-24 · Status: approved (2026-12-23)

## Start
- Pitch: a two-sided castle siege that the stream's own audience plays through chat, likes and gifts.
- Player story: "As a viewer I can send a unit with my name on it in order to feel that I am helping my side win."
- Core loop: pick a side -> send a unit or like -> see your name fight -> round ends -> defend your side again.
- Biggest unknown: can support for the weaker side give 2-3 minute rounds and at most 65% wins at 23 vs 17, while a gift still feels worth sending? The accelerated simulation (milestone 2) tests the numbers; a test stream tests the feeling.
- Stop criterion: TikTok's rules do not allow the format, or viewers do not stay for a second round after a few test streams.

## Milestones
| Milestone | Done means | Pillars it serves | Status |
|---|---|---|---|
| 1. Battle | Scene, castles, units, unnamed guards, one free soldier per round, fake event source and test buttons; 10 rounds with fake viewers run without errors | 1, 4 | done 2026-12-23 |
| 2. Balance | Accelerated simulation test meets the targets: 2-3 min average, larger side at most 65% at 23 vs 17, 20 vs 20 stays fair | 2 | done 2026-12-23 (simulated viewers) |
| 3. TikFinity | Raw JSON log written and field names checked against it; a real comment picks a side; a 5x streak gift spawns exactly 5 units | 1 | waiting for the user's TikFinity and a real stream |
| 4. Performance | 240 units at 60 FPS in the Windows build, pooled | 1, 4 | in progress: 60 FPS in the build in the calmest run, below it while other programs fill the processor; a run on an idle machine is still missing |
| T-A. Theme system, Ottoman vs Seljuk | Theme assets, menu before the round, folded words, sides reset on change | 3, 4 | done 2026-12-24, waiting for the user's test |
| T-B. Teams, Island, Phone, Gold vs Dollar | Four more themes; "Yatırım tavsiyesi değildir" always visible in the last one | 3, 4 | built 2026-12-24, waiting for the user's test |
| T-C. Tournament, Turkic states, 81 cities | Knockout table with byes, replayed draws, saved to disk, next match on screen | 3 | built 2026-12-24, waiting for the user's test |
| 5. Presentation | Art, sound, special entrance for big gifts | 1, 3 | built 2026-12-24, waiting for the user's look (D-015) |

## Known risks
- TikFinity field names are unverified. A web search on 2026-12-23 did not find official documentation, so only a real log settles it.
- TikTok rules for gift-driven games are unverified. The same search found no TikTok page specific to this format.

## Decision log
### D-001 (2026-12-23) Unity 2D, Windows build. Status: accepted
- Context: set in the brief.
- Decision: Unity 2D and C#. Editor 6000.3.25f1, the newest installed on this machine (technical choice by Claude).
- Consequences: battle rules live in plain C# without scene dependencies, so milestone 2 can simulate rounds faster than real time.

### D-002 (2026-12-23) Events behind `ILiveEventSource`. Status: accepted
- Context: set in the brief; the first real source is TikFinity.
- Decision: a fake source and a TikFinity source share one interface; socket messages are queued to the main thread.
- Consequences: everything except milestone 3 can be built and tested without a live stream.

### D-003 (2026-12-23) Four design answers. Status: accepted
- Context: open questions in the first VISION draft. The user answered in the supervising session, which passed the answers on.
- Decision: "That's me on the screen" is the first pillar; one free soldier per round for anyone who writes their side; unnamed guards fill a quiet stage; support for the side that is behind is visible.
- Consequences: milestone 1 includes the per-round soldier and the guards; milestone 2 balances with both of them and with the support active.

### D-004 (2026-12-23) URP 2D from Unity's own template. Status: accepted
- Context: the built-in pipeline is deprecated from Unity 6.5 on.
- Decision: URP with the 2D renderer and unlit sprites; no cloud project is linked.
- Consequences: 2D lights are available for milestone 5.

### D-005 (2026-12-23) Where the game departs from the prototype. Status: accepted (user, 2026-12-23)
- Context: the prototype drops gifts sent during the 8 second break and paid units still waiting at the end of a round.
- Decision: both fight in the next round, because the viewer paid for them. Waiting orders take turns, so a x500 gift does not hold back later viewers. Gifts from viewers without a side also count the units still waiting.
- Consequences: a side can start a round with units carried over from the last one.

### D-006 (2026-12-23) Support for the side that is behind. Status: accepted (form from the brief, numbers by simulation)
- Context: without support, rounds lasted about 40 seconds and the larger side won 71-84% at 23 vs 17.
- Decision: castle health 7500. Units of the side with fewer active viewers come out stronger: (viewer ratio) ^ 0.6 on health and damage, at most x2. Below half health a castle makes its last stand: volleys hit a share of the attackers near the wall, more as it falls. Both are written on the castle wall, and the last stand is announced once per round.
- Consequences: guards and an empty side are never strengthened, so the first viewer of a stream does not meet stronger enemies. Likes still repair 0.2 health each, which is now a smaller part of the bar.

### D-007 (2026-12-23) Milestone 4 before milestone 3. Status: accepted (decided by the supervising session)
- Context: milestone 3 needs the user's TikFinity and a real stream, an account and broadcast step that waits for the user.
- Decision: do milestone 4 first, because it needs neither.
- Consequences: the numbering stays. Field names and stream pace remain unverified until milestone 3.

### D-008 (2026-12-23) Names are grouped in a crowd. Status: accepted (user, 2026-12-23)
- Context: names overlapped; the user saw three options on the same frozen scenes.
- Decision: nearby units of one viewer share a label, "Ayşe x3". It is the default in `GameConfig`.
- Consequences: the other styles stay in the code until a real stream confirms the choice on phones (decision by Claude).

### D-009 (2026-12-24) The build runs at 60 FPS, not at the display's rate. Status: accepted (technical choice by Claude)
- Context: on a 165 Hz display the game drew up to 165 frames a second for a 60 FPS stream.
- Decision: vertical sync off and a limit of 60 in builds.
- Consequences: more processor and graphics time is left for OBS.

### D-010 (2026-12-24) Themes. Status: accepted (user, 2026-12-24)
- Context: the user ordered a theme system and six themes; see `mavi-kirmizi-savas.md`.
- Decision: a `Theme` asset holds names, colours, words and pictures and no numbers. Blue - Red stays as the first theme. Details chosen by Claude: a theme picked during a round starts when that round ends, so no paid unit is lost; wins return to zero with the sides; paid units still in the queue keep their castle; events wait while the start menu is open.
- Consequences: simulations before and after give identical results. VISION still names "mavi" and "kırmızı" as the only words, so it needs the user's approval for a new wording.

### D-011 (2026-12-24) Plain low poly art. Status: accepted (user, 2026-12-24)
- Context: the user compared plain low poly with outlined toy 3D at game size and at phone size; Claude had recommended the outlined one.
- Decision: plain low poly, no outline, one tone per surface. The game stays 2D: the models are rendered to pictures.
- Consequences: small units have less contrast on a phone, so the team colour covers most of each unit and the ground stays pale. Rules, unit sizes in the battle and speeds do not change; pictures are larger than the old circles. Choices by Claude: the models are written in `Tools/ArtRender/render.py`, because no Blender was found on this computer; units hop while walking instead of having walk frames.

### D-012 (2026-12-24) Livelier battle and four more themes. Status: ordered by the user, details chosen by Claude
- Context: the user asked for better visuals, load tests and the next themes made by an agent.
- Decision: units pop out, squash, flash when hit and break into shards; castles tremble, smoke below half health and burn below 35%; a gift that brings a giant shows a plate with the viewer's name for 1.8 seconds, at most 4 in line; score plates, confetti for the winner. Themes Teams, Island, Phone and GoldDollar with their own units, castles and grounds.
- Consequences: rules and numbers did not change (identical simulation output before and after). Effects have a fixed upper limit, and a full pool skips new ones.

### D-013 (2026-12-24) A long line comes out merged. Status: approved by the user
- Context: at 200 events a second about 31,000 paid units waited after 10 minutes, so viewers did not see their unit (first pillar).
- Decision: when a side is full and more than 120 of its units wait (`mergeAboveWaiting`), waiting units of one viewer and kind share one place in the line and come out as one unit of up to 10 (`mergeLimit`), with health and damage added up. It looks bigger, and the name shows "x10". Same kind only, so a giant stays a giant. Free soldiers never merge.
- A castle arrow hits a merged unit as hard as it would hit all its units, so the last stand keeps its strength.
- Consequences: normal streams are unchanged (identical simulation output; 500 viewers with 20 events a second never reach the limit). A limit above 10 brought nothing more in the simulation.

| Scenario | Median wait before / after | p95 before / after | Longest queue before / after |
|---|---|---|---|
| 5,000 viewers, 200 events/s, 10 min | 174 / 100 s | 422 / 168 s | 31,352 / 13,474 |
| 5,000 events in one tick, every 60 s | 100 / 25 s | 299 / 53 s | 10,888 / 2,966 |
| 20,000 viewers, 1,000 events/s, 3 min | 84 / 79 s | 164 / 155 s | 77,567 / 73,403 |

### D-014 (2026-12-24) Tournaments. Status: ordered by the user, details chosen by Claude
- Context: a knockout table for 81 cities and 8 Turkic states, with byes, replayed draws, saved to disk and the next match on screen.
- Decision: a tournament is a `Cup` asset (contestants, words, eight looks). Each match gets its own theme, made from its two contestants. Only the draw and the list of winners are stored, in `Tournaments/<cup>.json` in the game's data folder; the previous version stays as `.old`, an unreadable file as `.bad`. When the file cannot be read, the game goes on from `.old`, one match earlier.
- 81 cities: 17 matches in a first stage ("Ön eleme"), then the last 64; 80 matches in all, so it runs over several streams.
- Cities share units and castles in eight colours. When two alike would meet, the upper side gets the opposite colour.
- After a champion a new draw follows by itself. The menu (M) shows the matches of the stage and can draw again; the test panel (H) can end a match for either side.
- Paid units that still wait keep their castle, as with a theme change (D-010), so they may fight for another city in the next match.

### D-015 (2026-12-24) Presentation. Status: ordered by the user for the night, details chosen by Claude
- Context: guards looked medieval everywhere, texts covered the battle, a tournament had no table, and the game was silent.
- Decision: every theme and state has its own guards, always grey and faceless, so nobody takes them for a viewer's unit. The 81 cities keep the medieval guard.
- After a round the winner's giant, the star of the round and the next match are shown; in a tournament the table takes over for the last 4.5 of the 8 seconds. Names are hidden meanwhile.
- The top three stand on medal plates. The more names there are, the wider the area in which units of one viewer share a name, and the smaller the letters. The names on the castles stay free.
- Names look for a place that covers neither a name nor a unit, all in one size and tinted with their side. In a crowd the names of older units fade, but none is left out. Health bars lie at a unit's feet in the colour of its side.
- The name of a viewer whose likes repair a castle shows on its health bar, because VISION wants every action to carry a name.
- Sounds are made by `Tools/Sounds/make.py`, so there are no licences to keep. No music: the streamer picks it, and TikTok can mute music. The volume is in the menu (M).
- Consequences: rules and numbers did not change, apart from the bug fixes of the same day: a unit pushed past the castle walks back, a fallen castle is not repaired, a gift counts at most 10,000 times.

### D-016 (2026-12-24) The game raises its own priority. Status: decided by the user
- Context: with the processor at 100% the build held 43 FPS at normal priority and 60 FPS one step above.
- Decision: a build sets itself to "above normal" at the start and keeps a higher priority somebody already chose. The editor is never raised. `raisePriority` in `GameConfig.asset` turns it off; it is read when the game is built.
- Consequences: other programs on the streamer's PC, OBS included, can get slower while the processor is full. Check OBS for dropped frames on the test stream.

### D-017 (2026-12-24) Everything viewers need stands above the chat. Status: approved by the user, details chosen by Claude
- Context: TikTok covers y 34-129 with chips and about 1180-1875 with gifts and comments, so how to join, the lower castle's health and the top three were hidden (docs/tiktok-live-layout.md).
- Decision: scores and clock in one row at 132-202, how to join at 235, the battle at 268-1200, one switching row at 1206-1274, only scenery below. The three messages are gone, because TikTok shows joins and gifts itself.
- The switching row runs through the gifts of the lower side (6 s), the top three (8 s), the gifts of the upper side (6 s) and "likes repair your castle" (4 s). In a tournament it starts with the stage and the next match (5 s).
- A theme's legal notice stands on the join line, the one place that is never covered.
- During the break a castle that already belongs to the next match shows full health.
- The rules keep their distances. `Stage.FieldY` alone turns a height of the rules into a drawn one, about a quarter closer.
- Consequences: crowds are denser and more names cover each other. TikTok's gift banner still covers the left half of the switching row and part of the lower castle for a moment.
- Measured with the same events before and after (200 a second, about 240 units, single frozen pictures): names without a free place 7 and 0 before, 7 and 13 after (6 and 10 in a second run), of about 200.

## Open work
- When thousands of different viewers send gifts at once, waits stay long even with merging (D-013), because each of them needs a place on the stage: median 100 s at 200 events a second. Not decided whether that needs more.
- On a 1080p display Windows shrinks the 1080x1920 window to 1080x1080, so the stage is only 608x1080 there. Solve it with OBS in milestone 3, because it halves the size of the names.
- Quiet streams (one action every 2 seconds) average 200 seconds and half of the rounds end on the clock. Decide after a real stream shows the true pace.
- Layout for TikTok LIVE (D-017): the positions of TikTok's own controls were measured on pictures. Check them with a phone on a test stream.

## Measurements
- 2026-12-24, load on the rules alone (`dotnet run -c Release --project Tools/LoadTest -- [1-5]`), one tick of 1/60 s, processor at 100% with other projects, so single peaks are not reliable. The mix of events is a guess, because no real stream was recorded.

| Scenario | Events | Median | p99 | Memory | Longest queue |
|---|---|---|---|---|---|
| 500 viewers, 20 events/s, 30 min | 36,000 | 0.02 ms | 0.2 ms | 1 MB | 114 |
| 5,000 viewers, 200 events/s, 10 min | 120,000 | 0.4 ms | 2.3 ms | 3 MB | 31,352 |
| 20,000 viewers, 1,000 events/s, 3 min | 180,000 | 0.7 ms | 7.0 ms | 10 MB | 77,567 |
| 5,000 events in one tick, every 60 s | 62,000 | 0.3 ms | 1.9 ms | 2 MB | 10,888 |
| 50,000 viewers, 50 events/s, 6 hours | 1,080,000 | 0.3 ms | 4.5 ms | 14 MB | 1,314 |

- 2026-12-24, load on the real build, 240 units, processor at 100% with other projects:

| Pass | Normal priority | Above normal priority |
|---|---|---|
| No limit, effects on (3 passes) | 50-63 FPS | 126-155 FPS |
| No limit, effects off (3 passes) | 67-71 FPS | 138-160 FPS |
| Limit 60 | 43 FPS, p95 46 ms | 60 FPS, p95 16.8 ms |
| 200 events/s, limit 60 | 30 FPS | 60 FPS, p95 16.8 ms |
| 1,000 events/s, limit 60 | 25 FPS | 59 FPS, p95 18.9 ms |
| 5,000 events at once, longest frame | 150 ms | 54 ms |

- The four frame-time tests in the editor failed twice that day (p95 64-148 ms in the second run) at the same processor load. They still need a run on an idle machine.
- 2026-12-24, build with merging and tournaments (286 MB), 240 units, above normal priority: limit 60 holds 60 FPS (p95 16.8 ms), also at 200 and 1,000 events a second (p95 17.1 ms); 5,000 events at once make one frame of 35 ms.
- Same day, frame-time tests in the editor, two runs with the processor at 35-83%: the name style in use (Grouped) reached p95 18.2 and 17.5 ms against the limit of 16.7, so it still fails. One of four styles passed in each run, not the same one. A run on an idle machine is still missing.
- Before the fix of the same day the second and third scenario did not finish within 50 seconds: every gift sorted the whole ranking, and the queue was counted unit by unit in every frame.
- 2026-12-24, Windows build, 236-240 units, 120 viewers, grouped names, drawn at 1080x1920, RTX 3060 Laptop, i7-11800H, 15 seconds per pass. Another session was encoding videos, so no run had an idle machine.

| Processor load before and after | Without a limit | With the 60 FPS limit | Frames over 25 ms |
|---|---|---|---|
| 24-38% | 332 FPS, p95 6.9 ms | 60 FPS | 2 of 899 |
| 42-53% | 280 FPS, p95 8.2 ms | 59 FPS | 7 of 892 |
| 48-41% | 188 FPS, p95 11.9 ms | 59 FPS | 8 of 891 |
| 96-100% (themes included) | 96 FPS, p95 20.6 ms | 57 FPS | 32 of 857 |
| 100% (themes included) | 73 FPS, p95 29.6 ms | 46 FPS | 158 of 694 |

- 2026-12-24, low poly pictures, 235-240 units, other projects running. EditMode 57 of 57 and the four scene tests pass. Editor frame time at 52% load before the run, p95: Plain 12.8, Stacked 13.6, Grouped (the default) 14.5 ms; Priority failed its 16.7 ms limit in both runs. Overlapping names in the fullest scene, Grouped: 27 of 122 (26 of 119 with the old shapes).
- Same day, Windows build with the pictures: without a limit 310 FPS, p95 5.9 ms, no frame over 16.7 ms; with the 60 FPS limit 53 FPS, 58 of 790 frames over 25 ms, load 76% before and 100% after. The pictures are not the limit; the 60 FPS pass still has to be repeated on an idle machine.
- The first Windows build let Unity rewrite five settings files in its newer format (render pipeline, volume profile, project and connect settings). Scene, fonts and `GameConfig` did not change, and later builds changed nothing.
- 2026-12-23, frame time with 236-240 units, 120 viewers, 600 frames per style, drawn at 1080x1920 and read back. Editor in batch mode on an RTX 3060 Laptop, not a build; one run per style. The limit for 60 FPS is 16.7 ms and no frame passed it. "Overlapping" counts names without a free spot. The crowd columns are single frozen pictures with 40 viewers.

| Name style | Median | p95 | Max | Overlapping, 120 viewers | 47 units | 121 units | 240 units |
|---|---|---|---|---|---|---|---|
| Plain | 5.4 ms | 7.9 ms | 9.9 ms | 173 of 240 | 25 of 47 | 72 of 121 | 177 of 240 |
| Stacked | 6.2 ms | 8.1 ms | 10.3 ms | 9 of 239 | 0 of 47 | 0 of 121 | 57 of 240 |
| Grouped | 6.1 ms | 8.3 ms | 9.9 ms | 22 of 192 | 0 of 33 | 0 of 67 | 26 of 119 |
| Priority | 6.0 ms | 8.4 ms | 10.1 ms | 62 of 238 | 0 of 47 | 0 of 121 | 76 of 240 |

- 2026-12-23, final numbers of milestone 2, 1600 simulated rounds per row with 40 fake viewers; carried-over units included.

| Sides | Seconds between actions | Larger side wins | Average round | Ends on the clock |
|---|---|---|---|---|
| 23 vs 17 | 0.45 | 59% | 124 s | 15% |
| 23 vs 17 | 1 | 54% | 169 s | 31% |
| 23 vs 17 | 2 | 51% | 200 s | 49% |
| 20 vs 20 | 0.45 | 49% | 136 s | 21% |
| 20 vs 20 | 1 | 48% | 181 s | 39% |
| 20 vs 20 | 2 | 51% | 206 s | 55% |

- Same day, second run by the supervising session, 400 rounds per row, castle health 7500: 23 vs 17 gives the larger side 63% / 55% / 51% and 124 / 171 / 194 s at 0.45 / 1 / 2 seconds between actions; 20 vs 20 stays at 44-51%. With this sample a win rate moves by about 5 points either way (95%), with 1600 rounds by about 2.5. In a busy stream the larger side therefore reads 59-63%, close to the 65% limit.
- Same day, castle health 8500 and otherwise equal, one action per second: 30 vs 10 63%, 12 vs 8 58%, 5 vs 3 66%, 2 vs 1 79%, 60 vs 40 57% for the larger side. One extra giant per round for one side of 20 vs 20 raises its wins to 65-70%, so a big gift keeps its worth.
- 2026-12-23, 600 rounds with 40 fake viewers and no support for the weaker side: blue 307, red 293. Average over 20 other rounds: 31 seconds, far below the 2-3 minute target. Input for milestone 2.
