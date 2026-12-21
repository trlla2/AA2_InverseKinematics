using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public DrOctopus drOctopus;
    public SpiderMan spiderMan;
    public List<MechanicalArm> arms = new List<MechanicalArm>();
    public MouseAim mouseAim = new MouseAim();
    public Text statusText;
    public Text statsText;
    public int requiredArms = 2;
    public float maxDeltaTime = 0.033f;

    private bool caught = false; // held by at least one arm
    private bool captured = false; // held by requiredArms or more
    private int captures = 0;
    private float freeTime = 0.0f;
    private float bestTime = 0.0f;

    void Start()
    {
        Initialize();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            drOctopus.ToggleLegHover();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            ReleaseSpiderMan();
        }

        drOctopus.SetMoveInput(ReadAxis(KeyCode.A, KeyCode.D), ReadAxis(KeyCode.S, KeyCode.W));

        MyVector2 mouse = UnityBridge.ToMyVector2(Input.mousePosition);
        mouseAim.SetPointer(2.0f * mouse.x / Screen.width - 1.0f, 2.0f * mouse.y / Screen.height - 1.0f);

        StepSimulation(MyMath.Min(Time.deltaTime, maxDeltaTime));
    }

    float ReadAxis(KeyCode negative, KeyCode positive)
    {
        float value = 0.0f;

        if (Input.GetKey(negative))
        {
            value -= 1.0f;
        }

        if (Input.GetKey(positive))
        {
            value += 1.0f;
        }

        return value;
    }

    public bool IsCaught()
    {
        return caught;
    }

    public bool IsCaptured()
    {
        return captured;
    }

    public int GetCaptures()
    {
        return captures;
    }

    public void Initialize()
    {
        drOctopus.Initialize();
        spiderMan.Initialize();

        for (int index = 0; index < arms.Count; index++)
        {
            arms[index].Initialize();
        }

        UpdateHud();
    }

    public void StepSimulation(float dt)
    {
        drOctopus.StepSimulation(dt);
        spiderMan.StepSimulation(dt);
        mouseAim.StepSimulation(drOctopus, spiderMan);

        for (int index = 0; index < arms.Count; index++)
        {
            arms[index].SetAim(mouseAim.GetPoint(), caught || mouseAim.IsOnSpiderMan());
            arms[index].StepSimulation(dt);
        }

        int holding = CountHoldingArms();

        if (!caught)
        {
            freeTime += dt;
        }

        if (!caught && holding >= 1)
        {
            caught = true;
            bestTime = MyMath.Max(bestTime, freeTime);
            spiderMan.Catch();
        }

        if (!captured && holding >= requiredArms)
        {
            captured = true;
            captures++;
        }

        UpdateHud();
    }

    public void ReleaseSpiderMan()
    {
        if (!caught)
        {
            return;
        }

        caught = false;
        captured = false;
        freeTime = 0.0f;
        spiderMan.Escape();

        for (int index = 0; index < arms.Count; index++)
        {
            arms[index].Release();
        }
    }

    int CountHoldingArms()
    {
        int holding = 0;

        for (int index = 0; index < arms.Count; index++)
        {
            if (arms[index].GetState() == MechanicalArm.ArmState.Holding)
            {
                holding++;
            }
        }

        return holding;
    }

    void UpdateHud()
    {
        if (captured)
        {
            statusText.text = "SPIDER-MAN CAPTURED - PRESS R TO BREAK FREE";
        }
        else if (caught)
        {
            statusText.text = "SPIDER-MAN GRABBED!";
        }
        else
        {
            statusText.text = "DR. OCTOPUS IS HUNTING...";
        }

        statsText.text = "Captures: " + captures + "\nFree time: " + freeTime.ToString("0.0") + " s\nBest time: " + bestTime.ToString("0.0") + " s";
    }

    void OnDrawGizmos()
    {
        if (Application.isPlaying)
        {
            mouseAim.DrawGizmos(drOctopus.viewCamera, spiderMan.GetPosition());
        }
    }
}
