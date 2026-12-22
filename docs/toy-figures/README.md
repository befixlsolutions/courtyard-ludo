# Making the four toy figures for 3D mode

The 3D board's pieces are our family: Dadaji, Papa, Mummy and the Little One, as small toy figures dressed in the team's colour. Until the real models arrive, the game uses simple stand-ins built from basic shapes. This guide is everything needed to make the real ones in Tripo, one character at a time. Start with Dadaji: once he looks right on the board, the other three follow the same steps.

## The look

- **Style:** a smooth vinyl toy, like a collectible figure. Big head (about a third of the height), short limbs, rounded shapes, soft satin shine, simple friendly face with dot eyes. No fine wrinkles or realistic skin.
- **Clothes in plain light grey.** Every character is made once, with the clothes that carry the team colour in a flat light grey (about #A3A8AF). The game turns that grey into red, green, yellow or blue for each team, so one model serves all four teams. Skin, hair, glasses, jewellery, shoes and Dadaji's lathi keep their own colours.
- **Size on the board:** an adult stands about one board square tall; the Little One is about 0.42 of a square high, crawling.

The pictures beside this guide (`dadaji-proportions.png`, `papa-proportions.png`, `mummy-proportions.png`, `little-one-proportions.png`) show each stand-in from the front, three-quarter and side in the grey clothes. Use them for proportions and which parts are grey, not for the finish: the real figures should look like finished toys.

## Step 1: make a game-pose picture for each character

Tripo builds the best model from one clean, full-body picture in a relaxed A-pose. Make it with the image tool you used for the family portraits (ChatGPT or Flux). Attach the character's portrait from `tripo-pack/references/` and the proportions picture from this folder, then paste the prompt.

Check that the picture shows the whole body, head to feet, on a plain light background, with nothing else in it.

### Dadaji

> A collectible vinyl toy figure of the attached grandfather: same face, silver side hair and bald top, round gold glasses, big white moustache, a gentle smile. Chunky toy proportions like the attached grey figure: head about a third of the height, short arms and legs, smooth rounded shapes, soft satin finish. He wears a long kurta and a small waistcoat in plain flat light grey (#A3A8AF), cream pyjama, brown sandals, and holds a plain wooden walking stick upright in his right hand with its tip on the ground a little to his side, not touching his legs. Standing straight, facing the camera, relaxed A-pose with the left arm slightly away from the body, feet slightly apart. Full body, head to toe, plain light cream background, no shadow, no other objects, no text.

### Papa

> A collectible vinyl toy figure of the attached father: same face, neat black hair, short moustache, friendly smile. Chunky toy proportions like the attached grey figure: head about a third of the height, short arms and legs, smooth rounded shapes, soft satin finish. He wears a kurta in plain flat light grey (#A3A8AF) with a small gold button strip, lighter grey pyjama, brown shoes. Standing straight, facing the camera, relaxed A-pose with both arms slightly away from the body and open hands, feet slightly apart. Full body, head to toe, plain light cream background, no shadow, no other objects, no text.

### Mummy

> A collectible vinyl toy figure of the attached mother: same face, dark hair in a bun, small red bindi, gold earrings and bangles, warm smile. Chunky toy proportions like the attached grey figure: head about a third of the height, short arms, smooth rounded shapes, soft satin finish. She wears a saree and blouse in plain flat light grey (#A3A8AF) with a gold border at the hem; the pleats fall straight down and the pallu hangs over her left shoulder behind her arm. Standing straight, facing the camera, relaxed A-pose with both arms slightly away from the body and open hands. Full body, head to toe, plain light cream background, no shadow, no other objects, no text.

### The Little One

> A collectible vinyl toy figure of the attached toddler: same chubby face, messy black hair, big round eyes, happy smile. Chunky toy proportions like the attached grey figure, smooth rounded shapes, soft satin finish. Wears a romper in plain flat light grey (#A3A8AF) and white socks. Crawling on hands and knees, seen from the front three-quarter angle, head up looking at the camera, both hands flat on the ground, a clear gap between the arms and between the knees. Full body, plain light cream background, no shadow, no other objects, no text.

## Step 2: make each model in Tripo

1. **Create a model from an image** and upload the game-pose picture.
2. **Settings:**
   - Texture: **on**. PBR: **off** (the board lights the figures simply; a plain colour texture is enough).
   - Face limit or polycount: **about 4,000 faces** if Tripo offers it. Sixteen figures stand on the board at once, so 4,000 each keeps a mid-range phone at 60 frames a second. If Tripo has no limit setting, export as it comes and I'll reduce it.
   - Texture size: **1024** if offered.
3. **Look at it from all sides.** If the face or hands look melted, or grey has spread onto the skin, regenerate once. If it's still wrong, send a screenshot.
4. **Rig it** (not the Little One):
   - Model type: **Humanoid**. Unity imports it as a plain skeleton, which is cheaper on phones.
   - Add these animations from Tripo's library, searching by name, or the closest match:
     - **Idle**: a calm standing breath
     - **Walk**: a normal walk, not a run (for Dadaji an old-man walk if there is one)
     - **Cheer** (or Clap, Victory, Jump): for a six, getting home and winning
     - **Sad** (or Defeated, Disappointed): after being cut
     - **Fall** (or Knocked Down, Hit Reaction): the moment a goti is cut. Optional; without it the game tips the figure over itself.
   - Play each one and check elbows, knees, the saree and the lathi.
5. **Export:**
   - Format: **FBX**
   - Export skeleton: **on** (off for the Little One)
   - Animations: **all of them**
   - Bottom-center pivot: **on**
   - File name exactly: `dadaji.fbx`, `papa.fbx`, `mummy.fbx` or `little-one.fbx`
6. **Send the FBX** in our chat. Any character without a model keeps its stand-in, so they can arrive one at a time.

The Little One isn't rigged because Tripo's animations are for standing characters. The game rocks and bobs the crawling model itself, tips it back into a pout when it's cut and bounces it when it's happy.

## Step 3: in the game

When a model arrives I put it in `Assets/GharGharLudo/Characters/`. Unity imports it with a Generic rig and adds it to the Character Library by itself. Two things are added to the game with the first model, because they need a real model to check against:

- **Team colour:** the game copies the model's picture once per team at load time and turns the light-grey clothes into that team's colour, keeping the shading. Skin, hair and accessories stay as they are.
- **Size and facing:** each figure is scaled to its board height (1.0 square for adults, 0.42 for the Little One). If one faces backwards, the Character Library's Yaw Offset turns it round.

## Before release: Tripo's licence

Tripo's own help pages say this, checked on 22 Dec 2026:

- On the **free plan**, models are public, can't be used commercially, and Tripo keeps all rights to them ([Free plan](https://www.tripo3d.ai/help/billing/free-plan-features-and-trial-information), [Using Tripo models commercially](https://www.tripo3d.ai/help/privacy-policy/how-to-use-tripo-models-commercially)).
- On a **paid plan**, you hold the rights to your models and can use them commercially, and Tripo doesn't train on them. Tripo still gets a licence to use and display your content.

So free-plan figures are fine for trying the look, but they can't ship in a released game. Before release, make the final four on a paid plan (one month is enough to make and export them), and read Tripo's current terms when you subscribe, since the help pages are only a summary. Dadaji's earlier free-plan model needs the same treatment.
