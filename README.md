# Courtyard Ludo

(Formerly "Ghar Ghar Ludo". The code namespace and folders keep the old name `GharGharLudo`; everything a player sees says Courtyard Ludo.)

An original Ludo game for Android, built in Unity. Two board styles share one rules engine:

- **2D classic:** a flat, readable board with glyph-marked pieces.
- **3D family:** played sideways in a place (Haveli Garden: a stone plaza between four family havelis), or on a table, with a real die, where the four pieces are family figures: Dadaji with his lathi, Papa, Mummy and the Little One crawling on hands and knees. The figures are toy-like stand-ins built from simple shapes until the real character models arrive (Phase 4).

The look is a warm, festive Indian home: a maroon jaali wall, teak and brass, marigold garlands, diyas and rangoli. The painted pieces (buttons, cards, the board, pieces, dice, portraits, effects) are PNGs in `Assets/GharGharLudo/Resources/CourtyardArt`, drawn in code by the scripts in `ludo-game/tools` next to this project and loaded by `Art.cs`. If any piece is missing, the game falls back to the shapes it draws itself. Text uses Baloo 2 (SIL Open Font License, `CourtyardArt/fonts/OFL.txt`). Sounds are still synthesised in code.

Screens: Home, match setup (with 2D/3D board tiles and house-rule switches), rules card, the match, **Our Family** (each member's role and lines, with a button to hear them), and **Dice** (Brass, Sheesham, Rangoli or Diya; every look rolls the same way). Big family moments (a six, being caught, reaching home, winning) play over the board with each member's portrait, line and effect; Short reactions skip the six moment, Off shows none.

## Status

| Phase | What | State |
|---|---|---|
| 1 | Shared rules engine, house rules, computer players, save/resume, tests | Done, 40/40 core tests pass |
| 2 | Playable 2D mode: board, dice, vs computer, pass and play, 2-4 players, lobby, rules card, pause, results, settings | Code complete; type-checked against API stand-ins; **not yet run in Unity** |
| 3 | 3D board, dice and camera with stand-in figures | Code complete; type-checked; **not yet run in Unity** |
| 4 | Real family characters | Dadaji is in, rigged (`dadaji.fbx`: idle, walk, and a confused head-scratch for being captured; no cheer clip yet). Papa and Mummy are made in Tripo and wait for rig and export; Little One still a stand-in |
| 5 | Reactions and sounds with a Full/Short/Off setting | Code complete; type-checked; **not yet run in Unity** |
| 6 | Courtyard Ludo look: painted art, new menus, Our Family and Dice screens, themed 2D and 3D dice, family moments | Code complete; type-checked; **not yet run in Unity** |
| 7 | Goti cut sequence, physics dice roll, five 3D board themes | Rules parts tested (7 new tests); views type-checked; **not yet run in Unity** |
| 8 | Places: Haveli Garden built and baked, 3D played sideways, wins open new places | Unlock rules and the baked board's alignment tested (6 new tests); views type-checked; **not yet run in Unity** |

## Goti cut (capture)

When a goti lands on an opponent's goti on any square that is not a start or star square, the rules engine cuts it
(`LudoRules.ApplyMove`): the cut piece goes to its yard, the cutter gets another roll (house rule "Roll again on capture"),
and the move goes into the match's move history (`MatchState.History`, saved with the match). Each cut carries the square it
happened on and the cut piece's way home (`CaptureInfo.ReturnPath`), so the views never teleport a piece.

Both boards play the same beats (`CaptureTiming`): the attacker crouches and pounces onto the victim, the hit lands with a
burst, sparks, dust, a glow and a small shake, GOTI CUT! slams in over the half of the board away from the cut, the cut
piece is knocked up and back, runs home over every square it had travelled (a tap per square, faster and faster), and drops
into its yard with a bump. Each move has a sequence number; a view plays a move once, and piece taps are ignored while a move
plays, so an animation can never cause a second move or a second cut.

Sounds: `Resources/CourtyardArt/audio` holds the cut's whoosh, hit, GOTI CUT! sting (tabla stroke and ghungroo bells), run-home
tap and yard bump, and the dice clacks, all synthesised for this game (no recorded samples, no licences).

Online play: there is none yet. Everything in the cut comes from the move outcome, and the dice throw comes from the match's
own state (`DiceTumble.SeedFor`), so once moves are sent between phones every player would see the same cut and the same throw.

## Dice roll

`Core.DiceTumble` simulates a real throw (gravity, bounces on the die's corners, friction, rolling) once per roll. The rules
decide the number first; the simulated die's faces are then relabelled by one of the cube's 24 symmetries so that number is on
top, which leaves the motion untouched. The tray shows it through a small 3D stage (`DiceStage`) and the 3D board throws a real
die into the roller's yard, with a shake in the hand first, a clack on every bounce and the painted face popping in at rest.
Reduced motion keeps the old quick flat roll.

## Places (3D)

The 3D board is played in a place, picked on the setup screen. Each place has a settings file in
`Resources/CourtyardArt/places` (`index.txt` sets the order); the unlock rules are in `Core/Places` and are tested.

| Place | Opens | Look today |
| --- | --- | --- |
| Haveli Garden | free | Built: a stone plaza between four domed havelis in the team colours, in a garden |
| Home Table | free | The old Living Room table |
| Monsoon Village | 3 wins | Built: a mud-floored village courtyard between four clay-tiled houses, paddy and palms, in the rain |
| Desert Fort | 7 wins | Not built: shows "arrives in an update" once unlocked |
| Backwater Houseboat | 12 wins | Not built |
| Himalayan Village | 18 wins | Not built |
| Charbagh Palace Garden | 25 wins | The old Royal Palace table, until its place is built |
| Village Mela | 35 wins | Not built |
| Diwali Rooftop | open to all 3 days either side of Diwali; a win there keeps it | The old Diwali Night table |

- **Wins:** every finished match a person wins on this device counts, in 2D or 3D, vs computer or pass and play. A computer winning
  doesn't count, and a results screen shown twice counts once. Progress is kept in PlayerPrefs (`ggl.progress`).
- **Unlock moment:** after a win that opens a place, a card shows it with the win fanfare and offers to play there next.
- **Old saves:** players who picked a 3D theme before places existed keep the place that grew out of it (Royal Palace ->
  Charbagh, Diwali Night -> Diwali Rooftop, Monsoon -> Monsoon Village); saved matches and settings load as before.
- **Sideways:** a 3D match turns the screen to landscape (either way round); every other screen turns freely as before. The
  board fills the screen, players sit in the corners by their yards, the dice tray moves beside whoever is rolling.

### Baked places: how they're built and lit

Each baked place is modelled and lit in Blender by `ludo-game/tools/haveli`: `scene_kit.py` holds the shared parts (the
board, the bake), `haveli_place.py` and `monsoon_place.py` build each place, and `bake_place.py` bakes and exports any of
them. The light is baked there, so **no light baking is needed in Unity**:

- Four groups (board, buildings, garden, ground) are each joined into one mesh with its own 2048 picture. Cycles bakes the
  surface colour, the sunlight and the bounced light into the picture; the game shows it with an unlit material.
- The meshes are in `places/<place>/scene.bytes` (format in `Core/Places/BakedScene.cs`); four draw calls a place.
  Small repeated detail (lattice screens, planters, shutters) gets more of its picture than flat walls, so it stays sharp
  close up. Faces nobody can see (undersides, anything covered) are left out before baking.
- Figures and the die are lit by one directional light matching the baked sun, with no real-time shadows; each figure has a
  soft round shadow under it.
- Haveli Garden's moving touches: butterflies over the flower beds, a jet in each haveli's fountain, marigold petals on the
  breeze, and a garden sound loop (birds and fountains, synthesised).
- Monsoon Village's: light rain round the courtyard (one mesh, one draw call), rings spreading on the puddles, a paper boat
  sailing the front drain, and a rain loop (rain, drips, frogs, far thunder). The rain never falls over the board: it keeps
  outside the plaza square and, in front of the board, to ground level, so pieces, the dice and move highlights read as in
  fine weather. The place file's `rain inner outer alpha` line sets where and how faint; a test keeps it off the board.
- In both places the two buildings nearest the camera stand further out and smaller, so in the sideways view they keep to
  the bottom corners under the player plates. Haveli Garden is about 73,700 triangles, Monsoon Village about 24,300.
- To change a place: edit its `*_place.py` (or `scene_kit.py`), run
  `blender -b -P bake_place.py -- monsoon_place OUTDIR 2048 96`, and copy `scene.bytes` and the four PNGs (`board`,
  `buildings`, `garden`, `ground`) into `Resources/CourtyardArt/places/<place>`. A core test checks that every square a
  piece can stand on sits under it at the right height.
- A new place: a `*_place.py` with `build()`, `light()` and `BOOST`, a settings file in `places/` with its `scene`, `sun`,
  `camera`, `fit`, `fx` and `sound` lines, a thumbnail and a sound loop. The game code needs no change unless the place has a
  new kind of moving detail.

The toy-style family figures are made separately; `docs/toy-figures/README.md` has the pictures, prompts and Tripo settings.

## Music

Four original loops, composed in code by `ludo-game/tools/music/music.py` (no samples, no existing tunes): a tanpura drone,
a bansuri or santoor melody in a raga, a soft santoor pattern and a quiet tabla theka.

| Loop | Plays | Raga and feel |
| --- | --- | --- |
| `music_home` | home and menus, and 3D tables without their own | Khamaj colour, 88 bpm |
| `music_board2d` | 2D matches | Durga, 96 bpm, santoor lead |
| `music_haveli` | Haveli Garden | Bhupali, 76 bpm |
| `music_monsoon` | Monsoon Village | Megh / Malhar colour, slow six-beat dadra |

- A place brings its own loop with a `music <file>` line in its settings file.
- Each loop is exactly periodic (tails wrap to the start, the reverb is circular), so the join is seamless; files are Ogg
  Vorbis, streamed (about 2.1 MB for all four).
- It plays at 0.12 volume, about 34 dB below full scale, well under the effects and each place's ambience. It dips during
  the goti cut, a win and the unlock card.
- Settings has a Music switch separate from Sound effects, saved as `ggl.music` (on when missing, so older saves load as
  before).

## 3D table themes

Courtyard Day, Diwali Night, Royal Palace, Monsoon Garden and Living Room. Four of them now draw the table places above;
Courtyard Day is kept as the fallback when a place's files are missing.
Each is a text file in `Resources/CourtyardArt/themes` (table, board wood and trim, painted top, light, props, lamps, rain or
twinkling lights), generated with the art scripts kept alongside the project files; the preview renders read the same files.

## Opening the project

1. Create a new Unity 6 project (any 2D or 3D template) and close it.
2. Copy `Assets/GharGharLudo` and `Packages/manifest.json` into it (or merge the `dependencies` if you keep the template's manifest; the game needs `com.unity.ugui`).
3. Open the project. A setup step runs once: it creates `Assets/Scenes/Main.unity`, adds it to the build, saves a template material for the 3D board (URP Lit or built-in Standard, whichever your project uses) and sets the Android player settings. You can run it again from **Courtyard Ludo > Set Up Project**. If the 3D board looks pink after you change render pipeline, run **Courtyard Ludo > Refresh 3D Materials**.
4. Open `Assets/Scenes/Main.unity` and press Play. Use the Game view's portrait or landscape phone sizes; both layouts are supported.
5. Android: switch the build target to Android, then **Courtyard Ludo > Build Android APK** (writes `Builds/Android/CourtyardLudo.apk`).

If Unity says Active Input Handling was set to Both, let it restart; the Android back button uses the classic input class.

## Layout

```
Assets/GharGharLudo/
  Core/        Pure C# rules, board map and computer players. No Unity references (noEngineReferences).
    Board/       Board.cs: positions, routes, safe squares, the 15 x 15 grid map both views use.
    Rules/       RuleConfig (presets and house rules), MatchState (save/resume), LudoRules (roll, move, capture, finish).
    AI/          LudoAi: Easy, Normal, Hard.
  Runtime/     Unity side.
    App/         GameBootstrap, AppFlow (screens), MatchDriver (turn pacing), MatchSetup, GameSettings, IBoardView.
    Board2D/     Board2DView (flat board), DiceView2D.
    Characters/  CharacterLibrary (models and clips by id), ModelAnimator (plays clips without an Animator Controller).
    Board3D/     Board3DView (camera renders into the HUD's board area), BoardPainter (board top texture),
                 Dice3D (die that lands with the rolled face up), FamilyFigures (stand-in figures and their motion),
                 MeshFactory, Materials3D.
    UI/          Ui factory, Palette (blueprint tokens), Sprites (procedural), MatchHud, SafeArea.
    Audio/       SoundBank (synthesised sounds).
  Editor/      ProjectSetup (scene, player settings, APK build), CharacterImporter (Tripo FBX import and library).
  Characters/  Character models: rigged FBX files, or unrigged GLB files (dadaji.fbx is here).
CoreTests/     Console test runner for Core: `dotnet run -c Release` (needs the .NET 8 SDK, no Unity).
```

## Rules

Defaults follow traditional Indian Ludo as the popular apps play it. Each match starts with a rules card listing exactly what's in play.

- A 6 brings a piece out onto its start square.
- Extra roll for a 6, a capture or bringing a piece home. Three 6s in a row end the turn (earlier moves stand). A 6 with no possible move still rolls again.
- Start squares and star squares (8 steps after each start) are safe.
- Landing on an opponent sends it back to base. With walls off, two opponent pieces on one square are both captured.
- Exact roll needed to reach home. First to bring all four home wins; the others play on for places.

House-rule switches: walls (a pair can't be passed or landed on), come out on a 1, star squares safe, roll again on capture, roll again at home, three 6s end turn.

**Quick** preset: two pieces start out, a player's home lane opens only after their first capture (until then pieces keep circling), and the first piece home wins.

## Real character models (Phase 4)

The figures are made in Tripo (see `tripo-pack/TRIPO_GUIDE.md` next to this project). To add one, put `dadaji.fbx`, `papa.fbx`, `mummy.fbx` or `little-one.fbx` in `Assets/GharGharLudo/Characters/`. The importer sets a Generic rig and looping idle and walk clips, then rebuilds `Resources/GharGharLudoCharacters/CharacterLibrary` (also **Courtyard Ludo > Rebuild Character Library**). On the 3D board, each model is scaled to its stand-in's height, stood on the coloured plinth, and plays its idle, walk, happy and sad clips, found by name. The Little One is a crawling-pose model with no rig, moved by the game's own crawl motion. A character without a model keeps its stand-in.

An unrigged `.glb` straight from Tripo works too, through Unity's glTFast package (added to `Packages/manifest.json`, so Unity downloads it when the project opens). It has no skeleton or clips, so the figure glides square to square with the board's bob, lean and sway instead of a real walk. Rig it in Tripo and drop in the `.fbx` with the same name, and the FBX is used instead.

`dadaji.fbx` was rigged with fal's Meshy rigging and then adjusted here: his lathi is bound to his right hand and that arm is held still in every clip, so the stick stays straight in his hand while he walks. Its clips are `idle` (his original standing pose), `walk` (in place; the board moves him) and `sad_confused_scratch` (used when he is captured). With no cheer clip, his happy moments use the idle pose plus the board's bounce.

## Character reactions

After a capture, a piece reaching home, a finish or (on Full) a 6, the pieces involved react: Dadaji raises his lathi, Mummy twirls, Papa sways, and the Little One rears up to clap. When the Little One is captured it says "uh-oh" and sits back in a pout, shaking its head; it never cries.

- **Full:** every moment, about 1.4 seconds, with a second voice beat (the Little One's pout).
- **Short:** only the single most important moment, about 0.6 seconds.
- **Off:** no reactions or voices.

Reactions run alongside the match and never delay a turn. Every voice line also shows as a caption above the dice. The voices are synthesised placeholders; recorded voice lines can replace them later without code changes beyond `VoiceSynth`.

## Computer players

- **Easy** moves at random about half the time.
- **Normal** weighs captures, safe squares, entering, getting home and the danger to the piece it moves.
- **Hard** adds the risk to every piece and the opponents' progress. In tests Normal beats Easy 91% of the time and Hard beats Normal 55%.

Computer players never see future dice.

## Fairness

Dice values come from a seeded generator inside the rules engine, never from animation. The dice tray shows the most recent rolls. Saved matches store the generator state, so a resumed game continues exactly.

## Not verified yet

Places (phase 8): the Haveli Garden pictures were checked by rendering the exported meshes back in Blender as the game draws them,
not in Unity. Check in Unity: that the Unlit and BlobShadow templates exist (Courtyard Ludo > Set Up Project, which runs by itself
once after this update), that the baked colours look the same on a phone (sRGB, ASTC 6x6), the figures' brightness next to the
baked plaza (the `sun` line in `places/haveli.txt`), the landscape layout on short and tall phones, that the screen turns back
upright after a 3D match, and frame rate on a mid-range phone (target 60).

Nothing has been opened in Unity or run on a phone. The goti cut, dice and theme previews were drawn from the code's numbers
(2D with the screen emulator, 3D in Blender), not recorded in Unity. Things most likely to need tuning in Unity: the dice stage's
transparent render texture and layer 30 (used so its light touches only the die), the theme lights' brightness under URP, and
the alpha-cutout material for rangoli and puddle pictures. The Unity-facing code was compiled against hand-written stand-ins for the Unity API, which catches typos and type errors but not layout, look or runtime behaviour. Expect a round of fixes after the first open in Unity. The new screens were checked only as pictures drawn from the same layout numbers, not in Unity. The family portraits for Papa, Mummy and the Little One show their stand-ins and need redrawing once their models arrive.
