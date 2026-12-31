# BeatMonster 문서

> 전투 영상, 비교 화면과 시험 녹음은 작업한 PC의 `.local/previews/`에 보관한다. 저장소를 새로 받으면 이 자료는 포함되지 않는다.

[처음 연주하는 법](game-direction.md)과 [열여섯 전투 맛보기](../.local/previews/boss-battles.mp4)에서 모험을 시작한다. [보스 기술 도감](design/journey.html)에서 72개 구간의 준비와 발사, 맞닿는 순간을 골라 볼 수 있다. [돌진을 밀어내는 일곱 전투](../.local/previews/rushes.mp4)도 이어서 볼 수 있다.

[장소마다 달라지는 발걸음](../.local/previews/stage-motion-v20.mp4)을 보고 [이전 버전과 비교](../.local/previews/footwork-v20.mp4)한다. [네 가지 이동 방식](game-direction.md#어디서-달리고-어디서-멈추나)과 [버전 20 검증 기록](validation.md#windows-버전-20)을 볼 수 있다.

[보스와 장식 전후 비교](../.local/previews/proportions-v19.mp4)와 [열여섯 보스의 마지막 일격](../.local/previews/finishers-v20.mp4)에서 쓰러진 자세와 주변 장식을 확인한다. [보스별 측정값](measurements/landing-v19.csv)과 [검증 방법](validation.md#windows-버전-19)을 함께 볼 수 있다.

[보스와 탄막 작화 규격](design/stage-art.md#보스와-탄막을-다시-그릴-때)과 [PSD에 대응하는 PNG 387장](measurements/canvases-v21.csv)에서 다시 그릴 크기와 경로를 확인한다.

[그림 작업실에서 CLIP과 PNG 확인하기](../Tools/Art/Preview/README.md)에서 저장한 셀을 전투 장면에서 보는 방법을 확인한다. [PNG만 열기](../Tools/Art/Preview/index.html)와 [올려베기 두 장 겹쳐 보기](../.local/previews/studio-trace.png)로 자세를 맞춘다.

[분열탄 직접 만들기](../.local/previews/split-editor.mp4)에서 준비와 도착 박을 따로 정하는 법을 본다. [보스의 연속 돌진](../.local/previews/rush-page.png)을 찾은 뒤 [반복 연주](../.local/previews/rush-loop.png)로 확인한다.

[전투곡 여섯 곡 듣기](../.local/previews/cc0-battles.mp3)와 [편집기의 곡 목록](design/music-library.md)에서 새 보스전에 쓸 노래를 고른다. [산기슭 나루터](../.local/previews/river-skills.mp4)에서 공격마다 어떻게 모양이 달라지는지 보고 [투사체 원화](../Tools/Art/JourneySheets/Skills.md)에서 해당 그림을 찾는다.

| 하고 싶은 일 | 읽을 문서 | 직접 확인할 곳 |
| --- | --- | --- |
| 갈라지는 탄을 직접 만든다 | [큰 탄부터 놓는 방법](systems/level-editor.md#두-갈래로-나누기) | [조각의 움직임 바꾸기](../.local/previews/split-editor.mp4) |
| 카메라 연출을 비교한다 | [여섯 가지 구도](design/editor-plan.md#카메라-연출-여섯-가지) | [비교하고 넣기](../.local/previews/camera-editor.mp4) |
| 음악을 들으며 입력만 고친다 | [파형과 세 줄의 채보](systems/level-editor.md#음악을-들으며-채보만-고치기) | [채보만 보기](../.local/previews/rhythm-workbench.png), [20박을 옮긴 화면](../.local/previews/hare-rhythm.png), [따라간 동작](../.local/previews/hare-cue.png) |
| 그림과 파티클로 새 노트를 만든다 | [꽃잎 토끼 예제](examples/custom-art/README.md) | [그림 칸](../.local/previews/custom-grid.png), [입자 꼬리](../.local/previews/custom-trail.png) |
| 보스에게 직접 그린 동작을 붙인다 | [새 보스와 자유 동작](systems/level-editor.md#새-보스와-자유-동작) | [동작 고르기](../.local/previews/custom-boss.png), [자동 연주](../.local/previews/custom-art.mp4) |
| 하트를 잃었을 때 어디서 다시 시작하는지 본다 | [체력과 체크포인트](systems/rhythm.md#체력과-체크포인트) | [풍차 마을에서 세 번 놓친 장면](../.local/previews/hearts.mp4) |
| 편집한 맵을 소리와 함께 녹화한다 | [자동 연주 녹화](../Tools/Playback/README.md) | [열여섯 전투 요약](../.local/previews/journey.mp4) |
| 기술을 찾고 한 구간을 반복한다 | [기술과 난이도](design/stage-review.md) | [공격 찾기](../.local/previews/rush-find.png), [소환 시각과 입력](systems/rhythm.md) |
| 보스와 탄을 직접 그려 바꾼다 | [보스 시트](../Tools/Art/BossSheets/README.md), [배경과 기술 시트](../Tools/Art/JourneySheets/README.md) | [전투 화면에서 그림 찾기](../.local/previews/studio-art.png) |
| 박자에 맞춘 소리와 입력을 비교한다 | [리듬 퀘스트 개발일지와 적용한 부분](design/rhythm-quest-notes.md) | [녹음 세 가지](design/sync-review.html), [효과음 비교](../.local/previews/foley-ab.wav) |
| 마지막 일격과 결과를 확인한다 | [판정과 처치 조건](systems/rhythm.md) | [종지기와 마지막 네 타](design/journey.html#BellWraith/Final) |
| 한 곡에서 손을 쉴 자리를 찾는다 | [열여섯 전투의 밀도와 재도전 구간](design/stage-review.md) | [왕좌 채보 전후 비교](../.local/previews/bell-tempo.mp4), [일곱 전투의 연속 공격](../.local/previews/tempo-highlights.mp4), [8마디 듣기](design/rhythm-lab.html) |
| 베기와 방어의 색을 비교한다 | [탄막과 긴 방어](design/combat-and-holds.md) | [탄의 원색과 테두리](../.local/previews/ink-colors.png), [원화와 테두리](../.local/previews/ink-rows.png), [흑백](../.local/previews/ink-grey.png), [수정 전후 전투](../.local/previews/ink-motion.mp4) |
| 검에 불씨를 붙이고 무대에 효과를 넣는다 | [PixelFX 제작 스킬](design/pixelfx.md) | [무기 네 가지 막기](../.local/previews/telegraphs/holds.mp4) |
| 탄을 골라 버티기 길이를 바꾼다 | [표식 읽기](systems/level-editor.md#타임라인-표식-읽기) | [탄과 연출 아이콘](../.local/previews/markers.png) |
| 배경에 날씨와 먼지를 넣는다 | [날씨와 먼지](design/stage-art.md#날씨와-먼지) | [수정 전후](../.local/previews/weather.mp4) |
| 빈 박이나 연출에 소리를 넣는다 | [효과음 트랙](systems/level-editor.md#효과음-넣기) | [소리 목록](../.local/previews/sounds.png), [위치와 음량](../.local/previews/sound-track.png), [성공과 실패](../.local/previews/sound-response.mp4) |
| 미래의 탄과 편집기 재생 비용을 확인한다 | [프레임 측정](performance.md) | [구간별 결과](measurements/render-cost.csv), [전곡 검사](validation.md) |
| 졸라맨 위에 캐릭터를 그린다 | [작화와 교체 순서](design/posing.md) | [뷰어](design/pose-guide.html), [PSD](poses/) |
| 공식 맵의 그림을 고치고 박자에 맞춰 움직인다 | [무대, 그림 편집과 후처리](design/stage-art.md) | [편집과 전투](../.local/previews/studio-tour.mp4), [예제 맵](../Assets/StreamingAssets/StageExamples/ClockForest.bmstage) |
| 버튼 소리와 동작을 확인한다 | [게임과 에디터 화면](design/ui-style.md) | [조작 영상](../.local/previews/ui-tour.mp4), [11개 소리](../.local/previews/ui-sounds.wav) |
| 새 곡을 열고 저장한다 | [런타임 에디터와 단축키](systems/level-editor.md) | [파일 메뉴](../.local/previews/editor-files.png) |
| 탄도, 카메라, 반응을 묶는다 | [장면 제작 예제](design/editor-plan.md) | [추가 메뉴](../.local/previews/cues.png) |
| 보스가 다른 곡에 구절을 복사한다 | [패턴을 보관하고 붙여넣기](systems/level-editor.md) | [보관함](../.local/previews/shelf.png), [사슬로 바뀐 긴 방어](../.local/previews/adapted.png) |
| 자동 초안의 근거를 확인한다 | [BPM과 MIDI, 생성 절차](design/music-analysis.md) | [작업 구간과 밀도](../.local/previews/editor-generator.png), [8마디와 속공 비교](../.local/previews/speed-draft.png) |
| 판정과 재시작을 바꾼다 | [음악 시계, 판정, 기록](systems/rhythm.md) | [LevelManager API](../LevelManager_API_Documentation.md) |
| 프로젝트를 수정한다 | [폴더별 책임](architecture/project-structure.md), [이름과 호환성](architecture/refactoring.md), [화면 기준](design/ui-style.md) | [검사 방법](development.md), [실행 결과](validation.md), [에이전트 지침](../AGENTS.md) |

## 이전 시안 비교하기

[같은 곡의 48타와 17타](design/duel-review.html), [도착은 같고 출발은 다른 속공](../.local/previews/dart-compare.mp4), [이전 보스 도감](design/boss-gallery.html), [시계탑 영상](../.local/previews/clocktower.mp4)과 [속공 연습 파일](examples/flight/README.md)은 이전 설계를 비교하는 자료다. [당시 채보](../Tools/Charts/BeforeJourney/)는 개편 당시 상태로 보관한다.

`systems`에는 현재 동작을, `design`에는 제작 의도와 예제 및 실험 결과를 담았다. 브라우저 비교 도구는 개편 전 데이터와 제작 가설을 보존한다. 실제 채보는 [Resources/Chapters](../Assets/Resources/Chapters)에 있다.
