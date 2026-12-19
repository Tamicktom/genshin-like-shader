# Referências do shader

Use este índice para localizar a fonte de uma comparação e entender o que ela permite concluir. O [registro de decisões](decisions.md) explica como aplicamos essas observações no Godot. O [README](../README.md) reúne controles, capturas e comandos de reprodução.

## Butteruni e a sombra facial

**Fonte da P4.3.3.** O [artigo de Butteruni sobre a renderização de Genshin Impact](https://butteruni.github.io/2026/09/27/genshin-rendering-analysis/) inclui um simulador WebGL da Sandrone. A [seção sobre o limiar do mapa facial](https://butteruni.github.io/2026/09/27/genshin-rendering-analysis/#光向怎样决定-sdf-的比较阈值) mostra como a direção da luz se relaciona com os valores gravados na textura.

### Como explorar o simulador

| Controle | Uso |
| --- | --- |
| 着色 | Exibe o resultado iluminado e habilita o controle de luz. |
| 底色 / 法线 | Mostra a cor base ou as normais. A cor base ajuda a identificar detalhes já pintados no nariz. |
| 面部 / 眼部 | Enquadra o rosto ou aproxima a região dos olhos. |
| 主光方向 | Move a luz principal. Com a câmera frontal, 0° ilumina de frente, +90° pela direita da tela e −90° pela esquerda. |
| 描边 / 局部遮蔽 / 后处理 | Liga ou desliga contorno, oclusão local e pós-processamento, respectivamente. |

Para comparar, mantenha a câmera frontal e varie apenas a luz. Em **67°**, observe a pequena sombra no nariz e a bochecha ainda clara. Em **90°**, compare a área sob o olho com a parte inferior da mesma bochecha. Em **115°**, veja até onde a sombra avançou no lado oposto.

### O que o código do simulador confirma

- O [controle de luz](https://butteruni.github.io/peanut/viewer.js) altera o azimute. O [renderizador](https://butteruni.github.io/peanut/renderer.js) obtém a elevação dos dados da personagem. Na versão consultada para a P4.3.3, a elevação era de aproximadamente 35°.
- A função `faceBand` do [shader WebGL](https://butteruni.github.io/peanut/shaders.js) usa a direção horizontal da luz, combina os canais vermelho e alfa do mapa e compara o valor local com `clamp((1 − cos θ) / 2, 0.03, 0.97)`. Uma curva logística de inclinação 100 suaviza a borda. Cada ponto do rosto pode cruzar o limiar em um ângulo diferente.
- O artigo descreve a análise do jogo e o código mostra a implementação do simulador. Os detalhes diferem, inclusive no espelhamento horizontal. Para reproduzir o comportamento do controle interativo, usamos o código do simulador como referência.

**Limite da comparação.** Os ângulos de transição da Sandrone foram estimados em pontos da superfície. O desenho depende do mapa e das proporções de cada rosto. Ainda faltam medições equivalentes da Raiden dentro do jogo. Consulte a [decisão da P4.3.3](decisions.md#p433) para ver a adaptação e as medições locais.

## Paralaxe dos olhos

- Na [seção sobre a profundidade da íris](https://butteruni.github.io/2026/09/27/genshin-rendering-analysis/#先求视线在虹膜里的落点), Butteruni descreve como a direção de observação altera o ponto de leitura da íris e desloca os padrões sobrepostos em proporções diferentes. No simulador, selecione **眼部** e arraste a câmera com a luz parada. A engrenagem faz parte do desenho da Sandrone. O que aproveitamos na [P4.4](decisions.md#p44) foi o movimento relativo entre planos.
- A [referência de shaders espaciais do Godot](https://docs.godotengine.org/en/stable/tutorials/shaders/shader_reference/spatial_shader.html#vertex-built-ins) distingue a câmera principal do ponto de vista de cada passe. Usamos `MAIN_CAM_INV_VIEW_MATRIX` para que o deslocamento acompanhe a câmera mesmo durante a renderização de sombras. A documentação define as matrizes. As distâncias de deslocamento são ajustes locais.
- A inspeção do [modelo fornecido](../assets/raiden-shogun/source/raiden_shogun%202.glb) identificou no material `material_4` quatro partes desconectadas por olho. O disco tem 41 vértices, a pupila tem 21 e cada reflexo tem 19. O [teste local](../tools/check_eye_parallax.py) compara posição e área projetadas no Godot. A validação cobre a pose e o atlas atuais da Raiden.

## Capturas da Raiden no jogo

As publicações do HoYoLAB abaixo embasaram a [análise visual da P3.5](analise-p35/README.md), que identifica as imagens específicas e as vistas correspondentes no Godot.

| Origem | O que comparar | Limite |
| --- | --- | --- |
| [BunnyWifALaptop, missão da Raiden](https://www.hoyolab.com/article/4407952) | Sombra do nariz, franja, argolas e emblema | Os olhos estão fechados. |
| [Lacole, quinta foto](https://www.hoyolab.com/article/908319) | Leitura dos olhos e do nariz em contraluz | O efeito Electro altera a cor e o brilho da borda. |
| [Elli, duas primeiras fotos](https://www.hoyolab.com/article/17873751) | Silhueta e contraste entre as mangas e o céu | Câmera e cenário diferem do estúdio. |
| [ErzaScarleto, Inazuma à noite](https://www.hoyolab.com/article/23760230) | Contraste noturno e relação entre personagem e ambiente | A exposição e a contribuição de cada luz são desconhecidas. |

Essas capturas ajudam a avaliar [materiais](decisions.md#materiais) e [iluminação](decisions.md#ambiente). A direção exata da luz e as fórmulas do jogo permanecem indeterminadas.

## Estudos em Unity URP

- [Adrian Mendez, Genshin Impact Character Shader Breakdown](https://www.artstation.com/artwork/wJZ4Gg) apresenta uma reconstrução em Unity. A [versão local](genshin-impact-character-shader-breakdown.md) e a [comparação com Godot](shader-comparison-with-genshin-breakdown.md) ajudam a localizar os estudos de rampa, cabelo, metal, sombra facial e contorno. A comparação retrata uma etapa anterior do projeto.
- O [estudo de divergências](urp-reference-divergence/README.md) compara o projeto à amostra mínima `URPSimpleGenshinShaders`. A [metodologia](urp-reference-divergence/01-reference-baseline.md) delimita o escopo da amostra. Ela ajuda a investigar a direção da luz e a leitura do mapa facial. Recursos ausentes na amostra podem continuar úteis no Godot. Veja as [decisões de base](decisions.md#base).

## Evidências locais

| Investigação | Evidência que vale preservar | Decisão relacionada |
| --- | --- | --- |
| [Cobertura e altura do sol na P3.5](analise-p35/README.md) | Sob cobertura, os 7.425 pixels do recorte facial ficaram idênticos enquanto a roupa escureceu. A mudança de elevação também deixou o recorte inalterado. | [Visibilidade do sol e relevo](decisions.md#relevo) |
| [Continuidade entre rosto e pescoço](face-neck-validation.md) | Registra seleção de malha, pose, escala, projeção e comparação com a mistura desligada. | [Transição no pescoço](decisions.md#pescoco) |
| [Varreduras faciais no estúdio](../README.md#raidens-angular-facial-shadow-p433) | As capturas mostram o resultado final. O [teste de ângulos](../tools/check_face_bands.py) mede o sinal de luz em regiões fixas. | [Sombra angular](decisions.md#p433) |

Ao incluir uma fonte, registre a autoria ou origem, o link direto, a seção útil, a observação que influenciou o trabalho e os limites da evidência. Vincule a decisão correspondente quando houver.
