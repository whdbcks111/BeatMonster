# LevelManager 사용 계약

[LevelManager](Assets/02.Scripts/Manager/LevelManager.cs)는 `_02.Scripts.Manager`의 씬별 MonoBehaviour다. [GamePlayEssential](Assets/08.Prefabs/GamePlayEssential.prefab)에 연결되어 있다. 같은 오브젝트의 AudioSource, 메인 카메라, Player, 배경과 바닥 참조를 사용한다. GameScene과 LevelEditor에서 각각 생성되고 씬 종료 시 자신이 로드한 곡과 Addressables 핸들을 해제한다.

## 초기화와 로드

- `instance`는 Awake부터 유효하다. `Start`에서 `boss`, `ground`, `background` 라벨을 읽는다. `isLoaded` 또는 `onLoaded`로 준비 완료를 확인한다. 로드된 다음 `playAtLoaded`가 켜져 있으면 재생한다.
- `await LoadLevel(string path)`는 `$Stage1-2`, `$Chapters/MushroomDuel` 또는 외부 JSON, `.bmstage`, 같은 형식의 `.zip` 경로를 받는다. `LevelFiles.StageExample`은 예제 달을 감는 숲의 경로다. `await LoadLevel(Level level)`은 전달한 객체를 현재 데이터로 사용한다. 캐시에서 가져왔다면 `Copy()`를 넘긴다. 보스와 지원 탄종을 확인하고 곡을 연 뒤 세션을 초기화한다.
- `await LoadMusic(string path)`는 곡만 교체하고 0박으로 이동한다. 편집기의 실행 취소가 필요하면 [EditorFiles](Assets/02.Scripts/UI/EditorFiles.cs)의 `SwitchMusic`처럼 `PreparePreviewMusic(next)`이 성공한 뒤 문서와 미리보기를 교체한다. 이 메서드는 편집기에서만 참을 반환한다.
- `await SaveLevel(path)`는 현재 데이터를 외부 JSON이나 `.bmstage`로 저장한다. [StagePackage](Assets/02.Scripts/Manager/StagePackage.cs)는 별도로 읽은 그림과 외부 음악을 하나로 묶는다. 내장 음악은 원래 주소를 유지한다. 기록 ID를 새로 만드는 사본 저장은 편집기에서 처리한다. [LevelFiles](Assets/02.Scripts/Manager/LevelFiles.cs)가 상대 음원 경로를 계산하고 임시 파일을 쓴 뒤 목적 파일을 교체한다. 에디터에서 저장할 때는 [ChartReview](Assets/02.Scripts/Manager/ChartReview.cs)의 차단 항목도 먼저 확인한다.
- `MusicClip`은 매니저가 소유한다. 따로 `await LevelManager.GetAudioClipFromLevel(level)`로 가져왔으면 사용 후 `LevelFiles.Release(clip, level.musicPath.StartsWith("$"))`로 반환한다. 빈 곡은 null이다. 실패한 파일 작업은 호출자가 예외를 처리한다.

`BeatClock.SetFlightTime(note, seconds, prepare)`는 판정 박에서 거꾸로 계산해 비행과 준비 길이를 박으로 저장한다. 변속을 가로지르는 구간도 음원 시간으로 계산한다. 갑옷과 분열의 후속 탄은 부모 동작에서 출발한다. `Flight.Dart`는 기본 비행 410ms, 속공 버튼의 준비 390ms다. 수동으로 편곡한 내장 맵은 저장한 박 길이를 우선한다.

## 시간과 재생

