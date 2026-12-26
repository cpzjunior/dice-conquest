| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Dice Conquest: The High Roller’s War

Uma guerra de dados por turnos. Concentre forças, leia as chances, tome as colinas antes do
rival e derrube os muros da última cidade: só o mapa inteiro vale como vitória. Feito com
MonoGame (C#/.NET) e jogado com o mouse.

Este é um **jogo didático**, construído com a skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
o código é todo documentado, e a [documentação](#aprenda-com-o-código) explica como e por que
ele foi feito assim.

## Recursos

- **Batalhas com chances exatas:** os dois lados rolam todos os dados e comparam as somas. A
  chance de vencer aparece antes do ataque.
- **Terreno e muros:** florestas, colinas e montanhas ajudam o defensor. Cidades fortificadas
  somam mais e só caem com mais dados do que elas têm.
- **Exércitos pequenos:** poucos reforços, limite de dados por território e nenhuma carta. A
  partida é decidida por onde os dados estão, não por quem acumulou mais.
- **Uma só condição de vitória:** conquistar o mapa inteiro. Não há limite de rodadas.
- **Campanha:** 10 fases, cada uma com uma ideia nova, e até três estrelas por vencer rápido.
- **Jogo rápido:** três tamanhos de mapa, de um a três rivais, quatro níveis de dificuldade e
  9999 mapas numerados.
- **Quatro personalidades:** cautelosa, agressiva, oportunista e construtora.
- **Opções:** 5 idiomas (English, Português, Español, Italiano, Deutsch), volumes, velocidade
  das batalhas, tela cheia, 4 temas de cores e um botão para os efeitos de movimento.
- **Sem arquivos de arte ou som:** a arte é feita de formas simples, e os sons e a música são
  sintetizados no código.

## Capturas de tela

<table>
<tr>
<td align="center"><img src="docs/media/images/screenshot-20261224-194624.png" alt="Menu principal"><br><sub>Menu principal</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261224-194637.png" alt="Campanha"><br><sub>Campanha</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261224-194656.png" alt="Uma cidade murada cai"><br><sub>Uma cidade murada cai</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/screenshot-20261224-194652.png" alt="As chances contra uma cidade murada"><br><sub>As chances contra uma cidade murada</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261224-194627.png" alt="Jogo rápido"><br><sub>Jogo rápido</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261224-194630.png" alt="Como jogar"><br><sub>Como jogar</sub></td>
</tr>
</table>

## Vídeos

> **Nota:** os vídeos não têm som. O MonoGame não expõe a mixagem de áudio, então o gravador do
> jogo (F3) captura só a imagem.

Clique em uma imagem para abrir o vídeo.

<table>
<tr>
<td align="center"><a href="docs/media/videos/video-20261224-193528.mp4"><img src="docs/media/images/video-20261224-193528.png" alt="Vale Verde: conquistado em 2 rodadas"></a><br><sub>▶ Vale Verde: conquistado em 2 rodadas</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-193741.mp4"><img src="docs/media/images/video-20261224-193741.png" alt="O Primeiro Muro: conquistado em 2 rodadas"></a><br><sub>▶ O Primeiro Muro: conquistado em 2 rodadas</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-194132.mp4"><img src="docs/media/images/video-20261224-194132.png" alt="O Anel de Ferro: dois rivais, 5 rodadas"></a><br><sub>▶ O Anel de Ferro: dois rivais, 5 rodadas</sub></td>
</tr>
</table>

## Requisitos

O jogo de desktop só precisa do [.NET 10 SDK](https://dotnet.microsoft.com/download). As outras
versões são opcionais:

| Versão | Projeto | MonoGame | O que instalar além do .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/DiceConquest` | DesktopGL 3.8.6.1 | Nada |
| Navegador | `src/DiceConquest.Web` | WebGL2 3.8.7-preview.1 (uma prévia) | Workload `wasm-tools` |
| Android 9 ou mais novo | `src/DiceConquest.Android` | Android 3.8.6.1 | Workload `android`, Android SDK e um JDK |

Os comandos estão em [Gerar as versões de navegador e Android](docs/03-how-to/README.pt-BR.md#gerar-as-versões-de-navegador-e-android).

## Executar

```bash
dotnet run --project src/DiceConquest
dotnet test
```

A primeira compilação restaura as ferramentas de conteúdo do MonoGame
(`.config/dotnet-tools.json`) e gera as fontes.

## Como jogar

| Ação | Mouse | Toque |
|---|---|---|
| Colocar um dado de reforço | Clique esquerdo no seu território | Toque no seu território |
| Devolver um dado | Clique direito, antes de atacar | O botão -1, antes de atacar |
| Atacar | Clique esquerdo no seu território e depois em um vizinho destacado | Toque no seu território e duas vezes em um vizinho: o primeiro toque mostra a chance |
| Cancelar a seleção | Clique direito ou clique no mar | Toque no mar |
| Encerrar a etapa ou o turno | O botão amarelo | O botão amarelo |

1. O turno começa com 1 dado para cada 2 territórios, de 1 a 5. Dados não colocados são
   perdidos.
2. Ataque quantas vezes quiser, de qualquer território com 2 ou mais dados.
3. Se vencer, os dados avançam e 1 fica para trás. Se perder, sobra 1 dado e o defensor perde 1.
   O empate é do defensor.

| Defesa | Bônus |
|---|---|
| Planície | 0 |
| Floresta | +1 |
| Colina | +2 |
| Montanha | +3 |
| Muro de cidade | +2 por nível (1 a 3) |

Um território comporta até 6 dados, e uma cidade, até 4. As mesmas regras estão no jogo, em
**Como jogar**.

Os menus também funcionam com o teclado: **W/S** ou as setas mudam a linha, **A/D** ou as setas
mudam um valor, e **Enter** ou **Espaço** confirma. A partida em si usa só o mouse ou o dedo. No
celular, os menus têm um direcional, um **OK** e um **X** (voltar) na tela, e a partida tem um botão
de pausa.

Atalhos de teclado, nunca obrigatórios: **Esc** pausa ou volta, **F2** salva uma captura de tela
e **F3** grava um vídeo
([detalhes](docs/03-how-to/README.pt-BR.md#capturar-telas-e-vídeo)). Em builds Debug, **F9**
vence e **F10** perde a partida na hora.

## Aprenda com o código

| Capítulo | O que você vai aprender |
|---|---|
| [1. Arquitetura](docs/01-architecture/README.pt-BR.md) | Camadas, comandos, eventos, aleatoriedade com semente |
| [2. Regras e batalha](docs/02-rules-and-battle/README.pt-BR.md) | Turnos, probabilidades exatas, exércitos pequenos, hexágonos e geração de mapas |
| [3. Receitas](docs/03-how-to/README.pt-BR.md) | Criar um texto, uma fase, um terreno, uma personalidade; capturar; publicar |
| [4. Campanha e equilíbrio](docs/04-campaign/README.pt-BR.md) | Fases como dados, os jogadores do computador, equilíbrio por simulação |
| [5. Áudio](docs/05-audio/README.pt-BR.md) | Como sons e música são sintetizados sem arquivos |

Regras garantidas pela compilação: avisos são erros, sem usings implícitos, tipos de referência
anuláveis e **documentação XML obrigatória** em todo membro público.

## Publicação

`scripts/publish.ps1` roda os testes e gera um pacote autossuficiente por sistema em
`artifacts/release/<versão>/` ([detalhes](docs/03-how-to/README.pt-BR.md#publicar-uma-versão)).

## Contribuição e licença

Contribuições são bem-vindas: veja [CONTRIBUTING](CONTRIBUTING.pt-BR.md). O código está sob a
[Licença MIT](LICENSE).

## Créditos

Conceito original: [Dice Conquest: The High Roller's War](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/dice-conquest-the-high-rollers-war),
do repositório [project-ideas](https://github.com/cpzjunior/project-ideas).

Fontes: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) e Anonymous Pro
(Mark Simonson), ambas sob a SIL Open Font License (veja `src/DiceConquest/Content/Fonts`).
Música e efeitos sonoros: originais, gerados pelo código do jogo.
