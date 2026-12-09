namespace LiquidSort.Unity
{
    internal sealed class ShopKeys
    {
        private const int Most = 6;

        private readonly float[] _times = new float[Most];
        private readonly float[] _values = new float[Most];
        private int _count;

        public float End => _count > 0 ? _times[_count - 1] : 0f;

        public ShopKeys Hold(float value)
        {
            _count = 0;
            return Key(0f, value);
        }

        public ShopKeys Key(float time, float value)
        {
            if (_count < Most)
            {
                _times[_count] = time;
                _values[_count] = value;
                _count++;
            }

            return this;
        }

        public float At(float time)
        {
            if (_count == 0)
            {
                return 0f;
            }

            if (time <= _times[0])
            {
                return _values[0];
            }

            for (int i = 1; i < _count; i++)
            {
                if (time < _times[i])
                {
                    float span = _times[i] - _times[i - 1];
                    float u = span > 0f ? (time - _times[i - 1]) / span : 1f;
                    u = u * u * (3f - 2f * u);
                    return _values[i - 1] + (_values[i] - _values[i - 1]) * u;
                }
            }

            return _values[_count - 1];
        }
    }
}
