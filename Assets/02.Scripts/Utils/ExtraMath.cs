namespace _02.Scripts.Utils
{
    public static class ExtraMath
    {
        // 준비 구간에서 작아졌다가 박에 가장 크게 펴지고 양 끝에서 속도가 0이 된다.
        public static float BeatPulse(float beat)
        {
            var wave = .5f + .5f * UnityEngine.Mathf.Cos(beat * 2 * UnityEngine.Mathf.PI);
            return wave * wave * wave;
        }

        public static float PositiveMod(float x, float m)
        {
            var result = x % m;
            if (result < 0f) result += m;
            return result;
        }
    }
}
