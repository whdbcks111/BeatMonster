# 폴더와 소유권

## 씬에서 레벨까지

[빌드 순서](../../ProjectSettings/EditorBuildSettings.asset)의 첫 씬은 TitleScene이다. [TitleSceneGUI](../../Assets/02.Scripts/UI/TitleSceneGUI.cs)에서 첫 플레이 때 CalibrationScene을 거쳐 StageSelectScene으로 간다. 레벨 에디터는 타이틀에서 바로 연다. [SceneTransitionData](../../Assets/02.Scripts/Utils/SceneTransitionData.cs)가 다음 씬에 레벨을 전달한다. 에디터에서 테스트를 시작할 때만 편집 문서와 화면 위치를 따로 보관한다.

[StageSelectScene](../../Assets/01.Scenes/StageSelectScene.unity)과 에디터는 [StageCatalog](../../Assets/Resources/StageCatalog.asset)를 함께 읽는다. 월드 순서는 [바람들 마을](../../Assets/09.ScriptableObjects/World/BeatRoad.asset), [용의 산길](../../Assets/09.ScriptableObjects/World/DragonPass.asset), [검은 성](../../Assets/09.ScriptableObjects/World/ClockTower.asset) 순이다. 기존 참조를 유지하려고 에셋 파일명과 표시 이름을 분리했다. [StageData](../../Assets/02.Scripts/ScriptableObjects/WorldData.cs)는 보스 프리팹과 레벨 TextAsset을 묶고 최초 파싱 결과를 캐시한다. 선택 화면은 복사본을 넘긴다. 전투 보스는 JSON의 `bossId`로 찾는다. GameScene을 직접 열면 공용 목록의 첫 곡을 읽는다. 선곡과 전투는 같은 `landmark` 그림을 쓴다.

[BeatClock](../../Assets/02.Scripts/Manager/BeatClock.cs)은 기술의 대기와 출발, 분열 전후의 관계를 한 번 정한다. [준비 동작](../../Assets/02.Scripts/Level/BattleTelegraphs.cs)은 화면에 맞는 무기 대열, 당기는 순서와 발사 자세를 정한다. [보스 기술](../../Assets/02.Scripts/Level/BattleSpells.cs)은 기술별 궤적과 효과, [긴 방어](../../Assets/02.Scripts/Level/BattleProjectiles.cs)는 검과 사슬의 접촉, [BattleSession](../../Assets/02.Scripts/Level/BattleSession.cs)은 판정과 되돌아온 탄을 맡는다. [무대 그림](../../Assets/02.Scripts/Level/BattleLandscape.cs)은 장소에 쓸 그림을, [StageArtwork](../../Assets/02.Scripts/Level/StageArtwork.cs)는 수정할 수 있는 그림과 내보낼 목록을 정한다.

## 변경할 때 먼저 볼 곳

