using System;
using System.Collections.Generic;
using System.Linq;
using _02.Scripts.Manager;
using _02.Scripts.ScriptableObjects;
using UnityEngine;
using UnityEngine.UIElements;
using NoteData = _02.Scripts.Manager.Note;

namespace _02.Scripts.UI
{
    public sealed partial class LevelEditorGUI
    {
        private enum AttackPage { Suggested, Everyone, Split, Basic }
        private static readonly string[] RecipeTitles =
            { "갑옷 두 번 베기", "슬라임 나누기", "검 맞대기", "사슬 버티기", "멈췄다 돌진", "후렴 합주" };

        private string SpellHint(BossSpell spell) => spell switch
        {
            BossSpell.SeedSling when Data.bossId == "FlowerHare" => "새총에서 튕겨 나온 밤송이를 반 박 간격으로 막으세요.",
            BossSpell.FryPod when Data.bossId == "LakeKoi" => "물방울이 터지면 날치 두 마리를 반 박 간격으로 베세요.",
            BossSpell.WaterSkip when Data.bossId == "LakeKoi" => "수면 위로 튀는 날치를 세 번 베세요.",
            BossSpell.GlassBreak when Data.bossId == "MirrorJester" => "거울이 깨지면 파편을 베고 단검을 막으세요.",
            BossSpell.CardTrick when Data.bossId == "MirrorJester" => "반짝이는 카드 세 장만 베세요.",
            BossSpell.Juggle when Data.bossId == "MirrorJester" => "단검을 막고 카드 두 장을 벤 뒤 마지막 단검을 막으세요.",
            BossSpell.HatTrick when Data.bossId == "MirrorJester" => "모자에서 나온 단검을 막고 한 박 뒤에 두 번 더 막으세요.",
            BossSpell.LookingGlass when Data.bossId == "MirrorJester" => "파편을 베고 단검을 두 번 막은 뒤 한 박 뒤에 베세요.",
            BossSpell.GateDrop when Data.bossId != "IronRam" || Data.customBoss != null =>
                "첫 공격을 막고 한 박 뒤에 철창을 받치세요. 누른 채로 잠금쇠를 두 번 베세요.",
            BossSpell.SporePod => "빨간 버섯 갓이 터지면 흰 점이 박힌 포자 두 개를 차례로 베세요.",
            BossSpell.GlassBreak => "거울이 둘로 깨집니다. 둥근 왼쪽 조각을 베고 반 박 뒤에 칼날이 솟은 조각을 막으세요.",
            BossSpell.FryPod => "둥근 방울 안에 작은 물결 두 개가 보입니다. 터지면 반 박 간격으로 베세요.",
            BossSpell.TwinFlame => "큰 불덩이가 터지면 두 불씨를 반 박 간격으로 베세요.",
            BossSpell.Shrapnel => "포탄이 터지면 푸른 쇳조각 두 개를 막고 붉은 광석을 베세요. 모두 반 박 간격입니다.",
            BossSpell.PincerSnap => "첫 집게를 막고 반 박 뒤에 두 번째 집게를 받치세요. 한 박 뒤에 팔의 고정 핀을 베세요.",
            BossSpell.GateDrop => "방패를 막고 한 박 뒤에 철창을 받치세요. 누른 채로 잠금쇠를 두 번 베세요.",
            BossSpell.CrownBind => "사슬을 받치고 붉은 천을 묶은 고리를 한 박마다 두 번 베세요. 손을 떼면 종소리를 한 번 더 막으세요.",
            BossSpell.Pendulum => "종채를 막고 고리를 벤 다음 돌아오는 종채를 막으세요.",
            BossSpell.WaterSkip => "납작한 돌 하나가 물 위로 세 번 튑니다. 두 번은 반 박 간격으로, 마지막은 한 박 뒤에 베세요.",
            BossSpell.Bulwark => "둥근 촉이 달린 화살 세 발을 돌려보내 방패를 깨세요.",
            BossSpell.Seal => "푸른 파동을 네 번 돌려보내 종을 봉인한 자물쇠를 깨세요.",
            BossSpell.Quake => "땅에서 솟은 돌촉 두 개를 한 박씩 베고, 푸른 결정이 박힌 바위 둘을 연달아 막으세요.",
            BossSpell.Toll => "종이 울릴 때마다 금빛 파동이 옵니다. 검에 닿을 때 한 번씩 베세요.",
            BossSpell.Thunder => "왼쪽 구름부터 벼락이 칩니다. 주황빛 불꽃을 두 번 베고 먹구름을 두 번 막으세요.",
            BossSpell.CardTrick => "거울에 비친 파편을 보세요. 한 번 베고 한 박 뒤에 두 번 더 베세요.",
            BossSpell.FireFan => "불덩이 세 개를 미리 모은 뒤 한 발씩 쏩니다.",
            BossSpell.DrawBlade => "칼을 뽑는 순간을 보세요. 뒤따르는 검기를 한 박 간격으로 두 번 막으세요.",
            BossSpell.JellyPunch => "용수철처럼 늘어난 주먹이 두 번 뻗어 옵니다. 반 박 간격으로 막으세요.",
            BossSpell.Eclipse => "검은 달이 그려진 깃털을 베고 칼바람을 막으세요. 달이 가려지면 나머지 깃털을 두 번 베세요.",
            BossSpell.FeatherFan => "깃이 부채처럼 펼쳐진 화살 세 발을 당긴 순서대로 한 박에 한 발씩 베세요.",
            BossSpell.SlimeSpring => "작은 방울이 붙은 점액 세 덩이가 한 번씩 튑니다. 낮게 다가올 때 베세요.",
            BossSpell.SeedSling => "뒤로 휜 가지가 밤송이 두 개를 튕겨 보냅니다. 반 박 간격으로 막으세요.",
            BossSpell.Briar => "가시 세 개가 땅에서 자랍니다. 한 박에 하나씩 베세요.",
            BossSpell.SpringCap => "버섯에서 노란 포자 세 개가 튀어 오릅니다. 검 높이로 내려올 때 베세요.",
            BossSpell.TidalWave => "뾰족한 물보라 두 줄기를 베고, 뒤따르는 큰 파도 두 개를 막으세요.",
            BossSpell.Uproot => "뿌리가 엉긴 바위 두 개를 한 박 간격으로 막으세요.",
            BossSpell.WheelRoll => "이끼가 낀 돌바퀴 세 개를 반 박 간격으로 베세요.",
            BossSpell.Cannon => "날개 달린 포탄 두 발을 연달아 막고 한 박 뒤에 구리 광석을 베세요.",
            BossSpell.GearWind => "태엽이 풀리면 분홍빛 수정 세 덩이가 쏟아집니다. 반 박 간격으로 베세요.",
            BossSpell.WindShear => "잎이 말려든 회오리 두 개를 한 박씩 베고, 번개에 싸인 우박을 막으세요.",
            BossSpell.StormLink => "뿔에서 튄 불꽃 세 개가 차례로 풀립니다. 한 박에 한 번씩 베세요.",
            BossSpell.StormDive => "새처럼 날개를 편 벼락이 내리꽂힙니다. 두 번 연달아 막고 한 박 뒤에 한 번 더 막으세요.",
            BossSpell.RimCall => "가볍게 두 번, 세게 한 번 북을 칩니다. 두 박 뒤 그 리듬에 맞춰 붉은 깃을 두 번 베고 쇠촉을 막으세요.",
            BossSpell.DrumRoll => "넓은 쇠촉 세 발을 반 박 간격으로 막고 한 박 뒤에 붉은 깃살을 베세요.",
            BossSpell.CymbalEcho => "촉이 두 갈래인 화살을 반 박 간격으로 두 번 베세요. 첫 타에서 두 박 뒤에 한 쌍이 더 옵니다.",
            BossSpell.DrumBreak => "푸른 깃털이 달린 화살 두 발을 한 박씩 막고 검은 화살 두 발을 연달아 베세요.",
            BossSpell.CrossStitch => "엇갈린 독침을 한 박씩 두 번 막고 붉은 실이 감긴 고치 두 개를 반 박 간격으로 베세요.",
            BossSpell.Shuttle => "독침을 막고 반 박 뒤에 눈이 보이는 고치를 베세요. 한 박 뒤에 다음 독침을 막으세요.",
            BossSpell.ThreadPull => "독침을 두 박 반 동안 받치세요. 붉은 끈으로 묶인 매듭 두 개를 한 박에 하나씩 베세요.",
            BossSpell.RibbonKnot => "매듭을 두 번 연달아 베세요. 한 박 뒤에 독침을 막고 다시 한 박 뒤에 마지막 매듭을 베세요.",
            BossSpell.LampRelay => "화로에서 튄 불씨 두 개를 연달아 베세요. 한 박 뒤에 푸른 여우불을 막으세요.",
            BossSpell.PaperFlock => "제비 한 마리가 먼저 날아옵니다. 막고 한 박 뒤에 남은 두 마리를 반 박 간격으로 막으세요.",
            BossSpell.LeafFall => "불타는 단풍잎 두 장을 연달아 베세요. 한 박 뒤에 두 장이 더 떨어집니다.",
            BossSpell.NightSignal => "여우 얼굴이 보이는 불길을 막고 붉은 불씨를 베세요. 남은 두 번은 연달아 막으세요.",
            BossSpell.BoltRain => "쇠뇌에 꽂힌 화살 네 발을 한 박씩 베세요. 마지막 한 발은 시위가 늦게 풀립니다.",
            BossSpell.IronRain => "톱날 화살을 베고 위에서 떨어지는 가시 철구 두 개를 막으세요. 마지막 화살은 바닥을 스칩니다.",
            BossSpell.HarpoonLine => "작살을 세 박 동안 받치세요. 줄에 달린 매듭을 한 박에 하나씩 두 번 베세요.",
            BossSpell.Counterweight => "줄이 달린 쇠구슬을 한 박 반 간격으로 세 번 돌려보내세요. 맞힐 때마다 줄이 풀립니다.",
            BossSpell.Phalanx => "성벽에서 화살 네 발을 쏩니다. 무거운 두 발을 막고 가벼운 두 발을 베세요.",
            BossSpell.LockShot => "열쇠 모양 화살을 두 번 연달아 베세요. 마지막 한 발은 한 박 뒤에 옵니다.",
            BossSpell.MoonOrbit => "초승달 칼바람을 막고 별이 달린 깃털을 베세요. 반 박 뒤에 같은 초승달이 돌아옵니다.",
            BossSpell.NightDive => "끝이 둘로 갈라진 깃털이 떨어집니다. 반 박 간격으로 두 번 베세요.",
            BossSpell.Talons => "발톱이 할퀸 자리에 바람이 일어납니다. 반 박 간격으로 세 번 막으세요.",
            BossSpell.LookingGlass => "눈이 비치는 파편을 베고 휘어진 검격을 두 번 막으세요. 한 박 뒤에 파편이 하나 더 옵니다.",
            BossSpell.Juggle => "엇갈린 검격을 막고 별 모양 파편 두 개를 벤 뒤 마지막 검격을 막으세요.",
            BossSpell.HatTrick => "거울 속에서 찌르는 검을 막고 한 박을 기다리세요. 나머지 두 번은 연달아 막으세요.",
            BossSpell.Requiem => "뿔 투구를 쓴 기사들입니다. 칼을 겨눈 둘을 한 박씩 막고 금이 간 갑옷 둘을 한 박씩 베세요.",
            BossSpell.KnightMarch => "날개 투구를 보세요. 금이 간 갑옷 둘을 한 박씩 베고 찌르는 칼 둘을 반 박 간격으로 막으세요.",
            _ => "왼쪽에서 공격을 보고 아래 박자선에서 검에 닿는 순서를 확인하세요."
        };

