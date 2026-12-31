# 개발과 검증

## 프로젝트를 열기 전

저장소 루트에서 `git status --short`, [프로젝트 버전](../ProjectSettings/ProjectVersion.txt)과 [패키지](../Packages/manifest.json)를 확인한다. 이 저장소의 에디터 버전은 6000.3.0f1이다. 다른 버전을 시험할 때는 Assets, Packages와 ProjectSettings를 별도 빈 폴더에 복사한다. 원본의 씬 직렬화와 패키지 잠금 파일을 보존하기 위해서다. [이번 실행 결과](validation.md)에 실제 검사한 버전과 범위를 적었다.

[TitleScene](../Assets/01.Scenes/TitleScene.unity)에서 시작해 보정과 선곡을 확인한다. 레벨 제작은 [LevelEditor](../Assets/01.Scenes/LevelEditor.unity)에서 시작할 수 있다. Unity의 제작 도구와 게임 안에서 사용자가 여는 편집기가 서로 다른 위치에 있다. [구조](architecture/project-structure.md)를 참고한다.

Windows의 [파일 선택기](../Assets/Plugins/StandaloneFileBrowser/StandaloneFileBrowserWindows.cs)는 SFB 호출 방식을 유지한다. [Windows 파일 창](https://learn.microsoft.com/en-us/windows/win32/api/commdlg/ns-commdlg-openfilenamew)의 유니코드 필터와 여러 파일의 구분 문자를 검사한다. 긴 확장자는 선택이 끝난 뒤 붙인다. 저장 형식과 덮어쓰기 확인은 [편집기](../Assets/02.Scripts/UI/EditorFileList.cs)에서 한 번 처리한다. Windows용 `System.Windows.Forms.dll`과 `Ookii.Dialogs.dll`은 가져오기에서 제외했다.

작업 중 만든 영상, 화면 캡처와 녹음은 저장소 루트의 `.local/previews/`에 둔다. 그 밖의 임시 결과물도 `.local/` 아래에 모은다. 게임과 편집기가 읽는 에셋이나 편집용 원본은 이 폴더에 넣지 않는다.

## Unity 검사

| 실행 방법 | 확인할 범위 |
| --- | --- |
| **Tools → BeatMonster → 전투와 편집 검사** | [BeatMonsterChecks](../Assets/Editor/BeatMonsterChecks.cs)에서 시계, 판정, 유지와 중단, 끝박, 연출 조건, 연주 기록, 문서와 패턴, MIDI, 월드, 8비트 효과음 274개의 형식과 길이, 전곡 자동 판정과 셰이더를 확인한다. 임시로 만든 보관함은 검사 후 지운다. |
| **Tools → BeatMonster → 내장곡 분석 검사** | [BeatMonsterMusicChecks](../Assets/Editor/BeatMonsterMusicChecks.cs)가 공용 목록에서 같은 곡을 한 번씩 골라 Addressables 원본, Unity PCM, BPM 후보, 악기와 초안의 차단 오류를 확인한다. 진행 창에서 취소하면 통과 로그가 나오지 않는다. |
| **Tools → BeatMonster → 추가곡 자동 채보 검사** | 곡을 하나씩 불러와 첫 여덟 마디와 전곡의 초안을 만든다. 음원으로 마지막 마디까지 검사하고 악보가 있는 곡은 멜로디로도 만들어 본다. 입력 수, 채보를 저장할 수 없는 오류와 원본 보존 여부를 확인한다. 배치 실행은 `-executeMethod BeatMonsterMusicChecks.RunExtra`를 쓰고 `-quit`은 뺀다. 마지막 곡까지 읽은 뒤 검사기가 종료한다. |
| `-executeMethod BeatMonsterPlayChecks.Run` | [BeatMonsterPlayChecks](../Assets/Editor/BeatMonsterPlayChecks.cs)가 별도 배치 프로세스에서 실제 씬을 연다. 그래픽 장치가 있으면 탄의 원화와 반투명 선 보존, 외곽선 표시와 스프라이트 시트의 옆 칸 번짐을 확인한다. 예제의 밑그림과 화면 효과, 바닥 교체 후 위치와 필터, 내장곡 목록과 선곡 개수, 1-2 초안 적용, 취소와 재실행, 같은 프레임의 키 누름과 해제, 테스트 전투, 여러 손가락과 중단, 복귀 위치와 기록을 확인한다. |

별도 배치 실행에 `-beatMonsterAudio`를 더하면 [효과음 미리 듣기](design/editor-plan.md)와 [믹서 파형 검사](../Assets/Editor/BeatMonsterAudioChecks.cs)를 이어서 실행한다. 스테레오 출력을 쓴다. `-noaudio`를 함께 쓰면 동작하지 않는다. 현재 기기 보정값을 읽고 배치 프로세스 안에서만 음악과 효과음을 기본 크기로 맞춘다. 결과는 빠른 입력, 느린 입력, 모두 놓침 순이다. 세 조건에서 각각 빈 박의 활시위와 방패 소리를 포함해 15개 소리가 곡의 해당 박에서 2샘플 이내로 맞고 키 이벤트가 의도한 쪽에서 처리돼야 통과한다. 이어서 과수원 128박에서 한 프레임 안에 F를 한 번 눌렀을 때와 두 번 눌렀을 때의 판정 개수를 비교한다. 파형을 찾지 못하면 검사 구간과 원음 변경 여부부터 확인한다.

왕좌 전투에서 첫 두 소절의 뒷줄 기사는 같은 곳에서 출발한다. `CheckKnightPosts`는 7박 기사가 떠나고 11박 기사가 그곳에 설 때까지 실제로 보이는 기사를 센다. 대기 좌표가 같아도 그리는 시간이 겹치지 않는지 움직임 줄이기를 켜고 끈 상태에서 확인한다.

편집기에서 S와 Esc로 효과음 목록을 열고 닫는다. 검색 결과가 없을 때 초기화하고 칼 뽑기 소리를 추가한 뒤 실행 취소와 다시 실행, 교체와 미리 듣기를 확인한다. 76~80박 반복에서는 77박의 효과음만 한 번씩 예약한다. 긴 방어를 누르거나 놓을 때, 멈추거나 탐색할 때 지속음도 확인한다. [프레임 측정](performance.md)에서 미래 노트 12,001개를 추가하는 검사와 재생선 확인 방법을 볼 수 있다.

PowerShell에서 닫혀 있는 검증용 프로젝트를 대상으로 아래와 같이 실행할 수 있다. `$project`는 검증할 폴더를 가리켜야 한다. 로그가 유지되도록 실행마다 새 디렉터리를 만든다. 마지막 검사는 씬이 바뀌는 동안 실행 중이어야 하므로 `-quit`을 붙이지 않는다.

```powershell
$project = (Resolve-Path -LiteralPath '.').Path
$version = ((Get-Content -LiteralPath "$project/ProjectSettings/ProjectVersion.txt" -TotalCount 1) -split ' ')[-1]
$editor = "C:/Program Files/Unity/Hub/Editor/$version/Editor/Unity.exe"
$logs = Join-Path $env:TEMP ("BeatMonster-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $logs | Out-Null
foreach ($check in 'BeatMonsterChecks', 'BeatMonsterMusicChecks', 'BeatMonsterPlayChecks') {
    $log = Join-Path $logs "$check.log"
    $mode = if ($check -eq 'BeatMonsterPlayChecks') { '-force-d3d11 -beatMonsterAudio' } else { '-nographics -quit' }
    $options = '-batchmode -projectPath "{0}" -logFile "{1}" -executeMethod {2}.Run {3}' -f $project,$log,$check,$mode
    $process = Start-Process -FilePath $editor -WindowStyle Hidden -ArgumentList $options -PassThru -Wait
    if ($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch '[BeatMonster] PASS' -Quiet)) {
        throw "검사 실패. 로그를 확인하세요. $log"
    }
    Select-String -LiteralPath $log -SimpleMatch '[BeatMonster] PASS'
}
```

Unity Hub의 설치 위치와 Windows 이외 플랫폼에서는 실행 경로와 그래픽 옵션을 맞춘다. 코드 변경 후에는 종료 코드와 PASS 문구, 콘솔 예외를 함께 확인한다. 별도 테스트 프레임워크나 Python을 게임에 설치할 필요가 없다.

## 채보 검사와 음악 실험

저장소 루트에서 Python 3.10 이상을 쓴다. [chart_report.py](../.codex/skills/beatmonster-chart/scripts/chart_report.py)와 [chapters.py](../.codex/skills/beatmonster-chart/scripts/chapters.py)는 표준 라이브러리만 사용한다.

```powershell
$tools = '.codex/skills/beatmonster-chart/scripts'
py "$tools/chart_report.py" --journey
py "$tools/chart_report.py" --all
py "$tools/chart_report.py" Assets/StreamingAssets/StageExamples/ClockForest.bmstage --json
py "$tools/chart_report.py" Assets/StreamingAssets/StageExamples/Hare.bmstage --json
py "$tools/chart_report.py" Assets/Resources/Stage1-2.json --aspect 21:9 --json
py "$tools/chapters.py" --out (Join-Path $env:TEMP ([guid]::NewGuid().ToString("N")))
```

- 인자가 없으면 원본 세 곡을 본다. `--all`은 Chapters도 포함한다. 하트를 쓰는 맵은 한 번에 가장 많이 다시 칠 구간도 표시한다. `--json`은 `sections`에 구간별 타수와 다음 체크포인트를 출력한다. 유지 중 겹친 입력과 체크포인트 충돌은 종료 코드 1, 잘못된 인자는 2다. 진행 안내와 연출 연결 등 게임용 저장 가능 여부는 `ChartReview`에서 확인한다.
- 200ms 비교는 앞 입력의 끝에서 다음 입력까지다. 반복 마디는 0.25박 단위로 반올림한 위치와 입력을 비교한다. 자유 박자와 셋잇단음표에서는 실제 판정 박을 함께 본다. 탄 수는 필수 입력을 정박에 처리한다고 가정한다. 준비를 포함한 수치와 비행 중 수치를 나눠 본다.
- `chart_report.py`는 JSON과 `.bmstage`의 최상위 `level.json`을 읽는다. `--journey`는 StageCatalog를 따라 16개 전투를 실제 순서대로 읽는다. `--json`에 초당 타수, 보스 기술 종류와 타수, `medianFlightMs`와 각 속공의 도착 박, 비행 시간, 준비 시간이 들어간다. `peakWithWindup`에는 함께 소환한 탄과 갈라지기 전 탄을 포함한다. `runs`는 직전 입력이 끝나고 1.5박 안에 같은 키를 다시 누르는 구절을 센다. `attack`과 `defend`는 두 타 이상 묶인 구절 수다. `hits`와 `single`은 묶인 타수와 한 번만 치는 타수다. 묶음의 PNG와 음원 재생은 게임에서 확인한다.
- 구형 기본 비행은 16:9의 출발점과 접점을 기준으로 계산한다. `--aspect`는 개편 전 카메라라면 얼마나 달라졌을지 비교한다. 화면 크기에 따른 스프라이트 가림이나 손의 피로는 플레이로 확인한다.
- `chapters.py`는 [반 박별 강세](../.codex/skills/beatmonster-chart/scripts/journey-pulses.json)와 직접 작성한 구절을 합쳐 [열여섯 챕터](design/stage-review.md)를 재현한다. 인자 없이 실행하면 기존 파일과 비교만 한다. `--out`은 지정 폴더에 없는 파일만 만들며 `--write-new`는 Resources/Chapters에 빠진 파일만 추가한다. 게임 안에서 고친 곡은 별도 폴더에 만든 버전과 비교한다.

반 박별 강세를 새로 측정할 때는 [measure_pulses.py](../.codex/skills/beatmonster-chart/scripts/measure_pulses.py)를 쓴다. Python 3.12, NumPy 2.5.5, mido 1.3.3, imageio-ffmpeg 0.8.2에서 비교했다. 외부 라이브러리는 이 검사에만 필요하다. 기존 강세를 읽어 편곡할 때는 표준 라이브러리만으로 충분하다.

```powershell
py "$tools/measure_pulses.py"
py "$tools/measure_pulses.py" --out (Join-Path $env:TEMP ([guid]::NewGuid().ToString("N") + '.json'))
```

첫 명령은 열여섯 음원에서 기존 반 박별 강세와 달라진 칸을 센다. 두 번째는 별도 파일에 저장한다. [실측 표](design/music-analysis.md)와 [열여섯 전투의 밀도](design/stage-review.md)를 함께 본다. Studio 시안의 이전 챕터는 [보존 폴더](../Tools/Charts/BeforeJourney/)에 있다.

[draft.py](../.codex/skills/beatmonster-chart/scripts/draft.py)는 NumPy와 SoundFile을 써서 기존 고정 BPM 세 곡의 8마디 실험을 재현한다. 별도 환경에서 `py -m pip install numpy soundfile`로 준비할 수 있다. 44.1kHz와 48kHz의 4박자 세 곡용이다. Unity의 자동 생성 범위와 MIDI 지원은 [음원 분석](design/music-analysis.md)을 따른다.

```powershell
py "$tools/draft.py" Assets/Resources/Stage1-2.json --start 64
$examples = py "$tools/draft.py" --examples
if ($LASTEXITCODE -eq 0) {
    Compare-Object (Get-Content -LiteralPath 'docs/design/rhythm-examples.js') $examples
}
```

`candidates`는 주기 후보, `refined`는 세분화한 BPM, `phaseMs`는 위상이다. `original`과 `draft`는 박과 A 또는 D의 쌍이고 `cues`는 시범이다. 브라우저의 버티기는 [rhythm-lab.js](design/rhythm-lab.js)가 비교용으로 붙인다. 실험 출력을 게임용 채보 위에 쓰지 않는다.

## 자동 연주 녹화

[녹화 방법](../Tools/Playback/README.md)에 내장 맵, 폴더로 푼 맵과 묶음을 각각 여는 명령을 적었다. 예를 들어 FFmpeg가 PATH에 있을 때 `.\Tools\Playback\record.ps1 -Map FirstSteps -FromBeat 90 -ToBeat 109`로 속공과 연속기를 이어서 볼 수 있다. 먼저 저장하고 녹화에 쓸 프로젝트를 닫는다. [녹화 코드](../Assets/Editor/BeatMonsterCapture.cs)가 Play Mode에 진입한 뒤 종료하므로 직접 실행할 때도 `-quit`을 넣지 않는다. 녹화는 일정한 간격으로 화면을 그린다. 실제 컴퓨터에서 간헐적으로 오래 걸리는 프레임은 [실시간 검사](validation.md)로 따로 확인한다.

## 그림 작업실의 장면 갱신

PNG의 내용을 바꾸면 [그림 작업실](../Tools/Art/Preview/README.md)이 바로 읽는다. PNG의 경로와 크기, 시트 구성, 프리팹의 그림 참조나 장면 배치를 바꾸면 아래 순서로 다시 기록한다. 출력 위치는 빈 폴더를 쓴다. 샘플 구간을 조절할 때는 [장면별 시작과 끝 박](../Tools/Art/Preview/moments.txt)과 [웹 화면의 장면 이름](../Tools/Art/Preview/workshop.js)을 맞춘다.

```powershell
$project = (Resolve-Path -LiteralPath '.').Path
$version = ((Get-Content -LiteralPath "$project/ProjectSettings/ProjectVersion.txt" -TotalCount 1) -split ' ')[-1]
$editor = "C:/Program Files/Unity/Hub/Editor/$version/Editor/Unity.exe"
$layout = Join-Path $env:TEMP ("BeatMonster-Art-" + [guid]::NewGuid().ToString("N"))
$log = $layout + ".log"
$arguments = '-batchmode -force-d3d11 -projectPath "' + $project + '" -logFile "' + $log + '" -executeMethod BeatMonsterArtPreview.Run -bmLayout "' + $layout + '"'
$process = Start-Process -FilePath $editor -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
if ($process.ExitCode -ne 0) { throw "기록 실패. $log 확인" }
py -3 -X utf8 Tools/Art/Preview/build_catalog.py $layout
if ($LASTEXITCODE -ne 0) { throw "장면과 PNG 목록 확인" }
```

[기록기](../Assets/Editor/BeatMonsterArtPreview.cs)가 Play Mode에서 화면을 그린 뒤 종료하므로 프로젝트를 먼저 닫고 `-quit`과 `-nographics`를 빼고 실행한다. 에디터 아이콘과 타임라인을 포함한 화면 UI, 열여섯 전투의 좌표를 JSON으로 쓴다. 변환기는 `Tools/Art/Preview/data` 아래 두 JS 파일을 만든다. [작업실 페이지](../Tools/Art/Preview/index.html)에서 타이틀과 선곡, 편집기, 보스별 장면을 눌러 보고 원화의 크기와 경로를 확인한다. PNG를 다른 그림으로 바꿔 보는 검사는 작업 사본에서 한다.

## 러프와 소리 내보내기

[작화 안내](design/posing.md)의 PNG를 그대로 그려서 교체할 때는 Node.js가 필요 없다. 생성 도구를 쓸 때만 아래 명령을 실행한다. 예시는 PowerShell 7과 Node.js 24 기준이다. 의존성은 저장소 밖에 둔다.

```powershell
$art = Join-Path $env:TEMP ("BeatArt-" + [guid]::NewGuid().ToString("N"))
npm install --prefix $art --no-save playwright@1.62.1 ag-psd@34.4.1 pngjs@7.0.0 sharp@0.35.5
$env:NODE_PATH = Join-Path $art 'node_modules'
& "$art/node_modules/.bin/playwright.cmd" install chromium
node Tools/Art/export-rough.cjs
node Tools/Art/export-ink.cjs
node Tools/Art/timeline-icons.cjs --out (Join-Path $art 'Markers.png')
node Tools/Art/import-boss-sheets.cjs
node Tools/Art/import-journey.cjs --out (Join-Path $art 'journey')
node Tools/Art/canvas-templates.cjs --out (Join-Path $art 'templates')
node Tools/Art/canvas-templates.cjs --out (Join-Path $art 'templates') --check
node Tools/Art/layer-poses.cjs --check
node Tools/Art/layer-poses.cjs --out (Join-Path $art 'poses')
node Tools/Audio/export-foley.cjs
```

[보스와 탄막 PSD 생성기](../Tools/Art/canvas-templates.cjs)는 `ag-psd`와 `pngjs`만 사용한다. 새 폴더에 밑그림과 빈 덧그리기 레이어, 안내선, 그림 목록을 만든다. `--check`는 내보낸 직후의 파일을 다시 열어 밑그림과 원본 PNG의 픽셀까지 비교한다. 스프라이트 규격을 바꾸면 [작화 기준](design/stage-art.md#보스와-탄막을-다시-그릴-때)에 따라 그림 위치표를 먼저 갱신하고 작업실의 목록과 장면을 다시 기록한다. 보스와 여정 시트에서 잘라낸 그림은 [시트 분리 도구](../Tools/Art/canvas-frame.cjs)가 배경 크기를 유지하면서 보스와 탄에만 여백을 더한다.

[러프 내보내기](../Tools/Art/export-rough.cjs)는 [동작 정의](design/rough-motion.js)를 읽어 포즈 134장과 배경 및 효과 텍스처를 만든다. 이미 설치된 Chromium을 지정하려면 `CHROME_PATH`를 쓴다. [작화용 도형](../Tools/Art/pose-volumes.cjs)은 같은 관절 좌표에 고양이의 머리와 귀, 몸통, 앞뒤 팔다리와 꼬리를 그린다. [PSD와 시트 생성기](../Tools/Art/layer-poses.cjs)의 `--check`는 원래 러프와 도형의 픽셀, 폴더 순서, 빈 덧그리기 레이어, 안내선과 시트의 칸을 비교한다. `--out`으로 빈 폴더에 먼저 만든다. 기존 파일은 건너뛰고 내용이 다르면 멈춘다. [작화용 PSD](design/posing.md)는 복사해서 사용한다. [효과음](../Tools/Audio/export-foley.cjs)은 44.1kHz 모노 WAV로 전투 효과음 29개와 조작음 11개를 만든다. 에디터에서는 전투 중에 합성하는 세 가지 소리와 아래의 274개까지 합쳐 317개를 고를 수 있다. [소리 비교](design/sync-review.html)의 **하나씩 비교**에서 A는 [이전 시안](../.local/previews/foley-v1/), S는 [게임에서 읽는 파일](../Assets/Resources/BeatFoley/)을 재생한다. 음색을 바꾸고 S를 눌러 확인한다. 함께 실린 녹음과 모음 파일은 제작 당시의 소리를 유지한다. [손그림 UI](../Tools/Art/export-ink.cjs)는 게임에 쓰는 종이, 먹선과 음악용 표시를 만든다. PNG와 WAV 도구에서 `--write`는 기존 파일도 교체하므로 작업 중인 원화와 녹음에 주의한다.

[타임라인 표식](../Tools/Art/timeline-icons.cjs)은 52픽셀 칸 48개를 여덟 열로 내보낸다. 임시 폴더에서 [현재 아이콘](../Assets/Resources/BeatArt/UI/Markers.png)과 비교한다. 처음 20칸의 순서는 `CueKind`와 같다. 그림을 추가하거나 순서를 바꾸면 [표식 그리기](../Assets/02.Scripts/UI/EditorMarkers.cs)의 `Symbol`과 좌표, 검사용 크기도 함께 확인한다. 노트의 그림은 무대가 읽은 텍스처를 그대로 쓴다.

[PixelFX 사용법](design/pixelfx.md)을 따라 그림이나 소리를 찾는다. `node Tools/Art/PixelFX/check.mjs`로 예시 8개와 검에 붙는 불씨, 음원 목록 274개와 WAV, 검색과 미리 듣기를 확인한다. Unity 플레이어는 저장된 PNG, 시트 정보, 음원 목록과 WAV를 읽는다. 게임이나 레벨 에디터에서 제작 서버를 실행하지 않는다.

[보스 원화 24장과 프롬프트](../Tools/Art/BossSheets/README.md)는 동작과 무기를 한 장씩 다시 나눌 때 참고한다. [보스 그림 분리](../Tools/Art/import-boss-sheets.cjs)는 `--out`을 빼면 원화 구획만 검사한다. 새 폴더에 내보내서 [현재 116장](../Assets/03.Graphics/Boss/Cast/)과 비교한다. 바꾼 뒤 [보스 프리팹](../Assets/08.Prefabs/Boss/Cast/)의 대기, 준비, 발사, 쓰러짐과 베기, 방어, 긴 무기 연결을 본다.

[기술과 배경 원화](../Tools/Art/JourneySheets/README.md)는 `node Tools/Art/import-journey.cjs --out 비교폴더`로 195장을 다시 뽑을 수 있다. 보스마다 공격, 방어와 버티기에 쓰는 그림이 다르다. 아라네와 루나의 대기, 준비와 공격 자세도 이 시트에서 나온다. 단계별로 바꾸려면 [그림과 무대 편집](design/stage-art.md)을 참고한다. 원본 시트는 게임 빌드에 넣지 않는다.

## 변경 뒤 확인할 장면

1. 기본 16회, 블루투스 8회 측정과 건너뛰기, 출력별 저장과 10ms 조정, Shift를 누른 채 1ms 조정을 확인한다. 보정 후 첫 곡에서 안내를 잘못된 키로 넘길 수 없는지 본다. 풍차 마을에서 29박을 놓치고 하트 두 개로 32박 깃발을 지난 뒤 33박과 34박도 놓친다. 하트가 세 개로 돌아오고 32박부터 다시 칠 수 있어야 한다. 첫 깃발 전에도 복귀해 본다. 복귀 도중 일시정지하고 소리 크기와 창 모드를 바꾼다. 재개할 때 멈췄던 자세부터 이어지는지 본다. 성공과 실패 결과, 최고 기록과 F5의 차이를 확인한다.
2. 1-2의 64~96박, 80박 접촉과 81.5박 반격을 실제 입력과 1/60초 이동으로 본다. 4:3, 16:9, 21:9에서 검과 예고가 가려지는지, 움직임과 섬광을 줄여도 조작을 구분할 수 있는지 본다.
3. 텍스트 포커스와 단축키, 다중 선택과 잠금, 드래그 중 취소, 겹친 연출, 패턴의 보스 교체를 확인한다. 외부 곡과 MIDI를 불러서 다른 폴더에 사본을 저장하고 다시 연다. 경로 안에 한글, 공백, `#`을 포함해 본다.
4. [돌다리 효과음 연습](examples/sound/돌다리%20효과음.json)에서 26~28박의 연결선, 오른쪽 끝의 길이 조절과 실행 취소, 28.75박에 겹친 소리 두 개를 확인한다. 다른 구간으로 갔다가 돌아와도 날씨 위치가 같아야 한다. 효과 트랙의 M과 움직임 줄이기로 표시와 정지를 따로 확인한다.
5. **내장 맵 → 제작 예제 → [꽃잎 토끼와 숨바꼭질](examples/custom-art/README.md)**에서 6박의 파티클만 사본으로 바꾸고 7박과 비교한다. 채보만 보기에서 20박을 20.5박으로 옮기고 연결한 동작이 18.5박으로 이동하는지 확인한다. 실행 취소 뒤 사본을 저장하고 다시 연다.
6. Windows 빌드에 현재 대상의 Addressables 콘텐츠를 함께 넣는다. 마을, 산길, 야영지와 검은 성을 오가며 화살표와 전투 시작을 누른다. 창 크기를 바꾸고 전체 화면으로 전환한 뒤에도 반복한다. 외부 음원과 테스트 복귀, 첫 곡의 입력 안내, 마지막 곡의 기사단과 봉인, 기록 분리를 확인한다.
7. 3-1의 24박 J와 26박 F를 각각 두 키로 함께 쳐 본다. 한 번씩만 실패해야 한다. 두 키를 14.9ms, 15.1ms 차이로 보내 경계를 확인한다. 미리 누른 F를 유지하고 3-2의 25박과 26박을 벨 때는 두 번 모두 성공해야 한다. 테스트 시각을 과거로 지정하면 직전 기기 갱신보다 이른 입력을 Unity가 버릴 수 있다. 두 키를 재현하기 전의 해제 시각도 함께 확인한다.

## 프로젝트 작업 지침

Bobble3DRoguelite에서 `.editorconfig`와 한국어 문서 스킬을 가져왔다. `CLAUDE.md`는 같은 방식으로 공통 지침을 읽게 했다. 공통 [AGENTS.md](../AGENTS.md)에 폴더별 책임, 직렬화, 수명 관리, 검증과 커밋 규칙을 맞췄다. [채보 스킬](../.codex/skills/beatmonster-chart/SKILL.md)과 [런타임 편집기 스킬](../.codex/skills/beatmonster-uitk/SKILL.md)은 이 게임의 파일과 조작을 기준으로 작성했다. 수업 주간보고서, 다른 게임의 멀티플레이와 노션 기록 절차는 가져오지 않았다.

[감자밭을 지켜라에서 가져온 제작 도구](design/pixelfx.md)는 [프로젝트 스킬](../.agents/skills/pixelfx/SKILL.md)과 [읽기 전용 MCP](../.codex/config.toml)로 나눴다. 그림은 시트로 내보내고, 소리는 WAV와 한국어 목록을 만들어 Unity에 넣는다. 런타임에는 Node.js가 필요 없다. 보스가 공격하기 전에 동작을 보여 주는 기준과 UI 점검 항목은 각 스킬과 문서에 맞췄다. 언리얼 에셋이나 에디터를 직접 다루는 명령은 제외했다.
