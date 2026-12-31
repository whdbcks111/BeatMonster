# CLIP 파일 작업 도구

## 실행 환경

이 PC에서는 Python 3.14, Rust 1.91과 Cargo, Windows용 C++ 빌드 도구로 확인했다. 생성기는 `Cargo.lock`의 Rust 의존성을 쓰며 빌드 결과를 저장소 밖에 둔다. 처음 빌드할 때 패키지 다운로드가 필요할 수 있다. 읽기와 검사에는 Python 패키지가 필요하다. 현재 PC에는 이미 준비돼 있다.

다른 PC에서는 없는 도구만 설치한다. `CLIP_SKILL_CACHE`를 지정할 때는 아래 캐시 경로도 함께 바꾼다. 파이썬 패키지와 컴파일 결과를 프로젝트나 Unity의 Assets에 넣지 않는다.

```powershell
$cache = Join-Path $env:USERPROFILE ".codex/cache/clip-studio-files"
py -X utf8 -m pip install --target "$cache/lib" --no-deps --only-binary=:all: csp-format==0.2.1 clipparse==0.2.0
```

플레이어 PSD와 예제 시트를 읽으려면 Node.js와 다음 모듈도 필요하다. 프로젝트의 패키지 목록과 잠금 파일을 변경하지 않는다.

```powershell
npm.cmd install --prefix "$cache/node" --no-save --ignore-scripts --no-fund --no-audit ag-psd@34.4.1 pngjs@7.0.0
```

## 작업에 따라 고르기

| 도구 | 쓰는 곳 | 확인한 범위 |
| --- | --- | --- |
| [nanikasheila/csp-format](https://github.com/nanikasheila/csp-format) | Rust로 새 파일과 래스터 레이어를 만들고 셀을 배치한다. Python으로 저장한 결과를 읽는다. | 0.2.1로 파일 생성, 셀 순서 검사, fps 변경을 실행했다. |
| [wamsoft/clipparse](https://github.com/wamsoft/clipparse) | 다른 구현으로 파일 안의 참조를 검사한다. | 0.2.0의 `validate`를 썼다. Windows에서 한글 경로는 임시 사본의 영문 파일명으로 검사한다. |
| [Aodaruma/clip-anime-exporter](https://github.com/Aodaruma/clip-anime-exporter) | 타임라인과 연결된 레이어를 연속 PNG로 꺼낼 때 검토한다. | 문서 조사만 했다. 셀 재사용, 합성, 여백을 표본으로 비교한다. |
| [dobrokot/clip_to_psd](https://github.com/dobrokot/clip_to_psd) | 타 프로그램으로 레이어를 옮길 때 쓸 수 있는 PSD 변환기다. | 문서 조사만 했다. 벡터와 보정 레이어의 제약을 확인한다. 타임라인이 보존된다고 전제하지 않는다. |

자동 생성기는 비공식 형식을 사용한다. 별도 프로그램을 설치하거나 그림을 외부 서비스로 올릴 필요가 없다. CELSYS가 설명하는 [애니메이션 폴더와 셀](https://help.clip-studio.com/en-us/manual_en/600_animation/Animation_folders_and_cels.htm), [타임라인 팔레트](https://help.clip-studio.com/en-us/manual_en/600_animation/Timeline_Palette.htm), [PRO와 EX의 프레임 수 차이](https://support.clip-studio.com/en-us/faq/articles/20190136)를 확인한다.

## 레이어와 시간 지정

`make`의 JSON 파일에 셀 목록과 노출 시점을 쓴다. 아래 예시는 첫 그림을 두 칸 동안 보여 주고, 두 번째 그림 뒤에 첫 셀을 다시 쓴다. 경로는 JSON 폴더를 기준으로 읽고 픽셀 좌표는 왼쪽 위부터 센다.

```json
{
  "width": 768, "height": 640, "title": "호흡", "fps": 12, "frames": 5,
  "guide_alpha": 0.55,
  "cels": [
    {"name": "A", "layers": [
      {"name": "형태", "file": "body.png", "x": 0, "y": 0, "alpha": 0.65},
      {"name": "러프", "file": "a.png"}
    ]},
    {"name": "B", "file": "b.png"}
  ],
  "keys": [[0,0], [2,1], [4,0]]
}
```

- `keys`는 [시작 프레임, 셀 인덱스]다. 둘 다 0부터 시작한다. 첫 키는 [0,0]이다. 같은 칸에 여러 키를 넣지 않는다. 같은 셀을 반복할 때 인덱스를 다시 쓴다.
- 셀 이름은 한 트랙 안에서 겹치지 않게 한다. 각 항목에 `file` 또는 아래부터 위로 쌓는 `layers` 중 하나를 준다. 투명 PNG 원본은 캔버스 안에 모두 들어와야 한다. `alpha`와 `guide_alpha`는 0부터 1 사이다. 셀 내부의 폴더와 픽셀은 밑그림으로 들어간다.
- 캔버스는 각 변 1~8192픽셀, 속도는 1~60fps, 길이는 1~24프레임을 받는다. 큰 파일은 먼저 짧은 표본을 시험한다. 긴 구간을 나눌 때는 한 그림이 걸치는 경계와 분할 뒤의 첫 셀을 확인한다.

## 타임라인을 바꿀 때

[애니메이션 형식 분석](https://github.com/nanikasheila/csp-format/blob/main/docs/spec/08-animation.md)을 참고한다. 셀 폴더에 대응하는 트랙의 종류는 2000이다. 첫 프레임과 끝 다음 프레임으로 재생 범위를 표시한다. 셀 이름과 순서, 두 버전의 믹서(0100, 0110), 현재 셀 정보가 맞아야 한다.

- 이 PC의 PAINT PRO 5.2.1에서 눈금 간격 `GuidelineFrameRate`가 0인 시험본은 두 읽기 검사를 통과했어도 팔레트를 열 때 앱이 종료됐다. 0으로 나누기 오류가 기록됐다. 실제 앱의 저장본을 참고해 양수 눈금과 트랙 속성을 반영한 뒤 재생을 확인했다. 단독 원인까지 분리해 확인한 것은 아니다.
- `inspect --check`는 참조, 데이터베이스, 눈금과 범위를 검사한다. 240프레임 이내는 각 프레임의 셀도 보여 준다. 이 결과로 브러시, 색상 프로필, 마스크와 특수 효과의 재현 여부까지 판단하지 않는다.
- 알려지지 않은 형식이거나 기존 작품을 편집할 때는 원본을 보존한다. 앱의 ‘다른 이름으로 저장’으로 만든 시험 사본에서 재생과 재저장을 먼저 확인한다.
