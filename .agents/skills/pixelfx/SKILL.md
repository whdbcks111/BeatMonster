---
name: pixelfx
description: BeatMonster에서 쓸 픽셀 애니메이션과 8비트 효과음을 찾고 미리 듣거나 본 뒤 PNG 시트와 WAV를 내보낸다. PixelFX, PlinkFX, 검을 맞댄 불씨, 공격과 방어의 효과음 제작에 쓴다.
---

# 그림과 소리 만들기

무기가 움직이기 전, 칼이 닿는 박, 밀어내는 동안, 반격을 구분한다. 같은 효과를 여러 순간에 반복하지 않는다. 이름과 검색 도구는 작업 환경에서만 쓴다. 에디터에 스킬 이름이나 전용 메뉴를 만들지 않는다.

## 효과음

1. 프로젝트의 `pixelfx` MCP에서 `search_sounds`에 `{"query":"방패"}`를 보내고 `preview_sound`에 `{"id":"block"}`을 보낸다. 원본 WAV와 길이, 음량, 채보용 ID를 확인한다. `loop: true`로 반복 가능한 소리만 찾을 수 있다.
2. MCP가 없으면 저장소 루트에서 `node Tools/Art/PixelFX/sounds.mjs list "칼"`을 실행하고 [WAV](../../../Assets/Resources/BeatCues/)를 듣는다. 사본이 필요할 때만 `node Tools/Art/PixelFX/sounds.mjs export sword-clash Build/검격01`처럼 **새 폴더**를 지정한다. 기존 음원과 사용자 설정은 보존한다.
3. 채보에 놓을 때는 **+ 효과음**에서 찾는다. JSON에는 `CueKind.Sound`의 `preset`으로 검색 결과의 `sfx/sword-clash` 같은 이름을 쓴다. [에디터 사용법](../../../docs/systems/level-editor.md)을 확인한다. 조건이 **항상**인 소리는 판정 박에 예약한다. 마찰음은 실제 버티는 시간에만 이어진다.
4. 단독 재생과 곡 위에서 각각 듣고, 정지와 이어 듣기, 음소거, 구간 반복에서 잔음과 겹침을 검사한다. CC0로 공개된 소리와 MIT 합성기 코드를 구분한다. [원본과 재제작 절차](../../../docs/design/pixelfx.md)를 따른다.

## 애니메이션

- 같은 서버의 `search_effects`와 `preview_effect`로 효과의 시작과 반복 여부를 찾는다. 서버를 쓸 수 없으면 `node Tools/Art/PixelFX/effects.mjs list "받아치기"`를 실행한다. [제작 절차](../../../docs/design/pixelfx.md)에서 고정한 원본을 사용한다.
- `node Tools/Art/PixelFX/effects.mjs export impacts/parry Build/PixelFX/parry-01`로 새 폴더에 내보낸다. `contact.png`에서 첫 칸, 가장 밝은 칸, 잔광과 반복 경계를 본다. `recipe.json`과 [MIT 고지](LICENSE.txt)를 보관한다.
- 새 시트를 그릴 때는 작업 사본의 `docs/AUTHORING.md`와 `src/fx`에서 사례를 확인한다. 다른 프로젝트가 쓰는 원본 캐시를 수정하지 않는다. 원본 도구의 검사 대상에 실제 효과 ID가 포함됐는지 본다.
- **무대 → 레이어 → 그림 불러오기**에서 시트 PNG와 한 쌍인 JSON을 연다. 기준점, 재생 속도, BPM 변경 전후, 마지막 빈칸과 되감기를 확인한다. 묶음으로 저장하고 원래 PNG 없이 다시 연다.
- [버티기](../../../Assets/02.Scripts/Level/BattleHold.cs)처럼 입력에 반응해야 하는 효과는 실제 입력 상태를 읽는다. 판정선을 가리지 않는지, 일찍 놓거나 반격할 때 멈추는지, 움직임 줄이기와 섬광 끄기에서 구별되는지 본다. 연출 때문에 곡 시간을 멈추지 않는다.
