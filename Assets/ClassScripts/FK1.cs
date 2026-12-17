using System;
using System.Collections.Generic;
using UnityEngine;

public class FK1 : MonoBehaviour
{
    public List<Transform> joints;
    public List<LineRenderer> links;

    public int jointToRotate = 0;

    public float angleRotation = (float)Math.PI / 3;
    Vector3 axis = new Vector3(0.0f, 0.0f, 1.0f);

    private float time = 0.0f;
    public float dt = 0.02f;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        CreateLinks();
        InitializeLineRenderer(links, joints);
    }

    // Update is called once per frame
    void Update()
    {
        if (time < 1.0f) {

            FK.ApplyFK(joints, axis, angleRotation * dt, jointToRotate);
            UpdateVisualLinks();

            time = Math.Min(time + dt, 1.0f);
        
        }
        
    }

    void CreateLinks() { 
        
        links = new List<LineRenderer>();
        for (int index = 0; index < joints.Count - 1; index++) {
            GameObject obj = new GameObject("Link_" + index);
            LineRenderer line = obj.AddComponent<LineRenderer>();

            links.Add(line);
        
        }
    
    }

    void InitializeLineRenderer(
        List<LineRenderer> links,
        List<Transform> joints
        )
    {
        for (int index = 0; index < joints.Count - 1; index++)
        {

            links[index].positionCount = 2;
            links[index].SetPosition(0, joints[index].position);
            links[index].SetPosition(1, joints[index + 1].position);

            links[index].startWidth = 0.1f;
            links[index].endWidth = 0.1f;

            links[index].material = new Material(Shader.Find("Sprites/Default"));

            links[index].startColor = Color.white;
            links[index].endColor = Color.white;

        }
    }

    void UpdateVisualLinks()
    {
        for (int index = 0; index < joints.Count - 1; index++)
        {

            links[index].SetPosition(0, joints[index].position);
            links[index].SetPosition(1, joints[index + 1].position);

        }
     
    
    }


}
