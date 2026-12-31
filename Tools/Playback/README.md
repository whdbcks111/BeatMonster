# 자동 연주를 MP4로 녹화하기

게임에서 만든 맵을 저장한 뒤 [record.ps1](record.ps1)을 실행한다. Unity가 테스트 전투를 열고 카메라와 UI, 게임에서 섞은 음악과 효과음을 함께 녹화한다. 스테이지 전체를 녹화하면 마지막 공격과 결과 화면이 들어간다. Windows에서 그래픽 장치, 스테레오 출력, 프로젝트에 맞는 Unity 에디터와 `libx264`, `aac`를 지원하는 FFmpeg가 필요하다.

## 처음 녹화할 때

열려 있는 맵을 저장하고 녹화에 쓸 Unity 프로젝트를 닫는다. 편집 중인 프로젝트를 계속 열어 두려면 [검증용 복사본](../../docs/development.md)을 만들어 `-Project`로 지정한다. 명령은 저장소 최상위 폴더에서 PowerShell로 실행한다. FFmpeg가 PATH에 있으면 첫 줄은 생략한다.

```powershell
$env:BM_FFMPEG = 'C:\ffmpeg\bin\ffmpeg.exe'
.\Tools\Playback\record.ps1 -Map FirstSteps -FromBeat 90 -ToBeat 109
```

풍차 마을의 속공과 깃살 세 발을 볼 수 있다. 결과는 기본으로 `Build\Replays`에 날짜와 시각으로 저장된다. 창은 따로 뜨지 않는다. 명령이 끝나면 출력한 파일을 연다. 이미 있는 영상과 로그는 덮어쓰지 않는다.

## 원하는 전투 고르기

```powershell
# 북소리 초소의 못갖춘마디와 첫 열여섯 박
.\Tools\Playback\record.ps1 -Map WarDrums -ToBeat 16

# 왕좌 전투를 시작부터 별이 뜰 때까지
.\Tools\Playback\record.ps1 -Map BellThirteen -Video '.\Build\Replays\왕좌.mp4'

# 편집한 과수원의 가지와 열매
.\Tools\Playback\record.ps1 -Map '.\Build\BeatMonster-v14\그림 작업용\1-3 가시밭이 된 과수원\level.json' -FromBeat 91 -ToBeat 99

# 그림이 든 묶음을 열고 마지막 체크포인트부터
.\Tools\Playback\record.ps1 -Map '.\Build\BeatMonster-v14\편집용 맵\4-4 왕좌에 깃든 망령.bmstage' -FromBeat 335.75
```

- `-Map`에는 [내장 채보](../../Assets/Resources/Chapters/)의 확장자를 뺀 이름이나 외부 JSON, `.bmstage` 경로를 입력한다. 폴더를 풀어 작업했다면 그림과 음악을 원래 상대 경로에 둔다. 마지막 두 예시는 편집용 파일이 있을 때 쓴다.
- `-FromBeat`에서 시작하고 `-ToBeat`에 닿기 직전까지 담는다. 단위는 박이다. 생략하면 곡의 처음부터 결과 화면까지 담는다. 북소리 초소는 -2.5박부터 시작한다. 도입부를 뺄 때는 `-FromBeat 0`을 지정한다. 시작 박은 -4까지 입력할 수 있다. 준비 동작을 보려면 첫 입력보다 적어도 두 박 앞에서 시작한다. 함께 소환하는 기술은 편집기의 **채보 → 맵에서 찾기**로 시작 박을 먼저 확인한다.
- `-Unity`와 `-Ffmpeg`로 각각 실행 파일을 지정할 수 있다. 기본 Unity 경로는 선택한 [프로젝트 버전](../../ProjectSettings/ProjectVersion.txt)과 Unity Hub의 기본 설치 위치에서 찾는다. 다른 버전을 쓸 때는 복사본을 연다.
- `-Video`는 새 MP4 파일의 경로다. 그 옆에 `.mp4.log`가 남는다. `[BeatMonster] 녹화 완료`로 첫 프레임과 길이, 구간 타수와 처음부터 친 누적 타수, 샘플레이트를 확인할 수 있다.

## 녹화 기준과 오류 확인

[BeatMonsterCapture](../../Assets/Editor/BeatMonsterCapture.cs)는 별도의 배치 실행에서만 작동한다. 에디터의 테스트 전투를 사용하므로 플레이 기록에 점수가 남지 않는다. 녹화 중에는 1배속에 음악 64%, 효과음 88%로 맞춘다. 설정 파일은 수정하지 않는다. 기존 움직임과 섬광 설정, 출력 지연 보정이 있다면 읽어 온다.

카메라와 UI를 1280×720 화면에 초당 60프레임으로 그린다. 앞부분을 잘라도 사슬, 반격과 카메라 움직임이 이어지도록 0박부터 연주한다. 도입부를 함께 찍을 때는 지정한 음수 박부터 연주한다. 따라서 끝부분만 고르면 첫 장면이 나오기까지 시간이 걸린다. Unity가 출력한 스테레오 신호에서 녹화 시작점과 구간 길이만 맞춘다. 타격음은 게임에서 예약한 박 그대로 들어간다. [입력과 소리 검증](../../docs/validation.md)은 별도로 확인한다.

실패하면 로그에서 첫 오류를 확인한다. 프로젝트가 이미 열려 있거나 그림과 소리 경로가 바뀐 경우, 인코더가 없거나 출력 폴더의 여유 공간이 부족한 경우를 먼저 살핀다. 화면이나 소리를 끄는 옵션은 사용할 수 없다. 정상 종료하면 임시 파일이 정리된다.
