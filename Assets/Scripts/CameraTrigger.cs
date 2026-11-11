using System;
using UnityEngine;

public class CameraTrigger : MonoBehaviour
{
    public Transform assignedPerspective;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            CameraManager.instance.SwichCamera(assignedPerspective);
        }
    }
}
