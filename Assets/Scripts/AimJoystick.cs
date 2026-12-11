using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class AimJoystick : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
{
    public static AimJoystick Instance { get; private set; }

    public RectTransform background;
    public RectTransform handle;
    public Image cooldownOverlay;
    public TextMeshProUGUI cooldownText;
    public float cooldownTime = 3f;
    public float minAimDistance = 0.3f;

    public System.Action<Vector2> OnAim;
    public System.Action OnCancelAim;
    public System.Action<Vector2> OnReleaseAttack;

    private Vector2 inputVector;
    private float currentCooldown = 0f;
    private bool isDragging = false;

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        Instance = this;
        if (PlayerController.Local != null)
        {
            PlayerController.Local.SubscribeAimJoystick();
        }
    }

    private void OnDisable()
    {
        if (PlayerController.Local != null)
        {
            PlayerController.Local.UnsubscribeAimJoystick();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (currentCooldown > 0f)
        {
            currentCooldown -= Time.deltaTime;
            if (currentCooldown < 0f)
            {
                currentCooldown = 0f;
            }

            if (cooldownOverlay != null)
            {
                cooldownOverlay.fillAmount = currentCooldown / cooldownTime;
            }

            if (cooldownText != null)
            {
                if (currentCooldown > 0f)
                {
                    cooldownText.text = Mathf.CeilToInt(currentCooldown).ToString();
                }
                else
                {
                    cooldownText.text = "";
                }
            }
        }
    }

    public bool IsOnCooldown()
    {
        return currentCooldown > 0f;
    }

    public void StartCooldown()
    {
        currentCooldown = cooldownTime;
        if (cooldownOverlay != null)
        {
            cooldownOverlay.fillAmount = 1f;
        }
        if (cooldownText != null)
        {
            cooldownText.text = Mathf.CeilToInt(currentCooldown).ToString();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (currentCooldown > 0f)
        {
            return;
        }

        isDragging = true;
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || currentCooldown > 0f)
        {
            return;
        }

        Vector2 pos;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out pos))
        {
            pos.x = (pos.x / background.sizeDelta.x);
            pos.y = (pos.y / background.sizeDelta.y);

            inputVector = new Vector2(pos.x * 2f, pos.y * 2f);
            if (inputVector.magnitude > 1.0f)
            {
                inputVector = inputVector.normalized;
            }

            handle.anchoredPosition = new Vector2(inputVector.x * (background.sizeDelta.x / 2f), inputVector.y * (background.sizeDelta.y / 2f));

            if (inputVector.magnitude >= minAimDistance)
            {
                OnAim?.Invoke(inputVector.normalized);
            }
            else
            {
                OnCancelAim?.Invoke();
            }
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isDragging)
        {
            return;
        }

        isDragging = false;

        if (inputVector.magnitude >= minAimDistance && currentCooldown <= 0f)
        {
            Vector2 attackDir = inputVector.normalized;
            OnReleaseAttack?.Invoke(attackDir);
        }
        else
        {
            OnCancelAim?.Invoke();
        }

        inputVector = Vector2.zero;
        handle.anchoredPosition = Vector2.zero;
    }
}
