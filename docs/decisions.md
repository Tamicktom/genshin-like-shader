# Decisões técnicas e artísticas do shader

Este registro reúne as escolhas que explicam o comportamento atual e as alternativas que ainda aparecem nas comparações. Consulte as [referências](references.md) para avaliar as fontes e o [README](../README.md) para reproduzir os testes.

O [plano de refatoração](genshin-like-refactor-plan.md#decision-log) preserva o histórico inicial. Algumas decisões daquele plano mudaram. Por exemplo, hoje usamos testes numéricos junto das capturas e a Raiden tem um mapa angular próprio.

## P4.4

**Paralaxe dos olhos · Ativa apenas no slot Iris da Raiden.** Na P4.3.3, a profundidade entre pupila e reflexos dependia da geometria original. Para acentuar o movimento relativo observado no [estudo de Butteruni](references.md#paralaxe-dos-olhos), usamos as quatro partes que já existem em cada olho. Isso preserva a pintura da Raiden e dispensa novas texturas.

O [shader](../shaders/genshin_toon.gdshader) identifica as partes pelas ilhas UV do atlas de 1024 pixels. A pupila se desloca em direção ao observador no plano da íris e os dois reflexos se deslocam no sentido contrário, com amplitudes distintas. O disco permanece fixo. O primeiro teste usou um plano comum à cabeça e ocultou parte da pupila distante a −45°. Ajustamos um plano por olho e reduzimos o deslocamento perto do perfil para manter os reflexos dentro do disco.

No [teste do estúdio](../tools/check_eye_parallax.py), com a câmera a +45°, a pupila do olho mais próximo avançou cerca de 7,5 pixels para a direita e o centro dos dois reflexos recuou 6,6 pixels em relação à P4.3.3. A câmera frontal praticamente não mudou. A +25°, trocar apenas a direção do sol preservou as máscaras de pupila e reflexos. Os [comandos e capturas](../README.md#raidens-eye-parallax-p44) usam 1280 × 720.

Os valores medidos descrevem o nosso close. A profundidade é uma escolha artística. A calibração pressupõe escala uniforme, pose estática e a mesma distribuição de vértices e UVs. Ao mudar o modelo, rever as regiões de `eye_depth`, os planos e o enquadramento antes de habilitar `EyeParallax`. A pose animada e o movimento independente dos olhos permanecem sem validação.

## P4.3.3

**Sombra angular da Raiden · Em uso no estúdio, no jardim e na cena principal.**

**Problema.** Na P4.3.2, com luz a 67°, a sombra já avançava até perto do nariz. Entre 80° e 100°, o contorno ficava praticamente imóvel. A bochecha inferior e a região sob o olho escureciam juntas. A [referência de Butteruni](references.md#butteruni-e-a-sombra-facial) mostrou que essas regiões podem mudar em momentos diferentes.

**Escolha.** Cada ponto recebe um ângulo de transição no [gerador da Raiden](../tools/generate_raiden_details.py), na função `angular_threshold()`. O canal alfa disponível em [raiden_face_light.png](../looks/details/raiden_face_light.png) armazena o limiar convertido para cosseno. Isso mantém os canais RGB anteriores e evita outra textura. Os canais vermelho e alfa do simulador foram uma referência para entender o cálculo. O mapa local foi desenhado para as UVs da Raiden.

O [shader](../shaders/genshin_toon.gdshader) espelha a leitura conforme o lado da luz e calcula `clamp((1 − dot_f) / 2, 0.03, 0.97)` a partir da direção horizontal da cabeça. Aplica uma curva logística de inclinação 100 à diferença entre mapa e limiar. A mesma diferença orienta a rampa. A projeção no pescoço usa a mesma leitura. A elevação continua agindo sob o nariz e no queixo.

**Por que abandonar o intervalo fixo.** Adiar toda a sombra também atrasaria a pequena sombra do nariz. Um limiar por região permite manter a luz sob o olho depois que o maxilar escurece. A divisão vertical ainda pode aparecer na parte inferior do rosto.

### Evidência e limites

Com câmera frontal, elevação de 35° e resolução de 1280 × 720, medimos o primeiro ângulo em que a média do canal verde da vista `shade` caiu abaixo de 188 em cada recorte de 7 × 7 pixels. Esse valor representa aproximadamente meia luz linear na saída sRGB.

| Região | Referência estimada na Sandrone | Raiden P4.3.3 no Godot |
| --- | ---: | ---: |
| Bochecha inferior | 77° | 78° |
| Ao lado do nariz | 84° | 86° |
| Sob o olho | 100° | 98° |
| Bochecha oposta | 105° | 106° |

O [teste de regressão](../tools/check_face_bands.py) aceita até 3° de diferença por ponto e verifica se a luz volta a aparecer durante o avanço da sombra. Essa tolerância é do projeto. Uma troca de modelo, pose, câmera ou resolução exige conferir os recortes antes de interpretar os números.

- A série `raiden_studio_angle_*` percorre 55° a 125° em passos de 1°. Valores positivos iluminam a direita da imagem frontal. A série anterior `raiden_studio_turn_*` usa 24° de elevação e sinal oposto.
- Para reproduzir, use as [capturas comparativas e os comandos do estúdio](../README.md#raidens-angular-facial-shadow-p433). A tecla **vírgula** alterna com a P4.3.2. As variantes `p432` e `shade_p432` preservam a comparação.
- Na validação da P4.3.3, os 34 casos de continuidade passaram. Quatro capturas históricas de Ganyu e Ayaka divergiram na comparação pixel a pixel. Renderizar a P4.3.2 e a P4.3.3 na mesma máquina produziu imagens idênticas nos quatro casos. A causa da diferença histórica ficou em aberto.

### Como chegamos aqui

| Etapa | Escolha e motivo | Situação atual |
| --- | --- | --- |
| P4.3.1 | Manter o corte central entre 80° e 100° e inverter a leitura na contraluz estabilizou o desenho lateral. | O intervalo fixo foi substituído na [P4.3.3](#p433). A variante `p431` preserva o desenho anterior. |
| P4.3.2 | Suavizar os arcos da bochecha evitou repetir a forma do nariz ao longo da sombra. Removemos o ponto especular adicional porque o albedo já traz um brilho pintado. | A P4.3.3 preserva a remoção do brilho extra. O arco antigo continua em `p432`. O [teste de relevo](../tools/check_face_relief.py) separa a marca pintada da resposta especular. |

<a id="relevo"></a>
## P3.6 e P3.7 — Visibilidade do sol e relevo

**Em uso na Raiden.** Os [experimentos da P3.5](analise-p35/README.md) mostraram que bloquear a sombra geométrica do próprio rosto também impedia a resposta a um teto. Reativar todas as sombras traria de volta os recortes irregulares do cabelo e do nariz.

Na P3.6, o [HeadSunProbe](../scripts/HeadSunProbe.cs) passou a estimar a cobertura da cabeça com 21 segmentos contra o cenário, excluindo personagens. A área de transição no pescoço acompanha essa cobertura. O método pressupõe um sol direcional e tem limitações com recortes alfa, deformações e instâncias. Verifique com o [teste de cobertura](../tools/check_head_shadow.py).

Na P3.7, preservamos a direção horizontal para as bochechas e usamos a elevação para aprofundar a sombra sob a ponta do nariz e estender o contato no queixo. A P4.3.2 retirou o brilho especular adicional. Na P4.3.3 aproximamos a sombra móvel da ponta para preservar a resposta a 12°, 42° e 72°. Consulte o [teste de relevo](../tools/check_face_relief.py).

<a id="pescoco"></a>
## Continuidade entre rosto e pescoço

**Em uso na Raiden, Ganyu e Ayaka.** A iluminação facial e a iluminação do corpo divergiam na mandíbula. Projetamos as UVs faciais no alto do pescoço e misturamos a sombra, a rampa e a contribuição do cenário até voltar ao material do corpo. Isso preserva o albedo e limita a alteração à região da emenda.

O cálculo da Ayaka considera os ossos e a pose importada do GLB. O mapa do rosto vem do FBX. A Ganyu usa a malha rígida na importação atual. Mudanças de pose, escala ou UVs exigem revalidar a projeção. A [investigação da emenda](face-neck-validation.md) reúne causas, imagens, testes e limites.

<a id="ambiente"></a>
## P4.0 a P4.3 — Iluminação e ambiente

| Etapa e escopo | Decisão e motivo | Como conferir |
| --- | --- | --- |
| P4.0 · Estúdio e jardim | Reservamos as faixas de sombra e os reflexos para a luz direcional. As lanternas acrescentam luz difusa contínua, com resposta comum no rosto e pescoço, para preservar o desenho ao entrar em ambientes internos. | [Teste de ambiente](../tools/check_environment.py) e vista 26. |
| P4.1 · Cor | A correção atua em HDR depois dos contornos e antes do brilho. A máscara protege a personagem da vinheta e da perspectiva aérea. As vistas de diagnóstico ignoram a correção para preservar as medições. | [Teste de cor](../tools/check_color_grade.py) e tecla **G**. |
| P4.2 · Sombras locais | A lanterna projeta a sombra da personagem no ambiente. Uma luz correspondente ilumina a personagem sem projetar sombras sobre a franja e o rosto. O contato sob os pés tem controle independente. | [Teste de sombras e contato](../tools/check_ground_shadows.py), teclas **S** e **A**. |
| P4.3 · Luz indireta | Estimamos a luz refletida com cores das superfícies, altura e orientação. A aproximação pressupõe o piso em Y = 0 e as superfícies conhecidas das prévias. Na cena principal, a intensidade começa em zero. | [Teste de luz indireta](../tools/check_indirect_light.py), vista 27 e tecla **Q**. |

<a id="materiais"></a>
## Materiais e contornos da Raiden

- **P3.1 a P3.3.** A projeção da franja acompanha a direção da luz. Mapas de contato do cabelo e da roupa preservam detalhes entre mechas e dobras. Os mapas dependem da pose e das UVs fornecidas. Consulte os [testes do estúdio](../tools/check_raiden_studio.py).
- **P3.4.** A malha expandida controla a silhueta e a espessura das linhas. O compositor usa a máscara da personagem para tratar os contatos e reduzir traços duplicados. As variantes `nohull` e `nocomp` isolam cada contribuição. Veja o [estudo de contornos](urp-reference-divergence/04-outline-and-post-process-divergences.md).
- **P3.5, P3.8 e P3.9.** As máscaras de acabamento separam seda, tecido fosco e ouro. O mapa de dobras desloca o limiar difuso sem mudar a emissão. Os reflexos de ouro combinam uma resposta ampla com um brilho estreito para reduzir o contraste entre facetas. Confira os testes de [tecido](../tools/check_cloth_shadow.py) e [reflexos](../tools/check_reflections.py).

<a id="base"></a>
## Base do projeto

**Materiais configuráveis por personagem.** Os recursos de aparência e os slots selecionam mapas e materiais. Os presets agrupam parâmetros de iluminação compartilhados. Isso permite testar uma mudança na Raiden sem presumir que as UVs da Ganyu e da Ayaka sejam equivalentes. Consulte [CharacterLook](../scripts/resources/CharacterLook.cs), [ApplyCharacterLook](../scripts/ApplyCharacterLook.cs) e os [estudos em URP](references.md#estudos-em-unity-urp).

**Validação visual e numérica.** Comparamos a imagem final e as vistas de diagnóstico com câmera, pose e luz controladas pelo [LookdevSweep](../scripts/LookdevSweep.cs). Um enquadramento de corpo inteiro pode ocultar uma diferença de poucos pixels no rosto. Por isso os testes faciais usam closes. Os [procedimentos de captura](../AGENTS.md#lookdev-sweeps) explicam como repetir as comparações.

## Como registrar a próxima decisão

Identifique a etapa, o escopo e o estado da escolha. Descreva o problema observado, o motivo da solução e as alternativas consideradas. Vincule a fonte, a implementação e a forma de verificar o resultado. Registre incertezas e limites. Se outra decisão substituir a anterior, preserve o histórico e acrescente um link para a nova entrada.
