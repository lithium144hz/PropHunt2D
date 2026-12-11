using UnityEngine;
using TMPro;
using Photon.Pun;
using Unity.Cinemachine;

public class PlayerController : MonoBehaviourPun
{
    public static PlayerController Local { get; private set; }

    public float moveSpeed = 10f;
    public Rigidbody2D rb;
    public bool isHunter;
    public bool isCaught = false;
    public bool canMove = false;
    public Sprite[] propSprites;
    public GameObject flashlight;
    public GameObject backpackLight;
    public GameObject ghostAura;
    public GameObject aimCone;
    public TMP_Text nameText;
    public float catchRange = 3.5f;
    public float coneAngle = 75f;
    private bool aimSubscribed = false;
    private Joystick joystick;
    private SpriteRenderer sr;
    private Animator animator;
    private bool isTransformed = false;
    private Vector3 lastPos;
    private float moveHoldTimer = 0f;

    private void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        lastPos = transform.position;

        if (sr != null)
        {
            sr.color = Color.white;
            sr.sortingOrder = isHunter ? 10 : 12;
        }

        if (rb == null)
        {
            rb = GetComponent<Rigidbody2D>();
        }

        if (nameText != null && photonView.Owner != null)
        {
            nameText.text = photonView.Owner.NickName;
        }
        UpdateNameVisibility();

