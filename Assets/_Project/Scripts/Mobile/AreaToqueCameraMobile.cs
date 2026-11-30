using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Dedicated touch-drag camera zone that orbits CinemachineOrbitalFollow
/// using an isolated pointerId and disables CinemachineInputAxisController while mobile mode is active.
/// </summary>
public class AreaToqueCameraMobile : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("Sensibilidade")]
    [SerializeField, Min(0.01f)] private float sensibilidadeHorizontal = 0.25f;
    [SerializeField, Min(0.01f)] private float sensibilidadeVertical = 0.12f;
    [SerializeField] private bool inverterVertical = false;

    private CinemachineOrbitalFollow orbitalFollow;
    private CinemachineInputAxisController inputAxisController;
    private int pointerIdAtivo = int.MinValue;

    private void OnEnable()
    {
        InputMobileBridge.AoAlterarModoMobile += AtualizarControleCinemachine;
        ResolverReferenciasCamera();
        AtualizarControleCinemachine(InputMobileBridge.ModoMobileAtivo);
    }

    private void Start()
    {
        ResolverReferenciasCamera();
        AtualizarControleCinemachine(InputMobileBridge.ModoMobileAtivo);
    }

    private void OnDisable()
    {
        InputMobileBridge.AoAlterarModoMobile -= AtualizarControleCinemachine;
        pointerIdAtivo = int.MinValue;
    }

    private void ResolverReferenciasCamera()
    {
        if (orbitalFollow == null)
            orbitalFollow = FindFirstObjectByType<CinemachineOrbitalFollow>();

        if (inputAxisController == null)
            inputAxisController = FindFirstObjectByType<CinemachineInputAxisController>();
    }

    private void AtualizarControleCinemachine(bool modoMobile)
    {
        if (inputAxisController == null)
            inputAxisController = FindFirstObjectByType<CinemachineInputAxisController>();

        if (inputAxisController != null)
            inputAxisController.enabled = !modoMobile;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (pointerIdAtivo != int.MinValue)
            return;

        pointerIdAtivo = eventData.pointerId;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != pointerIdAtivo)
            return;

        if (orbitalFollow == null)
        {
            ResolverReferenciasCamera();
            if (orbitalFollow == null)
                return;
        }

        float alturaTela = UnityEngine.Device.Screen.height > 0 ? UnityEngine.Device.Screen.height : Screen.height;
        float fatorTela = alturaTela > 0f ? (1080f / alturaTela) : 1f;
        float deltaX = eventData.delta.x * fatorTela * sensibilidadeHorizontal;
        float deltaY = eventData.delta.y * fatorTela * sensibilidadeVertical;

        float novoHorizontal = orbitalFollow.HorizontalAxis.Value + deltaX;
        if (orbitalFollow.HorizontalAxis.Wrap)
        {
            Vector2 rangeH = orbitalFollow.HorizontalAxis.Range;
            float span = rangeH.y - rangeH.x;
            if (span > 0.001f)
                novoHorizontal = Mathf.Repeat(novoHorizontal - rangeH.x, span) + rangeH.x;
        }
        else
        {
            novoHorizontal = Mathf.Clamp(
                novoHorizontal,
                orbitalFollow.HorizontalAxis.Range.x,
                orbitalFollow.HorizontalAxis.Range.y);
        }
        orbitalFollow.HorizontalAxis.Value = novoHorizontal;

        float sinalY = inverterVertical ? 1f : -1f;
        float novoVertical = Mathf.Clamp(
            orbitalFollow.VerticalAxis.Value + deltaY * sinalY,
            orbitalFollow.VerticalAxis.Range.x,
            orbitalFollow.VerticalAxis.Range.y);
        orbitalFollow.VerticalAxis.Value = novoVertical;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId == pointerIdAtivo)
            pointerIdAtivo = int.MinValue;
    }
}
