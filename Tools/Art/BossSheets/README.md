# 보스 원화와 탄막

게임에서는 보스가 준비하고, 쏘고, 쓰러지는 자세를 곡의 시간에 맞춰 바꾼다. [보스 기술 도감](../../../docs/design/journey.html)에서 움직임과 전용 무기를 확인할 수 있다. 원화는 ChatGPT 내장 이미지 생성 도구로 만들었다. 원본 PNG 24장은 이 폴더에 있고 게임은 [동작별 PNG](../../../Assets/03.Graphics/Boss/Cast/)를 읽는다.

## 지금 쓰는 그림

이름을 누르면 [그림 작업실](../Preview/index.html)에서 전투가 열린다. 베기, 방어, 버티기 칸에는 대표 그림을 하나씩 골랐다. 기술마다 함께 움직이는 그림은 [기술별 시트](../JourneySheets/README.md)에서 찾는다. 예를 들어 아라네의 독침을 검으로 받칠 때 두 번 베는 매듭은 `SilkTie`다.

| 보스 | 원화 | 베기 | 방어 | 버티기 |
| --- | --- | --- | --- | --- |
| [사범 호밀](../Preview/index.html#battle/FirstSteps/0) | [시트](Sparrow.png) | [Quill](../../../Assets/Resources/BeatArt/Journey/Quill.png) | [PracticeBall](../../../Assets/Resources/BeatArt/Journey/PracticeBall.png) | [ShieldDash](../../../Assets/Resources/BeatArt/Journey/ShieldDash.png) |
| [슬라임 왕자 푸딩](../Preview/index.html#battle/SlimeRush/0) | [시트](SlimePrince.png) | [Glob](../../../Assets/Resources/BeatArt/Journey/Glob.png) | [JellyFist](../../../Assets/Resources/BeatArt/Journey/JellyFist.png) | [FistPress](../../../Assets/Resources/BeatArt/Journey/FistPress.png) |
| [나무 정령 홍옥](../Preview/index.html#battle/WaltzMeadow/0) | [시트](BriarTree.png) | [BriarSpike](../../../Assets/Resources/BeatArt/Journey/BriarSpike.png) | [SeedShell](../../../Assets/Resources/BeatArt/Journey/SeedShell.png) | [Taproot](../../../Assets/Resources/BeatArt/Journey/Taproot.png) |
| [검객 표고](../Preview/index.html#battle/MushroomDuel/0) | [시트](Toadstool.png) | [Spore](../../../Assets/Resources/BeatArt/Journey/Spore.png) | [BladeWind](../../../Assets/Resources/BeatArt/Journey/BladeWind.png) | [MushroomLunge](../../../Assets/Resources/BeatArt/Journey/MushroomLunge.png) |
| [이무기 여울](../Preview/index.html#battle/StillWater/0) | [시트](RiverSerpent.png) | [Skipper](../../../Assets/Resources/BeatArt/Journey/Skipper.png) | [RiverCrest](../../../Assets/Resources/BeatArt/Journey/RiverCrest.png) | [Torrent](../../../Assets/Resources/BeatArt/Journey/Torrent.png) |
| [골렘 모스](../Preview/index.html#battle/StoneChain/0) | [시트](HillColossus.png) | [StoneChunk](../../../Assets/Resources/BeatArt/Journey/StoneChunk.png) | [RoundStone](../../../Assets/Resources/BeatArt/Journey/RoundStone.png) | [Crusher](../../../Assets/Resources/BeatArt/Journey/Crusher.png) |
| [광부 볼트](../Preview/index.html#battle/GearHeart/0) | [시트](SteamCrab.png) | [OreBit](../../../Assets/Resources/BeatArt/Journey/OreBit.png) | [Shot](../../../Assets/Resources/BeatArt/Journey/Shot.png) | [Clamp](../../../Assets/Resources/BeatArt/Journey/Clamp.png) |
| [뇌룡 바르칸](../Preview/index.html#battle/StormRelay/0) | [시트](StormDrake.png) | [WindCurl](../../../Assets/Resources/BeatArt/Journey/WindCurl.png) | [Thunderbolt](../../../Assets/Resources/BeatArt/Journey/Thunderbolt.png) | [DrakeDive](../../../Assets/Resources/BeatArt/Journey/DrakeDive.png) |
| [군악대장 브루노](../Preview/index.html#battle/WarDrums/0) | [시트](DrumBoar.png) | [ScoutArrow](../../../Assets/Resources/BeatArt/Journey/ScoutArrow.png) | [HeavyBolt](../../../Assets/Resources/BeatArt/Journey/HeavyBolt.png) | [TuskRush](../../../Assets/Resources/BeatArt/Journey/TuskRush.png) |
| [여왕거미 아라네](../Preview/index.html#battle/SilkRoad/0) | [시트](SilkWeaver.png) | [Cocoon](../../../Assets/Resources/BeatArt/Journey/Cocoon.png) | [HookSting](../../../Assets/Resources/BeatArt/Journey/HookSting.png) | [BarbWeb](../../../Assets/Resources/BeatArt/Journey/BarbWeb.png) |
| [불여우 홍련](../Preview/index.html#battle/BeaconHill/0) | [시트](BeaconFox.png) | [Ember](../../../Assets/Resources/BeatArt/Journey/Ember.png) | [FoxFlame](../../../Assets/Resources/BeatArt/Journey/FoxFlame.png) | [FireStream](../../../Assets/Resources/BeatArt/Journey/FireStream.png) |
| [포대장 던컨](../Preview/index.html#battle/SiegeBridge/0) | [시트](SiegeTurtle.png) | [RedBolt](../../../Assets/Resources/BeatArt/Journey/RedBolt.png) | [IronBall](../../../Assets/Resources/BeatArt/Journey/IronBall.png) | [TetherPoint](../../../Assets/Resources/BeatArt/Journey/TetherPoint.png) |
| [기사단장 발터](../Preview/index.html#battle/Gatekeeper/0) | [시트](IronRam.png) | [RoyalArrow](../../../Assets/Resources/BeatArt/Journey/RoyalArrow.png) | [WallBolt](../../../Assets/Resources/BeatArt/Journey/WallBolt.png) | [ShieldRam](../../../Assets/Resources/BeatArt/Journey/ShieldRam.png) |
| [파수꾼 루나](../Preview/index.html#battle/MoonGarden/0) | [시트](MoonOwl.png) | [NightQuill](../../../Assets/Resources/BeatArt/Journey/NightQuill.png) | [MoonGust](../../../Assets/Resources/BeatArt/Journey/MoonGust.png) | [OwlSwoop](../../../Assets/Resources/BeatArt/Journey/OwlSwoop.png) |
| [그림자 녹스](../Preview/index.html#battle/MirrorBall/0) | [시트](MirrorShade.png) | [GlassEdge](../../../Assets/Resources/BeatArt/Journey/GlassEdge.png) | [ShadeEdge](../../../Assets/Resources/BeatArt/Journey/ShadeEdge.png) | [MirrorLunge](../../../Assets/Resources/BeatArt/Journey/MirrorLunge.png) |
| [종지기 모르트](../Preview/index.html#battle/BellThirteen/0) | [시트](BellWraith.png) | [KnightCharge](../../../Assets/Resources/BeatArt/Journey/KnightCharge.png) | [KnightThrust](../../../Assets/Resources/BeatArt/Journey/KnightThrust.png) | [Resonance](../../../Assets/Resources/BeatArt/Journey/Resonance.png) |

아라네와 루나는 [자세를 다시 그린 시트](../JourneySheets/Maneuvers.png)에서 대기, 준비와 공격을 읽는다. 각각 `SpiderRest`, `SpiderWind`, `SpiderSpit`과 `OwlRest`, `OwlWind`, `OwlFlap`이다. 쓰러지는 그림은 원래 시트의 `Down`을 쓴다.

## 이전 원화와 기존 맵

다음은 처음 그렸을 때의 이름과 시트 배치다. 꽃토끼, 잉어와 광대는 예전 맵을 위해 남겼다. 지금 여정에서는 홍옥과 여울, 녹스를 만난다.

| 보스 | 원화 | 베기, 방어, 무기 순서 | 게임 파일 |
| --- | --- | --- | --- |
| 짚단 사범 | [자세 네 장](Sparrow.png) | [첫 줄](Volley0.png) | [개별 PNG](../../../Assets/03.Graphics/Boss/Cast/Sparrow/) |
| 이슬 왕자 | [자세 네 장](SlimePrince.png) | [둘째 줄](Volley0.png) | [개별 PNG](../../../Assets/03.Graphics/Boss/Cast/SlimePrince/) |
| 갓칼 대장 | [자세 네 장](Toadstool.png) | [셋째 줄](Volley0.png) | [개별 PNG](../../../Assets/03.Graphics/Boss/Cast/Toadstool/) |
| 꽃등바위 | [자세 네 장](HillColossus.png) | [첫 줄](Volley1.png) | [개별 PNG](../../../Assets/03.Graphics/Boss/Cast/HillColossus/) |
| 벼락도마뱀 | [자세 네 장](StormDrake.png) | [둘째 줄](Volley1.png) | [개별 PNG](../../../Assets/03.Graphics/Boss/Cast/StormDrake/) |
| 꽃잎 왈츠 | [자세 네 장](FlowerHare.png) | [셋째 줄](Volley1.png) | [개별 PNG](../../../Assets/03.Graphics/Boss/Cast/FlowerHare/) |
| 태엽집게 | [자세 네 장](SteamCrab.png) | [첫 줄](Volley2.png) | [개별 PNG](../../../Assets/03.Graphics/Boss/Cast/SteamCrab/) |
| 거울 광대 | [자세 네 장](MirrorJester.png) | [둘째 줄](Volley2.png) | [개별 PNG](../../../Assets/03.Graphics/Boss/Cast/MirrorJester/) |
| 꿈꾸는 비단잉어 | [자세 네 장](LakeKoi.png) | [셋째 줄](Volley2.png) | [개별 PNG](../../../Assets/03.Graphics/Boss/Cast/LakeKoi/) |
| 철문지기 | [자세 네 장](IronRam.png) | [첫 줄](Volley3.png) | [개별 PNG](../../../Assets/03.Graphics/Boss/Cast/IronRam/) |
| 열세 시의 종지기 | [자세 네 장](BellWraith.png) | [둘째 줄](Volley3.png) | [개별 PNG](../../../Assets/03.Graphics/Boss/Cast/BellWraith/) |
| 달시계 부엉이 | [자세 네 장](MoonOwl.png) | [셋째 줄](Volley3.png) | [개별 PNG](../../../Assets/03.Graphics/Boss/Cast/MoonOwl/) |

### 야영지의 보스와 무기

[야영지 도감](../../../docs/design/journey.html#DrumBoar)에서 네 보스가 움직이는 모습을 확인할 수 있다. 대기, 준비, 발사, 쓰러짐은 보스별 한 장, 긴 방어에 쓰는 무기는 [Heavy.png](Heavy.png) 한 장에 모았다. 짧은 탄은 [camp.png](../JourneySheets/camp.png)를 나눠 사용한다.

| 보스 원화 | 베기 | 방어 | 긴 방어 그림 |
|---|---|---|---|
| [북잡이 멧돼지](DrumBoar.png) | 작은 징 | 북채 | [왼쪽 위](../../../Assets/03.Graphics/Boss/Cast/DrumBoar/DrumBoar_Weapon.png) |
| [재봉사 거미](SilkWeaver.png) | 실타래와 리본 | 은바늘 | [오른쪽 위](../../../Assets/03.Graphics/Boss/Cast/SilkWeaver/SilkWeaver_Weapon.png) |
| [봉화지기 여우](BeaconFox.png) | 붉은 등과 단풍잎 | 종이 제비 | [왼쪽 아래](../../../Assets/03.Graphics/Boss/Cast/BeaconFox/BeaconFox_Weapon.png) |
| [공성 거북](SiegeTurtle.png) | 쇠뇌 화살과 매듭 | 쇠구슬 | [오른쪽 아래](../../../Assets/03.Graphics/Boss/Cast/SiegeTurtle/SiegeTurtle_Weapon.png) |

멧돼지의 북, 거미의 실과 여우의 등불은 보스의 손에 맞춰 그린다. 원화에서 손 위치를 바꾸면 [BattleCamp.ReadyCampTool](../../../Assets/02.Scripts/Level/BattleCamp.cs)에서 대기, 준비, 발사의 기준점을 함께 확인한다.

## 덧그리기

- 맵 한 곳에서 수정할 때는 [내장 맵의 그림 편집](../../../docs/design/stage-art.md)을 이용한다. 보스의 네 자세는 **전투**, 날아오는 물체와 무기는 **탄막**에서 고른다. 좌우가 바뀌면 검과 맞닿는 위치가 어긋나니 무기 끝은 왼쪽을 향하게 한다.
- 프로젝트 전체에 반영하려면 그림 작업실에서 경로를 확인한 뒤 `Assets/03.Graphics/Boss/Cast` 또는 `Assets/Resources/BeatArt/Journey`에서 해당 PNG를 교체한다. Ready, Windup, Strike, Down은 모두 768 × 640px, 100 PPU다. 발 위치는 아래 중앙을 기준으로 밑그림에 맞춘다. [캔버스와 여백](../../../docs/design/stage-art.md#보스와-탄막을-다시-그릴-때)에서 탄막을 포함한 그림별 기준을 확인한다. `.meta` 파일은 유지한다.
- 원화 시트를 다시 분리하려면 Node.js와 `pngjs`가 설치된 환경에서 프로젝트 루트의 `node Tools/Art/import-boss-sheets.cjs --out 비교폴더`를 실행한다. 투명도와 그림 위치로 자르고 [그림 위치표](../../../Assets/Resources/BeatArt/CanvasFrames.json)에 맞춰 여백을 더한다. 다른 내용이 들어 있는 파일은 덮어쓰지 않는다. 내보낸 결과를 확인하고 필요한 파일만 교체한다.

## 생성할 때 쓴 문장

### 자세

투명 배경 옵션을 켜고 아래 본문 마지막에 보스별 문장 한 줄을 붙였다.

```text
Use case: illustration-story. Asset type: a production 2D game sprite sheet WITH TRANSPARENT BACKGROUND for a hand-inked side scrolling rhythm RPG.
Create a square image divided into an invisible regular 2 by 2 grid. FOUR full-body drawings of the SAME original boss in four different poses, same scale, same palette, same design, mirrored NEITHER in direction nor equipment. All must look and attack to screen LEFT, the player is on the left. Each full body completely contained, centered IN ITS OWN QUARTER with about 9 percent empty margin at each side. Do NOT cross the central horizontal and vertical gutters. No borders or boxes. Same large character size, feet near the bottom of each cell.
Style: a playful hand DRAWN fantasy battle sprite by a confident cartoonist. Chunky expressive silhouettes. Thick dark navy-black tapered outlines slightly irregular at the corners, clean flat fills, just one decisive cel shadow, only a few broad white highlights. 5-7 flat colors. Charm of a doodled notebook adventure, bold enough to read at 100 px. Keep inner marks sparse. A squat little boss, about two heads high, intensely expressive big eyes or glowing eye holes. NOT realistic, NOT smooth 3D rendering, no complex small detail, no gradients or painted textures, no white sticker outline.
Pose order on this one sheet: top left stands ready with a striking asymmetrical silhouette, looking left. Top right pulls back to wind up the attack (crouched, stores energy). Bottom left lunges LEFT to fire with the whole body, fierce expression (no projectile). Bottom right lies completely DEFEATED, humorously slumped over flat on the floor with closed or X-shaped eyes and limp parts in a puddle-like heap, non-graphic. Never crop a foot, antenna or weapon.
Absolutely NO background, floor, pedestal, scenery, drop shadows, motion lines, sparks or stray marks. No text, guides, numbers or symbols. All blank areas transparent.
```

#### 짚단 사범

```text
Subject in every pose: A small straw training dummy in the shape of a plump sparrow. Straw tufts like wings, amber straw and light tan bundles tied together with twine, red headband tied with two tails swept to the rear and a little round wooden shield bearing a painted red circle, two short wooden stump legs. A stern but friendly fencing instructor. Wings open in attack pose.
```

#### 이슬 왕자

```text
Subject in every pose: A mint green slime prince in the shape of a wobbly plump raindrop, with golden droplet crown, two bouncy bead-like translucent fists attached to the sides, a dark turquoise puddle rim and short sunflower yellow scarf. A tiny clover inside the jelly. Angry V eyebrows and small eyes. Faces left. Springs into a strong punch to attack, completely melts into a flat puddle with loose crown in defeat.
```

#### 갓칼 대장

```text
Subject in every pose: A grumpy stocky mushroom swordsman with a giant rounded red toadstool cap bearing three bold cream spots and one distinct chip in its rim. Short cream stalk body with bushy dark eyebrows, a black little moustache, stubby dark boots. Wears a short indigo scarf with the ends flying backward to the right. Holds a broad pale steel cleaver-like sword with an amber guard. Braces the sword then slashes left. On defeat the cap covers most of the body.
```

#### 꽃등바위

```text
Subject in every pose: A giant moss-covered stone golem, cranky, body formed of just a few heavy square grey blue granite rocks, each arm is a HUGE blocky fist. His head is a big monolithic slab with two simple glowing golden square eyes in a single dark slit. On his head is a lush green hilltop with three bright yellow daisies. No crown or clothing. Throws a mighty leftward punch, crumbles into inert stones on defeat.
```

#### 벼락도마뱀

```text
Subject in every pose: A fierce little storm drake, dark indigo cloud mane like three puffy thundercloud lobes, bright cyan dragon face with a broad short snout and two sharp fangs, thick ivory horns swept back, one short golden yellow lightning-bolt tail attached to the right, dark blue stout little feet. Leans in and opens its mouth to spit lightning for the striking pose. A confident impatient storm pet. No wings.
```

#### 꽃잎 왈츠

```text
Subject in every pose: A spirited cream-furred rabbit fencer with two long floppy ears, a huge crimson poppy as a flared skirt and a yellow scarf. Small green leaf-shaped saber in one mitten. Three-quarter side-on fencing posture. Wears a poppy bud on its bent ear. Lunge using that leaf in the striking pose. No humanoid clothes, big and simple.
```

#### 태엽집게

```text
Subject in every pose: A squat mechanical clockwork hermit crab with a big vermilion enamel shell, one large brass winding key emerging from the back, two chunky orange pincers with navy blue joints, yellow goggle eyes on short stalks. One enormous pincer stretches forward in the striking pose.
```

#### 거울 광대

```text
Subject in every pose: A bouncing little blue-black imp with an oversized two-tailed teal and raspberry jester hat with brass bells and a big off-white porcelain comedy mask with a curling grin. Harlequin ruff. One wide sleeve has a miniature sad porcelain mask like a puppet, reach it toward the left to strike. Short stumpy boots. Playful not creepy. No text on mask.
```

#### 꿈꾸는 비단잉어

```text
Subject in every pose: A round magical koi fish with a velvety navy teal body floating in the air, one big coral-red forehead patch topped by a single small pink lotus and green pad, two large soft ivory translucent fins and a flowing light blue tail that curls up behind, gold eyes and two curled yellow whiskers. Puffs cheeks then spits water, without drawing the water. Sweep fins back. Serene and a bit sleepy.
```

#### 철문지기

```text
Subject in every pose: A stocky little dark charcoal ram in bulky medieval scarlet gatekeeper armour, two massive curled warm ivory horns, thick iron front shield like a castle gate with a large brass keyhole-shaped hole, spiky crown of square battlements. Its snout and eyes stick out over shield. Strikes with the shield as a battering ram, feet braced.
```

#### 열세 시의 종지기

```text
Subject in every pose: A mischievous little ghost living in a giant upside down antique golden BRASS BELL with two bold dark bands. The bell is his oversized helmet. Brilliant mint ghost eyes in a black face, tattered deep violet cloak flaring at the bottom, two floating dark gauntlets attached closely to the cloak, holding a chunky little wooden striker to strike the bell. Red ribbon swoops back. His bell tips over completely when he loses.
```

#### 달시계 부엉이

```text
Subject in every pose: A round nocturnal horned owl guardian with navy wings, cream face, a crescent moon marking above round amber eyes and a small antique brass clock pendulum around its neck. A short lavender cloak like feathers. Turns its wing into a crescent scythe as it strikes. No clock digits.
```

### 야영지 보스 네 마리의 자세

```text
Create a professional illustration sprite atlas for one ORIGINAL miniboss of an inked hand-drawn 2D fantasy rhythm adventure. Square transparent canvas, four completely separate drawings of THE SAME CHARACTER at equal scale arranged evenly in exactly TWO rows and TWO columns like a 2x2 grid, calm negative space around each and clear transparent horizontal and vertical gutters along the center. No background whatsoever. Each sprite's entire silhouette fits INSIDE its quadrant, every edge, foot and held item fully visible. All elements in each drawing physically touch, four connected silhouettes in total. They all look and attack towards screen LEFT. Maintain design and palette across poses. Silhouettes must vary strongly to animate to the beat. Character proportions short and chunky, helmet-sized expressive head, about two heads high. Style: thick tapered dark navy-black ink contour with a confident pencil-like bounce, very simple flat bold colors, one decisive hard-edged dark cel shadow, two or three broad white glints. Model quality cartoon mascot for a commercial game. Every drawing must read clearly from 100 pixels away. Avoid detailed surfaces, smooth shading, airbrush, halos, gradients or painterly texture. No white sticker rim. No text or words, separators, box, border, labels, symbols, scenery, ground, cast shadows, motion trails, floating pieces, particles or detached marks. Lower right defeat pose is funny and harmless with X eyes. 
```

#### 북잡이 멧돼지

```text
A chunky brick-red wild boar drummer. Charcoal spiky mane, broad pink flat snout and two short ivory tusks, little tied cream headband, teal sleeveless tunic, bare dark hooves. A large vermilion red barrel war drum with a pale circular ivory head, mustard studs and midnight blue crossed lacing STRAPPED in front of his belly. He holds two stubby hardwood drumsticks with round amber tips, one in each hoof. Top left is upright and poised with the drum and sticks. Top right raises both sticks HIGH like a V to prepare the downbeat. Bottom left lunges and smacks both drumsticks onto the drum, eyes fierce. Bottom right the exhausted pig has collapsed sideways under the drum. Keep drum, both sticks and limbs visibly touching his body in each pose.
```

#### 재봉사 거미

```text
A squat indigo cartoon orb-weaver spider who is a military tailor, huge round indigo abdomen with two broad turquoise chevrons, white facial mask, two large angry yellow eyes, a small red silk scarf. SIX simple short bent dark side legs plus two forearms. Carries a single huge shiny silver sewing needle pointing left, with a thick single curved strand of red thread running from its eye to a red bobbin on her back. Top left crouches ready needle level. Top right raises needle diagonally and curls up, feet brace. Bottom left drives needle far LEFT in a lunging thrust with her legs splayed back. Bottom right is upside down, limp with legs curled up, wrapped in her own ribbon of white silk. One simple bold strand only, no nets. All appendages and needle must physically touch the body.
```

#### 봉화지기 여우

```text
One original little cream and rusty orange fox sorcerer, pointed long ears with dark tips, huge ONE fluffy tail with a white tip raised behind them on the right. Big narrow dark teal determined eyes, two simple red cheek stripes, dark navy short cloak fastened with an aqua clasp. Carries a stout hooked wooden staff with ONE big scarlet round paper lantern hanging from its tip. Lantern has two wide horizontal stripes, black rim and short yellow tassel. Top left a calm, sly keeper holding the staff upright. Top right raises lantern HIGH above the head while sinking onto haunches, both paws grasp the staff. Bottom left thrusts lantern hard to LEFT with both paws, tail streams back. Lower right sprawled asleep, nose down next to the fallen lantern curled into its bushy tail. Lantern always attached to the staff. No detached light, no flame.
```

#### 공성 거북

```text
A stocky olive green tortoise with enormous grumpy brow and pale yellow jaw. Its dark teal segmented shell on the right is a mobile fortress bearing ONE squat chunky brick-gray stone turret with three battlements and a tiny attached red pennant. A heavy medieval wooden ballista bow and one steel-tipped harpoon are mounted on the shell, aimed horizontally to screen left above the head, both clearly attached. Top left stands tall, cannon bow at rest. Top right hunkers down tucked into shell, the bow pulled taut with one large silver bolt poised. Bottom left lunges mouth open to the left, the ballista kicks up in recoil, bolt already gone. Bottom right tumbled over on its back, short feet up, eyes closed, turret flattened and drooped pennant. Keep the silhouette as simple and iconic as a toy made of 6 blocks, no tiny bricks or machinery.
```

### 탄막과 무기

#### Volley0

```text
Use case: illustration-story. Asset type: a production icon atlas for a hand drawn side scrolling rhythm RPG. Square canvas with TRANSPARENT background. Exactly nine hand inked sprites, in a regular invisible grid of three columns and three rows. Equal-sized square cells. One isolated item per cell, fully enclosed with 14% transparent margin even around the tips, keep the horizontal and vertical gutters generously spaced. ALL icons have bold near-black navy outlines, simple large flat color shapes, one cel shadow, two broad white highlight dabs. Charming chunky playful 2D cartoon doodle. Should read very clearly in 40 by 40 pixels game inventory, maximum 4-5 colors each. No gradients or tiny features. No background, floor, cards, tiles, text, symbols, borders, seams, motion lines, glow or scattered detail. Columns one and two are compact round icons. In column three all weapons are horizontal and point LEFT with their handle at the right, broad enough to read.
The exact 3 rows in order. Each contains three items from left to right:
Top row: a tightly bound golden straw dumpling with short wisps of straw and red string; a round wooden buckler with one red bullseye; a tan banded bamboo training spearhead.
Middle row: a little mint green angry jelly drop with a clover sprout; a dark turquoise glassy bubble containing a gold clover; a broad spear of jade crystal with tiny gold collar.
Bottom row: a tiny red mushroom with three cream spots and a grumpy face; a ball of dark purple spores with a pink skull face; a chunky bright silver cleaver sword with a brass guard and dark blue hilt.
```

#### Volley1

```text
Use case: illustration-story. Asset type: a production icon atlas for a hand drawn side scrolling rhythm RPG. Square canvas with TRANSPARENT background. Exactly nine hand inked sprites, in a regular invisible grid of three columns and three rows. Equal-sized square cells. One isolated item per cell, fully enclosed with 14% transparent margin even around the tips, keep the horizontal and vertical gutters generously spaced. ALL icons have bold near-black navy outlines, simple large flat color shapes, one cel shadow, two broad white highlight dabs. Charming chunky playful 2D cartoon doodle. Should read very clearly in 40 by 40 pixels game inventory, maximum 4-5 colors each. No gradients or tiny features. No background, floor, cards, tiles, text, symbols, borders, seams, motion lines, glow or scattered detail. Columns one and two are compact round icons. In column three all weapons are horizontal and point LEFT with their handle at the right, broad enough to read.
The exact 3 rows in order. Each contains three items from left to right:
Top row: a mossy boulder with a daisy; a dark blue-grey stone fist; a massive chiseled rock drill with mossy collar.
Middle row: a puffy furious dark purple storm cloud; a yellow lightning spark wrapped in cyan scales; a zig zag golden lightning sword with dark dragon horn guard.
Bottom row: a bright scarlet poppy flower; a green rose bud with leaves; a simple green pointed leaf rapier with gold and red hilt.
```

#### Volley2

```text
Use case: illustration-story. Asset type: a production icon atlas for a hand drawn side scrolling rhythm RPG. Square canvas with TRANSPARENT background. Exactly nine hand inked sprites, in a regular invisible grid of three columns and three rows. Equal-sized square cells. One isolated item per cell, fully enclosed with 14% transparent margin even around the tips, keep the horizontal and vertical gutters generously spaced. ALL icons have bold near-black navy outlines, simple large flat color shapes, one cel shadow, two broad white highlight dabs. Charming chunky playful 2D cartoon doodle. Should read very clearly in 40 by 40 pixels game inventory, maximum 4-5 colors each. No gradients or tiny features. No background, floor, cards, tiles, text, symbols, borders, seams, motion lines, glow or scattered detail. Columns one and two are compact round icons. In column three all weapons are horizontal and point LEFT with their handle at the right, broad enough to read.
The exact 3 rows in order. Each contains three items from left to right:
Top row: a vivid red round iron rivet with 4 bolts; a chunky brass cog wheel; an orange and red crab claw harpoon.
Middle row: an ivory laughing theater mask with a tiny rose-colored diamond at an eye; a deep blue frowning theater mask with a teardrop; a slender mirrored pale aqua sword, diamond guard and red hilt.
Bottom row: a small round pink lotus flower; a sea blue orb of rippling water with cream foam; a long aqua fish-shaped harpoon with a coral fin.
```

#### Volley3

```text
Use case: illustration-story. Asset type: a production icon atlas for a hand drawn side scrolling rhythm RPG. Square canvas with TRANSPARENT background. Exactly nine hand inked sprites, in a regular invisible grid of three columns and three rows. Equal-sized square cells. One isolated item per cell, fully enclosed with 14% transparent margin even around the tips, keep the horizontal and vertical gutters generously spaced. ALL icons have bold near-black navy outlines, simple large flat color shapes, one cel shadow, two broad white highlight dabs. Charming chunky playful 2D cartoon doodle. Should read very clearly in 40 by 40 pixels game inventory, maximum 4-5 colors each. No gradients or tiny features. No background, floor, cards, tiles, text, symbols, borders, seams, motion lines, glow or scattered detail. Columns one and two are compact round icons. In column three all weapons are horizontal and point LEFT with their handle at the right, broad enough to read.
The exact 3 rows in order. Each contains three items from left to right:
Top row: a small red castle turret; a bronze padlock with an ivory ram horn; a huge solid brass key with teeth and scarlet grip.
Middle row: a little golden bell with violet ribbon; a mint green wisp with a black sleepy ghost face; an elegant broad purple sword with a gold bell guard and short dark hilt.
Bottom row: a fat indigo feather with golden crescent marking; a golden crescent moon with a dark blue orb nestled in it; a thick glowing ivory crescent-bladed sword with bronze and indigo hilt.
```