        if (photonView.IsMine)
        {
            Local = this;
            joystick = FindFirstObjectByType<Joystick>();

            CinemachineCamera vcam = FindFirstObjectByType<CinemachineCamera>();
            if (vcam != null)
            {
                vcam.Follow = transform;
            }

            if (aimCone == null)
            {
                Transform coneChild = transform.Find("AimCone");
                if (coneChild != null)
                {
                    aimCone = coneChild.gameObject;
                }
            }

            if (aimCone != null)
            {
                aimCone.SetActive(false);
            }

            SubscribeAimJoystick();
        }
    }

    private void OnDestroy()
    {
        if (photonView.IsMine)
        {
            UnsubscribeAimJoystick();
        }

        if (Local == this)
        {
            Local = null;
        }
    }

    private void Update()
    {
        if (photonView.IsMine)
        {
            if (canMove && !isCaught)
            {
                float moveX = 0f;
                float moveY = 0f;

                if (joystick != null)
                {
                    moveX = joystick.Horizontal();
                    moveY = joystick.Vertical();
                }

                Vector2 movement = new Vector2(moveX, moveY).normalized;
                rb.linearVelocity = movement * moveSpeed;
            }
            else if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }

        UpdateAnimation();
        UpdateLights();
    }

    private void UpdateAnimation()
    {
        if (isTransformed || isCaught)
        {
            if (animator != null && animator.enabled)
            {
                animator.enabled = false;
            }
            return;
        }

        if (animator != null && !animator.enabled)
        {
            animator.enabled = true;
        }

        bool isMoving = false;

        if (photonView.IsMine)
        {
            if (rb != null && rb.linearVelocity.sqrMagnitude > 0.05f)
            {
                isMoving = true;
                if (rb.linearVelocity.x < -0.1f)
                {
                    sr.flipX = true;
                }
                else if (rb.linearVelocity.x > 0.1f)
                {
                    sr.flipX = false;
                }
            }
        }
        else
        {
            float deltaX = transform.position.x - lastPos.x;
            if ((transform.position - lastPos).sqrMagnitude > 0.00001f)
            {
                moveHoldTimer = 0.12f;
            }

            if (moveHoldTimer > 0f)
            {
                moveHoldTimer -= Time.deltaTime;
                isMoving = true;
            }

            if (deltaX < -0.005f)
            {
                sr.flipX = true;
            }
            else if (deltaX > 0.005f)
            {
                sr.flipX = false;
            }

            lastPos = transform.position;
        }

        if (animator != null)
        {
            animator.SetBool("isHunter", isHunter);
            animator.SetBool("isMoving", isMoving);
        }
    }

    [PunRPC]
    public void SetRole(bool hunter)
    {
        isHunter = hunter;
        isTransformed = false;

        int targetLayer = LayerMask.NameToLayer(isHunter ? "Hunter" : "Ghost");
        if (targetLayer != -1)
        {
            gameObject.layer = targetLayer;
        }

        if (sr != null)
        {
            sr.color = Color.white;
            sr.sortingOrder = isHunter ? 10 : 12;
        }

        if (animator != null)
        {
            animator.enabled = true;
            animator.SetBool("isHunter", isHunter);
        }

        if (photonView.IsMine)
        {
            GameManager gm = FindFirstObjectByType<GameManager>();
            if (gm != null)
            {
                gm.ShowRoleScreen(isHunter);
            }

            SubscribeAimJoystick();
        }

        UpdateLights();
        UpdateNameVisibility();
    }

    [PunRPC]
    public void RpcChangeProp(int propIndex)
    {
        if (propIndex < 0)
        {
            isTransformed = false;
            if (animator != null)
            {
                animator.enabled = true;
            }
            UpdateLights();
            UpdateNameVisibility();
            return;
        }

        if (propSprites != null && propIndex >= 0 && propIndex < propSprites.Length)
        {
            if (animator != null)
            {
                animator.enabled = false;
            }
            if (sr != null)
            {
                sr.sprite = propSprites[propIndex];
                sr.flipX = false;
            }
            isTransformed = true;
            UpdateLights();
            UpdateNameVisibility();
        }
    }

    public void SelectProp(int propIndex)
    {
        photonView.RPC("RpcChangeProp", RpcTarget.AllBuffered, propIndex);
    }

    [PunRPC]
    public void RpcGetCaught()
    {
        isCaught = true;
        canMove = false;
        rb.linearVelocity = Vector2.zero;

        if (animator != null)
        {
            animator.enabled = false;
        }

        if (sr != null)
        {
            sr.enabled = false;
        }

        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.enabled = false;
        }

        UpdateLights();
        UpdateNameVisibility();

        if (photonView.IsMine)
        {
            GameManager gm = FindFirstObjectByType<GameManager>();
            if (gm != null)
            {
                gm.ShowCaughtScreen();
            }
        }

        if (PhotonNetwork.IsMasterClient)
        {
            GameManager gm = FindFirstObjectByType<GameManager>();
            if (gm != null)
            {
                gm.CheckAllPropsCaught();
            }
        }
    }

    private void UpdateNameVisibility()
    {
        if (nameText != null)
        {
            nameText.gameObject.SetActive(!isTransformed && !isCaught);
        }
    }

    private void UpdateLights()
    {
        if (backpackLight != null && backpackLight.activeSelf != isHunter)
        {
            backpackLight.SetActive(isHunter);
        }

        if (ghostAura != null)
        {
            bool showAura = !isHunter && !isTransformed && !isCaught;
            if (ghostAura.activeSelf != showAura)
            {
                ghostAura.SetActive(showAura);
            }
        }

        if (flashlight != null)
        {
            if (flashlight.activeSelf != isHunter)
            {
                flashlight.SetActive(isHunter);
            }

            if (isHunter)
            {
                Vector2 dir = Vector2.zero;
                if (joystick != null && photonView.IsMine)
                {
                    dir = new Vector2(joystick.Horizontal(), joystick.Vertical());
                }
                else if (rb != null)
                {
                    dir = rb.linearVelocity;
                }

                if (dir.sqrMagnitude > 0.05f)
                {
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                    flashlight.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                }
            }
        }
    }

    public void SubscribeAimJoystick()
    {
        if (aimSubscribed || AimJoystick.Instance == null)
        {
            return;
        }

        AimJoystick.Instance.OnAim += HandleAim;
        AimJoystick.Instance.OnCancelAim += HandleCancelAim;
        AimJoystick.Instance.OnReleaseAttack += HandleAttack;
        aimSubscribed = true;
    }

    public void UnsubscribeAimJoystick()
    {
        if (!aimSubscribed || AimJoystick.Instance == null)
        {
            return;
        }

        AimJoystick.Instance.OnAim -= HandleAim;
        AimJoystick.Instance.OnCancelAim -= HandleCancelAim;
        AimJoystick.Instance.OnReleaseAttack -= HandleAttack;
        aimSubscribed = false;
    }

    private void HandleAim(Vector2 dir)
    {
        if (!isHunter || isCaught || !canMove)
        {
            return;
        }

        if (aimCone != null)
        {
            if (!aimCone.activeSelf)
            {
                aimCone.SetActive(true);
            }

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            aimCone.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        if (flashlight != null)
        {
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            flashlight.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void HandleCancelAim()
    {
        if (aimCone != null && aimCone.activeSelf)
        {
            aimCone.SetActive(false);
        }
    }

    private void HandleAttack(Vector2 dir)
    {
        if (!isHunter || isCaught || !canMove)
        {
            return;
        }

        if (aimCone != null)
        {
            aimCone.SetActive(false);
        }

        if (AimJoystick.Instance != null)
        {
            AimJoystick.Instance.StartCooldown();
        }

        ExecuteConeCatch(dir);
    }

    public void ExecuteConeCatch(Vector2 dir)
    {
        float halfAngle = coneAngle * 0.5f;

        PlayerController[] players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        for (int i = 0; i < players.Length; i++)
        {
            if (!players[i].isHunter && !players[i].isCaught)
            {
                Vector2 toProp = (Vector2)players[i].transform.position - (Vector2)transform.position;
                if (toProp.magnitude <= catchRange)
                {
                    float angle = Vector2.Angle(dir, toProp);
                    if (angle <= halfAngle)
                    {
                        players[i].photonView.RPC("RpcGetCaught", RpcTarget.AllBuffered);
                    }
                }
            }
        }
    }
}
