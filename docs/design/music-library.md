# 새 보스전에 쓸 곡 고르기

**레벨 에디터 → 파일 → 새 맵 → 맵 → 내장곡 선택**을 연다. [첫 전투를 만든다면](../systems/level-editor.md#새-보스전에-쓸-곡-고르기) 원하는 곡을 먼저 듣고 **사용**을 누른다. 맵을 고치던 중에는 **맵 → 내장곡 선택**부터 시작한다.

[목록 화면](../../.local/previews/song-library-v18.png)에서 **321곡**을 고를 수 있다. 버전 18에서 추가한 301곡을 이어 들으면 약 8시간 30분이 걸린다. [여정의 16곡](../music-credits.md)과 이전에 쓰던 4곡도 불러온다. 새로 넣은 64곡과 기존 20곡에 MIDI 악보가 있다. 추가곡 중 149곡은 150 BPM 이상이고 137곡은 1분 30초 이상이다.

- 가볍게 시작하려면 **결투**에서 악보가 있는 **Battle Theme III**를 골라 본다. 103 BPM이라 음표와 박자선을 비교하기 좋다.
- 최종 보스에 쓸 빠른 곡은 **추가곡 (CC0)**을 고르고 `MIDI 결전`을 검색한 뒤 **빠른 순**으로 정렬한다. 200 BPM인 **To fight a spell by dancing**과 180 BPM인 **The Test**를 비교할 수 있다.
- 발사 전에 탄이 여러 개 모였다가 잇달아 날아오는 전투는 **추격**에서 **빠른 순**으로 듣는다. 검색창에 **닌자**나 **우주**를 써도 된다.
- 박자표를 바꿔 보고 싶을 때는 **RPG Battle 3**을 열어 세 박을 한 마디로 세어 본다. **이전 곡**의 **Crisis**는 열세 박이 한 마디다.
- **분석 → 박자 찾기 → 원곡 기준**에서 곡과 박자음을 같이 듣는다. 숫자가 비슷한 후보가 나와도 먼저 소리를 비교한다. **분석 → 자동 탄막**에서 악기를 고르거나 음원 강세로 [초안을 만든다](music-analysis.md).
- **기본 스테이지**는 본편 전투가 끝난 뒤에도 음악이 이어지는 곡이 있다. 예를 들어 **Rush Point**는 과수원에서 176박까지만 쓰고 악보는 352박까지 볼 수 있다. 끝을 직접 정한 맵은 **맵 → 곡을 끝낼 때 → 종료 박**도 확인한다.
- 저장할 때 내장곡은 주소만 쓴다. 추가곡을 쓴 맵은 해당 주소를 아는 버전에서 연다. 다른 사람에게 원곡 파일을 따로 보낼 필요가 없다.

![내장곡 선택 창](../../.local/previews/song-library-v18.png)

## 푸딩과 첫 여덟 마디

[에디터 녹화](../../.local/previews/making-a-map-v18.mp4)에서 **Battle Theme III**를 고르고 첫 여덟 마디를 만든다. [맵 파일](../examples/battle-theme-iii.bmstage)을 내려받아 **파일 → 맵 열기**로 열면 [자동 연주](../../.local/previews/first-eight-v18.mp4)에 나온 베기 12번과 방어 6번을 직접 바꿀 수 있다.

**분석 → MIDI 악보**에서 **여기부터 8마디**와 **이 구간에 맞는 악기 찾기**를 순서대로 누르면 베이스를 고른다. **분석 → 자동 탄막 → 선택 범위의 초안 만들기**로 먼저 듣는다. 마음에 들면 **선택 구간에 적용**을 누른다. 예제에서는 32박에서 전투가 끝난다. 더 긴 전투를 만들 때는 **맵 → 곡을 끝낼 때**에서 종료 박을 0으로 바꾸면 마지막 입력까지 이어진다.

## 여울과 물수제비

[여울의 전투 영상](../../.local/previews/water-skip-v18.mp4)과 [맵 파일](../examples/water-skip.bmstage)은 악보가 없는 곡에 직접 리듬을 붙인 예제다. [3xBlast의 Now This Is A Waterpark!](https://opengameart.org/content/7-pop-punk-chiptune-tracks)를 처음부터 쓴다. 본편 **산기슭 나루터**와는 기록을 따로 저장한다.

1. **파일 → 맵 열기**에서 예제 맵을 연다. **분석 → 박자 찾기**에서 첫 후보인 79 BPM과 **원곡 기준**인 158 BPM을 번갈아 들어 본다. 이 맵에서는 158 BPM을 쓴다.
2. **채보만 보기**로 바꾼다. 첫 네 마디를 보면 2.5박, 6.5박, 10.5박, 14.5박에 강세가 있다. 같은 강세가 열여섯 마디 내내 돌아온다. 마디마다 마지막 베기나 버티기의 반격을 여기에 맞췄다.
3. 전투로 돌아가 6박과 21박을 비교한다. 큰 방울이 터지면 두 번 벤다. 납작한 돌이 수면을 튀면 두 번 벤 다음 **한 박을 기다렸다가** 한 번 더 벤다. 뒤쪽 48박부터는 방어 한 번, 물살 두 번, 물수제비 세 번을 한 구절로 묶어 두 번 반복한다.

| 여울의 동작 | 첫 타를 놓을 박 | 연주해 볼 곳 |
| --- | --- | --- |
| 둘로 갈라지는 물살 | 6, 14, 38, 50, 58 | 6박과 6.5박에 J |
| 물수제비 | 21, 29, 45, 53, 61 | 21박, 21.5박, 22.5박에 J |
| 물살을 버티기 | 33, 41 | 33박부터 34.5박까지 F |
| 마지막 구절에서 막기 | 48, 56, 64 | 첫 박에 F로 막고 두 박 뒤에 벤다. 64박은 막고 끝난다. |

처음부터 만들려면 **파일 → 새 맵 → 맵 → 내장곡 선택**에서 `물놀이`를 검색한다. 곡의 **사용**을 누르고 보스를 **이무기 여울**로 고른다. 6박의 빈 곳을 누르고 **채보 → 둘로 갈라지는 물살 → 첫 타를 6박에 놓기**를 누른다. 5박에 큰 방울이 터지고 6박과 6.5박에 물살이 닿는다. 다음에는 21박에 **물수제비**를 놓는다. **채보 점검**의 반 박 연타는 158 BPM에서 약 190ms 간격이다.

음원에서 자동으로 찾은 리듬과 비교하려면 빈 맵에 같은 곡을 불러온다. **분석 → 자동 탄막**에서 **리듬 기준**이 **음원 강세**인지 확인한다. 시작 박 0과 끝 박 32를 넣고 **선택 범위의 초안 만들기**를 누른다. 새 맵의 기본 보스인 푸딩과 기본 밀도로 만든 첫 여덟 마디는 12타다. [직접 만든 맵](../examples/water-skip.bmstage)은 같은 구간에서 18타를 연주한다.

## 전투곡 여섯 곡 듣기

[38초 미리 듣기](../../.local/previews/cc0-battles.mp3)에서 각 곡을 몇 초씩 이어 들을 수 있다. 편집기에서는 같은 곳에서 최대 18초간 재생한다.

| 시작 | 곡 | 작곡가 | BPM |
| ---: | --- | --- | ---: |
| 0:00 | Battle Theme I | HydroGene | 146 |
| 0:07 | Castle Stage | MintoDog | 180 |
| 0:12 | Chiptune Adventures - Boss Fight | Juhani Junkala | 174 |
| 0:18 | Boss Battle No. 8 | nene | 100.224 |
| 0:25 | Now This Is A Waterpark! | 3xBlast | 158 |
| 0:31 | 8Bit Action Boss Battle | MintoDog | 145 |

## 악보가 있는 여섯 곡 듣기

[40초 미리 듣기](../../.local/previews/cc0-midi.mp3)에서는 직접 악기를 골라 채보를 만들 수 있는 여섯 곡을 이어 들을 수 있다. **추가곡 (CC0)**을 고른 다음 **MIDI**를 검색하면 같은 조건의 곡만 남는다.

| 시작 | 곡 | 작곡가 | BPM |
| ---: | --- | --- | ---: |
| 0:00 | Battle Theme III | HydroGene | 103 |
| 0:07 | Boss Battle No. 5 | nene | 113.269 |
| 0:14 | Airship | Aureolus_Omicron | 126 |
| 0:19 | Fighting the Sellers's machine | Komiku | 140 |
| 0:26 | Music Pack 1 - Track 01 | phoenix1291 | 206.075 |
| 0:33 | We have to dance TOGETHER | Komiku | 150 |

## 배포처와 사용 조건

표의 곡명을 누르면 배포 페이지로 이동한다. 아래 곡은 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)로 배포된 음원이다. 여러 조건 중 하나를 선택할 수 있는 파일은 [OpenGameArt의 안내](https://opengameart.org/content/faq#q-multilicense)에 따라 CC0를 골랐다. HydroGene은 음악을 AI 학습에 쓰지 말아 달라고 요청한다. 이 목록은 직접 불러온 음악과 예전 외부 채보의 사용 조건을 대신하지 않는다.

[원본과 내장 파일 비교표](../measurements/music-library-v18.csv)에 배포자, 원래 파일명, 해시, 첫 박과 미리 듣기 위치, 악보, PCM 비교 결과와 여덟 마디 초안의 입력 수를 남겼다. 곡의 첫 박부터 끝까지 온전히 들어가는 마디만 골라 음원과 악보로 만든 초안도 구분했다. [게임에 함께 넣은 출처](../../Assets/StreamingAssets/ArtAndAudio.txt)에도 작곡가와 원본 주소가 있다.

곡마다 음량을 맞추고 일부 무압축 파일을 OGG로 바꿨다. 일부 음원의 끝에 남은 긴 무음이나 잔향을 다듬었다. **Boss Battle No. 8**은 작곡가가 나눠 제공한 도입부와 반복 구간을 한 번씩 이었다. 일부 악보의 템포 정보는 녹음에 맞췄다. 원본의 음표 위치와 길이는 MIDI 틱으로 대조했다. Komiku의 세 곡은 270, 280, 300 BPM을 각각 135, 140, 150 BPM으로 표시했다. 한 박에 해당하는 틱 수도 두 배로 맞춰 연주 시간은 같다.

## 분위기별로 찾기

[결전 56곡](#결전) / [결투 59곡](#결투) / [추격 59곡](#추격) / [성채 28곡](#성채) / [던전 33곡](#던전) / [잠입 6곡](#잠입) / [모험 60곡](#모험) / [이전 곡 4곡](#이전-곡)

BPM과 마디당 박 수는 새 맵에 곡을 적용할 때 쓰는 초깃값이다. 악보가 없는 곡은 음원의 강세와 구절 길이를 보고 정했다. 다른 박자표나 첫 박을 원하면 **맵**에서 바꿀 수 있다. 표에 나온 길이는 Unity에서 읽은 곡의 길이를 초 단위로 반올림했다.

## 결전

| 곡 | 작곡가 | BPM | 한 마디 | 길이 | 악보 |
| --- | --- | ---: | ---: | ---: | --- |
| [Big Boss Hélice](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 90 | 4박 | 1:07 | MIDI |
| [Boss Battle No. 8](https://opengameart.org/content/boss-battle-8-retro) | nene | 100.224 | 4박 | 1:00 | MIDI |
| [Boss 8](https://opengameart.org/content/boss-8) | Spring Spring | 110 | 4박 | 1:56 |  |
| [Boss Battle No. 1](https://opengameart.org/content/boss-battle-1-8-bit-re-upload) | nene | 113.263 | 4박 | 3:23 |  |
| [Boss Battle No. 5](https://opengameart.org/content/boss-battle-5-8-bit) | nene | 113.269 | 4박 | 0:51 | MIDI |
| [Boss Battle No. 4](https://opengameart.org/content/boss-battle-4-8-bit-re-upload) | nene | 114.045 | 4박 | 3:30 |  |
| [Boss Battle No. 6](https://opengameart.org/content/boss-battle-6-8-bit) | nene | 115.645 | 4박 | 1:40 | MIDI |
| [Level 3](https://opengameart.org/content/adventure-chiptunes-collection) | Holizna | 120 | 4박 | 4:48 |  |
| [Epic Combat](https://opengameart.org/content/epic-combat) | Chester01 | 128.766 | 4박 | 1:33 |  |
| [Die Hard Battle](https://opengameart.org/content/die-hard-battle) | Centurion\_of\_war | 130 | 4박 | 1:06 |  |
| [Hammer of the Berserker](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 130 | 4박 | 0:52 |  |
| [RPG Battle 8](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 130 | 4박 | 0:52 |  |
| [The biggest capitalist machine you've ever seen](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 135 | 4박 | 1:08 | MIDI |
| [Fighting the Sellers's machine](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 140 | 4박 | 1:22 | MIDI |
| [The Final Mega Boss!](https://opengameart.org/content/the-final-mega-boss) | Umplix | 140 | 4박 | 3:19 |  |
| [Unique Boss Battle](https://opengameart.org/content/unique-boss-battle) | haruta | 140 | 4박 | 1:31 |  |
| [8Bit Action Boss Battle](https://opengameart.org/content/8bit-action-boss-battle) | MintoDog | 145 | 4박 | 1:03 |  |
| [Boss Battle No. 3](https://opengameart.org/content/boss-battle-3-8-bit-re-upload) | nene | 145.055 | 4박 | 3:19 |  |
| [Boss Battle No. 2](https://opengameart.org/content/boss-battle-2-8-bit-re-upload) | nene | 145.065 | 4박 | 3:38 |  |
| [Battle Theme I](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 146 | 4박 | 1:01 | MIDI |
| [100 Victories](https://opengameart.org/content/10-free-chiptune-tracks-a-bag-of-chips) | Zane Little Music | 150 | 4박 | 2:14 |  |
| [Birbotronic - Boss](https://opengameart.org/content/birbotronicdoogdoog-soundtrack) | Spring Spring | 150 | 4박 | 0:45 |  |
| [Hey Boss!](https://opengameart.org/content/hey-boss) | megupets | 150 | 4박 | 1:42 |  |
| [Most Stereotypical Boss Theme Ever](https://opengameart.org/content/most-stereotypical-boss-theme-ever) | Spring Spring | 150 | 3박 | 1:30 |  |
| [The Burger Pope - Boss Theme](https://opengameart.org/content/the-burger-pope-boss-theme) | Spring Spring | 150 | 4박 | 2:40 |  |
| [We have to dance TOGETHER](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 150 | 4박 | 2:18 | MIDI |
| [Music Pack 1 - Track 10b](https://opengameart.org/content/music-pack-1) | phoenix1291 | 151.027 | 8박 | 3:23 | MIDI |
| [SickBoss](https://opengameart.org/content/sickboss) | Chasersgaming | 151.305 | 4박 | 1:42 |  |
| [Battle Zero](https://opengameart.org/content/battle-zero) | Bobjt | 152 | 4박 | 1:39 |  |
| [Medieval Fantasy 5](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 160 | 4박 | 1:00 |  |
| [Phantasy Boss Battle Encounter](https://opengameart.org/content/phantasy-boss-battle-encounter) | ansimuz | 160 | 4박 | 1:06 |  |
| [This Mad Gnosis](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 160 | 4박 | 1:30 |  |
| [RPG Battle Theme II](https://opengameart.org/content/rpg-battle-theme-ii) | Cleyton Kauffman | 164 | 4박 | 1:10 |  |
| [Heat Boss Battle](https://opengameart.org/content/heat-boss-battle) | MintoDog | 165 | 4박 | 1:39 |  |
| [Helgi the Hero Bold](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 170 | 4박 | 0:59 |  |
| [Ninja Adventure 18](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 170 | 4박 | 1:08 |  |
| [Chiptune Adventures - Boss Fight](https://opengameart.org/content/4-chiptunes-adventure) | Juhani Junkala | 174 | 4박 | 1:12 |  |
| [Ninja Adventure 13](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 180 | 4박 | 0:53 |  |
| [Rock City Ransom](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 180 | 4박 | 1:04 |  |
| [The Test](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 180 | 4박 | 1:47 | MIDI |
| [8Bit Action Final Boss Battle](https://opengameart.org/content/8bit-action-final-boss-battle) | MintoDog | 185 | 4박 | 0:52 |  |
| [Fairy Boss Battles Bpm185](https://opengameart.org/content/fairy-boss-battles) | MintoDog | 185 | 4박 | 1:44 |  |
| [Great Boss](https://opengameart.org/content/great-boss) | Spring Spring | 186 | 4박 | 1:51 |  |
| [The Best Move Is To Keep Going](https://opengameart.org/content/7-pop-punk-chiptune-tracks) | 3xBlast | 189 | 4박 | 3:56 |  |
| [Bossfight](https://opengameart.org/content/bossfight-1) | G\_P | 190 | 4박 | 1:54 |  |
| [RPG Battle 16](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 195 | 3박 | 1:30 |  |
| [RPG Battle 3](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 195 | 3박 | 0:50 |  |
| [Gojira Battle A](https://opengameart.org/content/12-music-loops) | Juhani Junkala | 196 | 4박 | 1:38 |  |
| [Fire Breathing Turtle Boss](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 200 | 4박 | 1:17 |  |
| [If You're Thinking About Giving Up, Think Again Because I Believe In You!](https://opengameart.org/content/7-pop-punk-chiptune-tracks) | 3xBlast | 200 | 4박 | 2:58 |  |
| [Super Scary Cave Dragon](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 200 | 4박 | 0:58 |  |
| [Sword of Mystery](https://opengameart.org/content/sword-of-mystery) | Alex McCulloch | 200 | 4박 | 1:26 |  |
| [To fight a spell by dancing](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 200 | 4박 | 1:55 | MIDI |
| [Super Action Chiptunes - Stage 9](https://opengameart.org/content/12-music-loops) | Juhani Junkala | 203 | 4박 | 1:35 |  |
| [Heavy Metal Chiptunes - Stage F](https://opengameart.org/content/12-music-loops) | Juhani Junkala | 204 | 4박 | 1:11 |  |
| [RPG Battle 10](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 210 | 4박 | 1:02 |  |

## 결투

| 곡 | 작곡가 | BPM | 한 마디 | 길이 | 악보 |
| --- | --- | ---: | ---: | ---: | --- |
| [Dance with two or more](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 100 | 4박 | 2:14 | MIDI |
| [The Old Magician](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 101 | 4박 | 0:48 | MIDI |
| [Battle Theme III](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 103 | 4박 | 1:25 | MIDI |
| [Return to the Planet of the Lobsters](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 110 | 4박 | 1:01 |  |
| [Battle! Wazeel!](https://opengameart.org/content/battle-wazeel) | Spring Spring | 111 | 4박 | 2:27 |  |
| [Battle 1](https://opengameart.org/content/15-melodic-rpg-chiptunes) | Aureolus\_Omicron | 112 | 4박 | 2:17 | MIDI |
| [Soft Then Loud](https://opengameart.org/content/free-nes-music-pack) | pmiller | 112.485 | 4박 | 1:34 |  |
| [Jester Theme](https://hydrogene.itch.io/high-quality-8-bit-musics) | HydroGene | 118 | 4박 | 1:05 | MIDI |
| [Battle Music 01](https://opengameart.org/content/chiptune-battle-music) | pmiller | 120 | 4박 | 2:28 |  |
| [Boss Fight Bounce](https://opengameart.org/content/boss-fight-bounce) | Locomule | 120 | 4박 | 1:12 |  |
| [Captain Glouglou contest](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 120 | 4박 | 1:44 | MIDI |
| [Everything is groovy (How to move your body)](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 120 | 4박 | 1:56 | MIDI |
| [Face the Facts](https://opengameart.org/content/10-free-chiptune-tracks-a-bag-of-chips) | Zane Little Music | 120 | 4박 | 2:11 |  |
| [Road 2 Fight](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 120 | 4박 | 1:08 | MIDI |
| [Road 4 Fight](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 120 | 4박 | 1:28 | MIDI |
| [RPG Battle 6](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 120 | 4박 | 1:00 |  |
| [Samurai Eats Ninja for Breakfast](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 120 | 4박 | 0:48 |  |
| [The promoters of capitalism](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 120 | 4박 | 0:48 | MIDI |
| [Road 1 Fight](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 125 | 4박 | 1:48 | MIDI |
| [Western 8](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 125 | 4박 | 0:54 |  |
| [Boss Fight 2](https://opengameart.org/content/boss-fight-2) | ansimuz | 130 | 4박 | 1:29 |  |
| [Confrontation](https://opengameart.org/content/confrontation-1) | Centurion\_of\_war | 130 | 4박 | 0:59 |  |
| [Game BOI 2](https://opengameart.org/content/game-boi-collection) | Holizna | 130 | 4박 | 2:10 |  |
| [Gamer 6969](https://opengameart.org/content/adventure-chiptunes-collection) | Holizna | 130 | 4박 | 4:26 |  |
| [RPG Battle 1](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 130 | 4박 | 0:46 |  |
| [RPG Battle 2](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 130 | 4박 | 1:03 |  |
| [RPG Battle 7](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 130 | 4박 | 0:44 |  |
| [Western 7](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 130 | 4박 | 1:00 |  |
| [Tusk](https://opengameart.org/content/vintage-collection-vgm-sfx-tracks-stuff-vol-ii) | iamoneabe | 133 | 4박 | 1:30 |  |
| [Road 3 Fight](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 135 | 4박 | 1:47 | MIDI |
| [Uphill Battle](https://opengameart.org/content/uphill-battle) | congusbongus | 139.665 | 4박 | 1:29 |  |
| [Disco Challenge](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 140 | 4박 | 1:09 | MIDI |
| [Lasso Lady](https://opengameart.org/content/lasso-lady-seamless-loop) | congusbongus | 140 | 4박 | 1:14 |  |
| [Western 1](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 140 | 4박 | 1:12 |  |
| [Battle 2](https://opengameart.org/content/15-melodic-rpg-chiptunes) | Aureolus\_Omicron | 143 | 4박 | 1:47 | MIDI |
| [Doogdoog - Track 14](https://opengameart.org/content/birbotronicdoogdoog-soundtrack) | Spring Spring | 150 | 4박 | 0:46 |  |
| [Glizzy Elf Forest Interrupted by Grizzly Dwarf Thief Battle](https://opengameart.org/content/10-more-chiptune-tracks-another-bag-of-chips) | Zane Little Music | 150 | 4박 | 3:04 |  |
| [Nostalgic Battle](https://opengameart.org/content/nostalgic-battle) | tamesu | 150 | 8박 | 1:58 | MIDI |
| [Battle! vs Minor Gyokaijuu](https://opengameart.org/content/battle-vs-minor-gyokaijuu) | Spring Spring | 150.225 | 4박 | 3:00 |  |
| [Music Pack 1 - Track 03](https://opengameart.org/content/music-pack-1) | phoenix1291 | 151.027 | 8박 | 3:23 | MIDI |
| [Music Pack 1 - Track 09](https://opengameart.org/content/music-pack-1) | phoenix1291 | 151.027 | 8박 | 3:23 | MIDI |
| [Medieval Fantasy 2](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 160 | 4박 | 1:12 |  |
| [Ninja Adventure 11](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 160 | 4박 | 1:08 |  |
| [Phantasy Battle Encounter](https://opengameart.org/content/phantasy-battle-encounter-chiptune) | ansimuz | 160 | 4박 | 1:36 |  |
| [RPG Battle 13](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 165 | 4박 | 1:01 |  |
| [Assumed Battle](https://opengameart.org/content/assumed-battle) | tamesu | 170 | 8박 | 1:22 | MIDI |
| [Extraterrestrial Trials](https://opengameart.org/content/7daysofvgm-free-asset-pack) | LemonheadVGM | 170 | 4박 | 1:19 |  |
| [8Bit Action Miniboss Battle](https://opengameart.org/content/8bit-action-miniboss-battle) | MintoDog | 175 | 4박 | 1:09 |  |
| [RPG Battle Encounter](https://opengameart.org/content/8-bit-rpg-battleencounter-theme) | Ted Kerr | 179.96 | 4박 | 1:05 |  |
| [8 Bit Battle Theme](https://opengameart.org/content/8-bit-battle-theme-famitracker) | celestialghost8 | 180 | 4박 | 1:15 |  |
| [Battle](https://opengameart.org/content/a-few-famitracks) | Spring Spring | 180 | 4박 | 1:57 |  |
| [Ninja Adventure 3](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 180 | 4박 | 0:53 |  |
| [Haydenwoffle - Battle](https://opengameart.org/content/haydenwoffle-it-soundtrack) | Spring Spring & VinsCool | 187.605 | 4박 | 1:53 |  |
| [A Knight's Challenge](https://opengameart.org/content/a-knights-challenge) | Umplix | 200 | 4박 | 1:02 |  |
| [Chick with Weapon](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 200 | 4박 | 1:41 |  |
| [Quest of Magic Cowboy Dude](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 200 | 4박 | 1:17 |  |
| [Old Tricks](https://opengameart.org/content/10-more-chiptune-tracks-another-bag-of-chips) | Zane Little Music | 214 | 4박 | 1:53 |  |
| [A Band of Jellyfish](https://opengameart.org/content/7-pop-punk-chiptune-tracks) | 3xBlast | 216 | 4박 | 0:44 |  |
| [Spiteful Fight](https://opengameart.org/content/spiteful-fight) | tamesu | 220 | 8박 | 1:32 | MIDI |

## 추격

| 곡 | 작곡가 | BPM | 한 마디 | 길이 | 악보 |
| --- | --- | ---: | ---: | ---: | --- |
| [Escape from the Planet of the Lobsters](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 110 | 4박 | 1:36 |  |
| [I Have No Joystick and I Must Press Start](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 110 | 4박 | 0:57 |  |
| [Angry Bullfrogs Riding Motorbikes](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 120 | 4박 | 0:56 |  |
| [Sideways City](https://opengameart.org/content/10-more-chiptune-tracks-another-bag-of-chips) | Zane Little Music | 125 | 4박 | 2:13 |  |
| [Blast Off](https://opengameart.org/content/7daysofvgm-free-asset-pack) | LemonheadVGM | 128 | 4박 | 1:45 |  |
| [Chip Bit Danger](https://opengameart.org/content/chip-bit-danger) | Sudocolon | 130 | 4박 | 0:59 |  |
| [In a Blink](https://opengameart.org/content/chiptune-inspired-music-pack) | Technodono | 130 | 4박 | 2:13 |  |
| [Retro Chiptune 1](https://opengameart.org/content/retro-chiptune-action) | PeakMusic | 130 | 4박 | 3:14 |  |
| [Space Cadet Training Montage](https://opengameart.org/content/10-free-chiptune-tracks-a-bag-of-chips) | Zane Little Music | 130 | 4박 | 1:13 |  |
| [The Fast Lane](https://opengameart.org/content/chiptune-inspired-music-pack) | Technodono | 140 | 4박 | 2:51 |  |
| [To be a penguin and be chased by a penguin eater](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 140 | 4박 | 1:26 | MIDI |
| [You need to dodge that spell](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 140 | 4박 | 1:04 | MIDI |
| [Takeoff for Combat](https://opengameart.org/content/aeitia-pd-famitracker-chiptune-dump) | Spring Spring | 149.97 | 4박 | 1:30 |  |
| [Hectic](https://opengameart.org/content/free-nes-music-pack) | pmiller | 149.98 | 4박 | 2:24 |  |
| [Dance Till You Die](https://opengameart.org/content/adventure-chiptunes-collection) | Holizna | 150 | 4박 | 2:10 |  |
| [Doogdoog](https://opengameart.org/content/birbotronicdoogdoog-soundtrack) | Spring Spring | 150 | 4박 | 1:04 |  |
| [Doogdoog - Music Level 1](https://opengameart.org/content/birbotronicdoogdoog-soundtrack) | Spring Spring | 150 | 4박 | 1:23 |  |
| [Red Skies](https://opengameart.org/content/adventure-chiptunes-collection) | Holizna | 150 | 4박 | 2:11 |  |
| [Savage Circuitboard](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 150 | 4박 | 5:14 |  |
| [Birbotronic](https://opengameart.org/content/birbotronicdoogdoog-soundtrack) | Spring Spring | 150.017 | 4박 | 2:24 |  |
| [Cosmic Combatants](https://opengameart.org/content/7daysofvgm-free-asset-pack) | LemonheadVGM | 160 | 4박 | 2:12 |  |
| [Game BOI 3](https://opengameart.org/content/game-boi-collection) | Holizna | 160 | 4박 | 3:18 |  |
| [Reason of the Itch](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 160 | 4박 | 0:46 |  |
| [Retro Sports - Stage 3](https://opengameart.org/content/12-music-loops) | Juhani Junkala | 160 | 4박 | 1:00 |  |
| [Viroid Planet](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 160 | 4박 | 2:15 |  |
| [Western 3](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 160 | 4박 | 0:54 |  |
| [Western 5](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 160 | 4박 | 1:23 |  |
| [Music Pack 1 - Track 06](https://opengameart.org/content/music-pack-1) | phoenix1291 | 163.092 | 8박 | 3:08 | MIDI |
| [Space Upbeat F](https://opengameart.org/content/12-music-loops) | Juhani Junkala | 169 | 4박 | 2:39 |  |
| [The Cool Factor](https://opengameart.org/content/10-more-chiptune-tracks-another-bag-of-chips) | Zane Little Music | 170 | 4박 | 2:12 |  |
| [Retro Sports - Final Stage](https://opengameart.org/content/12-music-loops) | Juhani Junkala | 174 | 4박 | 1:06 |  |
| [Dizzy Racing](https://opengameart.org/content/10-free-chiptune-tracks-a-bag-of-chips) | Zane Little Music | 175 | 4박 | 2:16 |  |
| [Space Boss Battle](https://opengameart.org/content/space-boss-battle) | MintoDog | 175 | 4박 | 1:44 |  |
| [Agressive Action](https://opengameart.org/content/agressive-action) | Centurion\_of\_war | 180 | 4박 | 1:15 |  |
| [Backup Plan](https://opengameart.org/content/10-more-chiptune-tracks-another-bag-of-chips) | Zane Little Music | 180 | 4박 | 3:12 |  |
| [Game BOI 1](https://opengameart.org/content/game-boi-collection) | Holizna | 180 | 4박 | 2:42 |  |
| [Hostile Planet](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 180 | 4박 | 0:53 |  |
| [Street Punks Fighting to Save the Princess](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 180 | 4박 | 1:04 |  |
| [Let's Go, Olive Boy!](https://opengameart.org/content/7-pop-punk-chiptune-tracks) | 3xBlast | 181 | 4박 | 1:33 |  |
| [Jazz Chiptune](https://opengameart.org/content/action-packed-jazz-chiptune) | Alex McCulloch | 186 | 4박 | 0:55 |  |
| [Sketch B-1](https://opengameart.org/content/corrosive-caverns-ii-original-soundtrack) | Spring Spring | 187.5 | 4박 | 4:11 |  |
| [Space Battle](https://opengameart.org/content/space-captain-yanya-original-soundtrack) | Spring Spring | 187.5 | 4박 | 2:50 |  |
| [Babe, You Look Poggers Tonight!](https://opengameart.org/content/7-pop-punk-chiptune-tracks) | 3xBlast | 190 | 4박 | 2:00 |  |
| [Music Pack 1 - Track 02](https://opengameart.org/content/music-pack-1) | phoenix1291 | 190.086 | 8박 | 2:42 | MIDI |
| [Going Up](https://opengameart.org/content/going-up-adventure-chiptune) | ansimuz | 192 | 4박 | 0:55 |  |
| [Challenge Accepted](https://opengameart.org/content/challenge-accepted) | DJ CrisP | 200 | 4박 | 1:18 |  |
| [Gods Forbid](https://opengameart.org/content/gods-forbid) | Centurion\_of\_war | 200 | 4박 | 1:17 |  |
| [Ninja Adventure 12](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 200 | 4박 | 1:09 |  |
| [Ninja Adventure 14](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 200 | 4박 | 1:00 |  |
| [Prehistoric Platformer 6](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 200 | 4박 | 1:24 |  |
| [We Got the Crud](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 200 | 4박 | 1:07 |  |
| [Welcome to Warp Zone](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 200 | 4박 | 1:10 |  |
| [Glimmer](https://opengameart.org/content/haydenwoffle-it-soundtrack) | Spring Spring & VinsCool | 200.065 | 4박 | 2:14 |  |
| [Trick Arc](https://opengameart.org/content/vintage-collection-vgm-sfx-tracks-stuff-vol-ii) | iamoneabe | 204 | 4박 | 1:36 |  |
| [Super Action Chiptunes - Stage 6](https://opengameart.org/content/12-music-loops) | Juhani Junkala | 208 | 4박 | 0:55 |  |
| [Ninja Adventure 1](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 210 | 4박 | 1:22 |  |
| [Retro Game - Level 2](https://opengameart.org/content/5-chiptunes-action) | Juhani Junkala | 211 | 4박 | 1:13 |  |
| [Retro Game - Level 3](https://opengameart.org/content/5-chiptunes-action) | Juhani Junkala | 211 | 4박 | 1:22 |  |
| [Super Action Chiptunes - Stage 7](https://opengameart.org/content/12-music-loops) | Juhani Junkala | 218 | 4박 | 1:10 |  |

## 성채

| 곡 | 작곡가 | BPM | 한 마디 | 길이 | 악보 |
| --- | --- | ---: | ---: | ---: | --- |
| [Castle on the Mountain](https://opengameart.org/content/15-melodic-rpg-chiptunes) | Aureolus\_Omicron | 96 | 4박 | 1:20 | MIDI |
| [Military Base](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 98 | 4박 | 0:49 | MIDI |
| [Dropda Basstion city](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 100 | 4박 | 0:48 | MIDI |
| [Poison the Sultan with Saltpeter](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 110 | 4박 | 1:10 |  |
| [Demon King Castle](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 112 | 3박 | 1:30 | MIDI |
| [Royal Castle](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 112 | 3박 | 1:04 |  |
| [Tsar](https://opengameart.org/content/vintage-collection-vgm-sfx-tracks-stuff-vol-ii) | iamoneabe | 117 | 4박 | 0:52 |  |
| [Cliff Road Fight](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 120 | 4박 | 1:28 | MIDI |
| [Crumbling Castles](https://opengameart.org/content/chiptune-inspired-music-pack) | Technodono | 120 | 4박 | 2:16 |  |
| [The Evil One](https://opengameart.org/content/15-melodic-rpg-chiptunes) | Aureolus\_Omicron | 120 | 4박 | 1:20 | MIDI |
| [Castle in the Darkness 2](https://opengameart.org/content/castle-in-darkness-chiptune-2) | Alex McCulloch | 122 | 4박 | 1:26 |  |
| [Final Castle](https://opengameart.org/content/final-castle) | Sudocolon | 130 | 4박 | 1:44 |  |
| [Space Castle](https://opengameart.org/content/adventure-chiptunes-collection) | Holizna | 130 | 4박 | 2:17 |  |
| [Medieval Fantasy 1](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 140 | 4박 | 1:17 |  |
| [Sinistrance](https://opengameart.org/content/vintage-collection-vgm-sfx-tracks-stuff-vol-ii) | iamoneabe | 140 | 4박 | 2:07 |  |
| [Tower of the Vampire](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 140 | 4박 | 1:50 |  |
| [Unit Lost](https://opengameart.org/content/vintage-collection-vgm-sfx-tracks-stuff-vol-ii) | iamoneabe | 140 | 4박 | 2:47 |  |
| [Birbotronic - Trifox Tower 2](https://opengameart.org/content/birbotronicdoogdoog-soundtrack) | Spring Spring | 150 | 4박 | 1:00 |  |
| [Castle Nosferatu](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 150 | 4박 | 1:17 |  |
| [Military Confrontation](https://opengameart.org/content/a-few-famitracks) | Spring Spring | 150 | 4박 | 1:10 |  |
| [Prison](https://opengameart.org/content/haydenwoffle-it-soundtrack) | Spring Spring & VinsCool | 150.045 | 4박 | 1:30 |  |
| [Music Pack 1 - Track 07](https://opengameart.org/content/music-pack-1) | phoenix1291 | 151.027 | 8박 | 3:23 | MIDI |
| [Sinister Abode](https://opengameart.org/content/10-free-chiptune-tracks-a-bag-of-chips) | Zane Little Music | 170 | 4박 | 2:27 |  |
| [Mecha Collection](https://opengameart.org/content/mecha-collection) | Jonathan So | 179.98 | 4박 | 2:19 |  |
| [Castle Stage](https://opengameart.org/content/castle-stage) | MintoDog | 180 | 4박 | 1:12 |  |
| [Egyptian Fortress Boss](https://opengameart.org/content/egyptian-fortress-boss) | Spring Spring | 180 | 4박 | 1:20 |  |
| [Princess Princess](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 180 | 4박 | 1:15 |  |
| [Castle of the Goblin Queen](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 190 | 4박 | 6:19 |  |

## 던전

| 곡 | 작곡가 | BPM | 한 마디 | 길이 | 악보 |
| --- | --- | ---: | ---: | ---: | --- |
| [The Ruins](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 100 | 4박 | 1:26 | MIDI |
| [Volcanic Crater](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 101 | 3박 | 1:26 | MIDI |
| [Magic Temple](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 103 | 4박 | 0:56 | MIDI |
| [Dwarven Mine](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 104 | 4박 | 0:51 | MIDI |
| [Pyramid](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 104 | 4박 | 0:46 | MIDI |
| [Dark Factory](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 107 | 4박 | 1:03 | MIDI |
| [Dangerous Cave](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 112 | 4박 | 1:19 | MIDI |
| [Insect Factory](https://opengameart.org/content/10-more-chiptune-tracks-another-bag-of-chips) | Zane Little Music | 113 | 4박 | 2:33 |  |
| [Hungry Ghost Fever](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 120 | 4박 | 0:52 |  |
| [Wandering Around Looking for Ammunition](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 120 | 4박 | 1:40 |  |
| [Youthful Elf in the Dark World](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 120 | 4박 | 1:12 |  |
| [Cave Hub](https://opengameart.org/content/corrosive-caverns-ii-original-soundtrack) | Spring Spring | 125 | 4박 | 4:37 |  |
| [Spookypop 3](https://opengameart.org/content/vintage-collection-vgm-sfx-tracks-stuff-vol-ii) | iamoneabe | 125 | 4박 | 1:29 |  |
| [Wonderful Wastepile II](https://opengameart.org/content/corrosive-caverns-ii-original-soundtrack) | Spring Spring | 125 | 4박 | 4:15 |  |
| [Evil Forest](https://opengameart.org/content/chiptune-inspired-music-pack) | Technodono | 130 | 4박 | 1:51 |  |
| [Hallow Quest](https://opengameart.org/content/spooky-action-loop-hallow-quest) | Zane Little Music | 130 | 4박 | 0:59 |  |
| [Under the Hill and Down the Drain](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 130 | 4박 | 1:29 |  |
| [Some Cave](https://opengameart.org/content/vintage-collection-vgm-sfx-tracks-stuff-vol-ii) | iamoneabe | 140 | 4박 | 2:21 |  |
| [Slimeking's Tower - Alpha](https://opengameart.org/content/the-slimekings-tower-ost-retro-like) | CodeManu | 145 | 4박 | 0:53 |  |
| [Slimeking's Tower - Delta](https://opengameart.org/content/the-slimekings-tower-ost-retro-like) | CodeManu | 145 | 4박 | 0:53 |  |
| [Slimeking's Tower - Epsilon](https://opengameart.org/content/the-slimekings-tower-ost-retro-like) | CodeManu | 145 | 4박 | 1:00 |  |
| [Slimeking's Tower - Gamma](https://opengameart.org/content/the-slimekings-tower-ost-retro-like) | CodeManu | 145 | 4박 | 0:53 |  |
| [8-Bit Cave](https://opengameart.org/content/8-bit-cave-loop) | Ted Kerr | 150 | 4박 | 1:04 |  |
| [Doom](https://opengameart.org/content/free-nes-music-pack) | pmiller | 150 | 4박 | 0:58 |  |
| [Haunted Forest of Iarnvid](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 150 | 4박 | 5:07 |  |
| [Lost Blues](https://opengameart.org/content/free-nes-music-pack) | pmiller | 150 | 4박 | 2:14 |  |
| [Music Pack 1 - Track 04](https://opengameart.org/content/music-pack-1) | phoenix1291 | 151.027 | 8박 | 3:23 | MIDI |
| [Music Pack 1 - Track 05](https://opengameart.org/content/music-pack-1) | phoenix1291 | 151.027 | 8박 | 3:23 | MIDI |
| [I Beat the Final Dungeon and All I Got Was This Lousy Triangle](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 170 | 4박 | 1:30 |  |
| [Hideout](https://opengameart.org/content/haydenwoffle-it-soundtrack) | Spring Spring & VinsCool | 187.62 | 4박 | 1:13 |  |
| [The Creeper](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 190 | 4박 | 1:31 |  |
| [Society in Ruins](https://opengameart.org/content/society-in-ruins) | Spring Spring | 192 | 4박 | 1:30 |  |
| [8-Bit Dungeon](https://opengameart.org/content/8-bit-dungeon) | Tsorthan Grove | 200 | 4박 | 0:55 |  |

## 잠입

| 곡 | 작곡가 | BPM | 한 마디 | 길이 | 악보 |
| --- | --- | ---: | ---: | ---: | --- |
| [Poker Night](https://opengameart.org/content/10-more-chiptune-tracks-another-bag-of-chips) | Zane Little Music | 113 | 4박 | 2:07 |  |
| [I'm in the Not-a-Club](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 120 | 4박 | 1:12 | MIDI |
| [Ninja Adventure 6](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 125 | 4박 | 1:26 |  |
| [Ninja Adventure 4](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 130 | 4박 | 0:52 |  |
| [The Quiet Spy](https://hydrogene.itch.io/high-quality-8-bit-musics) | HydroGene | 132 | 4박 | 1:42 | MIDI |
| [Hush Hamlet](https://opengameart.org/content/10-more-chiptune-tracks-another-bag-of-chips) | Zane Little Music | 150 | 4박 | 2:15 |  |

## 모험

| 곡 | 작곡가 | BPM | 한 마디 | 길이 | 악보 |
| --- | --- | ---: | ---: | ---: | --- |
| [East Town](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 98 | 4박 | 0:59 | MIDI |
| [Little town before Big city](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 100 | 4박 | 2:02 | MIDI |
| [Pop City](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 100 | 4박 | 1:36 | MIDI |
| [Unknown Island](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 101 | 3박 | 0:57 | MIDI |
| [Lively City](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 104 | 4박 | 1:05 | MIDI |
| [Wood Forest Town](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 105 | 4박 | 1:59 | MIDI |
| [Pavane](https://opengameart.org/content/15-melodic-rpg-chiptunes) | Aureolus\_Omicron | 108 | 4박 | 1:20 | MIDI |
| [Lost Rune of the Wind Princess](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 110 | 4박 | 0:52 |  |
| [Post-Adventure Tea Party](https://opengameart.org/content/10-free-chiptune-tracks-a-bag-of-chips) | Zane Little Music | 110 | 4박 | 3:45 |  |
| [Prehistoric Platformer 2](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 110 | 4박 | 0:59 |  |
| [Prehistoric Platformer 7](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 110 | 4박 | 1:10 |  |
| [The Town Where I Got the Magic Bottle](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 110 | 4박 | 1:45 |  |
| [You Owe Me for the Door Repair](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 110 | 4박 | 0:48 |  |
| [Heroic Loop](https://opengameart.org/content/heroic-loop) | Zane Little Music | 115 | 4박 | 1:07 |  |
| [Starlight City](https://opengameart.org/content/10-more-chiptune-tracks-another-bag-of-chips) | Zane Little Music | 115 | 4박 | 1:46 |  |
| [Dinosaur Spirit Guide](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 120 | 4박 | 1:16 |  |
| [Medieval Fantasy 6](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 120 | 4박 | 1:04 |  |
| [Prehistoric Platformer 1](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 120 | 4박 | 0:48 |  |
| [Rising Hero](https://opengameart.org/content/adventure-chiptunes-collection) | Holizna | 120 | 4박 | 2:42 |  |
| [SNES RPG Overworld](https://opengameart.org/content/snes-rpg-overworld) | Emma\_MA | 120 | 4박 | 1:04 |  |
| [The journey begins](https://opengameart.org/content/helice-incredible-adventure-fantasy-disco-rpg-battle-music-and-midi-files-pack) | Komiku | 120 | 4박 | 1:41 | MIDI |
| [Western 2](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 120 | 4박 | 0:48 |  |
| [Hayden](https://opengameart.org/content/haydenwoffle-it-soundtrack) | Spring Spring & VinsCool | 121 | 4박 | 2:53 |  |
| [Puppyland](https://opengameart.org/content/haydenwoffle-it-soundtrack) | Spring Spring & VinsCool | 125.07 | 4박 | 1:40 |  |
| [Airship](https://opengameart.org/content/15-melodic-rpg-chiptunes) | Aureolus\_Omicron | 126 | 4박 | 1:31 | MIDI |
| [Birbotronic - Biome 2](https://opengameart.org/content/birbotronicdoogdoog-soundtrack) | Spring Spring | 128.57 | 4박 | 1:29 |  |
| [Game BOI 4](https://opengameart.org/content/game-boi-collection) | Holizna | 130 | 4박 | 2:39 |  |
| [In the Land of Morose Where the Ladies Smoke Cloves](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 130 | 4박 | 0:48 |  |
| [Long Journey](https://hydrogene.itch.io/high-quality-16-bit-music) | HydroGene | 130 | 3박 | 0:46 | MIDI |
| [Ninja Adventure 5](https://opengameart.org/content/superpowers-assets-music) | Pixel-boy | 130 | 4박 | 0:59 |  |
| [Music Pack 1 - Track 08b](https://opengameart.org/content/music-pack-1) | phoenix1291 | 130.012 | 8박 | 3:56 | MIDI |
| [Sea Ventures](https://opengameart.org/content/chiptune-inspired-music-pack) | Technodono | 133.33 | 4박 | 2:17 |  |
| [Rin's Theme](https://opengameart.org/content/rins-theme-loopable-chiptune-adventurebattle-bgm) | request | 133.333 | 4박 | 2:17 |  |
| [Thanks For Listening!](https://opengameart.org/content/7-pop-punk-chiptune-tracks) | 3xBlast | 138 | 4박 | 0:56 |  |
| [Adventure Cats Pirate Radio](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 140 | 4박 | 3:05 |  |
| [It Takes a Hero](https://opengameart.org/content/10-free-chiptune-tracks-a-bag-of-chips) | Zane Little Music | 140 | 4박 | 2:34 |  |
| [Storytime](https://opengameart.org/content/12-music-loops) | Juhani Junkala | 140 | 4박 | 1:09 |  |
| [Youthful Elf Seeking Adventure](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 140 | 4박 | 1:50 |  |
| [Jazz](https://opengameart.org/content/free-nes-music-pack) | pmiller | 149.984 | 4박 | 2:20 |  |
| [Birbotronic - Track 02](https://opengameart.org/content/birbotronicdoogdoog-soundtrack) | Spring Spring | 150 | 4박 | 1:17 |  |
| [Blues](https://opengameart.org/content/free-nes-music-pack) | pmiller | 150 | 4박 | 1:17 |  |
| [Cheery](https://opengameart.org/content/free-nes-music-pack) | pmiller | 150 | 4박 | 0:48 |  |
| [Dinosaur Island Trailer Park](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 150 | 4박 | 0:51 |  |
| [It Is Dangerous to Be Lonely Without a Sword](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 150 | 4박 | 1:30 |  |
| [Level 1](https://opengameart.org/content/adventure-chiptunes-collection) | Holizna | 150 | 4박 | 1:49 |  |
| [The World Is Ours](https://opengameart.org/content/10-free-chiptune-tracks-a-bag-of-chips) | Zane Little Music | 150 | 4박 | 3:12 |  |
| [Ultra Legend of the Mega Quest Alpha](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 150 | 4박 | 2:14 |  |
| [Upbeat](https://opengameart.org/content/free-nes-music-pack) | pmiller | 150 | 4박 | 0:46 |  |
| [Doggo](https://opengameart.org/content/haydenwoffle-it-soundtrack) | Spring Spring & VinsCool | 150.06 | 4박 | 1:49 |  |
| [Chiptune Adventures - Stage 2](https://opengameart.org/content/4-chiptunes-adventure) | Juhani Junkala | 154 | 4박 | 0:56 |  |
| [RiderQuest Battle Theme](https://opengameart.org/content/riderquest-battle-theme) | lordlittlepants | 154.55 | 4박 | 1:10 |  |
| [Now This Is A Waterpark!](https://opengameart.org/content/7-pop-punk-chiptune-tracks) | 3xBlast | 158 | 4박 | 2:02 |  |
| [Cassette Culture](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 160 | 4박 | 0:48 |  |
| [Here a Captive Heart Busted](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 170 | 4박 | 1:08 |  |
| [Jonathan Livingston Sea Cucumber](https://opengameart.org/content/fakebit-chiptune-music-pack) | Ragnar Random | 170 | 4박 | 0:45 |  |
| [Retro Game - Level 1](https://opengameart.org/content/5-chiptunes-action) | Juhani Junkala | 181 | 4박 | 1:14 |  |
| [Stumble Around](https://opengameart.org/content/10-free-chiptune-tracks-a-bag-of-chips) | Zane Little Music | 186 | 4박 | 2:22 |  |
| [Haydenwoffle - Forest](https://opengameart.org/content/haydenwoffle-it-soundtrack) | Spring Spring & VinsCool | 187.605 | 4박 | 2:18 |  |
| [Super Overworld](https://opengameart.org/content/chiptune-inspired-music-pack) | Technodono | 200 | 4박 | 2:12 |  |
| [Music Pack 1 - Track 01](https://opengameart.org/content/music-pack-1) | phoenix1291 | 206.075 | 8박 | 2:29 | MIDI |

## 이전 곡

| 곡 | 작곡가 | BPM | 한 마디 | 길이 | 악보 |
| --- | --- | ---: | ---: | ---: | --- |
| [Truth](https://hydrogene.itch.io/high-quality-8-bit-musics) | HydroGene | 78 | 4박 | 1:51 | MIDI |
| [I am not clumsy](https://hydrogene.itch.io/high-quality-8-bit-musics) | HydroGene | 110 | 3박 | 0:39 | MIDI |
| [Mechanical Complex](https://hydrogene.itch.io/high-quality-8-bit-musics) | HydroGene | 118 | 4박 | 2:43 | MIDI |
| [Crisis](https://hydrogene.itch.io/high-quality-8-bit-musics) | HydroGene | 167 | 13박 | 0:42 | MIDI |