        private static string StrikeSequence(IEnumerable<NoteData> notes, float offset)
        {
            var items = notes.OrderBy(n => n.HitBeat).ToArray();
            string One(NoteData n) => n.IsHold
                ? $"{n.HitBeat + offset:0.###}~{n.EndBeat + offset:0.###}박 버티기"
                : $"{n.HitBeat + offset:0.###}박 {ActionName(n)}";
            return string.Join("    ", items.Take(5).Select(One)) + (items.Length > 5 ? $"   외 {items.Length - 5}개" : "");
        }

        private void ShowRecipes()
        {
            var inputs = Row(_fields);
            void Add(int index, string buttonName)
            {
                var choice = InputOption(inputs, index, () => AddNote(index != 0, index == 2 ? 2 : 0));
                choice.name = buttonName;
                var move = BossHolds.Native(Data.bossId);
                if (index == 2 && Data.customBoss == null && move != HoldMotion.None)
                    choice.tooltip = move.Title();
                choice.SetEnabled(!_doc.LockNotes);
            }
            Add(0, "PlaceCut");
            Add(1, "PlaceGuard");
            Add(2, "PlaceHold");
            var create = Row(_fields);
            var manual = ActionButton(create, "갈라질 탄 만들기", () =>
            {
                var at = InsertAt;
                Command(() => _doc.StartSplit(Cursor, at));
                SelectTab(Tab.Properties);
                Jump(at);
            });
            WithTool(manual, Tool.Split);
            manual.name = "StartSplit";
            manual.SetEnabled(!_doc.LockNotes);
            var preset = ActionButton(create, "분열 예시 보기", () => BrowseAttacks(AttackPage.Split));
            WithOriginal(preset, _playIcon);
            preset.name = "SplitChoices";
            Help(_fields, "탄을 직접 나누려면 깨질 박에 큰 탄부터 놓으세요.");
            Section(Data.customBoss != null ? "내 보스의 공격" : _game.BossName + "의 공격");
            var bar = Row(_fields);
            var show = ActionButton(bar, "모든 공격 보기", () => BrowseAttacks(AttackPage.Everyone));
            show.name = "OtherSpells";
            WithTool(show, Tool.Pattern);
            var shelf = ActionButton(bar, "보관함", ShowPatterns);
            shelf.name = "Patterns";
            WithTool(shelf, Tool.Folder);
            if (Data.customBoss == null)
            {
                foreach (var id in SpellPreset.ForBoss(Data.bossId))
                {
                    var bundle = SpellPreset.Create(id, _game.Chart.Clock, InsertAt);
                    AttackChoice(_fields, "Cast" + id, SpellName(id), bundle, Thumbnail(bundle.notes[0]),
                        _ => BrowseAttacks(AttackPage.Suggested, "Cast" + id));
                }
            }
            else
            {
                if (Data.customBoss.attacks.Count == 0)
                    Help(_fields, "노트와 보스 동작을 선택하고 ‘공격으로 저장’을 누르면 여기에 나타납니다.");
                else
                {
                    for (var i = 0; i < Data.customBoss.attacks.Count; i++)
                    {
                        var attack = Data.customBoss.attacks[i];
                        var key = "MyAttack" + i;
                        AttackChoice(_fields, key, attack.name, attack.Bundle(), Thumbnail(attack.notes[0]),
                            _ => BrowseAttacks(AttackPage.Suggested, key));
                    }
                }
            }
            Section("내 그림으로 만들기");
            MyNotes(Array.Empty<NoteData>());
        }

