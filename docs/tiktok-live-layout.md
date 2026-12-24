# What TikTok LIVE draws over the stream

Researched 2026-12-24 for the empty band at the bottom of the stage. Coordinates are stage pixels (1080x1920, y down).
TikTok publishes no pixel sizes for LIVE. The numbers below were measured by eye on two pictures (about 10 px accurate) and must be checked with a phone during a real test stream.

## Sources
1. TikTok LIVE Studio help, "Use Screen-adaptation", updated 2026-04-09: https://www.tiktok.com/live/studio/help/article/Enhance-visuals/screen-adaptation?lang=en
   Official. Shows a portrait stream on a 955x2058 phone, once as "Fit to screen" and once as "Fill screen". Recommends fit for gaming content.
2. Phone screenshot of a real gaming stream, Android, 2024: https://static1.anpoimages.com/wordpress/wp-content/uploads/2024/05/tiktok-live-creator-gift-1.jpg
3. Kloot, estimates for LIVE: top 12%, bottom 36% (from y 1230), right 12%: https://kloot.gg/free-tools/vertical-safe-zones
4. Padcraft, "bottom third" for comments, gifts and input: https://padcraft.shop/vertical-streams

Safe zone tables for ordinary TikTok videos and ads (320-670 px at the bottom) are not about LIVE and were not used.

## Fit to screen (use this one)
| Part of TikTok | Source 1 | Source 2 | What lay there before D-017 |
|---|---|---|---|
| Streamer, follow, viewers, close | above y 20 | above y 35 | nothing |
| Ranking and event chips | 34-101 | 63-129 | upper half of the score panels |
| Treasure box, not always there | 117-227, x 36-146 | not shown | left score panel |
| Gift banner with combo | 1136-1246, x 36-570 | not shown | field in front of the lower castle |
| Comments | 1280-1875, the oldest fade out | 1180-1826, up to x 1020 | lower castle and its health bar, how to join, top three, messages |
| Comment box, rose, gift, share | below the picture | from y 1880 | nothing |

## Fill screen
A phone this tall cuts about 94 px from the left and from the right, the chips move to 203-258 and the comment box covers about 1756-1839. Too much of the stage is lost.

## Consequences for the old layout
- The empty band (1764-1920) lies under the newest comment. Nothing useful can be shown there.
- The line that tells viewers what to write lies under the comments, and so do the top three and the last messages.
- TikTok itself lists who joined and shows gifts, so the three messages at the bottom repeat it.
- The lower side is at a disadvantage: its castle health is covered, the upper one is not.

## How the halay games do it
Halay streams are ready-made games in which every commenter becomes a dancer. These are pictures and statements of the sellers, not captures of a running stream.
- Indra Halay (https://tiktok.indra.com.tr/oyunlar/halay): nothing above y 150; score, time and top three at 150-360; dancers at about 550-1110; three gifts with their effect at about 1180-1260; "write halay to join" at about 1300; from about 1320 down only the dark floor, 31% of the picture. The seller says the texts stay outside TikTok's comments and buttons, and offers a safe area switch to check it.
- TikGo (https://www.tikgo.tr/): says the play area sits in the middle, so the icons above and the chat below do not cover it. The join line is at the top.
- TikLive Games Horon & Halay (https://tiklivegames.io/game/horon-tiktok-live-game): the counterexample. Its join line is at about 1810, under the comments by the measurements above.
- tiktokoyunlari.com Halay (https://tiktokoyunlari.com/oyun/halay-tiktok-oyunu): a landscape picture, 1920x1080, so not comparable.

This speaks for proposal A: the best match keeps the whole game above the chat and leaves the lower third empty.
Idea taken from it: the row right above the chat could switch between the top three and what each gift brings (1, 5, 20, 100 coins).

## Not verified
Hearts on the right edge (only source 3), phones with a 16:9 screen, tablets, the open keyboard, the size of the comments during a busy stream, the Turkish version of the app.

## Proposals (the user chose A with the switching row on 2026-12-24; built as D-017 in PLAN.md)
Picture: `Screenshots/tiktok-live-layout-draft.png` (local). In both, the area under the comments holds only scenery.
- A: scores in one row at 132-202, how to join under it, the whole battle between 268 and about 1200. Rules stay; only the drawn distance between the castles shrinks by about a third, so crowds get denser.
- B: the same two rows at the top, battle unchanged. The lower castle's health stays under the comments and the top three have no place.
