# Documento de Design de Jogo (GDD) — O Tesouro Perdido das Terras Secas

> **Subtítulo / Versão:** Versão Arqueólogo Metamorfo  
> **Título Alternativo:** *O Segredo das Areias*  
> **Autores:** Luan Victor das Chagas Soares, Carlos Nathan, Rafael de Souza do Carmo, Flavio Gabrig, Nilson Junior

---

## Ficha Técnica

| Atributo | Especificação |
| :--- | :--- |
| **Nome do Jogo** | O Tesouro Perdido das Terras Secas (*O Segredo das Areias*) |
| **Versão do Documento** | Versão Arqueólogo Metamorfo |
| **Gênero** | Aventura, Exploração Arqueológica, Furtividade e Ficção Científica Oculta (3D em terceira pessoa) |
| **Engine** | Unity `6000.3.23f1` |
| **Pipeline Gráfico** | Universal Render Pipeline (URP `17.3.0`) |
| **Principais Pacotes** | Cinemachine (`3.1.7`), AI Navigation (`2.0.16`), Input System (`1.20.0`), uGUI (`2.0.0`) |
| **Plataformas-Alvo** | Windows (`.exe` / `StandaloneWindows64`) e Android (`.apk`, `IL2CPP` + `ARM64`, `Landscape`) |
| **Cenas Oficiais (Build Settings `0..3`)** | `0: Cena_MenuPrincipal` · `1: Cena_principal` (Fase 1) · `2: Cena_Fase2_Ruinas` (Fase 2) · `3: Cena_Fase3_Nave` (Fase 3) |
| **Cena de Desenvolvimento/Testes** | `Assets/_Project/Scenes/Cena_Coletaveis_Inventario.unity` |

---

## 1. Visão Geral e Nome do Jogo

- **Título Principal:** *O Tesouro Perdido das Terras Secas*
- **Título Alternativo:** *O Segredo das Areias*
- **Conceito Central:** Uma aventura em terceira pessoa que combina o imaginário clássico de expedições arqueológicas em regiões áridas com um mistério oculto de ficção científica. O jogador controla um alienígena metamorfo disfarçado de arqueólogo clássico em busca de artefatos valiosos e do núcleo de energia de uma nave ancestral soterrada nas dunas.

---

## 2. Tema, Cenário e Atmosfera

### Tema e Cenário
O jogo abandona os ambientes aquáticos tradicionais e transporta o jogador para uma vasta região árida, composta por:
- Desfiladeiros esculpidos pelo vento;
- Cânions profundos;
- Antigas catacumbas soterradas na terra seca.

O grande mistério da narrativa gira em torno de uma **civilização perdida** e dos destroços de uma **antiga nave espacial acidentada há séculos nas dunas** — conhecida e tratada pelos nativos e historiadores primitivos como um **"navio dos deuses"** caído na terra.

### Atmosfera
Mistério arqueológico clássico misturado com ficção científica oculta, marcado por poeira constante, calor sufocante, ruínas enigmáticas e perigos ancestrais.

---

## 3. Personagem Principal

O protagonista é um **alienígena metamorfo** infiltrado na Terra. Para camuflar sua verdadeira identidade extraterrestre e transitar livremente por sítios arqueológicos e acampamentos humanos, ele assumiu a forma física permanente de um **arqueólogo corajoso ao estilo clássico (estilo Indiana Jones)**, equipado com:
- Chapéu de aba larga;
- Jaqueta de couro desgastada;
- Ferramentas de escavação;
- Um chicote adaptado.

### Habilidade Distintiva
Utilizando sua capacidade de **mudança de forma molecular**, o protagonista pode mimetizar traços humanos para:
- Se disfarçar de rivais específicos;
- Enganar autoridades locais;
- Acessar zonas restritas e caminhos bloqueados sem levantar suspeitas.

---

## 4. Objetivo do Jogador

Explorar as profundezas das ruínas e os destroços da nave soterrada para:
1. Recuperar artefatos históricos de alto valor e relíquias raras;
2. Resgatar a tecnologia ultra-secreta escondida no coração da estrutura — o **núcleo de energia alienígena**;
3. Impedir que facções rivais ou caçadores de relíquias corruptos encontrem o núcleo antes e coloquem o segredo de sua espécie em risco.

