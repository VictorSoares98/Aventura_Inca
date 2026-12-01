using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Multi-touch virtual analog stick that tracks its own pointerId
/// and writes normalized directional movement into InputMobileBridge.
/// </summary>
public class JoystickVirtualUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("Referências")]
    [SerializeField] private RectTransform areaBase;
    [SerializeField] private RectTransform alavanca;

    [Header("Ajuste Fino")]
    [SerializeField, Min(20f)] private float raioMaximo = 90f;
    [SerializeField, Range(0f, 0.5f)] private float zonaMorta = 0.12f;

    private int pointerIdAtivo = int.MinValue;

    private void Awake()
    {
        if (areaBase == null)
            areaBase = transform as RectTransform;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (pointerIdAtivo != int.MinValue)
            return;

        pointerIdAtivo = eventData.pointerId;
        AtualizarJoystick(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != pointerIdAtivo)
            return;

        AtualizarJoystick(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != pointerIdAtivo)
            return;

        ResetarJoystick();
    }

    private void OnDisable()
    {
        ResetarJoystick();
    }

    private void AtualizarJoystick(PointerEventData eventData)
    {
        if (areaBase == null)
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                areaBase,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 pontoLocal))
        {
            return;
        }

        Vector2 limitado = Vector2.ClampMagnitude(pontoLocal, raioMaximo);

        if (alavanca != null)
            alavanca.anchoredPosition = limitado;

        Vector2 normalizado = raioMaximo > 0.001f ? (limitado / raioMaximo) : Vector2.zero;

        if (normalizado.magnitude < zonaMorta)
            normalizado = Vector2.zero;

        InputMobileBridge.Movimento = normalizado;
    }

    private void ResetarJoystick()
    {
        pointerIdAtivo = int.MinValue;

        if (alavanca != null)
            alavanca.anchoredPosition = Vector2.zero;

        InputMobileBridge.Movimento = Vector2.zero;
    }
}
