using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class InimigoPerseguidor : MonoBehaviour
{
    [Header("Alvo")]
    [SerializeField] private Transform jogador;
    [SerializeField] private VidaPersonagem vidaJogador;

    [Header("Animação")]
    [SerializeField] private Animator animator;
    [SerializeField] private string animacaoIdle = "Idle1";
    [SerializeField] private string animacaoAndar = "WalkF";
    [SerializeField] private string animacaoCorrer = "Run";
    [SerializeField] private string[] animacoesAtaque = new string[] { "Attack1", "Attack2", "Attack3" };
    [Tooltip("Velocidade real no solo (m/s) correspondente a 1.0x da animação WalkF.")]
    [SerializeField, Min(0.3f)] private float velocidadeBaseAnimacaoAndar = 1.6f;
    [Tooltip("Velocidade real no solo (m/s) correspondente a 1.0x da animação Run.")]
    [SerializeField, Min(0.5f)] private float velocidadeBaseAnimacaoCorrer = 3.2f;
    [SerializeField, Range(0.4f, 1.0f)] private float velocidadeMinimaAnimator = 0.65f;
    [SerializeField, Range(1.0f, 2.5f)] private float velocidadeMaximaAnimator = 1.85f;
    [SerializeField, Min(2f)] private float velocidadeRotacao = 9.5f;

    [Header("Movimentação")]
    [SerializeField] private float distanciaPerseguicao = 30f;
    [SerializeField] private float distanciaCorrida = 8f;
    [SerializeField] private float velocidadeCaminhada = 2.5f;
    [SerializeField] private float velocidadeCorrida = 5.0f;

    [Header("Tempo e Reação")]
    [Tooltip("Tempo de espera ocioso inicial ao iniciar o jogo (permite ao jogador andar e se posicionar).")]
    [SerializeField] private float tempoEsperaInicial = 3.5f;
    [Tooltip("Tempo de preparação do ataque (windup) permitindo ao jogador ver o golpe e tentar desviar.")]
    [SerializeField] private float tempoPreparoAtaque = 0.6f;
    [Tooltip("Tempo de recuperação e finalização da animação do ataque antes de retornar a Idle.")]
    [SerializeField] private float tempoRecuperacaoAtaque = 0.8f;
    [Tooltip("Intervalo mínimo de descanso entre ataques consecutivos se o jogador sobreviver.")]
    [SerializeField] private float intervaloEntreAtaques = 1.8f;

    [Header("Combate")]
    [Tooltip("Distância horizontal (centro a centro) para iniciar o golpe corpo-a-corpo.")]
    [SerializeField, Min(1.2f)] private float distanciaAtaque = 2.0f;
    [Tooltip("Margem extra horizontal no momento do impacto após o windup.")]
    [SerializeField, Range(0f, 1.0f)] private float margemImpactoAtaque = 0.35f;
    [Tooltip("Diferença máxima de altura (Y) para o golpe atingir o jogador.")]
    [SerializeField, Min(0.5f)] private float alturaMaximaAcerto = 1.6f;
    [Tooltip("Produto escalar mínimo à frente da besta para o golpe acertar (0.25 ≈ ±75°).")]
    [SerializeField, Range(-1f, 1f)] private float alinhamentoMinimoAcerto = 0.25f;
    [Tooltip("Dano aplicado por golpe no jogador (padrão 25 = 4 golpes para 100 de vida).")]
    [SerializeField, Min(1f)] private float danoLetal = 25f;
    [SerializeField] private bool matarInstantaneo = false;

    [Header("Áudio")]
    [SerializeField] private AudioClip somAtaque;
    [SerializeField, Range(0f, 1f)] private float volumeAtaque = 0.9f;

    [Header("Aderência ao Solo (Fallback sem NavMesh)")]
    [SerializeField] private float offsetAlturaSolo = 0f;
    [SerializeField] private float alturaOrigemRaycast = 1.2f;
    [SerializeField] private float distanciaRaycastSolo = 100f;
    [SerializeField] private float velocidadeAjusteSolo = 15f;
    [SerializeField, Min(0.2f)] private float maxDegrauSubida = 1.0f;

    [Header("Formação e Separação de Bando")]
    [SerializeField, Min(1.5f)] private float distanciaSeparacaoAliados = 3.4f;
    [SerializeField, Min(0.5f)] private float forcaSeparacao = 2.2f;
    [SerializeField, Min(1.0f)] private float espacamentoLateralPerseguicao = 2.8f;

    [Header("Desvio de Obstáculos do Cenário")]
    [SerializeField, Min(0.4f)] private float raioColisaoObstaculo = 0.90f;
    [SerializeField, Min(1.5f)] private float distanciaDeteccaoObstaculo = 4.5f;
    [SerializeField, Range(0.5f, 4f)] private float pesoDesvioObstaculo = 2.4f;

    private static readonly List<InimigoPerseguidor> InimigosAtivos = new List<InimigoPerseguidor>();
    private static readonly float[] AngulosDesvio = { 35f, -35f, 65f, -65f, 95f, -95f, 125f, -125f };

    private NavMeshAgent agente;
    private Collider colisorProprio;
    private bool jaAtacou;
    private bool preparandoAtaque;
    private float cronometroEspera;
    private float cronometroAtaque;
    private float cronometroPosAtaque;
    private float cronometroRecargaAtaque;
    private string animacaoAtual;
    private Vector3 posicaoFrameAnterior;
    private float velocidadeRealSuavizada;
    private int ladoDesvioAtual;
    private float tempoMemoriaLadoDesvio;
    private readonly RaycastHit[] hitsChao = new RaycastHit[8];
    private readonly RaycastHit[] hitsObstaculos = new RaycastHit[16];
    private readonly Collider[] overlapsObstaculos = new Collider[12];

    private void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        if (agente != null)
        {
            agente.radius = 1.05f;
            agente.height = 2.0f;
            agente.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            agente.avoidancePriority = 20 + (Mathf.Abs(GetInstanceID()) % 6) * 12;
            agente.stoppingDistance = Mathf.Max(1.45f, distanciaAtaque * 0.78f);
            agente.angularSpeed = 360f;
            agente.acceleration = 10f;
            agente.autoBraking = true;
        }

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            animator.applyRootMotion = false;
        }

        ConfigurarColisorFisico();
        cronometroEspera = tempoEsperaInicial;
    }

    private void OnEnable()
    {
        posicaoFrameAnterior = transform.position;
        velocidadeRealSuavizada = 0f;
        ladoDesvioAtual = 0;
        tempoMemoriaLadoDesvio = 0f;

        if (!InimigosAtivos.Contains(this))
            InimigosAtivos.Add(this);

        AtualizarPrioridadeEColisoesAliados();
        VidaPersonagem.AoJogadorRenascer += AoRenascerJogador;
    }

    private void OnDisable()
    {
        InimigosAtivos.Remove(this);
        VidaPersonagem.AoJogadorRenascer -= AoRenascerJogador;
    }

    private void Start()
    {
        posicaoFrameAnterior = transform.position;
        velocidadeRealSuavizada = 0f;

        LocalizarJogadorSeNecessario();
        DefinirVelocidadeAnimator(1f);
        TocarAnimacao(animacaoIdle, 0.1f);
        AtualizarPrioridadeEColisoesAliados();

        if (agente == null || !agente.isOnNavMesh)
        {
            AjustarAlturaAoSolo(instantaneo: true);
        }
    }

    /// <summary>
    /// Configura colisor SÓLIDO e Rigidbody cinemático.
    /// Isso impede que o CharacterController do jogador atravesse o corpo da besta.
    /// </summary>
    private void ConfigurarColisorFisico()
    {
        Collider col = GetComponent<Collider>();
        if (col == null)
        {
            CapsuleCollider cap = gameObject.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 1.1f, 0f);
            cap.radius = 0.95f;
            cap.height = 2.2f;
            cap.isTrigger = false;
            col = cap;
        }
        else
        {
            col.isTrigger = false;
            if (col is CapsuleCollider capCol)
            {
                capCol.center = new Vector3(0f, 1.1f, 0f);
                capCol.radius = 0.95f;
                capCol.height = 2.2f;
            }
        }

        colisorProprio = col;

        // Rigidbody cinemático para que o PhysX impeça a penetração do CharacterController
        // sem causar interferência na navegação do NavMeshAgent
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void AtualizarPrioridadeEColisoesAliados()
    {
        int indice = InimigosAtivos.IndexOf(this);
        if (agente != null && indice >= 0)
            agente.avoidancePriority = 20 + (indice % 6) * 12;

        if (colisorProprio == null)
            return;

        for (int i = 0; i < InimigosAtivos.Count; i++)
        {
            InimigoPerseguidor outro = InimigosAtivos[i];
            if (outro == null || outro == this || outro.colisorProprio == null)
                continue;

            Physics.IgnoreCollision(colisorProprio, outro.colisorProprio, true);
        }
    }

    private void LocalizarJogadorSeNecessario()
    {
        if (jogador == null)
        {
            GameObject objJogador = GameObject.Find("Ch18_nonPBR") ?? GameObject.FindWithTag("Player");
            if (objJogador != null)
            {
                jogador = objJogador.transform;
                vidaJogador = objJogador.GetComponent<VidaPersonagem>();
            }
        }
        else if (vidaJogador == null)
        {
            vidaJogador = jogador.GetComponent<VidaPersonagem>();
        }
    }

    private void AoRenascerJogador()
    {
        jaAtacou = false;
        preparandoAtaque = false;
        cronometroPosAtaque = 0f;
        cronometroRecargaAtaque = 0f;
        cronometroEspera = 2.5f; // Dá 2.5s de trégua ao renascer
        ladoDesvioAtual = 0;
        tempoMemoriaLadoDesvio = 0f;
        DefinirVelocidadeAnimator(1f);
        TocarAnimacao(animacaoIdle, 0.2f);
    }

    private void Update()
    {
        GarantirAderenciaAoSoloSeForaDoNavMesh();
        AtualizarVelocidadeHorizontalReal();

        if (jogador == null)
        {
            LocalizarJogadorSeNecessario();
            if (jogador == null) return;
        }

        // Se o jogador já faleceu, cessa qualquer perseguição e mantém postura vitoriosa/idle
        if (vidaJogador != null && vidaJogador.EstaMorto)
        {
            PararMovimento();
            TocarAnimacao(animacaoIdle, 0.3f);
            return;
        }

        // Atualiza temporizador de recarga entre investidas de ataque
        if (cronometroRecargaAtaque > 0f)
        {
            cronometroRecargaAtaque -= Time.deltaTime;
        }

        // Conclusão e recuperação da animação do ataque pós-dano
        if (cronometroPosAtaque > 0f)
        {
            cronometroPosAtaque -= Time.deltaTime;
            PararMovimento();
            EncararJogador();
            if (cronometroPosAtaque <= 0f)
            {
                TocarAnimacao(animacaoIdle, 0.25f);
            }
            return;
        }

        // Se o golpe desferido já liquidou o alvo permanentemente
        if (jaAtacou)
        {
            PararMovimento();
            TocarAnimacao(animacaoIdle, 0.3f);
            return;
        }

        // Período de carência inicial para o jogador andar livremente
        if (cronometroEspera > 0f)
        {
            cronometroEspera -= Time.deltaTime;
            PararMovimento();
            TocarAnimacao(animacaoIdle, 0.2f);
            return;
        }

        float distancia = Vector3.Distance(transform.position, jogador.position);
        float distanciaHorizontal = ObterDistanciaHorizontalJogador();

        // Se está no meio do preparo do ataque (windup)
        if (preparandoAtaque)
        {
            PararMovimento();
            EncararJogador();

            cronometroAtaque -= Time.deltaTime;
            if (cronometroAtaque <= 0f)
            {
                preparandoAtaque = false;
                // Aplica o dano apenas se o jogador estiver realmente ao alcance físico e à frente da besta
                if (JogadorDentroDoAlcanceDeImpacto())
                {
                    DesferirDanoFatal();
                }
                else
                {
                    // Jogador conseguiu recuar ou desviar a tempo
                    cronometroRecargaAtaque = intervaloEntreAtaques;
                    TocarAnimacao(animacaoIdle, 0.25f);
                }
            }
            return;
        }

        // Início do ataque por proximidade física real com verificação de altura e recarga
        if (distanciaHorizontal <= distanciaAtaque &&
            Mathf.Abs(transform.position.y - jogador.position.y) <= alturaMaximaAcerto &&
            cronometroRecargaAtaque <= 0f)
        {
            IniciarPreparoAtaque();
            return;
        }

        // Perseguição e cerco ao jogador
        if (distancia <= distanciaPerseguicao)
        {
            Vector3 destinoTatico = ObterDestinoTatico();

            if (agente != null && agente.isOnNavMesh)
            {
                agente.isStopped = false;
                agente.speed = distancia > distanciaCorrida ? velocidadeCorrida : velocidadeCaminhada;
                agente.SetDestination(destinoTatico);
            }
            else
            {
                // Fallback sem NavMesh: desvia de obstáculos do cenário e impede penetração física
                Vector3 deltaDestino = destinoTatico - transform.position;
                deltaDestino.y = 0f;
                float distDestino = deltaDestino.magnitude;

                if (distDestino > 0.35f)
                {
                    Vector3 direcao = deltaDestino / distDestino;
                    Vector3 separacao = CalcularSeparacaoAliados();
                    Vector3 direcaoDesejada = direcao + separacao * forcaSeparacao;
                    direcaoDesejada.y = 0f;

                    if (direcaoDesejada.sqrMagnitude > 0.001f)
                    {
                        direcaoDesejada.Normalize();
                        Vector3 direcaoFinal = CalcularDesvioObstaculos(direcaoDesejada);

                        transform.rotation = Quaternion.Slerp(
                            transform.rotation,
                            Quaternion.LookRotation(direcaoFinal),
                            velocidadeRotacao * Time.deltaTime
                        );

                        float alinhamento = Vector3.Dot(transform.forward, direcaoFinal);
                        float fatorAlinhamento = Mathf.Lerp(0.20f, 1f, Mathf.Clamp01((alinhamento + 0.25f) / 1.25f));
                        float velAlvo = (distancia > distanciaCorrida ? velocidadeCorrida : velocidadeCaminhada) * fatorAlinhamento;
                        MoverComColisaoCenario(transform.forward * velAlvo * Time.deltaTime);
                    }
                }
                else
                {
                    EncararJogador();
                }

                AplicarEmpurraoMinimoAliados();
                ResolverSobreposicaoCenario();
                AjustarAlturaAoSolo(instantaneo: false);
            }

            AtualizarAnimacaoLocomocao(distancia);
        }
        else
        {
            // Ocioso fora de alcance
            PararMovimento();
            TocarAnimacao(animacaoIdle, 0.3f);
        }
    }

    /// <summary>
    /// Distribui múltiplos inimigos em faixas paralelas durante a perseguição e
    /// em ângulos de cerco ao redor do jogador na aproximação final (zero-GC).
    /// </summary>
    private Vector3 ObterDestinoTatico()
    {
        if (jogador == null)
            return transform.position;

        int indice = ObterIndiceAtivo(out int total);
        Vector3 destinoBase = jogador.position;

        if (total > 1)
        {
            Vector3 eixoAproximacao = jogador.position - transform.position;
            eixoAproximacao.y = 0f;
            if (eixoAproximacao.sqrMagnitude < 0.001f)
                eixoAproximacao = Vector3.forward;
            else
                eixoAproximacao.Normalize();

            Vector3 lateral = new Vector3(-eixoAproximacao.z, 0f, eixoAproximacao.x);
            float slotCentrado = indice - (total - 1) * 0.5f;
            float dist = Vector3.Distance(transform.position, jogador.position);

            if (dist > distanciaCorrida)
            {
                destinoBase = jogador.position + lateral * (slotCentrado * espacamentoLateralPerseguicao);
            }
            else
            {
                Vector3 vetorRelativo = -eixoAproximacao;
                Vector3 dirSlot = Quaternion.Euler(0f, slotCentrado * 65f, 0f) * vetorRelativo;
                float raioCerco = Mathf.Max(distanciaAtaque * 0.85f, 1.65f);
                destinoBase = jogador.position + dirSlot * raioCerco;
            }

            Vector3 separacao = CalcularSeparacaoAliados();
            if (separacao.sqrMagnitude > 0.001f)
                destinoBase += separacao * 1.5f;
        }

        if (agente != null && agente.isOnNavMesh &&
            NavMesh.SamplePosition(destinoBase, out NavMeshHit hit, 3.0f, NavMesh.AllAreas))
        {
            return hit.position;
        }

        return destinoBase;
    }

    private int ObterIndiceAtivo(out int total)
    {
        int indiceEncontrado = 0;
        total = 0;

        for (int i = 0; i < InimigosAtivos.Count; i++)
        {
            InimigoPerseguidor outro = InimigosAtivos[i];
            if (outro == null || !outro.isActiveAndEnabled)
                continue;

            if (outro == this)
                indiceEncontrado = total;

            total++;
        }

        return indiceEncontrado;
    }

    private Vector3 CalcularSeparacaoAliados()
    {
        Vector3 acumulador = Vector3.zero;
        float raioSq = distanciaSeparacaoAliados * distanciaSeparacaoAliados;

        for (int i = 0; i < InimigosAtivos.Count; i++)
        {
            InimigoPerseguidor outro = InimigosAtivos[i];
            if (outro == null || outro == this || !outro.isActiveAndEnabled)
                continue;

            Vector3 diff = transform.position - outro.transform.position;
            diff.y = 0f;
            float distSq = diff.sqrMagnitude;

            if (distSq >= raioSq)
                continue;

            if (distSq < 0.0001f)
            {
                float sinal = (GetInstanceID() > outro.GetInstanceID()) ? 1f : -1f;
                diff = transform.right * sinal;
                diff.y = 0f;
                if (diff.sqrMagnitude < 0.0001f)
                    diff = Vector3.right * sinal;
                distSq = 0.01f;
            }

            float dist = Mathf.Sqrt(distSq);
            float peso = 1f - (dist / distanciaSeparacaoAliados);
            acumulador += (diff / dist) * peso;
        }

        return acumulador;
    }

    private void AplicarEmpurraoMinimoAliados()
    {
        float distMinima = Mathf.Min(1.9f, distanciaSeparacaoAliados * 0.6f);
        float distMinimaSq = distMinima * distMinima;
        Vector3 deslocamento = Vector3.zero;

        for (int i = 0; i < InimigosAtivos.Count; i++)
        {
            InimigoPerseguidor outro = InimigosAtivos[i];
            if (outro == null || outro == this || !outro.isActiveAndEnabled)
                continue;

            Vector3 diff = transform.position - outro.transform.position;
            diff.y = 0f;
            float distSq = diff.sqrMagnitude;
            if (distSq >= distMinimaSq || distSq < 0.0001f)
                continue;

            float dist = Mathf.Sqrt(distSq);
            deslocamento += (diff / dist) * ((distMinima - dist) * 0.5f);
        }

        if (deslocamento.sqrMagnitude > 0.0001f)
            MoverComColisaoCenario(Vector3.ClampMagnitude(deslocamento, 1.2f * Time.deltaTime));
    }

    private void IniciarPreparoAtaque()
    {
        if (jaAtacou || preparandoAtaque) return;

        preparandoAtaque = true;
        cronometroAtaque = tempoPreparoAtaque;

        PararMovimento();
        EncararJogador();
        DefinirVelocidadeAnimator(1f);

        if (somAtaque != null)
        {
            Vector3 posAudio = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(somAtaque, posAudio, volumeAtaque);
        }

        // Dispara uma das animações de ataque reais da besta (Attack1, Attack2, Attack3)
        if (animacoesAtaque != null && animacoesAtaque.Length > 0)
        {
            string golpeSorteado = animacoesAtaque[Random.Range(0, animacoesAtaque.Length)];
            TocarAnimacao(golpeSorteado, 0.1f);
        }
    }

    private void DesferirDanoFatal()
    {
        cronometroPosAtaque = tempoRecuperacaoAtaque;
        PararMovimento();
        EncararJogador();

        if (vidaJogador != null)
        {
            Debug.LogWarning("[InimigoPerseguidor] Ataque desferido contra o jogador!");
            vidaJogador.ReceberDano(matarInstantaneo ? 9999f : danoLetal);

            if (matarInstantaneo || vidaJogador.EstaMorto)
            {
                jaAtacou = true;
            }
            else
            {
                cronometroRecargaAtaque = intervaloEntreAtaques;
            }
        }
        else
        {
            cronometroRecargaAtaque = intervaloEntreAtaques;
        }
    }

    private void EncararJogador()
    {
        if (jogador != null)
        {
            Vector3 dir = (jogador.position - transform.position);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion rotAlvo = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotAlvo, 12f * Time.deltaTime);
            }
        }
    }

    private void PararMovimento()
    {
        if (agente != null && agente.isOnNavMesh)
        {
            agente.isStopped = true;
            agente.velocity = Vector3.zero;
        }

        DefinirVelocidadeAnimator(1f);
    }

    private float ObterDistanciaHorizontalJogador()
    {
        if (jogador == null)
            return float.PositiveInfinity;

        Vector3 diff = jogador.position - transform.position;
        diff.y = 0f;
        return diff.magnitude;
    }

    private bool JogadorDentroDoAlcanceDeImpacto()
    {
        if (jogador == null)
            return false;

        Vector3 diff = jogador.position - transform.position;
        if (Mathf.Abs(diff.y) > alturaMaximaAcerto)
            return false;

        diff.y = 0f;
        float distHorizontal = diff.magnitude;
        float alcanceMaximo = distanciaAtaque + margemImpactoAtaque;
        if (distHorizontal > alcanceMaximo)
            return false;

        // Se estiver praticamente colado, sempre acerta; caso contrário exige estar no cone frontal
        if (distHorizontal <= 1.35f)
            return true;

        Vector3 dirJogador = diff / distHorizontal;
        return Vector3.Dot(transform.forward, dirJogador) >= alinhamentoMinimoAcerto;
    }

    private void OnTriggerEnter(Collider outro)
    {
        if (jaAtacou || preparandoAtaque || cronometroEspera > 0f || cronometroRecargaAtaque > 0f || cronometroPosAtaque > 0f)
            return;

        if (outro.CompareTag("Player") || outro.gameObject == jogador?.gameObject)
        {
            IniciarPreparoAtaque();
        }
    }

    private void OnCollisionEnter(Collision col)
    {
        if (jaAtacou || preparandoAtaque || cronometroEspera > 0f || cronometroRecargaAtaque > 0f || cronometroPosAtaque > 0f)
            return;

        if (col.gameObject.CompareTag("Player") || col.gameObject == jogador?.gameObject)
        {
            IniciarPreparoAtaque();
        }
    }

    private void AtualizarVelocidadeHorizontalReal()
    {
        Vector3 posAtual = transform.position;
        Vector3 deltaXZ = posAtual - posicaoFrameAnterior;
        deltaXZ.y = 0f;

        float dt = Time.deltaTime;
        float velInstantanea = dt > 0.0001f
            ? Mathf.Min(deltaXZ.magnitude / dt, Mathf.Max(velocidadeCorrida, 5f) * 1.5f)
            : 0f;

        velocidadeRealSuavizada = Mathf.Lerp(velocidadeRealSuavizada, velInstantanea, Mathf.Clamp01(12f * dt));
        posicaoFrameAnterior = posAtual;
    }

    private void AtualizarAnimacaoLocomocao(float distanciaJogador)
    {
        bool estavaParado = animacaoAtual == animacaoIdle;
        bool estavaCorrendo = animacaoAtual == animacaoCorrer;

        float limiarIdle = estavaParado ? 0.30f : 0.18f;
        float limiarCorrida = estavaCorrendo ? (velocidadeCaminhada + 0.15f) : (velocidadeCaminhada + 0.6f);

        if (velocidadeRealSuavizada < limiarIdle)
        {
            TocarAnimacao(animacaoIdle, 0.22f);
            DefinirVelocidadeAnimator(1f);
        }
        else if (velocidadeRealSuavizada > limiarCorrida || (distanciaJogador > distanciaCorrida && velocidadeRealSuavizada > 1.2f))
        {
            TocarAnimacao(animacaoCorrer, 0.18f);
            DefinirVelocidadeAnimator(velocidadeRealSuavizada / velocidadeBaseAnimacaoCorrer, limitarLocomocao: true);
        }
        else
        {
            TocarAnimacao(animacaoAndar, 0.18f);
            DefinirVelocidadeAnimator(velocidadeRealSuavizada / velocidadeBaseAnimacaoAndar, limitarLocomocao: true);
        }
    }

    private void DefinirVelocidadeAnimator(float velocidade, bool limitarLocomocao = false)
    {
        if (animator == null)
            return;

        animator.speed = limitarLocomocao
            ? Mathf.Clamp(velocidade, velocidadeMinimaAnimator, velocidadeMaximaAnimator)
            : velocidade;
    }

    private void TocarAnimacao(string nomeAnimacao, float tempoTransicao = 0.2f)
    {
        if (animator == null || string.IsNullOrEmpty(nomeAnimacao))
            return;

        if (nomeAnimacao == animacaoIdle)
            DefinirVelocidadeAnimator(1f);

        int hash = Animator.StringToHash(nomeAnimacao);
        bool emTransicao = animator.IsInTransition(0);
        bool jaNoEstado = !emTransicao && animator.GetCurrentAnimatorStateInfo(0).shortNameHash == hash;
        bool indoParaEstado = emTransicao && animator.GetNextAnimatorStateInfo(0).shortNameHash == hash;

        if (animacaoAtual == nomeAnimacao && (jaNoEstado || indoParaEstado))
            return;

        if (animator.HasState(0, hash))
        {
            animacaoAtual = nomeAnimacao;
            animator.CrossFadeInFixedTime(hash, tempoTransicao);
        }
    }

    private void GarantirAderenciaAoSoloSeForaDoNavMesh()
    {
        if (agente == null || !agente.isOnNavMesh)
            AjustarAlturaAoSolo(instantaneo: false);
    }

    private void AjustarAlturaAoSolo(bool instantaneo)
    {
        Vector3 pos = transform.position;
        bool temTerreno = TentarAmostrarTerrenosAtivos(pos, out float yTerreno);

        float offsetOrigem = Mathf.Min(alturaOrigemRaycast, 1.5f);
        float origemY = pos.y + offsetOrigem;
        if (temTerreno)
            origemY = Mathf.Min(origemY, Mathf.Max(pos.y + 1.5f, yTerreno + 2.0f));

        Vector3 origem = new Vector3(pos.x, origemY, pos.z);
        int mascara = ~LayerMask.GetMask("Ignore Raycast");
        float alcanceRay = Mathf.Max(distanciaRaycastSolo, 100f);

        int totalHits = Physics.RaycastNonAlloc(
            origem,
            Vector3.down,
            hitsChao,
            alcanceRay,
            mascara,
            QueryTriggerInteraction.Ignore
        );

        bool encontrouPisoValido = false;
        float melhorPisoY = float.NegativeInfinity;

        for (int i = 0; i < totalHits; i++)
        {
            Collider col = hitsChao[i].collider;
            if (col == null || col.transform.IsChildOf(transform))
                continue;

            if (col.GetComponentInParent<ControleJogador>() != null ||
                col.GetComponentInParent<InimigoPerseguidor>() != null ||
                col.GetComponentInParent<NavMeshAgent>() != null ||
                col.GetComponentInParent<ItemColetavel>() != null ||
                col.GetComponentInParent<Armadilha>() != null ||
                col.GetComponentInParent<PortalProximaFase>() != null)
            {
                continue;
            }

            float hitY = hitsChao[i].point.y;

            if (temTerreno)
            {
                // Ignore roofs, canopies, or lamp posts rising above the terrain surface
                if (hitY < yTerreno - 0.5f || hitY > yTerreno + 1.2f)
                    continue;
            }
            else if (!instantaneo && hitY > pos.y + maxDegrauSubida)
            {
                continue;
            }

            if (!encontrouPisoValido || hitY > melhorPisoY)
            {
                melhorPisoY = hitY;
                encontrouPisoValido = true;
            }
        }

        float yChao;
        if (temTerreno)
        {
            yChao = encontrouPisoValido ? Mathf.Max(yTerreno, melhorPisoY) : yTerreno;
        }
        else if (encontrouPisoValido)
        {
            yChao = melhorPisoY;
        }
        else
        {
            return;
        }

        float yAlvo = yChao + offsetAlturaSolo;
        bool quedaAlta = (pos.y - yAlvo) > 3.0f;
        pos.y = (instantaneo || quedaAlta)
            ? yAlvo
            : Mathf.Lerp(pos.y, yAlvo, velocidadeAjusteSolo * Time.deltaTime);

        transform.position = pos;
    }

    private bool TentarAmostrarTerrenosAtivos(Vector3 pos, out float yTerreno)
    {
        yTerreno = float.NegativeInfinity;
        bool dentro = false;

        Terrain[] terrenos = Terrain.activeTerrains;
        if (terrenos == null)
            return false;

        for (int i = 0; i < terrenos.Length; i++)
        {
            Terrain t = terrenos[i];
            if (t == null || !t.gameObject.activeInHierarchy || t.terrainData == null)
                continue;

            Vector3 tPos = t.transform.position;
            Vector3 tSize = t.terrainData.size;
            if (pos.x < tPos.x || pos.x > tPos.x + tSize.x ||
                pos.z < tPos.z || pos.z > tPos.z + tSize.z)
            {
                continue;
            }

            float altura = t.SampleHeight(pos) + tPos.y;
            if (!dentro || altura > yTerreno)
            {
                yTerreno = altura;
                dentro = true;
            }
        }

        return dentro;
    }

    private bool EhObstaculoDeCenario(Collider col)
    {
        if (col == null || col.isTrigger || col.transform.IsChildOf(transform) || col is TerrainCollider)
            return false;

        if (col.GetComponentInParent<ControleJogador>() != null ||
            col.GetComponentInParent<InimigoPerseguidor>() != null ||
            col.GetComponentInParent<NavMeshAgent>() != null ||
            col.GetComponentInParent<ItemColetavel>() != null ||
            col.GetComponentInParent<Armadilha>() != null ||
            col.GetComponentInParent<PortalProximaFase>() != null)
        {
            return false;
        }

        return true;
    }

    private void ObterCapsulaCorpo(Vector3 posicaoBase, float raio, out Vector3 pontoInferior, out Vector3 pontoSuperior)
    {
        pontoInferior = posicaoBase + Vector3.up * (raio + 0.25f);
        pontoSuperior = posicaoBase + Vector3.up * Mathf.Max(raio + 0.35f, 1.45f);
    }

    private bool TentarDetectarObstaculo(Vector3 posicaoBase, Vector3 direcaoXZ, float distanciaMax, float raio, out RaycastHit melhorHit)
    {
        melhorHit = default;
        direcaoXZ.y = 0f;
        if (direcaoXZ.sqrMagnitude < 0.0001f)
            return false;

        direcaoXZ.Normalize();
        ObterCapsulaCorpo(posicaoBase, raio, out Vector3 p1, out Vector3 p2);

        int mascara = ~LayerMask.GetMask("Ignore Raycast");
        int totalHits = Physics.CapsuleCastNonAlloc(
            p1,
            p2,
            raio,
            direcaoXZ,
            hitsObstaculos,
            distanciaMax,
            mascara,
            QueryTriggerInteraction.Ignore
        );

        bool encontrou = false;
        float menorDistancia = float.PositiveInfinity;

        for (int i = 0; i < totalHits; i++)
        {
            RaycastHit hit = hitsObstaculos[i];
            if (!EhObstaculoDeCenario(hit.collider) || hit.normal.y > 0.65f)
                continue;

            if (hit.distance < menorDistancia)
            {
                menorDistancia = hit.distance;
                melhorHit = hit;
                encontrou = true;
            }
        }

        return encontrou;
    }

    private Vector3 CalcularDesvioObstaculos(Vector3 direcaoBase)
    {
        direcaoBase.y = 0f;
        if (direcaoBase.sqrMagnitude < 0.0001f)
            return transform.forward;

        direcaoBase.Normalize();
        float raioSonda = Mathf.Max(0.45f, raioColisaoObstaculo * 0.72f);

        bool bloqueioFrente = TentarDetectarObstaculo(
            transform.position,
            direcaoBase,
            distanciaDeteccaoObstaculo,
            raioSonda,
            out RaycastHit hitFrente
        );

        if (!bloqueioFrente)
        {
            if (tempoMemoriaLadoDesvio > 0f)
            {
                tempoMemoriaLadoDesvio -= Time.deltaTime;
                if (tempoMemoriaLadoDesvio <= 0f)
                    ladoDesvioAtual = 0;
            }

            float alcanceDiagonal = distanciaDeteccaoObstaculo * 0.60f;
            Vector3 dirDireita = Quaternion.Euler(0f, 32f, 0f) * direcaoBase;
            Vector3 dirEsquerda = Quaternion.Euler(0f, -32f, 0f) * direcaoBase;

            bool bloqDir = TentarDetectarObstaculo(transform.position, dirDireita, alcanceDiagonal, raioSonda, out RaycastHit hitDir);
            bool bloqEsq = TentarDetectarObstaculo(transform.position, dirEsquerda, alcanceDiagonal, raioSonda, out RaycastHit hitEsq);

            if (bloqDir != bloqEsq || (bloqDir && bloqEsq))
            {
                float distDir = bloqDir ? hitDir.distance : alcanceDiagonal;
                float distEsq = bloqEsq ? hitEsq.distance : alcanceDiagonal;
                float diferenca = distDir - distEsq;

                if (Mathf.Abs(diferenca) > 0.25f)
                {
                    Vector3 ladoMaisLivre = diferenca > 0f ? dirDireita : dirEsquerda;
                    float intensidade = Mathf.Clamp01(Mathf.Abs(diferenca) / alcanceDiagonal) * (pesoDesvioObstaculo * 0.35f);
                    Vector3 ajuste = direcaoBase + ladoMaisLivre * intensidade;
                    ajuste.y = 0f;
                    if (ajuste.sqrMagnitude > 0.0001f)
                        return ajuste.normalized;
                }
            }

            return direcaoBase;
        }

        float melhorScore = float.NegativeInfinity;
        float melhorAngulo = 35f;
        Vector3 melhorDir = Quaternion.Euler(0f, 35f, 0f) * direcaoBase;

        for (int i = 0; i < AngulosDesvio.Length; i++)
        {
            float angulo = AngulosDesvio[i];
            Vector3 dirCand = Quaternion.Euler(0f, angulo, 0f) * direcaoBase;

            bool bateuCand = TentarDetectarObstaculo(
                transform.position,
                dirCand,
                distanciaDeteccaoObstaculo,
                raioSonda,
                out RaycastHit hitCand
            );

            float distLivre = bateuCand ? hitCand.distance : (distanciaDeteccaoObstaculo + 1.5f);
            float penalidadeAngulo = (Mathf.Abs(angulo) / 180f) * 1.1f;
            float bonusContinuidade = (ladoDesvioAtual != 0 && Mathf.Sign(angulo) == ladoDesvioAtual) ? 0.85f : 0f;
            float score = distLivre - penalidadeAngulo + bonusContinuidade;

            if (score > melhorScore)
            {
                melhorScore = score;
                melhorAngulo = angulo;
                melhorDir = dirCand;
            }
        }

        ladoDesvioAtual = melhorAngulo >= 0f ? 1 : -1;
        tempoMemoriaLadoDesvio = 0.6f;

        Vector3 normalXZ = hitFrente.normal;
        normalXZ.y = 0f;
        Vector3 tangente = melhorDir;
        if (normalXZ.sqrMagnitude > 0.0001f)
        {
            normalXZ.Normalize();
            tangente = Vector3.Cross(Vector3.up, normalXZ);
            if (Vector3.Dot(tangente, melhorDir) < 0f)
                tangente = -tangente;
        }

        float urgencia = Mathf.Clamp01(1.15f - (hitFrente.distance / distanciaDeteccaoObstaculo));
        Vector3 direcaoCombinada =
            direcaoBase * (1f - urgencia * 0.65f) +
            melhorDir * (pesoDesvioObstaculo * 0.55f) +
            tangente * (urgencia * pesoDesvioObstaculo);
        direcaoCombinada.y = 0f;

        if (direcaoCombinada.sqrMagnitude > 0.0001f)
            return direcaoCombinada.normalized;

        melhorDir.y = 0f;
        return melhorDir.sqrMagnitude > 0.0001f ? melhorDir.normalized : direcaoBase;
    }

    private void MoverComColisaoCenario(Vector3 deslocamentoXZ)
    {
        deslocamentoXZ.y = 0f;
        if (deslocamentoXZ.sqrMagnitude < 0.000001f)
            return;

        float raioCast = Mathf.Max(0.45f, raioColisaoObstaculo - 0.12f);
        const float margem = 0.16f;
        Vector3 restante = deslocamentoXZ;

        for (int iteracao = 0; iteracao < 2; iteracao++)
        {
            float dist = restante.magnitude;
            if (dist < 0.0001f)
                break;

            Vector3 dir = restante / dist;
            if (!TentarDetectarObstaculo(transform.position, dir, dist + margem, raioCast, out RaycastHit hit))
            {
                transform.position += restante;
                break;
            }

            float avancoSeguro = Mathf.Max(0f, hit.distance - margem);
            transform.position += dir * avancoSeguro;

            Vector3 normalXZ = hit.normal;
            normalXZ.y = 0f;
            if (normalXZ.sqrMagnitude < 0.0001f)
                break;

            normalXZ.Normalize();
            float distRestante = Mathf.Max(0f, dist - avancoSeguro);
            restante = Vector3.ProjectOnPlane(dir * distRestante, normalXZ);
            restante.y = 0f;

            if (restante.sqrMagnitude < 0.00001f)
                break;
        }
    }

    private void ResolverSobreposicaoCenario()
    {
        if (colisorProprio == null)
            return;

        float raioOverlap = raioColisaoObstaculo * 0.92f;
        ObterCapsulaCorpo(transform.position, raioOverlap, out Vector3 p1, out Vector3 p2);

        int mascara = ~LayerMask.GetMask("Ignore Raycast");
        int totalOverlaps = Physics.OverlapCapsuleNonAlloc(
            p1,
            p2,
            raioOverlap,
            overlapsObstaculos,
            mascara,
            QueryTriggerInteraction.Ignore
        );

        for (int i = 0; i < totalOverlaps; i++)
        {
            Collider col = overlapsObstaculos[i];
            if (!EhObstaculoDeCenario(col))
                continue;

            if (col is MeshCollider meshCol && !meshCol.convex)
                continue;

            if (Physics.ComputePenetration(
                colisorProprio,
                transform.position,
                transform.rotation,
                col,
                col.transform.position,
                col.transform.rotation,
                out Vector3 dirSaida,
                out float distSaida))
            {
                if (dirSaida.y <= 0.65f && distSaida > 0.001f)
                {
                    dirSaida.y = 0f;
                    if (dirSaida.sqrMagnitude > 0.0001f)
                    {
                        transform.position += dirSaida.normalized * (distSaida + 0.02f);
                    }
                }
            }
        }
    }
}
