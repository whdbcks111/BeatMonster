using System;
using _02.Scripts.Level;
using _02.Scripts.Manager;
using _02.Scripts.ScriptableObjects;
using UnityEngine;
using UnityEngine.UIElements;

namespace _02.Scripts.UI
{
    public class StageSelectGUI : MonoBehaviour
    {
        [SerializeField] private UIDocument bossNameLabelUIDoc;
        [SerializeField] private UIDocument stageNameLabelUIDoc;
        
        public SpriteRenderer stageSpriteRenderer;
        [NonSerialized] public StageData currentStageData;
        [NonSerialized] public StageSelectSceneManager stageSelectSceneManager;
        [NonSerialized] public bool isSelected = false;
        
        private VisualElement _bossNameLabelRoot, _stageNameLabelRoot;
        private Label _bossNameLabel, _stageNameLabel;
        private Button _stageEnterBtn;
        private StageData _displayed;
        private UiFeedback _ui;
        private bool _chosen;
        private Sprite _portrait;
        private Vector2 _portraitScale = Vector2.one, _footOffset;

        private void OnEnable()
        {
            _bossNameLabelRoot = bossNameLabelUIDoc.rootVisualElement;
            _stageNameLabelRoot = stageNameLabelUIDoc.rootVisualElement;
            
            _bossNameLabel = _bossNameLabelRoot.Q<Label>("BossNameLabel");
            _stageNameLabel = _stageNameLabelRoot.Q<Label>("StageNameLabel");
            
            _stageEnterBtn = _stageNameLabelRoot.Q<Button>("StageEnterBtn");
            _ui = new UiFeedback(_stageNameLabelRoot);
            _stageEnterBtn.clicked += Enter;
        }

        private void Enter()
        {
            if (isSelected && currentStageData != null) stageSelectSceneManager.EnterStage();
        }

        private void OnDisable()
        {
            _ui?.Dispose();
            _stageEnterBtn.clicked -= Enter;
            _displayed = null;
            _portrait = null;
        }

        private void Update()
        {
            if(currentStageData == null) return;
            
            _stageEnterBtn.style.display = isSelected ? DisplayStyle.Flex : DisplayStyle.None;
            _stageNameLabel.style.display = isSelected ? DisplayStyle.None : DisplayStyle.Flex;
            if (_chosen != isSelected || _displayed != currentStageData)
            {
                _chosen = isSelected;
                _ui.Reveal(_bossNameLabel, y: -8);
                _ui.Reveal(isSelected ? _stageEnterBtn : _stageNameLabel, y: 7, delay: .035f);
            }
            if (_displayed == currentStageData) return;
            _displayed = currentStageData;
            _bossNameLabel.text = currentStageData.boss.bossName;
            _stageNameLabel.text = currentStageData.levelData.levelName;
        }

        internal void PlaceBoss(float slide, Vector2 pulse)
        {
            var sprite = currentStageData.boss.displaySprite;
            if (_portrait != sprite)
            {
                _portrait = sprite;
                stageSpriteRenderer.sprite = sprite;
                var canvas = SpriteCanvas.Find(sprite.texture);
                var height = sprite.bounds.size.y;
                _portraitScale = Vector2.one;
                _footOffset = Vector2.zero;
                canvas?.Selection(sprite, out _portraitScale, out _footOffset, out height);
                bossNameLabelUIDoc.transform.localPosition = Vector2.up * (height + 1f);
            }

            var body = stageSpriteRenderer.transform;
            body.localPosition = Vector2.right * slide + Vector2.Scale(_footOffset, pulse);
            body.localScale = new Vector3(_portraitScale.x * pulse.x, _portraitScale.y * pulse.y, 1);
        }
    }
}
