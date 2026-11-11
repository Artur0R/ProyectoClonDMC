using System;
using UnityEngine;

public class CameraManager : MonoBehaviour
{
    public static CameraManager instance;
    public Camera mainCamera;

    private void Awake()
    {
        if (instance == null) instance = this;
    }

    public void SwichCamera(Transform newPerspective)
    {
        mainCamera.transform.position = newPerspective.position;
        mainCamera.transform.rotation = newPerspective.rotation;
    }

 
}
