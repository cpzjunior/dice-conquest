| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Arquitetura

O jogo é um só projeto dividido em pastas, com uma regra acima de todas: **`Core/` não conhece
o MonoGame**. As regras da guerra rodam sem janela e, por isso, podem ser testadas, simuladas e
lidas sozinhas.

```text
Scenes, UI, Rendering, Input, Audio, Localization, Settings
                          |
                          v
     Core (mapa, batalha, partida, IA, fases, simulação)
```

Em um sistema corporativo, `Core` seria o domínio, e as outras pastas, a infraestrutura.

## Uma decisão é um comando

Um jogador pode fazer cinco coisas, e cada uma é um pequeno record em
`Core/Match/TurnCommand.cs`:

```csharp
match.Execute(new PlaceDie(territory));
match.Execute(new Attack(from, to));   // false se as regras não permitem
```

`MouseCommander` transforma cliques em comandos, e `AiPlayer` transforma avaliações em comandos.
Os dois passam por `ConquestMatch.Execute`, o único método que altera a partida. O computador não
consegue trapacear, porque não tem outra porta.

## A partida informa, a cena reage

`ConquestMatch` publica eventos (`TurnStarted`, `DiePlaced`, `BattleFought`, `PlayerEliminated`,
`MatchEnded`) em um `EventBus`. `MatchScene` se inscreve em `Enter`, toca sons, atualiza o
desenho e cancela a inscrição em `Exit`. A partida nunca pede um som.

## O tempo pertence à cena

As regras são instantâneas: um ataque se resolve em uma chamada. O suspense é apresentação.
`MatchScene` segura o comando `Attack` enquanto os dados mostram faces variadas, e só então o
executa. Por isso a opção de velocidade não consegue afetar um resultado.

## A aleatoriedade tem semente

| O quê | Semente | Consequência |
|---|---|---|
| Mapa e posição inicial | `MapRecipe.Seed` | Uma fase da campanha é sempre o mesmo tabuleiro |
| Dados | Nova em cada partida | Repetir uma fase nunca é a mesma guerra |
| Erros do computador | Derivada da semente dos dados | Um teste pode repetir uma partida inteira |

## Telas

- `SceneManager` é uma máquina de estados: uma cena por vez, trocada no início da próxima
  atualização.
- `DiceConquestGame` é a raiz de composição: cria cada serviço uma vez e os entrega às cenas por
  `GameServices`.
- `Renderer` desenha em uma tela virtual de 1280x720 e a estica até a janela, com barras pretas.
- `MapLayout` é o único lugar que converte posições entre o mapa e a tela.

## Um jogo, várias plataformas

`Platform/IGamePlatform.cs` lista tudo o que muda entre os sistemas: onde ficam os saves, se o
jogo pode fechar, se ele roda em uma janela, se o dedo é o controle habitual. As cenas fazem
perguntas ("posso sair?") e nunca verificam em que sistema estão.

| Projeto | Classe de plataforma | Saves | Fica de fora |
|---|---|---|---|
| `src/DiceConquest` | `DesktopPlatform` | Arquivos | — |
| `src/DiceConquest.Web` | `WebPlatform` | `localStorage` do navegador | Capturas, "Sair" |
| `src/DiceConquest.Android` | `AndroidPlatform` | Arquivos do aplicativo | Capturas, opções de janela |

Os projetos web e Android incluem os arquivos do projeto de desktop, em vez de referenciar uma
biblioteca, porque cada um compila com um pacote diferente do MonoGame.

## Por que a partida usa só o mouse

Toda decisão é "este território" ou "aquele botão". Apontar faz isso diretamente; um cursor
movido por teclas só imitaria. Os menus são diferentes: são listas, e uma lista
é fácil de percorrer com teclas, então eles também aceitam WASD, as setas e Enter.

Os dois dispositivos dividem uma só linha destacada. O mouse a assume apenas quando se move,
clica ou gira a roda (`Menu.Update`); senão, um cursor parado desfaria cada tecla.

Um dedo também aponta, então um toque é um clique, com duas diferenças. Ele não consegue pairar para
ler a chance, por isso `MouseCommander.Tap` pede dois toques para atacar: o primeiro a mostra. E não
tem botão direito, por isso `MouseCommander.Undo` devolve o último dado. Nos menus, o dedo só seleciona
a linha, porque as linhas são finas demais para acertar com segurança; botões grandes fazem o resto
(`Rendering/TouchLayout.cs`).

Próximo: [2. Regras e batalha](../02-rules-and-battle/README.pt-BR.md) · Voltar ao [README](../../README.pt-BR.md)
