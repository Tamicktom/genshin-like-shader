# Continuidade rosto/pescoço: Ganyu e Ayaka

Implementação e validação em 2026-11-02, Godot 4.7 stable mono, Vulkan Forward+,
Intel Arc B580, DISPLAY=:0. A árvore inicial já continha a correção aceita da
Raiden e muitas alterações de lookdev não commitadas. Nenhum reset, commit,
push, PR ou publicação foi feito.

## Causa e correção

**Ganyu:** Face usava o mapa facial, enquanto o pescoço de Body usava N·L,
rampa de corpo e sombras projetadas até a mandíbula. A importação FBX atual
é rígida: posições transformadas e posições avaliadas coincidem. O bake antigo
selecionava a superfície por triângulos, escolhendo Face_Eye_0 (1.510 triângulos,
881 vértices), que não toca o pescoço. A seleção agora acompanha o binder por
vértices: Face_0 (918 vértices, 1.506 triângulos), com 25 vértices compartilhados
com Body e 24 segmentos de emenda. A máscara considera todas as superfícies
Body_Diffuse (Body_1 e Body_2); só o alto do pescoço recebe peso.

**Ayaka:** mesma divergência de iluminação entre Face e Body, somada ao espaço
das malhas do GLB: inverse binds, pose e transformação do Skeleton3D são
necessários. Por exemplo, 面1 tem AABB bruta perto de `(0,0,0.0016)` com altura
0.000157; avaliada na pose importada, começa em Y=0.161228 e tem altura
0.025299 nas unidades da raiz. No main isso corresponde ao rosto em escala
humana. Bake e cálculo do centro agora usam
`skeleton.global_transform * bone_global_pose * inverse_bind * vertex`,
ponderado pelos pesos. A máscara do atlas 肌 tem 24 segmentos compartilhados.
O mapa **facial** existente continua sendo o bake de Ayaka.fbx; só a projeção
**do pescoço** usa a pose de Ayaka.glb, como a cena.

Os dois looks ligam `FaceShadowTex` e `FaceNeckBlendTex` apenas em Body.
A infraestrutura existente mistura mapa facial, rampa facial row 7 e força de
cast shadow no alto do pescoço, voltando ao corpo abaixo. As larguras de raiz
são Ganyu 0.048 e Ayaka 0.005714; com escalas 1.25 e 10.5 do main, ambas dão
aproximadamente 6 cm. Raiden conserva seus dois mapas e materiais Body/Legs.

Foram preservados: albedos, mapa facial de cada personagem, filtro de pele ID 0,
mapa de IDs e emissão alpha de Ganyu, Iris separado de Ayaka, Cloth e sua emissão,
cabelo, roupas, luz, grade e contrato do shader. O shader não precisou de novas
ramificações por personagem. Os mapas de dados foram importados lossless, sem
mipmaps, sem compressão automática 3D e amostrados sem `source_color`.

Arquivos principais: `looks/{ganyu,ayaka}.tres`,
`looks/face/{ganyu,ayaka}_neck_blend.png` e seus `.import`,
`scripts/ApplyCharacterLook.cs`, `scripts/LookdevSweep.cs`,
`tools/godot/{bake_face_neck_blend,posed_mesh,check_face_neck_plane,inspect_neck_geometry}.gd`,
`tools/check_face_neck_{seam,preservation}.py`, README e AGENTS.

## Evidências visuais

As colunas dos comparativos são ANTES (`noneckblend`) / DEPOIS (`ramp`). As
linhas mostram os dois lados com sol traseiro, câmera baixa e sol alto:

- [Ganyu, antes/depois](../screenshots/lookdev/_compare_neck_ganyu.png)
- [Ayaka, antes/depois](../screenshots/lookdev/_compare_neck_ayaka.png)
- [Raiden, controle de regressão](../screenshots/lookdev/_compare_neck_raiden.png)

Os originais **anteriores à implementação** estão em
[`screenshots/lookdev/before_ganyu_ayaka/`](../screenshots/lookdev/before_ganyu_ayaka/),
com r/l_m120 e suas quatro variantes. O teste de preservação confirma que os
quatro `noneckblend` atuais coincidem pixel a pixel com esses originais.
As demais capturas usam o padrão
`screenshots/lookdev/{personagem}_face_neck_{vista}_{variante}.png`.
`neckblend` mostra o peso e `rampid` permite localizar a borda sem ROI manual.

Foram inspecionados os PNGs reais, incluindo câmera baixa, sol alto, máscara,
albedo e corpo inteiro. O resultado suaviza a iluminação sob a mandíbula,
preservando os detalhes pintados nas texturas e a sombra abaixo da faixa.

## Testes e resultados

`python3 tools/check_face_neck_seam.py` passou nos **34 casos**: 24 combinações
de r/l × quatro luzes nas três personagens, seis vistas de sol alto e quatro
vistas baixas de Ganyu/Ayaka. A tolerância original (salto <12 e redução de pelo
menos 50% quando o antes tem contraste mensurável) foi preservada.