---

## 5. Conceitos de Game Design: Framework MDA

Esta seção formaliza a relação entre regras do sistema (**Mecânica**), comportamento emergente durante a partida (**Dinâmica**) e experiência emocional entregue ao jogador (**Estética**).

### 5.1. Mecânica (*Mechanics*)
Conjunto de ações, sistemas e restrições implementados e planejados:
- **Locomoção e Câmera 3D (PC e Android):** Caminhada (`3.0 m/s`), corrida para frente (`6.0 m/s`), pulo (`1.2 m` de altura), rotação orientada à câmera Cinemachine (mouse no PC / arraste na tela no Android), joystick virtual e botões *touch* (`Prefab_ControlesMobile`), além de empurrão físico de objetos com `Rigidbody`.
- **Coleta, Cura e Inventário:** Coleta automática ao contato (moedas) ou interativa com `E` / botão *touch* (relíquias e consumíveis), armazenamento em grade de `20` slots (`Inventario.cs`), cura imediata de `+25 HP` ao pegar `Pocao_Vida` estando ferido (ou armazenamento no inventário se a vida estiver cheia) e contagem de progresso rumo à meta de relíquias (`ObjetivoReliquias.cs`).
- **Combate Ambiental, Armadilhas e Inimigo Perseguidor:** Dano por armadilhas (`Armadilha.cs`, padrão `20` de dano), perseguição via `NavMeshAgent` (com fallback com desvio de obstáculos e formação de bando) em raio de `30 m`, carência inicial de `3.5 s`, preparo de golpe (`0.6 s` de *windup* a `2.0 m`, alcance máximo `2.35 m` no cone frontal) aplicando `25` de dano por golpe, além de estado de morte e renascimento (`R` / botão mobile).
- **Progressão Multi-Fase e Áudio Completo:** Menu Principal com acesso direto às 3 fases jogáveis, transição no percurso via `PortalProximaFase` (com feixe sinalizador), `TelaVitoriaUI` ao concluir a Fase 3 e 3 camadas de áudio (trilha de fundo em loop, passos/aterrissagem sincronizados e efeitos sonoros contextuais).

### 5.2. Dinâmica (*Dynamics*)
Comportamentos emergentes produzidos pela interação das mecânicas durante o jogo:
- **Gestão de Risco vs. Recompensa:** Para alcançar relíquias em áreas vigiadas, o jogador precisa decidir entre atrair e contornar o inimigo perseguidor ou avançar rapidamente usando a corrida.
- **Leitura de *Windup* e Esquiva:** Como o perseguidor sinaliza o ataque durante `0.6 s` antes do impacto no cone frontal (`2.35 m`) e alterna entre caminhada (`<= 8 m`) e corrida (`> 8 m`), cria-se uma dinâmica de posicionamento, esquiva lateral e fuga reativa.
- **Gestão de Sobrevivência e Recursos:** Ao sofrer dano em armadilhas (`20`) ou golpes da besta (`25`), o jogador pode coletar `Pocao_Vida` para cura imediata ou abrir o inventário (`I`) para consumir poções guardadas quando a vida estava cheia.
- **Exploração Orientada por Feedback:** Contadores no HUD, avisos contextuais de coleta e notificações temporárias guiam a navegação pelo mapa sem interromper o ritmo.

### 5.3. Estética (*Aesthetics*)
Sensações principais que o protótipo busca despertar no jogador:
- **Descoberta:** Exploração de uma região árida hostil em busca de relíquias antigas e do segredo por trás do "navio dos deuses".
- **Desafio:** Superação de armadilhas mecânicas, rotas perigosas e da perseguição implacável da criatura guardiã.
- **Fantasia / Narrativa:** Assumir o papel de um arqueólogo clássico que, nos bastidores, é um infiltrado extraterrestre protegendo a tecnologia de sua espécie.
- **Tensão:** Pressão constante causada pela letalidade do perseguidor, pelo calor/cenário desértico e pela necessidade de cumprir a meta de relíquias sem sucumbir.

---

## 6. Regras do Protótipo

