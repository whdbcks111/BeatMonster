# 마을에서 검은 성까지 쓴 그림

[보스 기술 도감](../../../docs/design/journey.html)에서 어떤 그림이 함께 움직이는지 볼 수 있다. 원화 서른아홉 장은 내장 이미지 생성 도구로 만든 시트다. [보스 원화](../BossSheets/README.md), [졸라맨 동작](../../../docs/design/posing.md)과 따로 관리한다. [기술별 투사체](Skills.md)에서 새로 그린 89장의 이름과 원화 생성 지시문을 볼 수 있다.

[가져오기 도구](../import-journey.cjs)는 시트에서 283장을 분리하고 폐광에서 두 번째로 베는 [붉은 심](CogCore.svg)을 더해 284장을 내보낸다. [게임용 그림](../../../Assets/Resources/BeatArt/Journey/)에는 별도 파일인 [왕좌의 종](../../../Assets/Resources/BeatArt/Journey/Chime.png)까지 285장이 있다. Node.js에서 `pngjs`와 `sharp`를 찾을 수 있게 설정하고 저장소 루트에서 `node Tools/Art/import-journey.cjs --out 새폴더`를 실행한다. 보스 자세와 탄은 [게임의 캔버스 규격](../../../docs/design/stage-art.md#보스와-탄막을-다시-그릴-때)에 맞춰 여백을 더한다. 원화를 교체할 때는 같은 이름의 PNG와 나란히 비교하고 Unity의 기존 메타 파일을 보존한다.

한 맵만 고칠 때는 [무대에서 그림을 꺼낸다](../../../docs/design/stage-art.md). 사슬 몸통은 `Chain`, 이음쇠는 `Cuff`, 끝은 `Weight`다. 방패에는 멀쩡할 때와 금이 갈 때, 깨지기 직전의 그림과 부서진 조각이 따로 있다.

## 돌진과 반격을 그릴 때

[보스 목록](../BossSheets/README.md)에서 고칠 보스를 찾는다. 몸으로 돌진하는 보스는 제자리의 자세와 검에 닿는 자세를 같이 본다. 브루노의 평소 화살은 `ScoutArrow`다. 진군 신호에는 `MarchVane`과 `MarchHammer`가, 두 발씩 엇갈릴 때는 `EchoFletch`와 `HeavyBolt`가 날아온다. 엄니를 낮추고 달려들 때는 `TuskRush` 한 장에 몸과 엄니가 함께 들어간다.

| 원화 | 분리한 파일명 |
| --- | --- |
| [Charge.png](Charge.png) | `ShieldDash`, `DrakeDive`, `TuskRush`, `OwlSwoop` |
| [Company.png](Company.png) | `BowReady`, `BowDraw`, `BowLoose`, `KnightRest`, `Rack`, `Lookout`, `TallGlass` |
| [RoyalGuard.png](RoyalGuard.png) | `KnightAim`, `KnightThrust`, `KnightCharge`, `KnightFall` |
| [Aftermath.png](Aftermath.png) | `RoundStone`, `BrokenBell`, `HearthAsh`, `HearthEmber` |
| [Clash.png](Clash.png) | `FistPress`, `MushroomLunge`, `ShieldRam`, `MirrorLunge` |
| [CampShots.png](CampShots.png) | `ScoutArrow`, `HeavyBolt`, `PracticeBall`, `Cocoon`, `SilkTie`, `HookSting`, `Ember`, `FoxFlame`, `FireStream` |
| [ForcesFlat.png](ForcesFlat.png) | `BriarSpike`, `SeedShell`, `Taproot`, `Skipper`, `RiverCrest`, `DoubleWave`, `Torrent`, `BladeWind`, `ShadeEdge` |
| [Works.png](Works.png) | `Thunderbolt`, `MoonGust`, `Resonance`, `StoneChunk`, `Crusher`, `OreBit`, `SteelPin`, `CoalPan`, `Clamp` |
| [Crossings.png](Crossings.png) | `River`, `Pier`, `Deck`, `Thicket` |
| [Battalion.png](Battalion.png) | `GlassEdge`, `TwinShard`, `Rake`, `BarbWeb`, `TetherPoint`, `RoyalArrow`, `WallBolt`, `WindCurl`, `SealEcho` |
| [Maneuvers.png](Maneuvers.png) | `OwlRest`, `OwlWind`, `OwlFlap`, `SpiderRest`, `SpiderWind`, `SpiderSpit`, `Smash`, `Dig`, `SpreadWings` |

## 이전 시트 열일곱 장

12번부터 15번까지는 보스의 무기와 준비에 쓰는 도구다. 한 발을 고칠 때도 준비 자세에서 보이는 도구와 비행 중에 보이는 무기를 같이 확인한다. 예를 들어 밤송이는 `Chestnut`, 새총은 `Sling`이다. 주머니가 터지기 전부터 보이는 작은 무기에는 갈라진 뒤의 그림을 그대로 쓴다. 불꽃 두 기술은 직접 배치할 수 있도록 4번에 남겨 두었다.

<details>
<summary>1. 풍차 마을부터 버섯 숲까지</summary>

[journeyP1.png](journeyP1.png)

```text
Create ONE production 2D sprite atlas, a square transparent PNG for a small original side-scrolling rhythm RPG. Layout exactly TWO columns by TWO rows with four isolated, extra-wide, low-profile panorama cutouts. Keep entire four motifs within their quadrants, centered at 25/75% X and 25/75% Y with ample clear padding including a wholly transparent cross along x=50% and y=50%. Each motif a wide mound 2.4x wider than high, with a nearly level grassy or rocky base and sloping tips on both sides. Strictly SIDE elevation, flat front-facing, no isometric angle. These are distant scenery, NOT items or floating islands: no underside, no cliff cross section, no foreground, no ground path, no water extending beyond shape. Include a few gentle overlapping forms, broad and simple so they read very small. Hand painted like a warm, modest hand-inked old-school 2D RPG. Softly uneven dark teal or muted brown ink lines of varying weight, charming slightly wonky silhouettes, flat gouache colors with one or two simple cel-shadow shapes and occasional delicate dry-brush strokes. Keep value changes soft and lighter toward the distance. Avoid shiny 3D, heavy black borders, vectors with rigid geometric shapes, excessive tiny details, bloom and particle effects. No character, no monster, no human, no lettering, no border, no panel. NO sky, no clouds or sun, no rectangle behind, no solid-color backdrop, no drop shadows. Genuine transparent clear-cut alpha around each silhouette. Every quadrant is one connected scenic cluster. All tips and tops fully in frame.
The opening province of an earnest classic medieval fantasy RPG on a bright spring morning. A palette of leafy yellow greens, honey thatch, off-white clay, peach-red roof tiles, sage blue shadows. Upper left: a little rustic farm village, 3 low timbered cottages, one small windmill on the hill toward the left, fence posts, apple trees and grass. Upper right: a single arched old stone footbridge leading toward one riverside water mill with a big wooden wheel, with drooping willow and reed clumps at its feet. Lower left: low orchard on a hill, an old gnarled apple tree beside a low mossy stone wall, rustic beehive, daisies and red poppies. Lower right: a grove of overlapping sturdy forest trees with thick trunks, a few oversized broad rusty red mushrooms with cream spots, and ferns. Four completely separate natural clusters. Nothing tall crosses the central gap.
```

</details>

### 16. 성 밖 야영지의 네 장소

[journeyP4.png](journeyP4.png)의 첫 줄은 군영 초소와 깃발 공방, 둘째 줄은 봉화대와 도개교다. 파일명은 차례로 `Outpost`, `Workshop`, `Beacon`, `Drawbridge`다.

### 17. 야영지의 탄과 도구

[camp.png](camp.png)는 초기 야영지의 그림이다. 지금은 화살과 독침, 불씨를 `CampShots.png`에서 가져온다. 왼쪽에서 오른쪽 순서다. [긴 방어용 원화](../BossSheets/Heavy.png)는 따로 있다.

| 보스 | 첫 번째 | 두 번째 | 세 번째 | 네 번째 |
|---|---|---|---|---|
| 북잡이 멧돼지 | Cymbal | Drumstick | ClashPair | WarDrum |
| 재봉사 거미 | Yarn | Needle | SilkBow | Bobbin |
| 봉화지기 여우 | Lantern | Swallow | Maple | NightLamp |
| 공성 거북 | RedBolt | IronBall | RopeKnot | Winch |

<details>
<summary>2. 나루터부터 산길까지</summary>

[journeyP2.png](journeyP2.png)

```text
Create ONE production 2D sprite atlas, a square transparent PNG for a small original side-scrolling rhythm RPG. Layout exactly TWO columns by TWO rows with four isolated, extra-wide, low-profile panorama cutouts. Keep entire four motifs within their quadrants, centered at 25/75% X and 25/75% Y with ample clear padding including a wholly transparent cross along x=50% and y=50%. Each motif a wide mound 2.4x wider than high, with a nearly level grassy or rocky base and sloping tips on both sides. Strictly SIDE elevation, flat front-facing, no isometric angle. These are distant scenery, NOT items or floating islands: no underside, no cliff cross section, no foreground, no ground path, no water extending beyond shape. Include a few gentle overlapping forms, broad and simple so they read very small. Hand painted like a warm, modest hand-inked old-school 2D RPG. Softly uneven dark teal or muted brown ink lines of varying weight, charming slightly wonky silhouettes, flat gouache colors with one or two simple cel-shadow shapes and occasional delicate dry-brush strokes. Keep value changes soft and lighter toward the distance. Avoid shiny 3D, heavy black borders, vectors with rigid geometric shapes, excessive tiny details, bloom and particle effects. No character, no monster, no human, no lettering, no border, no panel. NO sky, no clouds or sun, no rectangle behind, no solid-color backdrop, no drop shadows. Genuine transparent clear-cut alpha around each silhouette. Every quadrant is one connected scenic cluster. All tips and tops fully in frame.
The rugged mountain crossing of the same earnest medieval fantasy RPG. Earthy slate-blue rock with moss, deep forest greens and warmer amber accents, clear daylight with cool shadows. Upper left: a low lakeside rocky islet with drooping evergreen trees and tiny rustic fishing hut with a dock just over the rocky edge, with the curved peaks of two pale green mountains behind. Upper right: completely different, an ancient broken grey stone viaduct beside the remains of a ruined watchtower on a moss covered ledge, two sparse pines. Lower left: an old abandoned dwarven mine entrance built into angular rocks, slanted wooden support beams and warm lanterns, a single tilted ore cart on a short track. Lower right: storm-dark craggy mountain pass with low windswept pine on the left, chipped runic standing stones, sparse grass bent by wind. A very small distant stone castle with crimson spires at the right end of the ridge. Four separate wide landscape silhouettes.
```

</details>

<details>
<summary>3. 성문부터 왕좌까지</summary>

[journeyP3.png](journeyP3.png)

```text
Create ONE production 2D sprite atlas, a square transparent PNG for a small original side-scrolling rhythm RPG. Layout exactly TWO columns by TWO rows with four isolated, extra-wide, low-profile panorama cutouts. Keep entire four motifs within their quadrants, centered at 25/75% X and 25/75% Y with ample clear padding including a wholly transparent cross along x=50% and y=50%. Each motif a wide mound 2.4x wider than high, with a nearly level grassy or rocky base and sloping tips on both sides. Strictly SIDE elevation, flat front-facing, no isometric angle. These are distant scenery, NOT items or floating islands: no underside, no cliff cross section, no foreground, no ground path, no water extending beyond shape. Include a few gentle overlapping forms, broad and simple so they read very small. Hand painted like a warm, modest hand-inked old-school 2D RPG. Softly uneven dark teal or muted brown ink lines of varying weight, charming slightly wonky silhouettes, flat gouache colors with one or two simple cel-shadow shapes and occasional delicate dry-brush strokes. Keep value changes soft and lighter toward the distance. Avoid shiny 3D, heavy black borders, vectors with rigid geometric shapes, excessive tiny details, bloom and particle effects. No character, no monster, no human, no lettering, no border, no panel. NO sky, no clouds or sun, no rectangle behind, no solid-color backdrop, no drop shadows. Genuine transparent clear-cut alpha around each silhouette. Every quadrant is one connected scenic cluster. All tips and tops fully in frame.
The end of a medieval journey, a once magnificent old stone castle behind a dark forest. Faded crimson cloth, dark blue indigo slates, muted violet grey sandstone, ivy, cool dusty blue shadows, a few amber lights. Broad readable forms, restrained hand painted two-tone lighting. Upper left: a fortress entrance flanked by two thick round towers with pointy blue slate roofs, low crumbling battlements to the sides, large portcullis and a faded small red pennant. Upper right: a moonlit overgrown castle garden with a statue of a winged knight in the center, two cypresses, broken cloister arches, small white roses. Lower left: a gothic gallery, three old arched amethyst mirrors between fluted pillars on a low platform, a pair of draped curtains hanging from stone frames. Lower right: empty medieval throne with a faded crimson seat on three long low steps, torn scarlet banners on columns flanking it, pointed headpiece, two braziers with small golden flames, no figure seated. No floor projection, no sky outside any of the four objects.
```

</details>

<details>
<summary>4. 불꽃과 마법탄</summary>

[magic.png](magic.png)

```text
Create one production-ready square transparent PNG sprite atlas, EXACTLY 3 COLUMNS x 3 ROWS, NINE SEPARATE sprite cutouts. Each sprite occupies its own perfectly equal square cell, centered at x=16.67%,50%,83.33%, y=16.67%,50%,83.33%. Keep 12% inner empty padding to each cell edge. The nine objects never touch, all centered, same scale, no marks or shadows or background anywhere else. Fully transparent alpha all around. A classic hand-drawn colorful 2D fantasy action RPG, thick dark navy slightly uneven pen outline, confident round taper, strong two-tone cel shadows, gouache fill and a single compact glint. Every sprite must have a very bold, immediately recognizable silhouette when shrunk to 40 pixels. No fussy bits, no text, no numbers, no faces, no emoticons, no UI, no border, no tiles, no circle surrounds, no 3D. Draw thick big solid energetic forms. No isolated disconnected details or detached particles. Full side-on orthographic side scroller view. These are dangerous RPG projectiles traveling FROM THE RIGHT TOWARD THE LEFT. No surrounding glow, no auras.
Draw magical missile cores. Compact plump round silhouette, diameter at least 75 percent of the width. Every one has a large round leading mass at LEFT and one or two short tapered flame flicks sweeping to the RIGHT horizontally and visibly attached to the round head. Distinct from each other. 
Row 1 left to right: iconic hot red-orange fireball with pearly yellow-hot core and fiery red sweep, translucent lime green slime glob with swirling gel inside and a short glossy gooey comet tail, crimson-red spiked seed pod with three golden prickles and a short forked trailing leaf-green flame.
Row 2: bright orange molten lava boulder with charcoal fractures on leading rim and trailing red flames, frothy aqua water sphere swept by a curling blue wave and foam crest, sun-yellow lightning ball edged with sharp orange electric strokes.
Row 3: white-hot ghost fire comet with a sky-blue center and indigo trailing edges, very distinct violet double fireball consisting of TWO pale lilac cores one directly ABOVE the other welded into one purple flame with a prominent luminous magenta crack running horizontally down the middle like a seam, ruby-red crystal orb encased in two gold metal half shells with a shiny horizontal split.
All nine compact and clear. Avoid long trails. No skulls or symbols.
```

</details>

<details>
<summary>5. 받아치는 무기</summary>

[weapons.png](weapons.png)

```text
Create one production-ready square transparent PNG sprite atlas, EXACTLY 3 COLUMNS x 3 ROWS, NINE SEPARATE sprite cutouts. Each sprite occupies its own perfectly equal square cell, centered at x=16.67%,50%,83.33%, y=16.67%,50%,83.33%. Keep 12% inner empty padding to each cell edge. The nine objects never touch, all centered, same scale, no marks or shadows or background anywhere else. Fully transparent alpha all around. A classic hand-drawn colorful 2D fantasy action RPG, thick dark navy slightly uneven pen outline, confident round taper, strong two-tone cel shadows, gouache fill and a single compact glint. Every sprite must have a very bold, immediately recognizable silhouette when shrunk to 40 pixels. No fussy bits, no text, no numbers, no faces, no emoticons, no UI, no border, no tiles, no circle surrounds, no 3D. Draw thick big solid energetic forms. No isolated disconnected details or detached particles. Full side-on orthographic side scroller view. These are dangerous RPG projectiles traveling FROM THE RIGHT TOWARD THE LEFT. No surrounding glow, no auras.
Draw nine dangerous heavy blockable fantasy weapons. Strong fat steel shapes. NOTHING EXCEPT the actual weapons. Every pointed or bladed weapon has the LARGE SHARP TIP ON THE LEFT and shaft or handle to the RIGHT. All elongated weapons horizontal. Short compact proportions. Steel in silver and deep sky blue reflected cel shade, blackened gunmetal, some brass fittings, dark blue-green leather. These must be immediately readable in their silhouettes.
Row 1 left to right: chunky left-pointing medieval crossbow bolt with a large triangular iron arrowhead and tuft of blue fletching on the right, a round dark heavy iron spiked cannonball with a single riveted steel band across the middle, a crescent throwing axe with a short thick wrapped handle extending right.
Row 2: chunky jagged icicle like an ice javelin with point to left, hefty angular granite boulder with one turquoise crack, pirate cannon shell with round black steel tip left and a burning cyan jet on right.
Row 3: mighty double-edged steel short sword left-pointing tip with gold guard and short blue handle to the right, compact pale-blue crescent moon throwing blade with BOTH pointed tips facing LEFT, a blackened steel hammer with massive engraved rectangular head on the left and a stubby handle to the right.
No shield icons. No extraneous banding or background of any kind. Entire weapon inside its cell.
```

</details>

<details>
<summary>6. 사슬과 비늘, 장창의 몸통과 끝</summary>

[links.png](links.png)

```text
Create one production-ready square transparent PNG sprite atlas, EXACTLY 3 COLUMNS x 3 ROWS, NINE SEPARATE sprite cutouts. Each sprite occupies its own perfectly equal square cell, centered at x=16.67%,50%,83.33%, y=16.67%,50%,83.33%. Keep 12% inner empty padding to each cell edge. The nine objects never touch, all centered, same scale, no marks or shadows or background anywhere else. Fully transparent alpha all around. A classic hand-drawn colorful 2D fantasy action RPG, thick dark navy slightly uneven pen outline, confident round taper, strong two-tone cel shadows, gouache fill and a single compact glint. Every sprite must have a very bold, immediately recognizable silhouette when shrunk to 40 pixels. No fussy bits, no text, no numbers, no faces, no emoticons, no UI, no border, no tiles, no circle surrounds, no 3D. Draw thick big solid energetic forms. No isolated disconnected details or detached particles. Full side-on orthographic side scroller view. Every item MUST be straight and horizontally elongated and symmetrical across the horizontal axis. No surrounding glow, no auras.
These are modular sections of three very long fantasy weapons. Each row: ONE long SEAMLESS connector piece then ONE large fitting then ONE bright GOLDEN tail ornament. Each motif is its own distinct sprite fully isolated in its square cell; 3 columns, 3 rows. Draw every piece level and HORIZONTAL, aligned along the middle of its cell. These sections should line up like train cars when joined in a horizontal line. 
TOP ROW (great iron chain): 1. TWO LINKED thick steel oblong chain links in a row, dark indigo metal with big sky blue highlights and clear holes. 2. A heavy horizontal silver steel rectangular chain shackle, with purple inlay and brass trim, the two ends blunt. 3. Solid large golden medieval flail counterweight with four blunt pyramid spikes, attached to a single small hoop on its left.
MIDDLE ROW (enchanted lance): 1. long straight ash wood lance shaft with warm brown wood grain and brass metal collar at each end. 2. short cylindrical sword hilt wrapped in indigo leather in a diamond pattern, gold end bands. 3. A brilliant golden spherical pommel, round central orange jewel, short band connection on its left, two red ribbon tips trailing to right.
BOTTOM ROW (sea dragon whip): 1. A short cylinder of overlapping turquoise dragon scale plates, scallops facing left. 2. A single horizontal blue dragon armor segment with fin rising along the top and gold spine. 3. A golden dragon tail barb, a rounded thick golden disc to the left with a jewel, and three curved yellow flukes trailing to the right.
No long beams of light and no glow. No gaps or loose flecks within any one piece.
```

</details>

<details>
<summary>7. 시전에 쓰는 도구</summary>

[props.png](props.png)

```text
Create one production-ready square transparent PNG sprite atlas, EXACTLY 3 COLUMNS x 3 ROWS, NINE SEPARATE sprite cutouts. Each sprite occupies its own perfectly equal square cell, centered at x=16.67%,50%,83.33%, y=16.67%,50%,83.33%. Keep 12% inner empty padding to each cell edge. The nine objects never touch, all centered, same scale, no marks or shadows or background anywhere else. Fully transparent alpha all around. A classic hand-drawn colorful 2D fantasy action RPG, thick dark navy slightly uneven pen outline, confident round taper, strong two-tone cel shadows, gouache fill and a single compact glint. Every sprite must have a very bold, immediately recognizable silhouette when shrunk to 40 pixels. No fussy bits, no text, no numbers, no faces, no emoticons, no UI, no border, no tiles, no circle surrounds, no 3D. Draw thick big solid energetic forms. No isolated disconnected details or detached particles. Full side-on orthographic side scroller view. These are magical props for a boss casting spells in an RPG, no projectiles. All motifs are centered. No people. No surrounding glow, no auras.
A set of nine spell SOURCE sprites used as backgrounds BEHIND missiles.
Row 1: an upward bursting crown splash of green slime curling to both sides, a pair of curved red thorny vines and big lush leaves forming a cup curling upward from ground with an empty gap between, a crown of small jagged sharp dark rock spires rising upwards from cracked earth.
Row 2: one isolated dark grey rolling thunderhead storm cloud from the side with thin golden cracks inside the cloud, a single curling breaking blue ocean wave with white foam tips splashing to the left, a brass and gunmetal steam cannon barrel like a little medieval howitzer but ONLY the chunky barrel with open black muzzle pointing LEFT, view from side. 
Row 3: a small upright standing tall oval antique silver mirror framed in amethyst facets, an ornate circular golden magic portal with an open fully transparent circular hole inside and four little pointed prongs facing out like a compass, a dark and crimson horned wrought-iron circular portal with a completely transparent opening at the center.
Each must be intact and easy to recognize as a single silhouette. No round badge around anything. Thick strokes. No cast shadows.
```

</details>

<details>
<summary>8. 바닥</summary>

[floorArt.png](floorArt.png)

```text
Create a landscape-wide FLAT 2D GAME TEXTURE ATLAS for a side-scrolling hand-drawn fantasy RPG. A single 3:2 image, FOUR continuous horizontal strips stacked from top to bottom, each one exactly the full image width by one quarter of image height. Absolutely no gutters or separators or alignment lines, no transparency, labels, characters, symbols, text, sky or perspective. Seamless horizontal tiling, edges fully filled from left to right, same colors and block heights at both edges. The left and right boundaries must match for each strip. Side elevation straight on like a painted wall. Very broad rounded stone blocks, uneven navy ink outline and two-tone gouache paint, simple and unassuming and low-contrast, dark but clear color. Art for fast moving ground. All strips have parallel horizontal TOP edges, straight and continuous from left to right with no objects extending up. 
0-25% height: Warm old brown footbridge wide wooden log planks with square nailheads on side, subtle navy ink sketch wood knots, faded ochre top edges, horizontal bands of wood.
25-50% height: course of warm weathered grey stone bricks with sparse green moss on the upper joints like an ancient mossy bridge, deep grey olive shadow.
50-75% height: chipped slate blue-grey dungeon stone walkway, pale stone top edge, occasional dark small crack. 
75-100% height: broad near-black royal violet stone bricks in a haunted castle, slim muted gold medieval decorative line inlaid along a wine-red fabric strip near the top 1/3.
Each of the four tileable horizontal strips is a flat straight band. Same width and height. No extraneous objects.
```

</details>

<details>
<summary>9. 폐광과 회랑의 벽</summary>

[wallsArt.png](wallsArt.png)

```text
Create one landscape rectangular 3:2 fully opaque texture sheet. Side scrolling hand painted RPG BACKGROUND, side elevation straight-on, no ground, not perspective. TWO panoramic back wall paintings stacked vertically, each exactly half of image height. They touch directly at the middle; no gaps, no borders, frames or text. Both must SEAMLESSLY TILE horizontally; do not have tall isolated edge features. End the left and right of each panorama with the same solid dark stone color. Dim, desaturated, simple and readable with massive shapes, soft dusty gouache paint and gently uneven ink. Flat 2D dark shadows. This is a far background wall for a classic medieval fantasy side-scrolling action game, so no high contrast elements in the lower half of each scene; warm luminous highlights are restricted to the upper half of each strip. 
TOP half is the smooth muted distant interior of a dwarven mine. Three overlapping planes of shadowed muted teal angular hanging rocks and great timber frames, small openings high up with shafts of pale blue light. Very sparse dull amber lanterns suspended by long iron chains. Wide open air and mine steps in the distance. 
BOTTOM half is a distant dark royal castle wall with massive stone masonry and slender high gothic pointed arches revealing three soft moonlit leaded glass windows in muted blue indigo. Delicate long wine red pennants with restrained worn golden stitching suspended high from two pillars. A stylized warm medieval fantasy painting.
No foreground, no monsters or characters or faces. No icons, sun, floor projection, text, diagrams, grids or lines separating the two bands.
```

</details>

<details>
<summary>10. 장소별 길</summary>

[pathsArt.png](pathsArt.png)

```text
Create a flat hand-inked 2D game texture atlas for a charming original rhythm action RPG. A single horizontal 1536x1024 PNG containing THREE horizontal platform strips on top of one another in equal thirds. Each of the three rows is a SEAMLESS SIDE VIEW GROUND cross section. Side elevation, perfectly parallel, all extend fully to left and right and will repeat horizontally. Top surfaces must be straight, flat, continuous and exactly horizontal from edge to edge. Each strip fills full width, no transparency, no gutters. The top of each strip shows a narrow worn walking surface and the rest is its thick supporting side shaded dark towards the bottom. A few very simple flat shapes, rounded slightly uneven heavy dark blue-black inky lines, soft matte gouache cel painting, rich muted colours. Big confident brush strokes, very simple, low contrast, for the floor that rushes under the player's feet. No sky, no characters, no text, no perspective, no markings or logos. 
TOP THIRD (Y 0 to 341) an ochre sandstone village footpath. Pale golden beige paving stones top edge laid on warm brown large weathered stone blocks, tiny clumps of dull green moss and grass growing in a few cracks near top. 
MIDDLE THIRD (Y 342 to 682) a reddish brown orchard trail. Short grass and clover along a thin mossy lip, below it warm dark soil with just two or three big embedded rusty pebbles and a couple of little winding roots and fallen pale leaves. 
BOTTOM THIRD (Y 683 to 1023) a deep dark pine-green moss-covered woodland path above a layer of earth with thick winding umber tree roots. A few tiny red mushrooms tucked in the shadows along the top. Do not make an image of a landscape. Exactly 3 horizontal unbroken layers and no other contents. Flat side view suited for a side-scroller.
```

</details>

<details>
<summary>11. 공성 무기와 방패</summary>

[siegeArt.png](siegeArt.png)

```text
Create one production-ready square transparent PNG sprite atlas, EXACTLY 3 COLUMNS x 3 ROWS, NINE SEPARATE sprite cutouts. Each sprite occupies its own perfectly equal square cell, centered at x=16.67%,50%,83.33%, y=16.67%,50%,83.33%. Keep 12% inner empty padding to each cell edge. The nine objects never touch, all centered, same scale, no marks or shadows or background anywhere else. Fully transparent alpha all around. A classic hand-drawn colorful 2D fantasy action RPG, thick dark navy slightly uneven pen outline, confident round taper, strong two-tone cel shadows, gouache fill and a single compact glint. Every sprite must have a very bold, immediately recognizable silhouette when shrunk to 40 pixels. No fussy bits, no text, no numbers, no faces, no emoticons, no UI, no border, no tiles, no circle surrounds, no 3D. Draw thick big solid energetic forms. No isolated disconnected details or detached particles. Full side-on orthographic side scroller view. These are weapons, shields, and magical cast pieces for a little fantasy boss, in 3 rows. EACH piece a single connected solid object, NO shadows or glow or text. 
TOP ROW: three large stout vertical medieval kite shields each showing THREE STAGES OF DAMAGE OF THE SAME SHIELD. Near frontal view with a hint of side perspective. Each is identical in size and silhouette and palette, dark petrol-blue steel, chunky worn gold rim, silver round boss at center, two small brass rivets on each side. First top left shield perfectly intact. Second top middle shield with a large pale gold jagged crack through the left half. Third top right shield with a huge pale yellow luminous star-shaped crack through the middle and gaping chip on top left. Important only one shield per cell. No crest no insignia.
MIDDLE ROW: on left a round metallic deep iron-purple GRENADE with exactly THREE round glowing hot orange holes in a triangle in front, its short curved rope fuse coming out top right, a small connected yellow spark on it. In middle a stubby steel blue heavy crossbow dart with wide triangular serrated silver head pointing LEFT, stubby shaft horizontal, blue feathered tail right. On right a hot orange and red splinter of molten rock like an angular fireball with a short flame trail at right.
BOTTOM ROW: on left a single irregular chunky triangular blue and gold shard knocked from the kite shield. In middle an explosion of three bright yellow jagged tongues of flame spreading radially together at center, orange-red edges, no smoke, no floating details. On right a single spiky blue-white crystal rising ON a little cluster of dark blue rock shards like a stalagmite. 
No frames or text. Strictly NINE pieces, exactly on grid.
```

</details>

<details>
<summary>12. 마을에서 버섯 숲까지 쓰는 무기</summary>

[weald.png](weald.png)

윗줄 왼쪽부터 `Quill`, `PracticeSpear`, `JellyFist`, `LeafDart`, `Chestnut`, `Carrot`, `Cap`, `Spore`, `Knife` 순서로 잘라 쓴다.

```text
Create one production-ready square transparent PNG sprite atlas, EXACTLY 3 COLUMNS x 3 ROWS of NINE SEPARATE original sprite cutouts. Each sprite occupies its own perfectly equal square cell, centered at x=16.67%,50%,83.33%, y=16.67%,50%,83.33%. Keep 12% inner empty padding to each cell edge. The nine objects never touch, all centered, same scale, no marks or shadows or background anywhere else. Fully transparent alpha all around. A classic hand-drawn colorful 2D fantasy action RPG, thick dark navy slightly uneven pen outline, confident round taper, strong two-tone cel shadows, gouache fill and a single compact glint. Every sprite must have a very bold, immediately recognizable silhouette when shrunk to 40 pixels. No fussy bits, no text, no numbers, no faces, no emoticons, no UI, no border, no tiles, no circle surrounds, no 3D. Draw thick big solid energetic forms. Each cutout ONE connected silhouette with NO isolated disconnected details or detached particles. Full side-on orthographic side scroller view. These are dangerous RPG projectiles traveling FROM THE RIGHT TOWARD THE LEFT. No surrounding glow, no auras, no fire or flames. Each flying item points straight LEFT, NOT diagonally, long axis strictly horizontal.

TOP ROW, left to right: (1) a sharp left-pointing golden wheat-yellow feather quill like a throwing knife with a little red binding on the shaft and flared golden fletching on the right. (2) a stout left-pointing honey-brown wooden practice spear, sharpened broad triangular wood point, creamy rope tightly bound, split red ribbon trailing right. (3) an angry mint-green jelly fist punch with four great big squishy knuckles on the LEFT and elastic gelatinous slime stretching horizontally toward the RIGHT.
MIDDLE ROW: (4) a lethal bright green serrated throwing leaf, pointed tip left, with prominent golden midrib blade and tiny ruby stem on the right. (5) A compact oval golden-brown spiked chestnut, green husk tightly cupping the nut like three teeth. (6) a stubby horizontal carrot javelin with big orange left-pointing carrot and leafy tuft on the right.
BOTTOM ROW: (7) an upright broad vermilion mushroom cap with three creamy large white spots on top and a short golden stalk, tiny violet gills across its underside. (8) a chunky amethyst-purple spiky spherical poisonous spore with several fat round protrusions and pink tips. (9) a fantasy curved steel throwing knife with a broad silver scimitar blade pointing left and a dark indigo hilt with gold guard to the right.
Important: all nine objects must be distinct. Nine non-touching connected shapes on transparent canvas. No characters. No swords outside the specified cells.
```

</details>

<details>
<summary>13. 호수와 산길에서 만나는 무기</summary>

[summit.png](summit.png)

윗줄 왼쪽부터 `Fry`, `Bubble`, `Surf`, `StoneFist`, `Wheelstone`, `Flint`, `Cog`, `Screw`, `Gale` 순서로 잘라 쓴다.

```text
Create one production-ready square transparent PNG sprite atlas, EXACTLY 3 COLUMNS x 3 ROWS of NINE SEPARATE original sprite cutouts. Each sprite occupies its own perfectly equal square cell, centered at x=16.67%,50%,83.33%, y=16.67%,50%,83.33%. Keep 12% inner empty padding to each cell edge. The nine objects never touch, all centered, same scale, no marks or shadows or background anywhere else. Fully transparent alpha all around. A classic hand-drawn colorful 2D fantasy action RPG, thick dark navy slightly uneven pen outline, confident round taper, strong two-tone cel shadows, gouache fill and a single compact glint. Every sprite must have a very bold, immediately recognizable silhouette when shrunk to 40 pixels. No fussy bits, no text, no numbers, no faces, no emoticons, no UI, no border, no tiles, no circle surrounds, no 3D. Draw thick big solid energetic forms. Each cutout ONE connected silhouette with NO isolated disconnected details or detached particles. Full side-on orthographic side scroller view. These are dangerous RPG projectiles traveling FROM THE RIGHT TOWARD THE LEFT. No surrounding glow, no auras, no fire or flames. Each flying item points straight LEFT, NOT diagonally, long axis strictly horizontal.

TOP ROW, left to right: (1) a small blue and pearl-white darting flying fish with a pointed nose like a spear aimed left, sunshine yellow side fins, forked teal tail on the right. (2) ONE nearly round sky blue water bubble, strong bright splash ring, two small pale blue fish silhouettes clearly encased together inside. The fish must be contained entirely within the solid blue bubble. (3) compact left-pointing curved deep blue breaking wave blade, foamy white crest curling over the tip, like a thrown water scythe.
MIDDLE ROW: (4) an enormous gray stone golem fist, blocky square knuckles straight toward the left, splotches of lime green moss and one tiny yellow flower on top. (5) a heavy tumbling gray stone wheel, orthographic circular side profile facing the viewer, concentric chiseled masonry, moss on two opposing wedges. (6) a sharp left-pointing jagged, faceted rock fragment, pale stone interior and deep slate angular blade tip, green moss edge at right.
BOTTOM ROW: (7) round bronze cogwheel sawblade with six chunky sharp angled silver teeth, red copper hub, front view perfectly circular. (8) an iron threaded bolt like a stubby left-pointing missile with silver spiral threads, copper hexagonal nut head at right, reads as a metal screw. (9) an arcing whirl of blue and pale turquoise wind blades, three connected pale crescent streaks curled into one spinning miniature tornado. Swooping points aimed left.
Important: all nine objects distinct. Nine non-touching connected shapes on transparent canvas. No characters or tiles.
```

</details>

<details>
<summary>14. 성 안의 기사와 광대가 쓰는 무기</summary>

[keep.png](keep.png)

윗줄 왼쪽부터 `WardKey`, `NightQuill`, `GlassShard`, `DiamondCard`, `JesterKnife`, `Mallet`, `Helm`, `Bell`, `WraithBlade` 순서로 잘라 쓴다.

```text
Create one production-ready square transparent PNG sprite atlas, EXACTLY 3 COLUMNS x 3 ROWS of NINE SEPARATE original sprite cutouts. Each sprite occupies its own perfectly equal square cell, centered at x=16.67%,50%,83.33%, y=16.67%,50%,83.33%. Keep 12% inner empty padding to each cell edge. The nine objects never touch, all centered, same scale, no marks or shadows or background anywhere else. Fully transparent alpha all around. A classic hand-drawn colorful 2D fantasy action RPG, thick dark navy slightly uneven pen outline, confident round taper, strong two-tone cel shadows, gouache fill and a single compact glint. Every sprite must have a very bold, immediately recognizable silhouette when shrunk to 40 pixels. No fussy bits, no text, no numbers, no faces, no emoticons, no UI, no border, no tiles, no circle surrounds, no 3D. Draw thick big solid energetic forms. Each cutout ONE connected silhouette with NO isolated disconnected details or detached particles. Full side-on orthographic side scroller view. These are dangerous RPG projectiles traveling FROM THE RIGHT TOWARD THE LEFT. No surrounding glow, no auras, no fire or flames. Each flying item points straight LEFT, NOT diagonally, long axis strictly horizontal.

TOP ROW left to right: (1) A short chunky horizontal golden castle key like a spear, bit and teeth pointing LEFT, iron grip in the form of a ram's curled horn at the right end. (2) A feathered dark indigo owl quill throwing dart, spiky white tip pointing LEFT, a pale crescent against violet plumage to the right. (3) A gleaming horizontal throwing blade made of one big turquoise-silver triangular shard of broken mirror, tip LEFT with jagged broken right rim, rose-violet frame on one edge.
MIDDLE ROW: (4) A single sinister jester's playing card, nearly square cream parchment rotated diagonally like a diamond, with a large red diamond symbol, no numbers, one gold trim line, corners sharp. (5) A sleek horizontal dark purple juggler's dagger with a pale crescent blade pointing left, a red and teal striped grip and a single gold jingle bell on the hilt. (6) A chunky steel-headed bell striker, a golden-banded dark oak mallet on the LEFT, blood red wrapped short horizontal handle to the right.
BOTTOM ROW: (7) A spectral floating mint green hollow half-helm knight's helmet aiming LEFT, empty black visor, two swept back indigo plume feathers on the right. (8) A heavy dark antique bronze ringing church bell with golden rim, straight upright silhouette, large clapper and top loop, red cloth tied at top, no markings. (9) A solid lavender spectral flying blade, a wan lilac steel longsword pointing straight LEFT with a jewel in a gothic wing-shaped cross guard and short wrapped grip on the right.
Nine unique bold single connected shapes on transparent canvas. No fireballs. No numerals or letters on any sprite.
```

</details>

<details>
<summary>15. 힘을 모으는 데 쓰는 도구</summary>

[rigs.png](rigs.png)

윗줄 왼쪽부터 `Sling`, `Bud`, `SpringCap`, `Winder`, `Pincer`, `Grille`, `Eclipse`, `Hat`, `Padlock` 순서로 잘라 쓴다.

```text
Create one production-ready square transparent PNG sprite atlas, EXACTLY 3 COLUMNS x 3 ROWS of NINE SEPARATE original sprite cutouts. Each sprite occupies its own perfectly equal square cell, centered at x=16.67%,50%,83.33%, y=16.67%,50%,83.33%. Keep 12% inner empty padding to each cell edge. The nine objects never touch, all centered, same scale, no marks or shadows or background anywhere else. Fully transparent alpha all around. A classic hand-drawn colorful 2D fantasy action RPG, thick dark navy slightly uneven pen outline, confident round taper, strong two-tone cel shadows, gouache fill and a single compact glint. Every sprite must have a very bold, immediately recognizable silhouette when shrunk to 40 pixels. No fussy bits, no text, no numbers, no faces, no emoticons, no UI, no border, no tiles, no circle surrounds, no 3D. Draw thick big solid energetic forms. Each cutout ONE connected silhouette with NO isolated disconnected details or detached particles. Full side-on orthographic side scroller view.
These are in-world moving weapon parts. No glow, no hands, no people, no scenery, no particle effects, no arrows, no fire.
TOP row: (1) Deep sienna wooden Y-shaped slingshot frame with two short forked ends opening towards the TOP, green ivy wrapped around the base, no elastic band. (2) A single thick clump of dark green broad leaves LIKE a closed tulip calyx covering a large red rosebud, upright on a short curving vine. (3) A short fat springy orange mushroom with creamy spots and broad nearly flat circular cap seen from the side, stout stem, dark green tuft of moss at foot.
MIDDLE row: (4) A big thick brass double loop wind-up clockwork key seen straight on, base centered pointing DOWN, top resembles numbers eight laid horizontally, simple brass and copper shape. (5) A large red armoured lobster pincer open wide pointing LEFT, orange highlights, indigo segmented wrist on right. (6) An iron medieval portcullis section with heavy dark oak crossbar at top and THREE sharp long bronze-banded steel spikes pointing down, shape like descending gate.
BOTTOM row: (7) A round total eclipse consisting of a deep ink-purple solid disk covering the sun, surrounded by one continuous jagged golden corona with smooth pointed yellow rays, perfectly symmetric front view, no eyes. (8) A royal theatrical jester's voluminous purple silk top hat facing opening LEFT with gold and wine-red ribbon around brim, dark opening. (9) An ornate, solid, dark violet and gold giant sealing padlock with thick silver hoop and indigo metal casing, unmistakable large white keyhole in the center, worn edges.
Strictly one connected cutout within each cell, with transparent air around each. No text or grid.
```

</details>
