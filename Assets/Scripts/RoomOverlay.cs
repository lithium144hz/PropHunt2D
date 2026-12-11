using UnityEngine;

public class RoomOverlay : MonoBehaviour
{
    private Animator animator;
    private Collider2D roomCollider;

    private void Start()
    {
        animator = GetComponent<Animator>();
        roomCollider = GetComponent<Collider2D>();
    }

    private void Update()
    {
        if (animator == null || roomCollider == null)
        {
            return;
        }

        Transform target = GameManager.SpectateTarget;
        if (target == null && PlayerController.Local != null)
        {
            target = PlayerController.Local.transform;
        }

        if (target != null)
        {
            bool inside = roomCollider.OverlapPoint(target.position);
            animator.SetBool("isInside", inside);
        }
    }
}