        private void BrowseAttacks(AttackPage page, string selected = null)
        {
            SamplePage("공격 미리 보기");
            _sampleTabs.style.display = DisplayStyle.Flex;
            var at = InsertAt;
            Action start = null;
            var hasLocal = Data.customBoss != null && Data.customBoss.attacks.Count != 0;
            var hasSuggested = hasLocal || SpellPreset.ForBoss(Data.bossId).Count > 0;
            if (page == AttackPage.Suggested && !hasSuggested) page = AttackPage.Everyone;
            void TabButton(AttackPage tab, string text)
            {
                var option = ActionButton(_sampleTabs, text, () => BrowseAttacks(tab));
                option.EnableInClassList("chosen", page == tab);
                option.name = "Browse" + tab;
            }
            if (hasSuggested) TabButton(AttackPage.Suggested, hasLocal ? "내 공격" : "추천");
            TabButton(AttackPage.Everyone, "전체");
            TabButton(AttackPage.Split, "갈라짐");
            TabButton(AttackPage.Basic, "기본");
            void Add(string key, string title, PatternBundle bundle, string hint)
            {
                var show = new Action<Button>(button => PreviewAttack(button, bundle, at, title, hint));
                var card = AttackChoice(_choices, key, title, bundle, Thumbnail(bundle.notes[0]), show);
                if (start == null || selected == key) start = () => show(card);
            }
            void Spells(IEnumerable<BossSpell> spells)
            {
                foreach (var spell in spells)
                    Add((page == AttackPage.Split ? "Split" : "Cast") + spell, SpellName(spell),
                        SpellPreset.Create(spell, _game.Chart.Clock, at), SpellHint(spell));
            }
            switch (page)
            {
                case AttackPage.Suggested:
                    if (hasLocal)
                    {
                        foreach (var attack in Data.customBoss.attacks)
                            Add("MyAttack" + Data.customBoss.attacks.IndexOf(attack), attack.name, attack.Bundle(),
                                $"{Data.customBoss.name}에게 저장한 공격입니다. 복사한 뒤 각 박을 따로 바꿀 수 있습니다.");
                    }
                    else Spells(SpellPreset.ForBoss(Data.bossId));
                    break;
                case AttackPage.Everyone:
                    var listed = new HashSet<string>();
                    foreach (var world in StageCatalog.Read())
                    foreach (var stage in world.stages)
                    {
                        var boss = stage.boss;
                        if (!listed.Add(boss.bossId)) continue;
                        var set = SpellPreset.ForBoss(boss.bossId);
                        if (set.Count == 0) continue;
                        Help(_choices, boss.bossName, "section");
                        Spells(set);
                    }
                    Help(_choices, "불꽃 마법", "section");
                    Spells(new[] { BossSpell.FireFan, BossSpell.TwinFlame });
                    break;
                case AttackPage.Split:
                    Spells(new[] { BossSpell.SporePod, BossSpell.FryPod, BossSpell.GlassBreak, BossSpell.Shrapnel, BossSpell.TwinFlame });
                    break;
                case AttackPage.Basic:
                    for (var i = 0; i < RecipeTitles.Length; i++)
                    {
                        var basic = Recipe(i);
                        foreach (var n in basic.notes) n.HitBeat -= i == 1 ? 2 : 0;
                        Add("Recipe" + i, RecipeTitles[i], basic, "첫 입력을 선택한 박에 놓습니다. 넣은 뒤 그림과 박을 바꿀 수 있습니다.");
                    }
                    break;
            }
            start?.Invoke();
            if (selected != null && _chosen != null)
            {
                var chosen = _chosen;
                _choices.schedule.Execute(() => { if (chosen.panel != null) _choices.ScrollTo(chosen); });
            }
        }

