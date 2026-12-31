using System;
using System.Collections.Generic;
using _02.Scripts.Level.Note;
using UnityEngine;

namespace _02.Scripts.Level
{
    public class Boss : MonoBehaviour
    {
        private const float HitBloomTime = 0.5f;
        private static readonly int Intensity = Shader.PropertyToID("_Intensity");
        
        public string bossId;
        public string bossName;
        public Sprite displaySprite;
        public Sprite deadSprite;
        [Header("공격 동작과 전용 탄")]
        public Sprite windupSprite;
        public Sprite strikeSprite;
        public Sprite weaponSprite;
        [Range(90, 190)] public float height = 140;
        [SerializeField, Range(.75f, 1.6f), Tooltip("쓰러진 그림의 여백을 감안해 가로와 세로를 같은 비율로 조절합니다.")]
        private float _defeatScale = 1;
        public float DefeatScale => _defeatScale;
        public bool hovering;
        [NonSerialized] public float hp, maxHp;
        public readonly Dictionary<string, NoteObject> noteMap = new();
        
        
        [SerializeField] private NoteObject[] notes;
        public Transform shootPoint;
        public Transform bodyCenter;
        
        private SpriteRenderer _spriteRenderer;
        private float _hitBloomTimer = 0f;

        private Sprite _originalSprite;
        public Sprite CutSprite => Shot("Attack");
        public Sprite GuardSprite => Shot("Defend");

        private Sprite Shot(string action) => noteMap.TryGetValue(action, out var item) && item && item.spriteRenderer
            ? item.spriteRenderer.sprite : null;
        

        private void OnDrawGizmos()
        {
            if(!shootPoint) return;

            Gizmos.color = Color.magenta;
            Gizmos.DrawSphere(shootPoint.position, 0.1f);

            Gizmos.color = Color.red;
            Gizmos.DrawSphere(bodyCenter.position, 0.1f);
        }

        public void ResetHealth(float maximum)
        {
            hp = maxHp = maximum;
        }

        private void Awake()
        {
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            _originalSprite = _spriteRenderer.sprite;
            InitNoteMap();
        }

        private void Update()
        {
            if (!_spriteRenderer.enabled) return;
            if (_hitBloomTimer > 0f)
            {
                _hitBloomTimer -= Time.deltaTime / HitBloomTime;
                _spriteRenderer.material.SetFloat(Intensity, Mathf.Clamp01(Mathf.Pow(Mathf.Clamp01(_hitBloomTimer), 1.5f)));
            }
            
            _spriteRenderer.sprite = hp <= 0f ? deadSprite : _originalSprite;
        }

        public void InitNoteMap()
        {
            noteMap.Clear();
            foreach (var noteObject in notes)
            {
                noteMap[noteObject.noteType] = noteObject;
            }
        }

        public void ApplyCounterHit()
        {
            // 성공한 탄이 전부 돌아와도 남은 한 칸은 마지막 돌진이 깎는다.
            hp = Mathf.Max(1, hp - 1);
            
            _hitBloomTimer = 1f;
        }
    }
}
