# PixelFX 스킬로 그림과 효과음 만들기

[제작 스킬](../../.agents/skills/pixelfx/SKILL.md)은 이 프로젝트의 Codex 작업 환경에 둔다. 게임은 미리 만든 그림과 소리만 읽는다. Node.js, MCP 서버나 인터넷 연결 없이 플레이할 수 있다.

## 효과음 찾기

[PixelFx Studio의 8비트 효과음](https://pixelfx.io/sfx/)은 [PlinkFX 원본](https://github.com/maximilianfeix/plinkfx/tree/7e5f6a477037679a29df9c5141e9853b1267e7d8)에서 왔다. 해당 버전의 274개를 첫 번째 음색으로 각각 한 번 합성해 [게임의 효과음 폴더](../../Assets/Resources/BeatCues/)에 넣었다. 하나의 파일은 48kHz, 16비트 모노 WAV다. 사운드 정의와 출력 음원에는 [CC0 1.0](../../Tools/Art/PixelFX/LICENSE-SOUNDS.txt)이 적용된다. 원본 합성기의 코드는 MIT이며 플레이어에 넣지 않았다.

`search_sounds`에 한국어 동작이나 영어 이름을 넣고 결과의 ID를 `preview_sound`에 보낸다. 예를 들어 ‘칼 뽑기’로 찾은 `sword-draw`를 보내면 실제 WAV와 음원 정보가 돌아온다. 채보에는 `sfx/sword-draw`로 저장된다. `loop`는 원본을 이음새 없이 반복할 수 있는지 표시한다. **효과음 트랙에서는 한 번 재생한다.** 반복되는 마찰음은 [버티기](combat-and-holds.md)에서 따로 다룬다.

MCP 없이도 [검색 도구](../../Tools/Art/PixelFX/sounds.mjs)를 쓸 수 있다. 설치된 Node.js로 실행하며 네트워크는 쓰지 않는다. 저장할 때 기존 폴더는 거부한다.

```powershell
node Tools/Art/PixelFX/sounds.mjs list "방어"
node Tools/Art/PixelFX/sounds.mjs export block Build/방패01
```

[에디터](../systems/level-editor.md)에서는 **+ 효과음**을 눌러 제자리에 넣는다. 전투와 조작에 사용하던 29개도 고를 수 있다. 내장곡과 마찬가지로 저장한 맵은 게임에서 이 소리를 불러온다. WAV를 복사하거나 개발용 폴더를 지정할 필요가 없다.

### 원본에서 WAV 다시 만들기

직접 합성할 때만 Node.js 24와 비어 있는 두 경로가 필요하다. [제작 코드](../../Tools/Audio/render-cues.mjs)는 버전과 원본 변경 여부를 확인하고 길이, 음량과 최고 레벨을 검사한다. 아래 명령은 비교용 사본을 만든다.

```powershell
git clone https://github.com/maximilianfeix/plinkfx.git Build/plinkfx-source
git -C Build/plinkfx-source checkout --detach 7e5f6a477037679a29df9c5141e9853b1267e7d8
node Tools/Audio/render-cues.mjs Build/plinkfx-source Build/비교용효과음
```

## 시트를 무대에 올리기

1. 타임라인에서 시작할 박을 선택한다. **무대 → 레이어 → 그림 불러오기**를 누른다. 배경 트랙의 잠금은 먼저 푼다.
2. PNG 옆에 있는 시트 JSON을 고른다. 예를 들어 검을 맞받을 때 쓸 시트는 `parry.json`이다. `recipe.json`은 제작용 설정이다.
3. 그림을 원하는 곳에 놓고 **스프라이트 시트**를 펼친다. 한 번 터지는 효과는 **한 번 재생**, 불이 계속 타는 효과는 **시작 박부터 반복**을 쓴다. **첫 칸 표시 후 반복**은 시작 전에도 첫 칸이 보인다.
4. **속도 기준**에서 **초**를 고르면 BPM이 변해도 곡 시간 기준으로 같은 속도다. **박**을 고르면 템포를 따라간다. 예를 들어 16칸을 두 박에 걸쳐 재생하려면 **한 박에 넘길 칸**을 8로 맞춘다. 기준을 바꿀 때는 시작 박의 BPM으로 환산한다.
5. 시작 직전, 재생 중, 끝난 다음 박을 확인한다. 첫 칸이 비어 있는 효과도 있다. `.bmstage`로 저장하면 시트 그림과 재생 설정도 함께 들어간다. 다시 열 때 외부 JSON을 찾지 않는다.

가져올 수 있는 파일은 [PixelFX의 고정 격자 시트](../../Assets/02.Scripts/Manager/PixelFxSheet.cs)다. PNG와 JSON을 같은 폴더에 둔다. PNG는 16MB까지, 한 변은 4096픽셀까지다. JSON은 2MB까지다. 가로와 세로는 각각 64칸 이내여야 한다. 마지막 줄의 빈 칸은 건너뛴다. 각 칸의 크기와 재생 시간이 같아야 하며, 잘라내거나 회전해 채운 시트는 읽지 않는다. 원점은 첫 칸의 왼쪽 위에서부터 잰다.

## 검을 맞댄 불씨

[불씨 원본](../../Tools/Art/PixelFX/blade-lock.mjs)은 64×64픽셀 16칸을 4행 4열로 담는다. [전투 화면](../../Assets/02.Scripts/Level/BattleHold.cs)은 실제로 버틴 시간에 맞춰 초당 24칸씩 읽는다. 무기마다 파편의 방향과 색을 바꾸고 반 박마다 검에 힘을 싣는다. 놓치거나 밀어낸 뒤에는 남지 않는다. 강한 빛을 끄면 밝은 맥동을 줄이고 움직임을 줄이면 불씨가 제자리에서 멈춘다.

공식 맵의 그림을 바꿀 때는 **검을 맞댄 불씨**의 PNG를 4행 4열로 유지한다. 이 그림은 칼끝을 따라간다. 타임라인에 별도의 시트를 올리면 정해진 박에 재생되므로 방어 실패 여부와 상관없이 보인다.

## 놓쳤을 때의 불꽃

[피격 불꽃](../../Assets/Resources/BeatArt/PixelFX/crit-hit.png)은 `impacts/crit-hit`을 좌우로 뒤집고 시드 321로 그렸다. 팔레트는 어두운 쪽부터 `#69253f`, `#c7252b`, `#ff5233`, `#ff9967`, `#fff3d8` 순서다. [시트 정보](../../Assets/Resources/BeatArt/PixelFX/crit-hit.sheet.json)는 한 칸에 216×136픽셀, 가로 5칸과 세로 6칸, 총 28장이다. [실제 피격](../../Assets/02.Scripts/Level/BattleRevival.cs)은 다음 탄이 보이도록 첫 18장 안에서 마무리한다. 섬광을 끄면 처음 네 장을 건너뛴다. 동작을 줄이면 5번째 그림을 고정하고 투명도만 바꾼다.

## 새 그림 찾기

감자밭을 지켜라 프로젝트의 [PixelFX](https://github.com/patch-gg/pixelfx/tree/5294518ce7c72e48b6100a744596e0acf57f2826) 사용법을 Unity에 맞췄다. 원본 효과 244개와 전투용 불씨 1개를 검색할 수 있다. [MIT 고지](../../Assets/StreamingAssets/ArtAndAudio.txt)를 게임과 함께 배포한다. 언리얼 전용 서버와 플러그인은 사용하지 않는다.

- 이 저장소의 [스킬](../../.agents/skills/pixelfx/SKILL.md)과 [프로젝트 설정](../../.codex/config.toml)은 새 Codex 세션에서 확인한다. 신뢰한 프로젝트에서 해당 설정을 읽는다. [Codex 스킬](https://developers.openai.com/codex/skills)과 [MCP 설정](https://developers.openai.com/codex/mcp)을 참고한다.
- [로컬 서버](../../Tools/Art/PixelFX/mcp.mjs)는 [표준 입출력](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports)을 사용한다. `search_effects`로 이름과 ID를 찾고 `preview_effect`에 정확한 ID를 건네면 대표 칸을 볼 수 있다. 파일을 쓰는 도구는 없다.
- 제작 도구에는 Git과 Node.js 18 이상이 필요하다. 기본 작업 사본은 `~/.codex/cache/pixelfx-5294518`이다. 다른 위치를 쓰려면 환경 변수 `PIXELFX_HOME`에 경로를 넣는다. 도구는 원본 버전과 파일 변경 여부를 확인한다. 감자밭에서 쓰던 작업 사본은 그대로 둔다.

처음 설치할 때만 빈 경로를 골라 원본을 준비한다.

```powershell
$env:PIXELFX_HOME = Join-Path $HOME ".codex/cache/pixelfx-5294518"
git clone https://github.com/patch-gg/pixelfx.git $env:PIXELFX_HOME
git -C $env:PIXELFX_HOME checkout --detach 5294518ce7c72e48b6100a744596e0acf57f2826
```

저장소 루트에서 다음처럼 검색하고 내보낸다. 이미 있는 폴더는 덮어쓰지 않는다.

```powershell
node Tools/Art/PixelFX/effects.mjs list "받아치기"
node Tools/Art/PixelFX/effects.mjs export impacts/parry Build/PixelFX/parry-01
node Tools/Art/PixelFX/check.mjs
```

`contact.png`에서 예고와 가장 밝은 순간, 잔광을 본다. 에디터에서는 `parry.json`을 고른다. `recipe.json`에는 버전, 효과 ID와 설정이 남는다. 새 효과를 배포할 때는 함께 나온 `LICENSE.txt`도 보관한다. 검사는 [개발용 예시 8개](../../Assets/Editor/SheetSamples/)와 불씨의 PNG, JSON을 다시 만들어 대조한다. WAV 274개의 형식과 길이, 검색과 미리 듣기도 검사한다.
