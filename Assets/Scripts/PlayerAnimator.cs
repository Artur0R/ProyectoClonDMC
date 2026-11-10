using UnityEngine;

public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private Animator animator;

    [SerializeField] private string speedParam = "Speed";
    [SerializeField] private string groundedParam = "IsGrounded";

    private void Reset()
    {
        movement = GetComponent<PlayerMovement>();
        animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        if (movement == null || animator == null) return;

        float normalizedSpeed = movement.MaxSpeed > 0f
            ? movement.CurrentSpeed / movement.MaxSpeed
            : 0f;

        animator.SetFloat(speedParam, normalizedSpeed, 0.1f, Time.deltaTime);
        animator.SetBool(groundedParam, movement.IsGrounded);
    }
}
