# Raiden P3.5 comparada com Genshin Impact

A Raiden já se aproxima bastante da referência em retrato. Os olhos preservam o ponto de luz, o cabelo tem mechas desenhadas, a mandíbula se separa do pescoço e a faixa da cintura distingue tecido, metal e emissão. **A maior quebra de continuidade ocorre quando a iluminação muda.** Na sombra de um objeto, o rosto continua recebendo o mesmo desenho de luz direta enquanto o corpo inteiro escurece.

Esta análise usa a versão local de 16/12/2026, incluindo as alterações ainda sem commit. A Raiden concentra os recursos da P3.5. Ayaka e Ganyu entram na avaliação da cobertura do sistema.

## O que comparar no jogo

As referências são capturas de jogadores publicadas no HoYoLAB. Pose, câmera, equipamento, horário e pós-processamento variam. Elas servem para comparar desenho, hierarquia de contraste e legibilidade. Não permitem inferir as fórmulas da HoYoverse ou medir uma porcentagem de fidelidade. A [reconstrução em Unity](../genshin-impact-character-shader-breakdown.md) serve como contexto técnico.

| Referência do jogo | Vista correspondente no Godot | O que observar |
| --- | --- | --- |
| [BunnyWifALaptop, missão da Raiden, primeira imagem](https://www.hoyolab.com/article/4407952) · [abrir imagem](https://upload-os-bbs.hoyolab.com/upload/2022/04/24/140218917/8cf0d9bd7d62cc0cb8663439e28b3212_7095012807614680989.png) | [Busto](../../screenshots/lookdev/raiden_outdoor_bust_ramp.png) e [faixa](../../screenshots/lookdev/raiden_studio_obi_ramp.png) | Desenho do nariz, reflexo na franja, argolas e emblema. Os olhos estão fechados na referência. |
| [Lacole, quinta foto](https://www.hoyolab.com/article/908319) · [abrir imagem](https://upload-os-bbs.hoyolab.com/upload/2021/09/16/119209137/14cf2b5db72baed8ec056c6da653fe54_638939429406166472.jpg) | [Contraluz](../../screenshots/lookdev/raiden_studio_back_ramp.png) | Na sombra, olhos e nariz continuam legíveis. O efeito Electro interfere na cor e no brilho da borda. |
| [Elli, primeiras duas fotos](https://www.hoyolab.com/article/17873751) · [abrir primeira imagem](https://upload-os-bbs.hoyolab.com/upload/2023/04/21/216034256/47f561f1c290e409740e8c3464bd4e37_4594757253045473343.jpg) | [Corpo inteiro](../../screenshots/lookdev/raiden_outdoor_ramp.png) | Silhueta, contraste das mangas e separação entre as áreas escuras e o céu. |
| [ErzaScarleto, Inazuma à noite](https://www.hoyolab.com/article/23760230) | [Entardecer](../../screenshots/lookdev/raiden_outdoor_sunset.png) | A noite é um cenário de teste que falta. O entardecer atual ainda tem luz direta forte. |

## Dois testes que explicam a diferença

### 1. Uma cobertura sobre a personagem

| Luz direta | Mesma câmera e luz, sob cobertura |
| --- | --- |
| ![Estúdio sem cobertura](../../screenshots/lookdev/raiden_studio_ramp.png) | ![Estúdio com cobertura](sob-cobertura.png) |

Em uma cópia do [estúdio](../../scenes/raiden_studio.tscn), acrescentei apenas um `BoxMesh` de 14 × 0,1 × 14 em (0, 2,45, 0), com `cast_shadow = 3` (somente sombra). Mantive a luz em −53° de azimute e 24° de elevação. Comparei também os closes [original](../../screenshots/lookdev/raiden_studio_face_ramp.png) e [com cobertura](rosto-sob-cobertura.png).

| Recorte do close em 1280 × 720, limites finais exclusivos | RGB médio ao sol | RGB médio sob cobertura | Pixels alterados¹ |
| --- | --- | --- | --- |
| Bochecha e nariz (695,401)–(830,456) | 222, 194, 190 | 222, 194, 190 | 0% |
| Pele abaixo da gola (650,686)–(818,717) | 233, 210, 217 | 192, 147, 150 | 100% |
| Cabelo (630,62)–(805,156) | 56, 49, 124 | 23, 16, 98 | 99,3% |
| Manga (15,562)–(346,646) | 222, 212, 250 | 137, 127, 204 | 100% |

¹ Diferença absoluta acima de 5 em algum canal de 8 bits do PNG final. Os 7.425 pixels do recorte facial foram idênticos até sem tolerância. São medições locais do Godot. A vista `dbg_cast` confirmou que a manga e o colo passaram de branco a preto, enquanto o rosto permaneceu branco.

**Causa confirmada.** O [preset facial](../../materials/presets/face.tres) usa `CastShadowStrength = 0`. Isso protege o desenho contra sombras irregulares do próprio cabelo e do nariz. No [cálculo de cast_shade](../../shaders/genshin_toon.gdshader#L533), essa proteção também elimina as sombras do cenário. A franja projetada simula o cabelo, mas não indica se o sol está bloqueado.

**Primeiro ajuste.** Testar um fator suave de visibilidade do sol na cabeça, considerando apenas o cenário. Um protótipo pode usar amostras perto da cabeça e dos ombros, excluindo a personagem e suavizando a transição no tempo. Modular a luz direta da face e a faixa de transição do pescoço, mantendo o desenho facial e a legibilidade das íris. Reativar toda a sombra geométrica no rosto traria de volta o ruído que o mapa facial evita. Validar entrando e saindo de uma sombra, inclusive com cobertura parcial.

### 2. Sol baixo e sol alto

| Elevação de 12° | Elevação de 72° |
| --- | --- |
| ![Sol baixo](sol-12.png) | ![Sol alto](sol-72.png) |

Mantive a câmera `raiden_studio_face` e o azimute de −53°. O recorte da bochecha e do nariz continuou idêntico. Na pele abaixo da gola, 73,5% dos pixels mudaram acima da mesma tolerância. A sombra da franja também se desloca, especialmente junto à sobrancelha.

O [cálculo angular](../../shaders/genshin_toon.gdshader#L464) normaliza a luz em XZ. Isso preserva a forma da sombra ao variar a altura do sol. Já a [projeção da franja](../../shaders/genshin_toon.gdshader#L494) usa a altura no referencial da cabeça e o corpo responde à normal tridimensional. Essa simplificação pode ser desejável em anime. O problema aparece quando a diferença de luminosidade entre pele do rosto e corpo chama mais atenção que a expressão.

**Segundo ajuste.** Manter o mapa horizontal como base e testar uma correção vertical de baixa intensidade nas pálpebras, sob o nariz e sob o queixo. Verificar também a mancha clara triangular abaixo do olho no [close lateral](../../screenshots/lookdev/raiden_studio_face_ramp.png), desenhada pelo [gerador do mapa](../../tools/generate_raiden_details.py#L71). Validar com luz frontal, lateral e traseira, preservando a [continuidade do pescoço](../face-neck-validation.md).

## Onde ajustar a direção de arte

| Área | Diferença observada | Experimento recomendado |
| --- | --- | --- |
| Nariz e olhos | Na missão, uma pequena forma de sombra descreve o nariz. Na foto com Electro, um ponto claro permanece na sombra. No estúdio, o brilho lateral é largo e quase some em contraluz. As íris já se leem bem. | Separar a intensidade do detalhe do nariz da iluminação difusa completa. Hoje o [brilho é multiplicado por shade](../../shaders/genshin_toon.gdshader#L743). Testar uma marca menor, preservando o brilho dos olhos. |
| Cabelo | A referência da missão mostra blocos largos interrompidos por mechas finas. Nossa faixa tem uma sequência mais regular de pequenos triângulos e uma névoa clara por baixo. | Variar a largura e os intervalos dos [traços em UV](../../tools/generate_raiden_details.py#L123). Comparar `ramp` e `nosheen` enquanto a câmera gira, mantendo a separação entre as mechas da trança. |
| Ouro e emblema | Na missão, argolas claras e relativamente uniformes destacam o centro violeta. No nosso close, cada faceta alterna entre marrom e amarelo brilhante. A diferença também depende da orientação da peça. | Isolar `nogoldfinish` e `nometal`. Reduzir primeiro o contraste entre facetas das argolas e alargar a faixa clara. Preservar o brilho estreito só em pontos de destaque. Avaliar o emblema depois disso. |
| Manga e faixa | A seda já responde à câmera, e o bordado mantém boa leitura. Em alguns ângulos há muitas variações suaves de brilho em áreas pequenas. | Comparar `nosilk` e `p34` no busto e no corpo inteiro. Simplificar apenas as regiões em que o reflexo corta o desenho do tecido. |
| Contorno e cenário | O contorno colorido separa bem a mandíbula, o cabelo e a gola no estúdio. No jardim, portal, copa e grama têm alto contraste perto da silhueta. | Manter a espessura atual como controle. Reduzir o contraste do fundo em uma cópia da cena, travar a câmera e repetir `nocomp`. Observar também o movimento a 720p e 1080p. |

## O que falta para funcionar fora do estúdio

- **Iluminação do ambiente.** O [preenchimento atual](../../shaders/genshin_toon.gdshader#L219) mistura céu e chão. As [lanternas do jardim](../../scripts/outdoor/CliffGarden.cs#L123) são geometria luminosa. Falta validar uma luz próxima, a transição exterior/interior e a noite. No shader, `ATTENUATION` alimenta o corte de sombra, e a contribuição de cada luz é somada. Antes de adicionar luzes locais, testar a queda com distância para evitar que cada fonte ilumine a personagem toda como outro sol.
- **Controle artístico por região.** Os [IDs de material](../../tools/generate_material_id.py#L49) partem de regras de cor, com ajustes específicos. As [rampas](../../tools/generate_shadow_ramps.py#L33) escolhem a cor da sombra. Falta um controle direto por texel para deslocar a fronteira luz/sombra da roupa. Testar primeiro na manga e na faixa, independentemente da máscara de brilho e da oclusão.
- **Consistência entre personagens.** [Raiden](../../looks/raiden_shogun.tres) tem mapas de detalhe, franja, cabelo, contato da roupa, acabamento e contorno sensível à luz. [Ayaka](../../looks/ayaka.tres) e [Ganyu](../../looks/ganyu.tres) usam a base comum, com configurações diferentes. Ayaka separa a íris, Ganyu agrupa olhos e rosto. Na [cena principal](../../scenes/main.tscn#L143), só a Raiden recebe o preenchimento de céu e solo. Levar primeiro a iluminação comum e o estilo de linha às outras duas, depois criar máscaras próprias para cada UV.
- **Movimento.** A pose da Raiden é fixa. Girar o modelo testa a relação entre câmera, luz e superfície. A franja e a oclusão dos acessórios e da roupa dependem da pose usada na geração dos mapas. Falta verificar mechas e roupa se movendo em relação ao corpo.

## Critério para a próxima versão

Começaria pela sombra externa na cabeça. Com a personagem passando sob uma cobertura, rosto e colo devem escurecer juntos sem apagar as íris nem criar uma linha no pescoço. Depois avaliaria nariz, mechas e ouro com a mesma câmera e em três iluminações. O ajuste do cenário pode ser feito separadamente.

A compilação .NET passou. A análise usou 171 capturas via [LookdevSweep](../../scripts/LookdevSweep.cs) no Godot 4.7 Forward+ a 1280 × 720, incluindo 30 para elevação e 6 com cobertura em uma cópia temporária. As capturas de produção do busto externo, retrato, close facial e faixa coincidiram byte a byte com as existentes no projeto. Os testes de cobertura de sombra, separação das bandas e mapa facial passaram. A regressão do estúdio passou sobre as imagens existentes. Esses testes verificam o comportamento do projeto e não medem semelhança com o jogo.
