using UnityEngine;

namespace _02.Scripts.Level.Note
{
    // 보스가 쏘는 탄의 그림, 입력, 효과음 정의. 재생 상태는 BattleSession에서만 관리한다.
    public sealed class NoteObject : MonoBehaviour
    {
        public string noteType;
        public HitType hitType;
        public AudioClip hitSound;
        public SpriteRenderer spriteRenderer;
        public AnimationCurve moveCurve = AnimationCurve.Linear(0, 0, 1, 0);
        public float moveCurveHeight = 1;
        public float scrollSpeedRate = 1;
        public bool fitInShootPoint = true;
    }

    public enum HitType { Attack, Defend }
}
