# Mavi Kırmızı Savaş

Two-sided castle siege that a TikTok LIVE audience plays through chat, likes and gifts. Runs on the
streamer's PC; OBS or TikTok LIVE Studio captures the window. Brief: `mavi-kirmizi-savas.md` (Turkish).
`mavi-kirmizi-savas.html` is the working prototype: a reference for rules and numbers, not code to translate.

## Vision (summary; full text in docs/VISION.md)
Pillars, in priority order: 1) "That's me on the screen" 2) "We can still turn this around" 3) "My side" 4) "I get it"
Never (for now): RPG mode; accounts or a database; a mobile version or any viewer install; other streaming platforms.
Read docs/VISION.md before designing a new feature or a pillar-related change.
Stop and ask the user when a task conflicts with a firm item or the Never list.
Never edit VISION.md without the user's approval; update this summary in the same step.

## Oyun kimliği (taslak, kullanıcı onayı bekliyor)
- Platform: PC (Windows, Steam dışı)
- Tür: STREAM; alt tür: iki taraflı kale kuşatması
- Kitle: TikTok canlı yayın izleyicisi; dil: Türkçe
- Giriş: izleyici yorum, beğeni, hediye; yayıncı yalnız test paneli (H)
- Çevrimiçi: olaylar yerel WebSocket'ten (TikFinity); hesap yok, kayıt yok
- Görsel yön: 2D, dikey 1080x1920

## Code map
- `Assets/Scripts/Core`: battle rules in plain C#, no Unity references, so rounds can be simulated faster than real time.
- `Assets/Scripts/Game`: Unity side (runner, pooled views, HUD, test panel).
- `Assets/Settings/GameConfig.asset`: every balance number.
- Scene coordinates are the prototype's: 1080x1920 pixels, y grows downwards. Only `Stage` converts to world units.

## Commands (Unity 6000.3.25f1; close the editor for this project first)
- Tests: `Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode|PlayMode -testResults TestResults/x.xml -logFile Logs/x.log`
- PlayMode tests render screenshots into `Screenshots/`, so do not pass `-nographics`.
- Try balance numbers in seconds, without Unity: `dotnet run -c Release --project Tools/BalanceSim -- rounds=400 every=0.45,1,2 castleHealth=7500`. Keep the defaults in `GameRules.cs` and `GameConfig.asset` equal.
- Load on the rules: `dotnet run -c Release --project Tools/LoadTest -- [1-6] [merge limit, 0 = off]`; load on a build: `MaviKirmiziSavas.exe -measure report.txt`.
- Theme pictures: `python Tools/ArtRender/render.py [theme]` (first two themes), `cups.py [States|Cities] [look]` (tournaments) or `more_themes.py [theme] --sheet Screenshots/sheet.png` writes `Assets/Art/<theme>/`; the next command links new files to the theme.
- Sounds: `python Tools/Sounds/make.py` writes `Assets/Audio/*.wav`.
- Rebuild scene and config if missing: `-executeMethod MaviKirmizi.EditorTools.ProjectSetup.Run -quit`

## Store images
Never commit them here: local `docs/store-assets-originals/` (ignored) and the private `pictures` repository.
