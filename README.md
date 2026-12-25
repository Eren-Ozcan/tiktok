# Mavi Kırmızı Savaş *(working title)*

A two-sided castle siege that a TikTok LIVE audience plays together. Viewers join the blue or the red side by writing in
the chat, their names appear above the soldiers, likes repair the castle and gifts send in stronger troops. The game runs on
the streamer's PC; the stream shows its window.

<p align="center">
  <img src="docs/readme/battle.jpg" alt="Blue soldiers with viewer names reach the red castle" width="240"/>
  <img src="docs/readme/crowded.jpg" alt="A crowded round with both armies on the field" width="240"/>
  <img src="docs/readme/tournament.jpg" alt="Tournament bracket between Turkish cities" width="240"/>
</p>

*All names in the pictures belong to simulated viewers.*

## How it plays

- **Join** by writing "mavi" or "kırmızı" in the chat.
- **Send troops** with chat messages and gifts; bigger gifts bring bigger units.
- **Repair the castle** with likes.
- **Tournaments** let cities or other groups fight through a bracket.

**Status:** the battle, its balance, several themes and the tournaments work with simulated viewers. It has not been tried
on a real stream yet. The game is in Turkish.

## How it is built

- Unity 6000.3.25f1, 2D URP, Windows, portrait 1080x1920.
- The battle rules are plain C# in `Assets/Scripts/Core`, without Unity references, so thousands of rounds can be simulated
  outside the engine.
- Live events arrive through one interface (`ILiveEventSource`): simulated viewers, or TikFinity over a local WebSocket.
- No accounts and no database.

```sh
# balance: play many rounds without opening Unity
dotnet run -c Release --project Tools/BalanceSim -- rounds=400 every=0.45,1,2 castleHealth=7500

# load on the rules
dotnet run -c Release --project Tools/LoadTest
```

## Documents

| File | Content |
|---|---|
| [`docs/VISION.md`](docs/VISION.md) | What the game is for and what it will never do |
| [`docs/PLAN.md`](docs/PLAN.md) | Milestones, decisions and measurements |
| [`docs/tiktok-live-layout.md`](docs/tiktok-live-layout.md) | Which parts of the screen TikTok covers |

This is an independent project, not affiliated with TikTok or TikFinity.

## Türkçe

TikTok canlı yayın izleyicilerinin yorum, beğeni ve hediyeyle birlikte oynadığı iki taraflı kale kuşatması. Oyun yayıncının
bilgisayarında çalışır. Şu an yalnız sahte izleyicilerle denendi; gerçek yayında henüz denenmedi.
