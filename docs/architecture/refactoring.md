# 이름과 책임을 바꾼 곳

개편 전에는 [LevelManager](../../Assets/02.Scripts/Manager/LevelManager.cs)와 [LevelEditorGUI](../../Assets/02.Scripts/UI/LevelEditorGUI.cs)가 런타임 C# 4,441줄 중 2,403줄을 차지했다. 재생과 판정, 화면과 저장이 같은 클래스에 있어 판정 박을 바꾸면 표시와 기록이 함께 바뀌기 쉬웠다. 지금은 아래 경계에서 호출자를 찾는다.

## 같은 단어로 불리던 시점

| 기존 이름 | 지금 읽거나 호출할 곳 | 의미 |
| --- | --- | --- |
| `Note.appearBeat` | `Note.HitBeat` | 검에 닿는 박. 유지 종료는 `EndBeat`다. |
| `LevelEvent.appearBeat` | `LevelEvent.TriggerBeat` | 연출이 시작할 기준 박. 판정에 반응하면 결과가 확정될 때까지 기다릴 수 있다. |
| 생성 시각과 비행 속도 | `Target.StartBeat`, `Target.Lead`, `Target.Remaining` | 예고 시작, 비행에 걸리는 박, 남은 수평 거리의 비율이다. 분열 조각은 부모의 박부터 비행한다. |
| `currentPlayTime`, `currentBeat` | `BeatClock.SecondsAt`, `BeatClock.BeatAt` | 공개 읽기 이름은 유지했다. 변속을 포함한 초와 박을 한 곳에서 바꾼다. |
| `maxPlayTime` | `Chart.LastBeat`, `EndBeat`, `ResultBeat`, `MusicClip.length` | 마지막 입력의 끝, 채보의 끝, 결과 표시 박, 파일 길이를 구분한다. `maxPlayTime`은 결과 표시까지의 곡 시간이다. |
| `startOffset`, `offset` | `Level.startOffset`과 `LevelManager.AudioOffsetSeconds` | 파일에서 0박이 놓인 초와 사용자별 보정이다. 기존 `offset`도 읽을 수 있다. |

`appearBeat`는 두 JSON에서 쓰던 키라 유지했다. `HitBeat`와 `TriggerBeat`는 `JsonIgnore`인 속성이다. 버전이 없으면 형식 1로 읽는다. 비행값을 따로 지정하지 않은 구형 탄의 기본 경로는 직선이다. 형식 2 또는 **역할별 비행으로 전환** 이후에는 공격과 방어의 비행 기본값이 다르다.

## 입력을 받는 코드와 보여 주는 코드

- `Player.Attack`과 `Defend`는 `LevelManager.InputDown`으로 모인다. `BattleSession.Press`가 입력 시각과 종류를 받아 탄을 고른다. `Target.Windows`와 `JudgementTimeSettings.Grade`가 허용 범위와 등급을 계산한다. `Release`와 `Tick`도 같은 탄의 상태를 사용한다.
- 예전 `NoteObject.Hit`에서 하던 처리는 `BattleSession.Resolved`, `LevelManager.Resolve`와 `BattleStage`로 나눴다. `NoteObject`에는 기존 프리팹의 참조와 정의가 남아 있다. 원본의 이동 곡선과 속도 필드가 새 비행의 기준이라고 가정하지 않는다.
- 예전 `NoteObject.CheckHitSound`가 맡던 정박 예약은 `LevelManager.ScheduleGuides`에서 한다. `Resolve`에서 같은 타격음을 다시 재생하면 입력 오차만큼 이중으로 들린다. `BattleAudio`는 충돌과 반격의 음색을 고르고 잡은 동안만 마찰음을 유지한다. [직접 연주 녹음](../design/sync-review.html)을 들어 본다.
- `Player.PlayHurtSound`는 플레이어가 맞는 소리다. `Boss.ResetHealth`는 초기화, `Boss.ApplyCounterHit`은 반격을 한 번 반영한다. `_counterHitBeats`는 반격할 박의 대기열, `_bossHpTrail`은 지연되어 따라오는 체력 막대다.
- `LevelEvent.Prevent`처럼 지나온 연출을 역순으로 취소하던 처리는 현재 박을 평가하는 `StageEffects`와 `StageTravel`로 옮겼다. 탐색에서는 순간음을 재생하지 않는다. [대표 사례](../systems/rhythm.md)에서 중간 상태를 확인한다.

## 편집기에서 변경을 찾는 순서

1. 메뉴와 단축키에서 `LevelEditorGUI`의 부분 클래스로 들어간다. `EditorInspector`는 공통 속성, `EditorEffects`는 연출과 묶음, `EditorAnalysis`는 자동 생성, `EditorPatterns`는 패턴 보관함, `EditorPractice`는 연주 기록을 담당한다.
2. `EditorTimeline`은 화면을 그린다. `TimelineInput`이 드래그 중 임시 상태와 확정을 구별한다. `ChartDocument`에 변경, 선택, 커서와 실행 취소 이력을 둔다. `Command` 후 미리보기를 다시 만든다.
3. `EditorFiles`와 `EditorFileList`는 경로와 사용자의 선택을 처리한다. `LevelFiles`가 파일과 음악의 실제 위치를 다룬다. 곡 교체와 이력 복원은 새 오디오를 연 뒤 확정한다.
4. `LevelEditorGUI`는 기존 씬의 연결 지점이다. 부분 클래스는 하나의 컴포넌트로 컴파일된다. 같은 오브젝트에 각각 붙이지 않는다. `LevelEditorBindings`는 씬에서 복제해 편집한 곡이 프로젝트 에셋에 남지 않게 한다.

## 그대로 둔 계약

- 레벨 파일의 `levelUuid`, `musicPath`와 기존 `noteType`, Unity 프리팹의 직렬화된 이름과 `.meta` GUID를 보존한다. `Note.Copy`는 선택과 이력 복원을 위해 ID를 유지하고 `Note.Clone`은 복제를 위해 새 ID를 만든다.
- 루트의 세 JSON과 기존 레벨의 표기까지 일괄 수정하지 않았다. `AudioTypeFinder.AvailableExtensions`처럼 C# 호출만 바꾸면 되는 이름과 게임 내 표시 제목, Input System의 `On...` 메시지는 영향 범위가 다르다.
- 다음에 필드를 옮길 때 Unity 씬과 프리팹은 `FormerlySerializedAs`를, 외부 채보는 이전 키 또는 별도 읽기 규칙을 검토한다. [검사 절차](../development.md)로 세 원본과 새 채보를 왕복한다.