| 바꾸는 동작 | 코드와 데이터 |
| --- | --- |
| 채보, 기록, 곡 파일 | [Level](../../Assets/02.Scripts/Manager/Level.cs)은 저장 형식, [LevelFiles](../../Assets/02.Scripts/Manager/LevelFiles.cs)는 역직렬화와 음원, [LevelPlayerData](../../Assets/02.Scripts/Manager/LevelPlayerData.cs)는 판정 집계와 최고 기록을 맡는다. |
| 음악 시계, 중단과 복귀 | [LevelManager](../../Assets/02.Scripts/Manager/LevelManager.cs)가 씬과 오디오의 수명을 관리한다. [BeatClock과 BeatChart](../../Assets/02.Scripts/Manager/BeatClock.cs)가 박과 초, 표시 순서와 도착순을 계산한다. [AudioCalibration과 AudioStart](../../Assets/02.Scripts/Manager/AudioCalibration.cs)는 기기별 클릭 측정과 재개 시각을 맡는다. |
| 키, 탭과 점수 | [입력](../../Assets/02.Scripts/Input)과 [GameInputActions](../../Assets/11.InputActions/GameInputActions.inputactions)에서 버튼과 손가락의 시각을 읽는다. LevelManager가 직전 프레임과 현재 프레임 사이의 곡 시간으로 변환해 [BattleSession](../../Assets/02.Scripts/Level/BattleSession.cs)에 넘긴다. [GameViewGUI](../../Assets/02.Scripts/UI/GameViewGUI.cs)는 진행 상황과 결과를 보여 준다. |
| 전투 화면 | [Level](../../Assets/02.Scripts/Level)의 BattleStage가 장면을 그린다. BattleProjectiles는 탄과 접촉, BattleLandscape는 배경, BattleCanvas는 스프라이트 풀, BattleAudio는 탄별 음색과 마찰음을 선택한다. 곡에 맞춰 내는 소리는 LevelManager가 예약한다. StageEffects와 [StageTravel](../../Assets/02.Scripts/Manager/StageTravel.cs)이 특정 박의 지속 상태와 주행 거리를 계산한다. |
| 무대 | [StageLayer](../../Assets/02.Scripts/Manager/StageLayer.cs)의 기본 상태와 움직임을 [StageLayers](../../Assets/02.Scripts/Level/StageLayers.cs)가 해당 박에서 계산한다. [StageArtwork](../../Assets/02.Scripts/Level/StageArtwork.cs)는 내장 그림 목록과 외부 PNG를 관리한다. [StagePostProcess](../../Assets/02.Scripts/Level/StagePostProcess.cs)는 전투 카메라에만 [후처리](../../Assets/Resources/BeatArt/StagePost.shader)를 적용한다. |
| 레벨 묶음 | [StagePackage](../../Assets/02.Scripts/Manager/StagePackage.cs)는 `level.json`, PNG와 외부 음악을 ZIP으로 읽고 쓴다. [예제](../../Assets/StreamingAssets/StageExamples/ClockForest.bmstage)는 StreamingAssets에 두어 선곡 목록에 추가하지 않고 편집기에서 연다. |
| 에디터 | [LevelEditorGUI](../../Assets/02.Scripts/UI/LevelEditorGUI.cs)와 같은 폴더의 Editor로 시작하는 부분 클래스, TimelineInput, [UXML과 USS](../../Assets/10.UIToolkit)를 본다. 편집 명령, 검수와 실행 취소는 [ChartDocument](../../Assets/02.Scripts/Manager/ChartDocument.cs)와 [ChartReview](../../Assets/02.Scripts/Manager/ChartReview.cs)를 거친다. 보관한 묶음은 [PatternLibrary](../../Assets/02.Scripts/Manager/PatternLibrary.cs), 직접 친 기록은 [PracticeLog](../../Assets/02.Scripts/Manager/PracticeLog.cs)에만 둔다. |
| 자동 생성 | [MusicAnalysis](../../Assets/02.Scripts/Manager/MusicAnalysis.cs)는 PCM 분석, [MidiGuide](../../Assets/02.Scripts/Manager/MidiGuide.cs)는 악보, [PatternDraft](../../Assets/02.Scripts/Manager/PatternDraft.cs)는 후보를 고르고 교체할 범위를 지킨다. |
| 씬과 정의 | [씬](../../Assets/01.Scenes)에서 [GamePlayEssential](../../Assets/08.Prefabs/GamePlayEssential.prefab)의 오버라이드를 확인한다. [공유 정의](../../Assets/09.ScriptableObjects)와 [사용자 설정](../../Assets/02.Scripts/Settings/GameSettings.cs)을 구분한다. |
| 보스 그림과 전용 탄 | [보스 프리팹](../../Assets/08.Prefabs/Boss/Cast/)의 네 자세와 [전용 탄 및 무기](../../Assets/03.Graphics/Boss/Cast/)를 확인한다. [무대 그림 목록](../../Assets/02.Scripts/Level/StageArtwork.cs)은 맵에 쓰는 보스의 ID를 기준으로 교체할 자리를 정한다. [원화와 분리 방법](../../Tools/Art/BossSheets/README.md)을 참고한다. |
| 그림과 소리 | [그림 원본](../../Assets/03.Graphics), [클립](../../Assets/04.Animations), [곡](../../Assets/05.Sounds), [전투 셰이더와 러프](../../Assets/Resources/BeatArt), [기본 효과음](../../Assets/Resources/BeatFoley), [8비트 소리](../../Assets/Resources/BeatCues), [저장 ID와 음원 연결](../../Assets/02.Scripts/Manager/StageSounds.cs), [효과음 선택과 배치](../../Assets/02.Scripts/UI/EditorSounds.cs), [재생성 도구](../../Tools)를 확인한다. |
| Unity 전용 | [Assets/Editor](../../Assets/Editor)에 프리팹 Inspector, 검사와 [자동 연주 녹화](../../Tools/Playback/README.md) 코드를 둔다. 플레이어에서 쓰는 레벨 에디터는 [Assets/02.Scripts/UI](../../Assets/02.Scripts/UI)에 둔다. |

## 새 스테이지를 등록할 때

1. `Assets/Resources/Chapters`에 고유한 파일명과 `levelUuid`를 쓴다. 내장 파일은 연결된 TextAsset을 먼저 Chapters에서 찾는다. 이전 세 파일은 Resources 바로 아래에 있다. 본편 목록에서는 제외했다. 점수 파일명은 `RecordId`를 따른다. `$Chapters/MushroomDuel`처럼 확장자를 빼고 읽는다. 외부 JSON은 전체 파일 경로로 읽는다.
2. 곡 주소 `$HydroRush`는 `Music/HydroRush`로 바뀐다. [실제 그룹](../../Assets/Plugins/AddressableAssetsData/AssetGroups/Default%20Local%20Group.asset)과 MP3의 GUID를 대조한다. 새 주소와 [악보](../../Assets/Resources/ScoreMaps)의 이름을 일치시킨다. `Assets/AddressableAssetsData`와 `Assets/Plugins/AddressableAssetsData`를 혼동하지 않는다.
3. `boss` 라벨의 프리팹과 해당 보스의 `noteMap`에 들어가는 [NoteObject](../../Assets/02.Scripts/Level/Note/NoteObject.cs)를 확인한다. 보스별 `noteType`, 공격과 방어, 선택 화면의 프리팹과 전투의 `bossId`를 맞춘다.
4. WorldData의 `stages`에 보스와 TextAsset을 연결한다. 새 월드는 `StageCatalog.asset`의 `worlds`에 추가한다. [선곡 매니저](../../Assets/02.Scripts/Manager/StageSelectSceneManager.cs)의 씬별 배열은 비워 두면 공용 목록을 따른다. 선곡과 내장곡 목록, 자동 검사에서 새 파일이 열리는지 확인한다. 기존 리소스를 수정할 때는 [이름과 호환성](refactoring.md)을 따른다.
