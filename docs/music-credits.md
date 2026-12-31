# 음악 출처와 사용 범위

[새 보스전에 쓸 곡 목록](design/music-library.md)에서 추가곡 301곡과 이전 곡 4곡의 출처, 빠르기와 길이를 확인할 수 있다. 버전 18에서 새로 넣은 곡은 모두 [CC0](https://creativecommons.org/publicdomain/zero/1.0/)로 배포된 음원이다. 그중 64곡은 MIDI 악보를 함께 넣었다. [음원과 악보 비교표](measurements/music-library-v18.csv)에 원본 파일명과 해시, 손본 곳을 기록했다.

## 여정의 열여섯 곡

[여정 음악](../.local/previews/journey.mp4)은 모두 HydroGene의 곡이다. 마을, 산길과 검은 성에서 열두 곡을 [8비트 모음집](https://hydrogene.itch.io/high-quality-8-bit-musics)에서 골랐다. 성 밖 야영지 네 곡은 [16비트 RPG 모음집](https://hydrogene.itch.io/high-quality-16-bit-music)에서 가져왔다. 두 모음집 모두 [CC0](https://creativecommons.org/publicdomain/zero/1.0/)로 상업적 이용이 가능하다. 제작자는 AI 학습에 쓰지 말아 달라고 요청한다. 이 프로젝트에서는 음악을 재생하고 채보를 만들 때 악보와 음원을 대조했다.

8비트 모음집은 2026년 12월 27일, RPG 모음집은 29일에 받았다. [음원](../Assets/05.Sounds/Clips/BGM)은 `HydroGene - 곡명.mp3`, [악보](../Assets/Resources/ScoreMaps)는 `주소.bytes`로 보관했다. 이름만 바꿨다. 아래 표에서 BPM과 박자는 MIDI의 첫 템포와 박자표를, 재생 박은 게임에서 쓰는 길이를 뜻한다. 선곡과 전투에서는 원본 파일을 그대로 읽고 곡마다 음량을 맞춘다. 외부 음원과 옵션의 음악 음량은 그대로 둔다.

| 스테이지 | 원본 MP3 | 원본 MIDI | 주소 | BPM | 박자 | 재생 박 |
| --- | --- | --- | --- | ---: | ---: | ---: |
| 풍차 마을 | 01. Slay The Evil.mp3 | 01. Slay The Evil Midi.mid | HydroSlay | 140 | 4/4 | 192 |
| 물레방앗간 다리 | 08. Space Adventure.mp3 | 08. Space Adventure Midi.mid | HydroVoyage | 140 | 4/4 | 192 |
| 가시밭이 된 과수원 | 15. Rush Point.mp3 | 15. Rush Point Midi.mid | HydroRush | 140 | 4/4 | 176 |
| 버섯 숲의 결투 | 07. MonsterVania #1.mp3 | 07. MonsterVania I Midi.mid | HydroVaniaFirst | 132 | 4/4 | 264 |
| 산기슭 나루터 | 06. Unknown Planet.mp3 | 06. Unknown Planet Midi.mid | HydroPlanet | 140 | 4/4 | 160 |
| 무너진 돌다리 | 03. Boss Battle.mp3 | 03. Boss Battle Midi.mid | HydroBattle | 132 | 4/4 | 224 |
| 폐광의 지름길 | 02. Perilous Dungeon.mp3 | 02. Perilous Dungeon Midi.mid | HydroDungeon | 128 | 4/4 | 240 |
| 번개 치는 고갯길 | 05. Last Mission.mp3 | 05. Last Mission Midi.mid | HydroMission | 140 | 4/4 | 160 |
| 북소리 초소 | 09. Battle Theme II (full).mp3 | 09. Battle Theme II MIDI.mid | HydroMarch | 148 | 4/4 | 240 |
| 찢어진 군기 | 14. Traveling the Sky.mp3 | 14. Traveling The Sky MIDI.mid | HydroSky | 137 | 4/4 | 160 |
| 봉화 언덕 | 24. Battle Theme IV (full).mp3 | 24. Battle Theme IV MIDI.mid | HydroBeacon | 138 | 4/4 | 196 |
| 해자를 건너서 | 27. The Evil One.mp3 | 27. The Evil One MIDI.mid | HydroEvil | 151 | 4/4 | 208 |
| 굳게 닫힌 성문 | 14. MonsterVania #2.mp3 | 14. MonsterVania II Midi.mid | HydroVania | 134 | 4/4 | 160 |
| 달빛 정원 | 18. Infinite Darkness.mp3 | 18. Infinite Darkness Midi.mid | HydroDarkness | 140 | 4/4 | 192 |
| 거울 회랑 | 11. Jester Battle.mp3 | 11. Jester Battle Midi.mid | HydroJester | 140 | 4/4 | 224 |
| 왕좌에 깃든 망령 | 12. Strong Boss.mp3 | 12. Strong Boss Midi.mid | HydroStrong | 158 | 4/4 | 352 |

**두 번째 연주**가 음원에만 있는 경우에는 같은 악보를 다시 쓴다. 풍차 마을은 96박, 버섯 숲은 132박, 돌다리는 112박, 북소리 초소는 120박, 왕좌는 176박 간격이다. 전투는 곡 후반에 맞춰 따로 짰다.

**내장곡 선택**의 길이는 편집할 수 있는 음원 전체를 가리킨다. 여정에서 앞부분만 쓰는 네 곡도 뒷부분까지 채보를 만들 수 있다. 과수원은 176박, 굳게 닫힌 성문은 160박, 달빛 정원은 192박 단위로 처음부터 반복한다. 산마루 전투곡은 160박에서 도입부 32박을 건너뛰고 128박을 더 연주한다. [악보를 읽는 코드](../Assets/02.Scripts/Manager/MidiGuide.cs)에서 그 구간만 이어 붙인다. 맵에 지정한 종료 박은 그대로 둔다.

**북소리 초소**는 북소리가 두 박 반 먼저 들린다. 처음 한 번만 나오는 이 부분까지 들을 수 있도록 선곡과 전투를 맞췄다. 0박은 첫 마디의 시작이다. MIDI에 없는 112박부터 120박 직전까지는 녹음을 기준으로 삼았다.

아래 네 곡은 예전 파일을 다시 열 수 있도록 남겨 뒀다. 표의 길이는 당시 채보 기준이다. Crisis는 편집기에서 레이어를 연습하는 [달을 감는 숲](../Assets/StreamingAssets/StageExamples/ClockForest.bmstage)에도 쓰인다.

| 이전 스테이지 | 원본 MP3 | 원본 MIDI | 주소 | BPM | 박자 | 재생 박 |
| --- | --- | --- | --- | ---: | ---: | ---: |
| 꽃밭의 세 걸음 | 13. I am not clumsy.mp3 | 13. I am not clumsy! Midi.mid | HydroWaltz | 110 | 3/4 | 72 |
| 톱니의 심장 | 04. Mechanical Complex.mp3 | 04. Mechanical Complex Midi.mid | HydroWorks | 118 | 4/4 | 160 |
| 잠든 호수 | 16. Truth.mp3 | 16. Truth Midi.mid | HydroTruth | 78 | 4/4 | 72 |
| 열세 번째 종 | 09. Crisis.mp3 | 09. Crisis Midi.mid | HydroCrisis | 167 | 13/4 | 117 |

[교체 전 채보](../Tools/Charts/BeforeCamp)와 원본 세 스테이지에는 MFCC의 Retro Arcade Game Music, nickpanek의 Platform Shoes와 Chiptune Medium Boss가 남아 있다. 버전 12부터는 메인 여정에서 사용하지 않는다. 예전 맵을 읽기 위한 이 세 곡과 기존 효과음은 상용 배포 전에 원출처와 사용 조건을 별도로 확인해야 한다.

## 출처 확인용 원본 SHA-256

- `18 High Quality 8-bit Musics.zip`  `09593A0C0DB387118E26DED2350E4F9157E93B49F209CFD6735F89CD76B4F048`
- `Midi Files.zip`  `491ADD26AB3F4D7415BCAF1B364418FF56E6CE04F5171B6F4FA18C69DD7D9A2C`

- 16비트 RPG 음원  `0b05400358ac746edbe38427ad6c2ea0123e5128506e1110a4d6893960514416`
- 16비트 RPG 악보  `b15af4168ae003a52958ab30948f9a98e305e100b428c05cd9a55fa1ecb78690`

| 주소 | MP3 | MIDI |
| --- | --- | --- |
| HydroSlay | `5190ef472856ea8fcd595f9237dbd0d1933288da92469aa864ca685bad3d8d93` | `15f532d3d4816b9cf40142915474724a96dce92812b270d6428385a87bb5f247` |
| HydroVaniaFirst | `f9269a3c2445a30bd518b44f8feaefe2aca35758e06aaf71efcbe1e6f1d8bdf6` | `d1f093b8a7482f521963ff3a81c4083366d35d47e0544be53cc28b75dadc4912` |
| HydroBattle | `98b292318f7b3e04b0c5f5a46abd17884db44a35ddae649b7110cdcf0ceb9bd8` | `1fb2fcbad995b081dd0c549dd1843ed18627c9aa1ae1885f00abbd249fea475c` |
| HydroMarch | `613afdd040dbb06a712d9db992d58632b390292c1fc22555861f14568357fd60` | `490ba28526b2296e2edb1bcfd358a23ae5a0fc1aff26ff2be53c5776d9a2a292` |
| HydroSky | `416987729bd1d5d805ade62534fe67a068f6a43aa348cf84c2bb0c8fef1793c1` | `1cadfd81f68b19bdc0f1041dba4ba69cb890bd20a32b05313ea8fcb2540ecf03` |
| HydroBeacon | `82b19ccf677ef10352cb4914f396fad10c6a7a5e594ffad1987a94356544cc8b` | `36d65b6d770f69373d39cf8d06c68c766ac8554bd2564ec8da75b0f3270261d3` |
| HydroEvil | `c7be1e00bf69a2405408e419f6e7e70d3a7ecbb5d6773c78b44a1475fe50ffd6` | `2034f2447c13a63222d30de168ffc6bc7435a8772e1e8893472a64a1f2f69ccd` |
| HydroWaltz | `f182ced3fc7689549aa6ba8a4195433e12701477185f67f6e72af069bcbbf147` | `1350ab761c421ef0fd23a9bd5e739059aa23b52076155138ff778536e17463eb` |
| HydroWorks | `ffe3eb080f49e6d848a1eb56c36501b7cf06bac18735f0123732b741fd8f7009` | `5b3b050ad5b018194d860d8ed795648919cf1a18c03f64a5737404e0b402ffa3` |
| HydroJester | `1a66b19b62b7ad1a76bd975d34120ac1d55415fe369205163c5eb100b188f84d` | `a4318f0f89733480fd2d3ea1c3f34e77215ce648d0365ca8b4f654a9a3dd04b4` |
| HydroTruth | `ecbf55eeac469e72fa336a5e1838bc50a95ca8f6049ce551cd43eeaf06e066c9` | `35d380662aa19dd038c5b619dc1d345ac06bbfef2ace876ead2921e48f26542a` |
| HydroStrong | `06651ec01b08d118c1d7216a96a0214272367bf84cb96e287a943c94badb8c76` | `69fdcc4d4bf19b97885a2713c727a8d58cd83236d7484da17ef4e57675254d8d` |
| HydroCrisis | `8538aec9333c416314493f1ad964818b49b1ec57136fe3c1c5061bed02fb5b8e` | `c41828ad1d42557f24cc114afb49f4ae9b6e267b5b477abcc2e84aa1836dba0c` |
| HydroDungeon | `db5118263e4192bb4e47be9a0e8ac49c26b4d7ea55805923ffa04fb640311ebc` | `443f9faecb3f7c3252c08861b044840ddccf53607f0df761e1162cce12f10605` |
| HydroMission | `64c123bef716c010f2dd66f214b9b85b818c5e03b8e9aba671bd892aa40f1a18` | `686fbbde5794ca8825ef75a915336112450a85c5a38fd78fcd1394c98b7af920` |
| HydroPlanet | `f77ce2eb90df02429355919c03efedf62a2dc19983ea326685cdb7f52b097165` | `cfc630eebe362c2ece8be429ef95cc77b61bfd571a24321e986c1dc8eca06cf8` |
| HydroVoyage | `f8a232f6fc5a52d1ea85705447617a1d6132e63d993d63ad542c253f1b614b93` | `a14d954ca87ace69678fb38de26edf6a6333210a1d272d72ed04c542889801f9` |
| HydroVania | `7ae1aa225ddc2e9a4268cd666749f3c63e494841ff572e37c89363dbc9de30ed` | `7e3919d61d4a1dab7649cfaf84c21e098097c91002e2b7da6b5974d5fa29ba27` |
| HydroRush | `e8db6f6a3133662deccfb779b4ce4f497c9a6294f135fc2632aa71c31f416b25` | `3a75dd9065b0f86c3d94045f95326837c2b6d111870f30dc79e56b6ec385eb98` |
| HydroDarkness | `3d46e9b05921da0e171fb4e700074bec63a3bc1533a42200626627aa6df15441` | `270c5ba34d83368fea7aca2f31e010102f5fd84716fa9be5b3c6e30b754d7e75` |

[여덟 마디 비교 영상](../.local/previews/duel-comparison.mp4)에는 기존 1-2의 Platform Shoes가 나온다. [브라우저에서 전환할 원본 소리](../.local/previews/duel-original.m4a)는 영상의 두 번째 오디오 트랙을 다시 인코딩하지 않고 분리한 파일이다.

## 전투와 결과 효과음

[효과음 생성기](../Tools/Audio/export-foley.cjs)는 외부 샘플 없이 파형과 노이즈를 합성한다. [이전 시안과 새 효과음](../.local/previews/foley-ab.wav)은 0초와 4초에 같은 순서로 시작한다. 8초에 처치, 9.25초에 클리어가 나온다. 44.1kHz 모노 WAV로 저장했다.

| 파일 | 용도와 소리 |
| --- | --- |
| `CueCut`, `CueGuard` | 두 종류의 준비 신호. 톱니파가 긁히는 소리와 낮게 잠기는 계단형 삼각파 |
| `Hilt`, `Counter` | 첫 충돌과 끝박의 반격 |
| `Grind`, `ChainRattle` | 날이 갈리는 소리와 사슬이 걸리는 소리 |
| `ShaftDrag`, `ScaleCrackle` | 창대가 긁히는 소리와 비늘 사이로 전기가 튀는 소리 |
| `Stone`, `Jelly`, `Whoosh`, `Break` | 바위, 방울, 헛스윙, 갑옷 파괴. 펄스 폭, 노이즈 속도와 잔향을 다르게 썼다. |
| `Finisher`, `Clear` | 처치의 첫 충격과 파열, 착지, 별을 찍는 간격에 맞춘 150ms 단위 화음 |
| `Measure` | 출력 지연을 측정하는 클릭. 재생 시작에 무음을 두지 않았다. |

[세 가지 직접 입력 녹음](design/sync-review.html)은 기존 Platform Shoes를 쓴다. [마무리 영상](../.local/previews/finisher.mp4)은 순서대로 Retro Arcade Game Music, Strong Boss, Platform Shoes를 쓴다. 기본 타격음 `BaseAttack`, `BaseDefend`와 피격음, 결과의 `Coin3`, `Success`는 기존 파일이다. 새 효과음의 생성기와 원래 녹음의 출처를 구분한다.
