# BeatMonster

> 전투 영상, 비교 화면과 시험 녹음은 작업한 PC의 `.local/previews/`에 보관한다. 저장소를 새로 받으면 이 자료는 포함되지 않는다.

풍차 마을의 호밀 사범에게 검을 배우고 왕성까지 나아간다. 가는 금빛 테두리가 보이면 **J**로 베고 굵은 푸른 테두리가 보이면 **F**로 튕긴다. 엄니나 검 끝에 흰 선과 보라색 외곽선이 보이면 닿는 순간부터 **F**를 길게 누른다. [플레이어의 검에 붙은 선](.local/previews/hold-light.mp4)이 짧아지다가 상대를 밀어내면 손을 뗀다.

나루터에서는 발을 딛고 여울의 물살을 막는다. 다리에서는 끝까지 버텨 한 걸음씩 앞으로 간다. 폐광과 고갯길에서는 상대를 따라 달린다. [열여섯 전투의 발걸음](.local/previews/stage-motion-v20.mp4)과 [같은 박에서 전후 비교](.local/previews/footwork-v20.mp4)를 볼 수 있다. [내 맵에서 이동 방식 고르기](docs/systems/level-editor.md#맵마다-이동-방식-바꾸기)

[왕성까지 가는 길](.local/previews/boss-battles.mp4)에서 열여섯 전투를 한 구절씩, [돌진을 막는 장면](.local/previews/rushes.mp4)에서 보스가 검 앞까지 왔다가 돌아가는 동작을 이어 본다. 실제 게임의 자동 연주를 녹화했다. [열여섯 곡](docs/music-credits.md)은 HydroGene의 CC0 음악이다.

[보스 기술 도감](docs/design/journey.html)에서 72개 구간을 볼 수 있다. **순서 가리기**를 켜고 어떤 순서로 베고 막을지 맞혀 보자. [전체 요약 영상](.local/previews/journey.mp4)에서 준비 동작부터 타격까지 이어 본다.

[그림 작업실](Tools/Art/Preview/index.html)에서 원하는 장면을 멈추고 보스나 탄, 화면 버튼을 누르면 어떤 PNG를 고칠지 찾을 수 있다. 이름 옆의 네 칸 아이콘을 누르면 [보스와 탄막](.local/previews/studio-cast.png)을 한눈에 비교할 수 있다. [클립 스튜디오로 작업하는 법](Tools/Art/Preview/README.md)

[보스와 탄막 작화 규격](docs/design/stage-art.md#보스와-탄막을-다시-그릴-때)에서 캔버스와 기준점을 확인한다. 이 PC의 `Build/Art-Sizes-v21/index.html`에서 원화 크기와 실제 화면을 비교하고 해당 PSD를 받을 수 있다.

[산기슭 나루터 한 곡](.local/previews/jetty-v20.mp4)을 처음부터 끝까지 볼 수 있다. [여울의 기술만 골라 보기](.local/previews/river-skills-v20.mp4)에서는 물수제비를 세 번 베고 방울에서 갈라져 나온 물결을 두 번 벤다. [기술별 원화](Tools/Art/JourneySheets/Skills.md)에서 같은 보스의 기본 탄과 기술에 쓰는 그림을 비교할 수 있다.

새 보스전은 **레벨 에디터 → 파일 → 새 맵 → 맵 → 내장곡 선택**에서 시작한다. [여섯 곡 미리 듣기](.local/previews/cc0-battles.mp3)와 [전체 곡 목록](docs/design/music-library.md)에서 어울리는 곡을 찾아보자. **MIDI 포함**을 고르면 악기별로 채보를 만들 수 있다. [첫 여덟 마디 만들기](.local/previews/making-a-map-v18.mp4)를 따라 하거나 [예제 맵](docs/examples/battle-theme-iii.bmstage)을 열어 [실제 전투](.local/previews/first-eight-v18.mp4)와 비교해 보자.

[버전 19 전후 비교 영상](.local/previews/proportions-v19.mp4)과 [비교 사진](.local/previews/landing-v19.png)에서 푸딩과 여울의 크기, 발사대와 초소의 비율을 확인한다. [열여섯 보스의 마지막 일격](.local/previews/finishers-v20.mp4)은 전투 순서대로 모았다. [그림 작업실](Tools/Art/Preview/index.html#battle/SlimeRush/2)에서는 **마지막 일격**을 골라 그림을 한 장씩 확인한다.

## 처음 시작할 때

1. Unity에서 [TitleScene](Assets/01.Scenes/TitleScene.unity)을 연다. [프로젝트 버전](ProjectSettings/ProjectVersion.txt)을 확인한다. 이 PC에서는 `Build/BeatMonster-v21/BeatMonster.exe`로 버전 21을 실행한다. 설정은 이전 미리보기와 공유한다.
   `편집용 맵`에는 맵 사본, `그림 작업실`에는 웹페이지와 PNG, 작화용 PSD가 있다. `BeatMonster-Windows-x64-v21.zip`에는 Windows 실행에 필요한 파일만 담았다. 전곡 자동 연주는 `Build/BeatMonster-v20/영상`에 있다.
2. 보정에서 기본은 1을 누른 뒤 16번, 블루투스는 2를 누른 뒤 8번 친다. 좌우 방향키로 10ms씩, Shift를 함께 누르면 1ms씩 조절한다. Enter로 적용한다. Esc로 넘기면 기존 값을 쓴다.
3. **1 바람들 마을 → 풍차 마을**에서 시작한다. 첫 곡에서 안내가 나오면 해당 키를 눌러 노래를 재개하고 실제 탄이 도착할 때 다시 친다. Esc로 일시정지하고 음악과 효과음 크기를 바꾼다. 판정과 기기별 보정, 움직임, 섬광은 타이틀의 설정에서 조절한다.
4. 숫자 키 1~4로 지역을 고르고 좌우 방향키로 곡을 바꾼다. Enter로 시작한다. [게임 진행과 조작](docs/game-direction.md)에 처치 조건과 조작 방법을 정리했다.

주인공 머리 위의 **하트 세 개**가 내 체력이다. 탄을 놓치거나 긴 방어를 일찍 풀면 한 칸씩 줄어든다. 마지막 한 칸을 잃으면 [깃발까지 날아가 착지하는 순간](.local/previews/hearts.mp4) 하트가 다시 찬다. 깃발을 지나기 전이면 곡 처음으로 돌아간다.

J와 F를 **15ms 이내에 둘 다 새로 누르면** 판정 범위에 있는 탄 하나를 놓친다. 빈 박에서는 체력이 줄지 않는다. 헛친 뒤 다음 입력을 막는 시간은 없다. F로 이미 버티고 있을 때 J로 베는 동작은 그대로 된다. [두 동작을 비교한 7.6초 영상](.local/previews/chord-input.mp4)에서 왼쪽 아래의 F와 J를 보자.

| 먼저 해 볼 전투 | 어디를 볼까 |
| --- | --- |
| [1-1 풍차 마을](docs/design/journey.html#Sparrow/Long) | 21박에 사범의 방패를 받고 23박까지 버틴다. |
| [1-4 버섯 숲의 결투](docs/design/journey.html#Toadstool/Long) | [첫 돌진은 두 박, 다음은 네 박](.local/previews/mushroom-rush.mp4)이다. 134박에 손을 떼고 136박에 다시 받는다. |
| [2-3 폐광의 지름길](docs/design/journey.html#SteamCrab/PincerSnap) | 집게를 받치고 다른 손으로 이음새를 벤다. 톱니바퀴가 오면 겉날과 붉은 심을 반 박 간격으로 두 번 벤다. |
| [3-1 북소리 초소](docs/design/journey.html#DrumBoar/Long) | 24박과 25박에 화살을 베고 26박에 무거운 화살을 막는다. [27박부터 멧돼지의 엄니를 받친다.](.local/previews/tusk-rush.mp4) |
| [3-2 찢어진 군기](docs/design/journey.html#SilkWeaver/ThreadPull) | 24박에 거미줄을 받치고 25박과 26박에 매듭을 벤다. |
| [3-4 해자를 건너서](docs/design/journey.html#SiegeTurtle/Counterweight) | 쇠구슬을 되받아쳐 다리 위 도르래를 맞힌다. |
| [4-2 달빛 정원](docs/design/journey.html#MoonOwl/Long) | 부엉이가 한 번 날아오른 뒤 다시 덮친다. 172박과 176.5박에 나눠 받는다. |
| [4-4 왕좌에 깃든 망령](docs/design/journey.html#BellWraith/Final) | 망령 기사단을 뚫고 마지막 네 타를 끝낸 뒤 종이 부서지는 순간까지 본다. |

## 채보와 그림 만들기

- **채보만 보기**를 누르면 [파형과 세 줄의 입력](.local/previews/rhythm-workbench.png)이 남는다. 노트를 옮기면 연결된 동작과 소리도 따라간다. 왕좌 전투에서는 아래 **반 박 연타**를 열어 [두 타 사이의 간격](.local/previews/editor-halves.png)을 확인하고 앞 동작부터 반복한다.
- [분열탄을 만드는 22초 영상](.local/previews/split-editor.mp4)처럼 14박을 고르고 **채보 → 갈라질 탄 만들기**를 누른다. **도착할 박**에 16을 쓰고 **베기 추가**, 17을 쓰고 **방어 추가**를 누른다. 14박에는 누를 키가 없다.
- **분열 예시 보기**에서는 첫 타를 기준으로 넣는다. **버섯 숲의 결투** 16박에서 **깨진 거울**을 고르면 거울은 14.5박에 깨지고, 16박에 베고 16.5박에 막는다. **돌아가기**나 Esc로 미리 보기만 닫을 수 있다.
- **연출 → 카메라 → 움직임 비교**로 [같은 구간에서 구도를 바꿔 본다](.local/previews/camera-editor.mp4). 원래 모습은 **현재 화면**에서 확인하고 마음에 드는 구도에서 **이 연출 넣기**를 누른다.
- **채보 → 노트 만들기**에서 PNG나 시트를 불러오고 [파티클을 붙인다](.local/previews/custom-note.png). 같은 그림과 효과는 **내 노트**에서 다시 쓴다.
- **맵 → 새 보스 만들기**에서 대기 그림을 등록한다. **연출 → 보스 → 보스 동작**에서 [직접 추가한 동작](.local/previews/custom-boss.png)을 원하는 박에 놓는다. 노트와 동작을 선택해 **공격으로 저장 → 이 보스의 공격에 추가**를 누르면 다음 구절에 다시 쓸 수 있다.

## 보스 기술 하나만 연습하기

**레벨 에디터 → 내장 맵**에서 맵을 열고 **채보 → 맵에서 찾기**를 누른다. 공격을 고르고 박을 누르면 준비 직전으로 이동한다. **반복 연주**로 직접 치거나 자동 연주로 본다. 버섯 숲에서 132박을 고르면 두 번째 돌진이 끝나고 표고가 돌아오는 데까지 이어진다. [구간 찾기](.local/previews/rush-find.png), [누르고 뗄 박](.local/previews/rush-page.png), [편집기 사용법](docs/systems/level-editor.md)

**내장 맵 → 제작 예제 → [꽃잎 토끼와 숨바꼭질](docs/examples/custom-art/README.md)**을 열면 [노트와 파티클, 보스 동작을 넣은 예제](.local/previews/custom-art.mp4)를 직접 고칠 수 있다.

![검객 표고의 연속 돌진을 반복해서 연습하기](.local/previews/rush-loop.png)

[타임라인에서 탄과 연출 읽기](docs/systems/level-editor.md#타임라인-표식-읽기)에서 검과 방패, 버티기 길이와 아래 여섯 줄의 아이콘을 확인할 수 있다. 그림이 작으면 마우스를 올린다. 화면 아래에 해당 탄의 그림과 박이 나온다.

![26박에서 28박까지 사슬을 버티는 구간](.local/previews/markers.png)

## 원하는 박에 효과음 넣기

**효과음**이나 S로 [소리 목록](.local/previews/sounds.png)을 연다. 칼, 방패, 번개처럼 이름이나 동작을 검색하고 **듣기**로 비교한다. **추가**를 누르면 현재 박에 소리가 들어간다. [효과음 트랙](.local/previews/sound-track.png)에서 위치와 음량, 음높이와 재생 조건을 바꿀 수 있다. 전투음 32개, 조작음 11개와 8비트 효과음 274개 중에서 고른다. [효과음 넣기](docs/systems/level-editor.md#효과음-넣기)

[16초 편집 영상](.local/previews/place-sound.mp4)에서 무너진 돌다리 25박에 ‘칼 뽑기’를 넣는다. [소리만 비교하기](.local/previews/sound-before-after.wav)에서는 두 번째 연주에 칼을 뽑는 소리가 들린다. [돌다리 효과음 연습](docs/examples/sound/돌다리%20효과음.json)을 편집기에서 열면 사슬을 막은 경우와 놓친 경우에 서로 다른 소리가 나는 [두 가지 결과](.local/previews/sound-response.mp4)를 직접 들어 볼 수 있다.

## 그림 고치기

**연출**에서 [날씨와 먼지](docs/design/stage-art.md#날씨와-먼지)를 넣고 양, 바람, 입자의 배치를 조절한다. [15초 비교 영상](.local/previews/weather.mp4)에서 위가 수정 전, 아래가 수정 후다.

클립 스튜디오에서 작업할 때는 `Build/BeatMonster-v21/그림 작업실/index.html`을 열고 `작업용` 아래의 PNG를 같은 이름으로 내보낸다. **원본 비교**를 켜고 경계선을 움직이면 달라진 부분이 보인다. **그림만**에서 [베기와 방어, 버티기 외곽선](.local/previews/studio-ink.png)을 번갈아 씌워 볼 수 있다.

![화면에서 원화를 고르는 그림 작업실](.local/previews/studio-art.png)

맵 하나만 바꿀 때는 `그림 작업용`에서 한 스테이지를 골라 그 안의 `images`를 수정한다. 작업실에서 **작업 폴더 열기**로 그 스테이지를 연결한다. 게임에서 확인할 때는 레벨 에디터로 `level.json`을 열고 **무대 → 레이어 → 연결한 PNG 새로고침**을 누른다. 편집 사본과 내장 맵은 기록을 따로 쓴다.

직접 꺼낼 때는 **파일 → 내장 그림까지 꺼내기 → 이 맵에서 쓰는 그림**을 고른다. **무대 → 레이어 → 그림 불러오기**로 PNG 한 장이나 애니메이션 시트의 JSON을 넣을 수 있다. [토끼 맵으로 연습하기](docs/examples/custom-art/README.md), [그림과 화면 효과](docs/design/stage-art.md), [원화와 생성 지시문](Tools/Art/JourneySheets/README.md), [제작 스킬과 파일 형식](docs/design/pixelfx.md)을 참고한다.

## 제작 자료

- [직접 만든 맵을 MP4로 녹화하기](Tools/Playback/README.md)
- [열여섯 곡의 밀도와 기술 구성](docs/design/stage-review.md)과 [기존 곡으로 들어 보는 8마디](docs/design/rhythm-lab.html)
- [공격과 방어, 보스별 버티기](docs/design/combat-and-holds.md), [134프레임 뷰어](docs/design/pose-guide.html), [고양이 체형을 얹은 PSD와 투명 시트](docs/design/posing.md)
- [탄과 에디터가 프레임에 미치는 영향](docs/performance.md)과 [전곡 입력 검사](docs/validation.md)
- [카메라와 기믹 만들기](docs/design/editor-plan.md), [BPM 후보와 자동 생성 방식](docs/design/music-analysis.md)
- [리듬 퀘스트 개발일지에서 배운 점](docs/design/rhythm-quest-notes.md), [박자와 판정](docs/systems/rhythm.md)
- [음악 출처](docs/music-credits.md), [개발 문서](docs/README.md), [검증 결과](docs/validation.md), [작업 지침](AGENTS.md)

HTML 도구는 저장소를 내려받은 뒤 브라우저에서 직접 연다. 리듬 비교는 저장소의 기존 MP3를 사용한다. 편집과 판정의 기준은 Unity 게임이다.