Nas vistas traseiras m120, o salto RGB mediano por canal foi:

| Personagem/lado | Antes | Depois |
| --- | ---: | ---: |
| Ganyu r | 23.00 | 2.50 |
| Ganyu l | 14.00 | 1.33 |
| Ayaka r | 24.00 | 1.00 |
| Ayaka l | 41.67 | 0.67 |

O mesmo teste foi executado sobre os quatro originais pré-implementação;
todos falharam como esperado, exit 2. O teste rejeita a emenda real, não apenas
verifica que o projeto inicia.

Foi corrigido um falso positivo do teste de buracos: o contorno colorido dos
acessórios/silhuetas aparecia como salto no debug de peso da Ayaka. A verificação
agora exclui somente dois pixels junto à borda do ID de pele; continua percorrendo
a imagem inteira e detectando cortes internos entre pixels de pele. Os close-ups
isolam a personagem, evitando pares falsos com a Raiden ao fundo.

`check_face_neck_plane.gd` passou nas três personagens:

| Personagem | Amostras UV centrais | Desvio máximo do plano | Amostras corporais auditadas | Maior distância ativa ao rosto |
| --- | ---: | ---: | ---: | ---: |
| Raiden | 36 | 0.000164 m | 103726 | 0.06074 m |
| Ganyu | 31 | <0.000001 m | 88851 | 0.05660 m |
| Ayaka | 216 | <0.000001 m | 21826 | 0.05786 m |

A auditoria percorre vértices, pontos médios de arestas e centros de triângulos
de todos os materiais com projeção, respeitando a amostragem bilinear e o ID de
pele. Não encontrou influência em membros ou outras áreas remotas por UVs
sobrepostas. O limite geométrico de 0.065 m acomoda discretização e padding dos
mapas com faixa nominal de 0.06 m.

`check_face_neck_preservation.py` passou: albedo A/B idêntico nas três personagens;
zero pixels com mudança >3/255 fora da máscara dilatada em oito pixels nos
corpos inteiros; os quatro antes originais idênticos à via desligada atual.
A margem cobre MSAA/FXAA/glow da borda, e a auditoria geométrica complementa o
que não está visível na câmera. O detalhe `ayaka_rear` também passou no mesmo teste. No recorte de Vision
`ganyu_hip_r`, sem pescoço visível, as imagens de produção antes/depois são
idênticas pixel a pixel, assim como o albedo. A exigência de mudança não nula
do teste de pescoço não se aplica a esse recorte (o log inicial registra esse
controle inadequado, seguido da verificação de igualdade exata).

Também passaram `dotnet build --no-restore` (zero warnings/erros), importação,
`check_shade_coverage.py`, `check_face_map.py` e `check_band_separation.py`.
Os sweeps reais produziram 144 capturas da matriz de pescoço e 56 capturas de
preservação/debug, além das capturas iniciais e de detalhes.

Logs completos em [neck_validation](../screenshots/lookdev/neck_validation/):
`seams.log`, `before-negative-controls.log`, `plane-and-projection.log`,
`preservation.log`, `geometry.log`, `build.log`, os três checks gerais e logs
do Forward+/import. Godot informa pequenos vazamentos de RID no encerramento
do compositor; não houve erro de shader ou execução nos sweeps finais.

## Reproduzir

Os comandos de bake, importação e regressão estão em
[README: Face / neck continuity](../README.md#face--neck-continuity).
Para a inspeção dos espaços importados:

```bash
timeout -s INT 60 "$GODOT" --path . --headless -s res://tools/godot/inspect_neck_geometry.gd
```

Para demonstrar que o antes falha, por exemplo:

```bash
python3 tools/check_face_neck_seam.py screenshots/lookdev/before_ganyu_ayaka/ganyu_face_neck_r_m120_ramp.png
python3 tools/check_face_neck_seam.py screenshots/lookdev/before_ganyu_ayaka/ayaka_face_neck_l_m120_ramp.png
# ambos devem retornar exit 2
```

## Limites reais

A validação é da pose estática demonstrada, com sol direcional no Forward+ real.
Animação da cabeça, blend shapes e luzes omni/spot não foram validados. O centro
facial é medido ao aplicar o look e armazenado no espaço da raiz; não se promete
acompanhamento de deformação posterior.

As duas vistas baixas pré-existentes da Raiden continuam sendo checks visuais,
como antes desta tarefa. A métrica de pares a quatro pixels retorna cerca de
10.33 mesmo com a correção; não demonstra redução relativa nesses enquadramentos.
Os 34 casos automatizados não incluem essas duas vistas e os limites não foram
reduzidos para fazê-las passar. O controle de albedo da vista m47 já tem salto de 5.67, comprovando uma
contribuição da própria textura à métrica. Os demais dez casos da Raiden passam, assim como
seu plano facial e a auditoria de ambos os atlases do pescoço.