| 호출 또는 값 | 단위와 효과 |
| --- | --- |
| `currentPlayTime`, `currentBeat` | 곡 시간 초와 박. 준비 중에는 음수일 수 있다. |
| `BeatToPlayTime(beat)`, `PlayTimeToBeat(seconds)` | 변속을 포함한 양방향 변환. 파일 오프셋과 기기 보정은 이 값에 포함되지 않는다. |
| `dspTime`, `AudioOffsetSeconds`, `WaitingForOutput` | 화면과 입력이 읽는 보간 시계, 선택한 기기의 보정 초, 출력 대기 여부. 양수면 재개할 때 오디오를 먼저 예약하고 그만큼 화면과 입력을 기다린다. |
| `maxPlayTime` | `Chart.ResultBeat`를 초로 바꾼 값. 원본 음원 길이는 `MusicClip.length`다. |
| `Play()`, `Pause()` | 중단한 곳에서 시작하거나 현재 시간을 저장하고 소리와 예약을 멈춘다. 결과, 안내 대기와 막힌 메뉴에서는 재생하지 않는다. |
| `Stop()` | 새 플레이처럼 하트, 판정, 성적, 튜토리얼과 처치 상태를 초기화한다. 준비 구간에 멈춘다. |
| `SetRate(value)` | 0.25~2배. 범위 밖은 무시한다. 재생 중이면 현재 위치에서 새 배속으로 다시 예약한다. |
| `Seek(double time, float prepareTime = 0)` | 둘 다 초다. 목표 위치까지 준비할 시간을 뺀 곳에서 시작한다. 이미 재생 중이면 오디오도 다시 예약한다. |
| `SeekBeat(float beat)`, `StepFrame(int direction)` | 박으로 탐색한다. 프레임 이동은 편집기에서 멈춘 뒤 부호에 따라 1/60초 이동한다. |
| `MaxHearts`, `Hearts`, `UsesHearts` | 최대 3개, 남은 개수, 이 맵에서 하트를 쓰는지 알려 준다. 에디터 미리보기는 제외한다. 자동 연주는 하트를 소모하지 않는다. |
| `SetCheckpoint(float beat)`, `GotoCheckpoint()` | 해당 박 앞의 성공 수와 성적을 기억한다. 체크포인트를 지날 때 하트는 유지한다. 돌아갈 때 하트를 채우고 누적 실수와 복귀 횟수를 유지한다. 첫 0.64초 동안 `Reviving`이 참이다. 머리 위 하트는 착지할 때 찬다. 복귀 동작을 포함해 1초와 네 박 뒤 다시 판정한다. |

[기술과 판정](docs/systems/rhythm.md)에서 각 박의 역할을 구분한다. `Chart.Hits`는 판정순, `Chart.Launches`는 준비순이다. 같은 시전의 탄은 `Target.StartBeat`와 `FirstRelease`를 공유한다. 각각의 `ReleaseBeat`와 `Note.HitBeat`는 다를 수 있다. 갈라지기 전의 탄은 `Launches`에만 들어 있다. `CastIndex`는 첫 발이 0이고 `CastSize`는 한 번에 띄운 수다. `Chart.Clock`이 초와 박, `Chart.Travel`이 이동 거리를 정한다. [재생과 판정](docs/systems/rhythm.md)에 시작과 복귀 처리 예가 있다.

## 입력과 결과

`InputDown(false)`는 베기, `InputDown(true)`는 방어다. 반환값은 입력 수락 여부다. 긴 방어를 잡거나 안내를 통과한 경우에도 참이다. 즉시 점수를 추가하지 않는다. 여러 손가락을 지원할 때는 같은 `finger`를 `InputDown(guard, finger)`와 `InputUp(finger)`에 넘긴다. `OverGameMenu(position)`로 메뉴 터치를 분리한다.

시각을 전달하지 않는 위 API는 현재 곡 시간으로 판정한다. 실제 장치에서 읽은 입력은 런타임 내부의 `InputDownAt`, `InputUpAt`으로 넘긴다. 시각 인자는 Unity 입력 이벤트의 실제 경과 초다. [BeatClock.InputSeconds](Assets/02.Scripts/Manager/BeatClock.cs)가 직전 프레임과 현재 프레임 사이에서 곡 시각을 찾는다. 탐색과 재생 재개 때 기준을 갱신한다. 이미 판정한 탄이나 타격음 예약은 바뀌지 않는다.

