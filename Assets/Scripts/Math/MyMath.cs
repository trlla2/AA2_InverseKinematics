public static class MyMath {

    public const float PI = 3.14159265358979f;
    public const float TWO_PI = 6.28318530717959f;
    public const float HALF_PI = 1.5707963267949f;
    public const float DEG_TO_RAD = PI / 180.0f;
    public const float RAD_TO_DEG = 180.0f / PI;
    public const float EPSILON = 1e-6f;

    public static float Abs(float a) { return a < 0.0f ? -a : a; }
    public static float Min(float a, float b) { return a < b ? a : b; }
    public static float Max(float a, float b) { return a > b ? a : b; }
    public static float Sign(float a) { return a < 0.0f ? -1.0f : 1.0f; }

    public static float Clamp(float value, float min, float max) {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }

    public static float Clamp01(float value) { return Clamp(value, 0.0f, 1.0f); }

    public static int Floor(float a) {
        int i = (int)a;
        if (a < i) i--;
        return i;
    }

    public static float Sqrt(float a) {
        if (a <= 0.0f) return 0.0f;
        float x = a > 1.0f ? a : 1.0f;
        for (int index = 0; index < 32; index++) {
            float next = 0.5f * (x + a / x);
            if (Abs(next - x) <= 1e-7f * next) return next;
            x = next;
        }
        return x;
    }

    public static float WrapAngle(float angle) {
        return angle - TWO_PI * Floor((angle + PI) / TWO_PI);
    }

    public static float Sin(float angle) {
        float x = WrapAngle(angle);
        if (x > HALF_PI) x = PI - x;
        else if (x < -HALF_PI) x = -PI - x;
        float x2 = x * x;
        return x * (1.0f - x2 / 6.0f * (1.0f - x2 / 20.0f * (1.0f - x2 / 42.0f * (1.0f - x2 / 72.0f * (1.0f - x2 / 110.0f)))));
    }

    public static float Cos(float angle) { return Sin(angle + HALF_PI); }

    public static float Atan(float a) {
        if (a > 1.0f) return HALF_PI - Atan(1.0f / a);
        if (a < -1.0f) return -HALF_PI - Atan(1.0f / a);
        if (a > 0.41421356f) return PI * 0.25f + AtanSeries((a - 1.0f) / (a + 1.0f));
        if (a < -0.41421356f) return -PI * 0.25f + AtanSeries((a + 1.0f) / (1.0f - a));
        return AtanSeries(a);
    }

    private static float AtanSeries(float z) {
        float z2 = z * z;
        float term = z;
        float result = 0.0f;
        for (int index = 0; index < 12; index++) {
            result += term / (2 * index + 1);
            term *= -z2;
        }
        return result;
    }

    public static float Atan2(float y, float x) {
        if (x > 0.0f) return Atan(y / x);
        if (x < 0.0f) return y >= 0.0f ? Atan(y / x) + PI : Atan(y / x) - PI;
        if (y > 0.0f) return HALF_PI;
        if (y < 0.0f) return -HALF_PI;
        return 0.0f;
    }

    public static float Acos(float a) {
        a = Clamp(a, -1.0f, 1.0f);
        return Atan2(Sqrt(1.0f - a * a), a);
    }

    public static float Asin(float a) {
        a = Clamp(a, -1.0f, 1.0f);
        return Atan2(a, Sqrt(1.0f - a * a));
    }

    public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }

    public static float SmoothStep(float t) {
        t = Clamp01(t);
        return t * t * (3.0f - 2.0f * t);
    }
}
