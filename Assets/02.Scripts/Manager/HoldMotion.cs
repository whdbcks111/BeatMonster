namespace _02.Scripts.Manager
{
    // 판정 폭과 소리의 기준인 Skin은 예전 맵과 같다. 아래 동작은 재생할 때만 고른다.
    internal enum HoldMotion
    {
        None, Shield, Jelly, Root, Duel, Water, Boulder, Pincer, Dive, Tusks,
        Silk, Fire, Harpoon, Ram, Grille, Owl, Reflection, Toll, Chains
    }

    internal static class BossHolds
    {
        internal static HoldMotion Resolve(Level level, Note n)
        {
            if (!n.IsHold || n.skin != Skin.Boss || !string.IsNullOrEmpty(level.ArtFor(n))) return HoldMotion.None;
            // 직접 만든 보스에게도 이음새를 베는 기술은 붙일 수 있다.
            return n.spell switch
            {
                BossSpell.PincerSnap => HoldMotion.Pincer,
                BossSpell.GateDrop => HoldMotion.Grille,
                BossSpell.ThreadPull => HoldMotion.Silk,
                BossSpell.HarpoonLine => HoldMotion.Harpoon,
                BossSpell.CrownBind => HoldMotion.Chains,
                BossSpell.None or BossSpell.Bolt when level.customBoss == null => Native(level.bossId),
                _ => HoldMotion.None
            };
        }

        internal static HoldMotion Native(string id) => id switch
        {
            "Sparrow" => HoldMotion.Shield,
            "SlimePrince" => HoldMotion.Jelly,
            "BriarTree" => HoldMotion.Root,
            "Toadstool" => HoldMotion.Duel,
            "RiverSerpent" => HoldMotion.Water,
            "HillColossus" => HoldMotion.Boulder,
            "SteamCrab" => HoldMotion.Pincer,
            "StormDrake" => HoldMotion.Dive,
            "DrumBoar" => HoldMotion.Tusks,
            "SilkWeaver" => HoldMotion.Silk,
            "BeaconFox" => HoldMotion.Fire,
            "SiegeTurtle" => HoldMotion.Harpoon,
            "IronRam" => HoldMotion.Ram,
            "MoonOwl" => HoldMotion.Owl,
            "MirrorShade" => HoldMotion.Reflection,
            "BellWraith" => HoldMotion.Toll,
            _ => HoldMotion.None
        };

        internal static bool Charges(this HoldMotion move) => move is HoldMotion.Shield or HoldMotion.Duel
            or HoldMotion.Dive or HoldMotion.Tusks or HoldMotion.Ram or HoldMotion.Owl or HoldMotion.Reflection;

        internal static string Title(this HoldMotion move) => move switch
        {
            HoldMotion.Shield => "나무 방패 밀어내기", HoldMotion.Jelly => "늘어난 주먹 받치기",
            HoldMotion.Root => "솟아난 뿌리 누르기", HoldMotion.Duel => "검 맞대기",
            HoldMotion.Water => "물살 가르기", HoldMotion.Boulder => "구르는 바위 받치기",
            HoldMotion.Pincer => "집게 벌리기", HoldMotion.Dive => "비룡의 발톱 막기",
            HoldMotion.Tusks => "멧돼지 돌진 막기", HoldMotion.Silk => "실에 매달린 독침 받치기",
            HoldMotion.Fire => "불길 가르기", HoldMotion.Harpoon => "작살 받치기",
            HoldMotion.Ram => "기사의 방패 밀어내기", HoldMotion.Grille => "철창 들어 올리기",
            HoldMotion.Owl => "부엉이의 급강하 막기", HoldMotion.Reflection => "분신과 검 맞대기",
            HoldMotion.Toll => "종의 울림 막기", HoldMotion.Chains => "왕의 사슬 풀기",
            _ => "버티기"
        };
    }
}
