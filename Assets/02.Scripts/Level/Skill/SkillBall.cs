using System;
using _02.Scripts.Manager;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _02.Scripts.Level.Skill
{
    public class SkillBall : MonoBehaviour
    {
        public float duration;
        public float shootTime = 0.5f;

        [NonSerialized] public float awakenBeat;

        private void Awake()
        {
            awakenBeat = LevelManager.instance.currentBeat;
        }

        public void Shoot(Transform parent = null)
        {
            transform.SetParent(parent);
            ShootTask().Forget();
        }

        private async UniTask ShootTask()
        {
            var startPos = transform.position;
            var endPos = LevelManager.instance.currentBoss.bodyCenter.position;

            for (var i = 0f; i < 1f; i += Time.deltaTime / shootTime)
            {
                await UniTask.Yield(cancellationToken: destroyCancellationToken);
                transform.position = Vector3.Lerp(startPos, endPos, i);
            }
            
            // 피해는 전투 판정에서 예약한다. 이 프리팹을 별도로 재생해도 다시 차감하지 않는다.
            Destroy(gameObject);
        }
    }
}
