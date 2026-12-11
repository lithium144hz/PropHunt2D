using UnityEngine;
using UnityEngine.UI;

public class Minimap : MonoBehaviour
{
    public RectTransform playerDot;
    public RectTransform propPingDot;
    public RectTransform mapRect;

    public float worldMinX = -14.33f;
    public float worldMaxX = 14.33f;
    public float worldMinY = -10f;
    public float worldMaxY = 17.33f;

    private float pingTimer = 0f;
    private Image pingImage;

    private void Start()
    {
        if (propPingDot != null)
        {
            pingImage = propPingDot.GetComponent<Image>();
            propPingDot.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (PlayerController.Local != null && playerDot != null && mapRect != null)
        {
            playerDot.anchoredPosition = WorldToMap(PlayerController.Local.transform.position);
        }

        if (pingTimer > 0f && propPingDot != null)
        {
            pingTimer -= Time.deltaTime;

            if (pingImage != null)
            {
                Color c = pingImage.color;
                c.a = Mathf.PingPong(Time.time * 4f, 1f);
                pingImage.color = c;
            }

            if (pingTimer <= 0f)
            {
                propPingDot.gameObject.SetActive(false);
            }
        }
    }

    public void ShowPropPing(Vector2 worldPos, float duration)
    {
        if (propPingDot == null || mapRect == null)
        {
            return;
        }

        propPingDot.anchoredPosition = WorldToMap(worldPos);
        propPingDot.gameObject.SetActive(true);
        pingTimer = duration;
    }

    private Vector2 WorldToMap(Vector3 pos)
    {
        float normX = Mathf.InverseLerp(worldMinX, worldMaxX, pos.x);
        float normY = Mathf.InverseLerp(worldMinY, worldMaxY, pos.y);

        float posX = (normX - 0.5f) * mapRect.rect.width;
        float posY = (normY - 0.5f) * mapRect.rect.height;

        return new Vector2(posX, posY);
    }
}
