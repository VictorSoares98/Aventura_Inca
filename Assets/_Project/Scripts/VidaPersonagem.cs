
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class VidaPersonagem : MonoBehaviour
{
    [Header("Configuração da Vida")]
    [SerializeField] private float vidaMaxima = 100f;
    [SerializeField] private float vidaAtual;

    [Header("HUD")]
    [SerializeField] private Image barraVida;
    [SerializeField] private TextMeshProUGUI textoVida;

    [Header("Queda da Borda do Mapa")]
    [Tooltip("Distância vertical abaixo do ponto mais baixo do terreno/início que dispara morte por queda.")]
    [SerializeField, Min(5f)] private float profundidadeQuedaMortal = 18f;
    [Tooltip("Teleporta o jogador de volta ao ponto inicial da fase ao renascer (e ao morrer por queda).")]
    [SerializeField] private bool teleportarParaInicioAoRenascer = true;

    [Header("Áudio")]
    [SerializeField] private AudioClip somDano;
    [SerializeField] private AudioClip somCura;
    [SerializeField] private AudioClip somMorte;
    [SerializeField, Range(0f, 1f)] private float volumeAudio = 0.85f;

    private bool estaMorto;
    private Vector3 posicaoInicialFase;
    private Quaternion rotacaoInicialFase;
    private float alturaLimiteQueda;

    public bool EstaMorto => estaMorto;
    public bool EstaComVidaCheia => vidaAtual >= vidaMaxima;
    public float VidaAtual => vidaAtual;
    public float VidaMaxima => vidaMaxima;

    public static event System.Action<float, float> AoVidaMudar;
    public static event System.Action AoJogadorMorrer;
    public static event System.Action AoJogadorRenascer;

    private void OnEnable()
    {
        InputMobileBridge.AoSolicitarRenascer += TentarRenascerExterno;
    }

    private void OnDisable()
    {
        InputMobileBridge.AoSolicitarRenascer -= TentarRenascerExterno;
    }

    private void Start()
    {
        posicaoInicialFase = transform.position;
        rotacaoInicialFase = transform.rotation;
        alturaLimiteQueda = CalcularAlturaLimiteQueda();

        vidaAtual = vidaMaxima;

        AtualizarHUD();
    }

    private float CalcularAlturaLimiteQueda()
    {
        float menorY = posicaoInicialFase.y;

        Terrain[] terrenos = Terrain.activeTerrains;
        if (terrenos != null)
        {
            for (int i = 0; i < terrenos.Length; i++)
            {
                Terrain t = terrenos[i];
                if (t != null && t.gameObject.activeInHierarchy)
                {
                    if (t.transform.position.y < menorY)
                        menorY = t.transform.position.y;
                }
            }
        }

        return menorY - profundidadeQuedaMortal;
    }

    private void TentarRenascerExterno()
    {
        if (estaMorto)
            Renascer();
    }

    private void Update()
    {
        if (!estaMorto && transform.position.y < alturaLimiteQueda)
        {
            MorrerPorQuedaForaDoMapa();
            return;
        }

        if (estaMorto && Input.GetKeyDown(KeyCode.R))
        {
            Renascer();
        }
    }

    private void MorrerPorQuedaForaDoMapa()
    {
        Debug.LogWarning("[VidaPersonagem] Jogador caiu da borda do mapa! Aplicando morte e retornando ao ponto inicial.");
        TeleportarParaPontoInicial();
        ReceberDano(vidaMaxima + 1f);
    }

    private void TeleportarParaPontoInicial()
    {
        CharacterController character = GetComponent<CharacterController>();
        bool estavaAtivo = character != null && character.enabled;

        if (estavaAtivo)
            character.enabled = false;

        transform.SetPositionAndRotation(posicaoInicialFase, rotacaoInicialFase);
        Physics.SyncTransforms();

        if (estavaAtivo)
            character.enabled = true;

        ControleJogador controle = GetComponent<ControleJogador>();
        if (controle != null)
            controle.ResetarVelocidades();
    }

    public void ReceberDano(float quantidade)
    {
        if (estaMorto || quantidade <= 0)
            return;

        vidaAtual -= quantidade;

        vidaAtual = Mathf.Clamp(
            vidaAtual, 0, vidaMaxima
        );

        AtualizarHUD();

        Debug.Log("Vida atual: " + vidaAtual);

        if (vidaAtual <= 0)
        {
            Morrer();
        }
        else
        {
            TocarSom(somDano);
        }
    }

    public void RecuperarVida(float quantidade)
    {
        if (estaMorto || quantidade <= 0)
            return;

        vidaAtual += quantidade;

        vidaAtual = Mathf.Clamp(
            vidaAtual, 0, vidaMaxima
        );

        AtualizarHUD();
        TocarSom(somCura);
    }

    private void TocarSom(AudioClip clip)
    {
        if (clip == null)
            return;

        Vector3 posAudio = Camera.main != null ? Camera.main.transform.position : transform.position;
        AudioSource.PlayClipAtPoint(clip, posAudio, volumeAudio);
    }

    private void AtualizarHUD()
    {
        if (barraVida != null)
        {
            barraVida.fillAmount = vidaMaxima > 0f ? (vidaAtual / vidaMaxima) : 0f;
        }

        if (textoVida != null)
        {
            textoVida.text = $"{Mathf.CeilToInt(vidaAtual)} / {Mathf.CeilToInt(vidaMaxima)} HP";
        }

        AoVidaMudar?.Invoke(vidaAtual, vidaMaxima);
    }

    private void Morrer()
    {
        estaMorto = true;
        InputMobileBridge.ResetarEstado();
        TocarSom(somMorte);

        Debug.LogWarning("[VidaPersonagem] O personagem morreu! Pressione [R] para renascer com vida cheia.");

        ControleJogador controle = GetComponent<ControleJogador>();
        if (controle != null)
        {
            controle.enabled = false;
        }

        AoJogadorMorrer?.Invoke();
    }

    public void Renascer()
    {
        estaMorto = false;
        vidaAtual = vidaMaxima;

        if (teleportarParaInicioAoRenascer)
        {
            TeleportarParaPontoInicial();
        }

        AtualizarHUD();

        ControleJogador controle = GetComponent<ControleJogador>();
        if (controle != null)
        {
            controle.ResetarVelocidades();
            controle.enabled = true;
        }

        CharacterController character = GetComponent<CharacterController>();
        if (character != null)
        {
            character.enabled = true;
        }

        AoJogadorRenascer?.Invoke();
        Debug.Log("[VidaPersonagem] Jogador renasceu no ponto inicial com vida cheia e movimento reativado!");
    }
}
