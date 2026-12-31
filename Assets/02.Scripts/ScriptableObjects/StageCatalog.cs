using System.IO;
using UnityEngine;

namespace _02.Scripts.ScriptableObjects
{
    // 선곡, 런타임 편집기와 제작 검사가 같은 순서와 같은 TextAsset을 사용한다.
    public sealed class StageCatalog : ScriptableObject
    {
        [SerializeField, Tooltip("선곡 화면과 내장곡 목록에 표시할 월드 순서")]
        private WorldData[] worlds;

        public static WorldData[] Read()
        {
            var catalog = Resources.Load<StageCatalog>("StageCatalog");
            if (!catalog || catalog.worlds == null || catalog.worlds.Length == 0)
                throw new InvalidDataException("Resources/StageCatalog에 월드를 연결하세요.");
            foreach (var world in catalog.worlds)
            {
                if (!world || world.stages == null || world.stages.Length == 0)
                    throw new InvalidDataException("각 월드에 하나 이상의 스테이지를 연결하세요.");
                foreach (var stage in world.stages)
                    if (stage == null || !stage.levelFileAsset || !stage.boss)
                        throw new InvalidDataException($"{world.DisplayName}의 보스와 채보를 연결하세요.");
            }
            return catalog.worlds;
        }
    }
}
