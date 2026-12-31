using System;
using _02.Scripts.Level;
using UnityEngine;

namespace _02.Scripts.ScriptableObjects
{
    [CreateAssetMenu(fileName = "World", menuName = "Data/World", order = 0)]
    public class WorldData : ScriptableObject
    {
        public string worldName;
        public string DisplayName => worldName;
        public Sprite worldBackground;
        public Sprite worldGround;
        
        public StageData[] stages;
    }

    [Serializable]
    public class StageData
    {
        public Boss boss;
        public TextAsset levelFileAsset;
        
        [NonSerialized] private Manager.Level _levelDataCache;
        public Manager.Level levelData => _levelDataCache ??= ReadLevel();

        public Manager.Level ReadLevel()
        {
            var key = "Chapters/" + levelFileAsset.name;
            if (Resources.Load<TextAsset>(key) != levelFileAsset) key = levelFileAsset.name;
            return Manager.Level.Parse(levelFileAsset.text, "$" + key);
        }
    }
}