        private void PreviewAttack(Button selected, PatternBundle bundle, float at, string title, string hint, bool matchBoss = false)
        {
            var data = SampleBase();
            bundle.Insert(data, new HashSet<string>(), at, matchBoss);
            var summary = StrikeSequence(data.pattern, 0);
            var locked = _doc.LockNotes && data.pattern.Count != 0 || bundle.cues.Any(e => _doc.IsLocked(e.Track));
            if (locked) hint = "이 공격을 넣으려면 먼저 노트와 연출 트랙의 잠금을 푸세요.";
            var overlap = data.pattern.FirstOrDefault(n => n.Required && Data.pattern.Exists(other =>
                other.Required && Mathf.Abs(other.HitBeat - n.HitBeat) < .0001f));
            if (!locked && overlap != null) hint = $"{overlap.HitBeat:0.###}박에 이미 노트가 있습니다. 넣으면 두 노트가 겹칩니다.";
            var first = data.pattern.Where(n => n.Required).Select(n => n.HitBeat).DefaultIfEmpty(float.NaN).Min();
            var label = Mathf.Abs(first - at) < .0001f ? $"첫 타를 {at:0.###}박에 놓기" : $"{at:0.###}박에 놓기";
            PlaySample(selected, data, title, hint, summary, label, locked ? null : () =>
            {
                Command(() => _doc.Paste(at, bundle, matchBoss));
                SelectTab(Tab.Properties);
                Jump(at);
            });
        }
    }
}