1. **Saúde Inicial e Dano:** O jogador inicia cada fase (e cada renascimento) com `100` pontos de vida (`VidaPersonagem.cs`). Armadilhas aplicam `20` de dano por padrão ao entrar no gatilho (podendo se autodestruir se `destruirAoTocar` estiver ativo).
2. **Coleta de Itens:**
   - **Moedas (`Moeda_Ouro`):** Coletadas automaticamente ao tocar no colisor *trigger* do objeto;
   - **Relíquias (`Reliquia_Inca`) e Consumíveis (`Pocao_Vida`):** Exigem proximidade e pressionamento da tecla `E`. Ao concluir a coleta total, o objeto é removido da cena.
3. **Uso do Inventário e Cura:** O inventário comporta até `20` slots (`I` abre/fecha; `Esc` fecha). Coletar `Pocao_Vida` estando ferido cura `+25` pontos de vida na hora; com vida cheia (`100%`), a poção é guardada no inventário para ser usada clicando no slot quando necessário (uso bloqueado com vida cheia ou morto).
4. **Comportamento do Inimigo Perseguidor:**
   - Aguarda `3.5 s` no início da partida (e `2.5 s` de trégua após o respawn do jogador) antes de iniciar perseguição;
   - Detecta e persegue o jogador até `30 m` (`2.5 m/s` andando até `8 m`; `5.0 m/s` correndo acima de `8 m`), desviando de obstáculos do cenário e mantendo formação separada em bando;
   - Ao entrar na distância de ataque (`2.0 m`), inicia preparo de `0.6 s` executando animação (`Attack1`, `Attack2` ou `Attack3`). Se o jogador permanecer dentro de `2.35 m` à frente da criatura ao fim do preparo, sofre `25` pontos de dano (4 golpes para eliminar um jogador com vida cheia), seguido de recarga de `1.8 s`.
5. **Derrota e Renascimento (Respawn):** Ao atingir `0` de vida, os controles de locomoção são bloqueados, o HUD exibe a mensagem de eliminação e o jogador pode pressionar `R` (ou o botão mobile `RENASCER`) para renascer com vida cheia.
6. **Condição de Vitória / Avanço de Fase:** Coletar a quantidade-alvo de relíquias definida em `ObjetivoReliquias.cs` (padrão `5` relíquias) e cruzar o `PortalProximaFase` para avançar da Fase 1 → Fase 2 → Fase 3; ao concluir a Fase 3, exibe a `TelaVitoriaUI` com opções de jogar novamente ou voltar ao Menu Principal.

---

## 7. Loop de Gameplay (*Core Loop*)

O ciclo central de jogabilidade repete-se em escalas micro (encontros e coleta) e macro (progressão entre fases):

```mermaid
flowchart LR
    Explorar["1. Explorar Terreno Árido e Ruínas"] --> Ameacas["2. Detectar e Evitar Armadilhas / Inimigo"]
    Ameacas --> Coletar["3. Coletar Moedas, Poções e Relíquias"]
    Coletar --> Gerenciar["4. Gerenciar Vida e Inventário (I)"]
    Gerenciar -->|"Vida = 0 (Morte / Respawn R)"| Explorar
    Gerenciar -->|"Meta de Relíquias Atingida"| Avancar["5. Avançar no Percurso / Próxima Fase"]
    Avancar --> Explorar
```

1. **Explorar:** Percorrer o cenário árido e as ruínas observando trilhas de moedas e pontos de interesse;
2. **Detectar e Evitar Ameaças:** Desviar de armadilhas de piso e gerenciar a distância do inimigo perseguidor aproveitando o tempo de preparo do golpe;
3. **Coletar:** Acumular moedas de ouro, recuperar poções de cura e resgatar relíquias antigas (`E`);
4. **Gerenciar Recursos:** Abrir o inventário (`I`) para restaurar vida quando ferido ou reiniciar o embate com `R` em caso de eliminação;
5. **Avançar:** Cumprir a meta de relíquias (`ObjetivoReliquias`) e progredir pelo percurso até a próxima fase ou objetivo final.

---

## 8. Obstáculos e Desafios (Visão Conceitual)

Os desafios do projeto completo dividem-se em três pilares principais:

