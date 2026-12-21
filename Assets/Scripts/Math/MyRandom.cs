public class MyRandom
{
    private uint state;

    public MyRandom(uint seed)
    {
        state = seed;
    }

    public float Value()
    {
        state = state * 1664525u + 1013904223u;
        return (state >> 8) / 16777216.0f;
    }

    public float Range(float min, float max)
    {
        return min + (max - min) * Value();
    }

    public int Index(int count)
    {
        return (int)(Value() * count);
    }
}