- `Session.Holding`, `HitCount`, `Combo`, `Finished`, `CanFinishBoss`는 이번 플레이 상태다. `Session.Resolved`가 한 입력의 결과를 확정한다. `currentLevelPlayerData`는 기록용 집계다.
- `IsOver`는 결과 표시 상태, `IsCleared`는 이때 처치 조건까지 만족한 경우다. `IsTesting`은 편집기에서 연 GameScene이다. 테스트, 자동 연주를 사용한 판, 처치 실패는 최고 기록에 저장하지 않는다.
- `WaitingForTutorial` 동안 일치하는 입력으로 다시 시작한다. `RedisplayTutorial()`은 일시정지 메뉴를 닫은 뒤 대기 안내를 복원한다.
- `onLoaded`, `onAddJudgement`, `onMessage`는 각각 로드 완료, 판정 등급, 초기화 오류를 전달한다. 구독 해제는 [GameViewGUI](Assets/02.Scripts/UI/GameViewGUI.cs)를 참고한다.

## 런타임 에디터

본편 성적은 `Level.RecordId`를 키로 저장한다. 이전 파일은 `levelUuid`, 이번 여정은 그 뒤에 `-v2`가 붙는다. 맵 사본을 저장하면 별도의 UUID를 사용한다.

`Preview(level, beat)`는 같은 곡에서 보스와 차트를 다시 계산하고 새 판정 상태로 해당 박에 멈춘다. 정지한 자동 연주에서는 접촉, 반격, 성공과 실패 장면을 소리나 기록 없이 볼 수 있다. `PreviewFailure`는 실패 확인, `Practice`는 직접 연주한 최근 기록에 쓴다. `RebuildChart()`는 현재 데이터의 박을 유지하며 차트를 다시 계산한다. `ChangeBoss`와 `RefreshScenery`는 편집 이력을 쌓지 않는다. UI에서는 [ChartDocument](Assets/02.Scripts/Manager/ChartDocument.cs)를 먼저 수정한다.

`LoopStart`와 `LoopEnd`는 박이다. `Loop`를 켜고 끝이 시작보다 클 때만 반복한다. `GridClick`은 채보 격자, `ClickBpm`과 `ClickOrigin`은 후보 BPM과 곡 시간 기준 클릭 시작 초에 쓰인다. `ClickOrigin`에는 후보의 파일 시각에서 `startOffset`을 뺀 값을 넣는다. `GuideVolume`, `MusicVolume`, `HitVolume`은 각각 보조 클릭, 배경음악, 타격음과 연출 효과음에 적용한다. 기본 타격음은 입력에 관계없이 미리 한 번 예약한다. 체력과 점수는 세션이 판정할 때 바뀐다. [예약과 복귀 규칙](docs/systems/rhythm.md)을 따른다. `Mix`에서 트랙별 미리보기, 흔들림과 섬광을 바꾼다. 입력을 가로채는 UI가 열리면 `BlockEditorInput` 또는 `BlockGameInput`을 맞춘다.

[효과음을 배치](docs/systems/level-editor.md#효과음-넣기)하면 기존 `LevelEvent`의 `kind`에 `CueKind.Sound`, `preset`에 [등록된 ID](Assets/02.Scripts/Manager/StageSounds.cs)를 넣는다. `TriggerBeat`는 시작 박이다. `value`는 음량 0~1, `secondary`는 재생 음높이와 속도 배율 0.5~2다. 옛 채보에서 배율을 생략했거나 양수가 아니면 1로 듣는다. 예를 들어 `sfx/sword-draw`는 8비트 칼 뽑기 소리다. 같은 소리를 여러 곳에 넣어도 맵에서 사용하는 클립은 한 번만 준비한다. 미리 듣는 동안 다른 소리로 바꾸면 앞 소리를 끈다.

[편집 경로](docs/systems/level-editor.md)와 [이전 이름 대조표](docs/architecture/refactoring.md)에서 호출 위치를 확인한다.