### 8.1. Ambiente — Perigos Naturais
- Calor extremo e risco de desidratação;
- Tempestades de areia impiedosas;
- Cavernas subterrâneas altamente instáveis, com risco iminente de desmoronamento.

### 8.2. Ameaças — Fauna e Rivais
- Animais peçonhentos do deserto (como serpentes e escorpiões);
- Armadilhas ancestrais mecânicas espalhadas pelas ruínas;
- Mercenários humanos à espreita em busca dos mesmos tesouros.

### 8.3. Complexidade — Mecânica e Destroços
- Destroços metálicos emperrados por séculos de acúmulo de areia;
- Portas trancadas por enigmas lógicos;
- Necessidade constante de gerenciar o uso da metamorfose para evitar esgotamento energético ou exposições acidentais da forma alienígena.

---

## 9. Mecânicas e Ações do Jogador (*O Que o Jogador Poderá Fazer*)

De acordo com a especificação conceitual, a experiência completa contempla sete frentes de interação:
1. **Locomoção e Exploração:** Explorar o deserto implacável, cânions profundos e ruínas subterrâneas a pé ou utilizando veículos de época adaptados.
2. **Escavação e Travessia:** Escavar locais soterrados, escalar paredões rochosos e utilizar ferramentas de precisão arqueológica.
3. **Investigação e Enigmas:** Decifrar hieróglifos, inscrições antigas e pistas deixadas por civilizações extintas.
4. **Coleta e Progressão:** Coletar tesouros valiosos, relíquias raras e artefatos de valor inestimável.
5. **Metamorfose Estratégica:** Utilizar a habilidade de metamorfose para se disfarçar de rivais específicos ou abrir caminhos bloqueados.
6. **Furtividade e Agilidade:** Evitar armadilhas mortais e criaturas hostis através de furtividade e agilidade.
7. **Infiltração Final:** Infiltrar-se no núcleo dos destroços para recuperar a tecnologia secreta de sua raça.

---

## 10. Estado Atual do Protótipo vs. Roadmap

As listas abaixo documentam o que já está implementado na base técnica atual em `Assets/_Project/` em comparação ao restante previsto para o projeto e avaliação.

### 10.1. Implementado no Protótipo Unity (Entrega P2)
- **Menu Principal, 3 Fases Jogáveis e Transição (`MenuPrincipalController.cs`, `PortalProximaFase.cs`, `TelaVitoriaUI.cs`):** `Cena_MenuPrincipal.unity` com botões *Jogar*, *Selecionar Fase* (acesso direto às Fases 1, 2 e 3) e *Sair*; 3 fases em regiões distintas do mapa desértico (`Cena_principal.unity`, `Cena_Fase2_Ruinas.unity` e `Cena_Fase3_Nave.unity`) registradas na ordem `0..3` no `EditorBuildSettings.asset`, portais com feixe luminoso e Tela de Vitória na Fase 3.
- **Movimentação em Terceira Pessoa e Controles Mobile (`ControleJogador.cs`, `InputMobileBridge.cs`, `JoystickVirtualUI.cs`, `AreaToqueCameraMobile.cs`, `ControladorControlesMobile.cs`):** Caminhada (`3.0`), corrida (`6.0`), pulo (`1.2`), rotação orientada à câmera Cinemachine, animações Mixamo (`Ch18_nonPBR` com `Locomocao`, `Corrida` e `Jump`), passos e aterrissagem sincronizados, empurrão físico e interface *touch* Android (`Prefab_ControlesMobile`) com detecção automática de dispositivo móvel e simulação via `[F9]`.
- **Sistema de Vida, Morte e Respawn (`VidaPersonagem.cs`, `HUDVida.cs`):** Controle de vida máxima (`100`), dano, cura, barra de vida desacoplada por eventos, sons de dano/cura/morte, tela de eliminação e renascimento via `R` ou botão mobile.
- **Armadilhas e Inimigo Perseguidor (`Armadilha.cs`, `InimigoPerseguidor.cs`):** Armadilhas de piso (`20` de dano) e besta perseguidora (`SciFi Beast06 Bull`) com `NavMeshAgent` + fallback multi-terreno, desvio proativo e bloqueio físico contra obstáculos do cenário, formação de bando com separação Boids, sincronização de velocidade de passada (*Stride Matching*), *windup* de `0.6 s` a `2.0 m` e dano calibrado de `25` por golpe.
- **Inventário, Itens e Coletáveis (`Inventario.cs`, `ItemDados.cs`, `ItemColetavel.cs`, `HUDInventario.cs`, `InventarioUI.cs`, `ObjetivoReliquias.cs`):** Inventário de `20` slots, `Moeda_Ouro` (coleta automática), `Reliquia_Inca` (coleta interativa + meta de fase) e `Pocao_Vida` (cura imediata `+25 HP` quando ferido ou armazenamento no inventário quando com vida cheia).
- **3 Camadas de Áudio e Prefabs Modulares:** Música de fundo em loop (`Prefab_MusicaFundo` — `Desert Music Pack`), 8 variações de passos na areia + aterrissagem e SFX contextuais em `Assets/_Project/Audio/SFX/`, além dos prefabs padronizados (`Prefab_Jogador`, `Prefab_HUD_Sistema`, `Prefab_Camera`, `Prefab_ControlesMobile`, `Prefab_PortalProximaFase`, `Prefab_TelaVitoria`, `Prefab_Inimigo_Beast`).
- **Ferramentas de Editor e Qualidade (`Assets/_Project/Scripts/Editor/`):** Utilitários de geração, organização Sortify, assentamento no solo, auditoria automatizada (`AuditorQualidadeP2.cs` — `36` prefabs/assets distintos, `0` referências *Missing*) e otimização dedicada para `.apk` (`OtimizadorBuildAndroid.cs`).

