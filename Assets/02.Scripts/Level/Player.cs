using _02.Scripts.Manager;
using UnityEngine;
using UnityEngine.InputSystem;

namespace _02.Scripts.Level
{
    public sealed class Player : MonoBehaviour
    {
        public HeartBeat heartbeat;
        public SpriteRenderer spriteRenderer;
        public Transform bodyCenter;
        public Transform hitPoint;
        public bool autoPlay;
        [SerializeField] private AudioSource hitAudioSource;
        [SerializeField] private float hitSoundVolume = 1f;
        [Tooltip("원본 방어 동작에서 푸른 물결만 전투 화면에 겹칩니다.")]
        [SerializeField] private Sprite[] guardSplash;

        internal Sprite[] GuardFrames => guardSplash;

        internal Texture2D GuardSplash(float phase)
        {
            if (guardSplash == null || guardSplash.Length == 0) return null;
            var index = Mathf.Clamp((int)(phase * guardSplash.Length), 0, guardSplash.Length - 1);
            return guardSplash[index] ? guardSplash[index].texture : null;
        }

        private void Awake()
        {
            // 원래 고양이와 클립은 유지하고, 전투 화면에서는 덧그리기용 프레임을 쓴다.
            spriteRenderer.enabled = false;
            if (spriteRenderer.TryGetComponent<Animator>(out var animator)) animator.enabled = false;
            if (heartbeat) heartbeat.enabled = false;
            if (hitPoint && hitPoint.TryGetComponent<SpriteRenderer>(out var marker)) marker.enabled = false;
            if (hitPoint && hitPoint.TryGetComponent<HeartBeat>(out var pulse)) pulse.enabled = false;
        }

        private void Update()
        {
            var manager = LevelManager.instance;
            if (!manager || !manager.isLoaded || manager.isLevelEditor || !manager.IsTesting) return;
            if (Keyboard.current?.f6Key.wasPressedThisFrame == true) autoPlay = !autoPlay;
        }

        public void Attack() => LevelManager.instance.QueueButton(false);
        public void Defend() => LevelManager.instance.QueueButton(true);
        public void ReleaseGuard() => LevelManager.instance.QueueButton(null);

        public void PlayHurtSound() => PlayHurtSound(1);

        internal void PlayHurtSound(float volume)
        {
            if (volume > 0 && hitAudioSource && hitAudioSource.clip)
                hitAudioSource.PlayOneShot(hitAudioSource.clip, Mathf.Clamp01(hitSoundVolume) * volume);
        }
    }
}
