// One foot: it stays fixed on the ground until it is told to step, then it moves in an arc to its target.
public class ProceduralLeg
{
    private MyVector3 footPosition;
    private MyVector3 stepStart;
    private float stepTimer = 0.0f;
    private float stepTime = 1.0f;
    private bool grounded = true;

    public bool IsGrounded()
    {
        return grounded;
    }

    public MyVector3 GetFootPosition()
    {
        return footPosition;
    }

    public void StartStep(MyVector3 start, float time)
    {
        stepStart = start;
        footPosition = start;
        stepTime = time;
        stepTimer = 0.0f;
        grounded = false;
    }

    public void StepSimulation(float dt, MyVector3 target, float stepHeight)
    {
        if (grounded)
        {
            return;
        }

        stepTimer += dt;
        float t = MyMath.Clamp01(stepTimer / stepTime);
        footPosition = MyVector3.Lerp(stepStart, target, MyMath.SmoothStep(t)) + MyVector3.Up() * (stepHeight * MyMath.Sin(t * MyMath.PI));
        grounded = t >= 1.0f;
    }
}