### 10.2. Roadmap Futuro (Expansão Pós-Protótipo)
- **Expansão Conceitual do GDD:** Sistema de metamorfose molecular (energia/disfarces/exposição), veículos de época adaptados, escavação/escalada/chicote, decifração de hieróglifos, sobrevivência climática (calor, tempestades, desmoronamentos), fauna do deserto e mercenários humanos.

---

## 11. Controles do Protótipo

### 11.1. PC (Teclado e Mouse)

| Entrada | Ação | Script Responsável |
| :--- | :--- | :--- |
| `W` / `A` / `S` / `D` ou Setas | Mover personagem | `ControleJogador.cs` |
| `Mouse` | Controlar direção da câmera | Câmera / Cinemachine |
| `Left Shift` (segurar + mover para frente) | Correr | `ControleJogador.cs` |
| `Espaço` | Pular | `ControleJogador.cs` |
| `E` | Coletar relíquias e consumíveis no alcance | `ItemColetavel.cs` |
| `I` | Abrir / fechar painel do inventário | `InventarioUI.cs` |
| `Esc` | Fechar painel do inventário (quando aberto) | `InventarioUI.cs` |
| `R` | Renascer com vida cheia quando eliminado | `VidaPersonagem.cs` |
| Clique no slot do inventário | Visualizar detalhes / usar consumível (`Pocao_Vida`) | `InventarioUI.cs` / `SlotUI.cs` |

### 11.2. Android (Tela de Toque — `Prefab_ControlesMobile`)

| Entrada Touch | Ação | Script Responsável |
| :--- | :--- | :--- |
| **Joystick Virtual** (canto inferior esquerdo) | Mover personagem | `JoystickVirtualUI.cs` / `InputMobileBridge.cs` |
| **Arraste na metade direita da tela** | Rotacionar câmera orbital | `AreaToqueCameraMobile.cs` |
| Botão **PULAR** | Pular | `ControladorControlesMobile.cs` |
| Botão **CORRER** | Alternar corrida | `ControladorControlesMobile.cs` |
| Botão **PEGAR** *(contextual)* | Coletar relíquias / poções no alcance | `ControladorControlesMobile.cs` / `ItemColetavel.cs` |
| Botão **INVENTÁRIO** | Abrir / fechar inventário (e tocar no slot para usar poção) | `ControladorControlesMobile.cs` / `InventarioUI.cs` |
| Botão **RENASCER** *(exibido ao morrer)* | Renascer com vida cheia | `ControladorControlesMobile.cs` / `VidaPersonagem.cs` |
