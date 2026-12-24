| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Regras e batalha

Todos os números deste capítulo ficam em `Core/Match/ConquestRules.cs`.

## Um turno

1. **Reforçar.** Você recebe 1 dado para cada 2 territórios, nunca menos de 1 nem mais de 5.
   Dados não colocados são perdidos.
2. **Atacar**, quantas vezes quiser, e encerrar o turno.

Você vence quando o mapa inteiro é seu e perde quando fica sem territórios. Nada mais encerra uma
partida.

## Uma batalha

Os dois lados rolam todos os dados. O defensor soma o terreno e os muros. O atacante precisa de
uma soma **maior**: o empate mantém a posição.

Exemplo: 4 dados atacam 3 dados em uma colina. O atacante tira 5, 4, 2, 4 = 15. O defensor tira
6, 3, 4 = 13, mais 2 = 15. É empate, e a colina resiste.

| Resultado | Origem | Alvo |
|---|---|---|
| Conquistado | Fica com 1 dado | Recebe o resto, até o limite dele |
| Repelido | Fica com 1 dado | Perde 1 dado, mas nunca o último |

## As chances são contadas, não estimadas

Com poucos dados, não é preciso simular. `BattleOdds` monta a probabilidade de cada soma, um dado
por vez, e acumula os casos em que o atacante está na frente:

```csharp
for (var face = 1; face <= Sides; face++)
{
    next[sum + face] += distribution[sum] / Sides;
}
```

| Ataque | Defesa | Chance |
|---|---|---|
| 3 dados | 2 na planície | 77,9% |
| 3 dados | 3 na planície | 45,4% |
| 4 dados | 3 na planície | 74,3% |
| 4 dados | 3 na colina | 58,6% |
| 6 dados | 6 na montanha | 27,9% |
| 6 dados | 4 em cidade, nível 1 | 79,5% |
| 6 dados | 4 em cidade, nível 3 | 53,6% |

Um dado a mais vale muito mais que um ponto de terreno. Esse é o coração da estratégia:
concentrar forças é melhor que espalhá-las.

As duas primeiras imagens mostram o mesmo ataque: 3 dados contra 1 em uma cidade com muro de
nível 2. O +4 do muro reduz a chance para 76%, e o ataque dá certo por 10 a 7.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261224-194652.png" alt="As chances contra uma cidade murada"><br><sub>As chances contra uma cidade murada</sub></td>
<td align="center"><img src="../media/images/screenshot-20261224-194656.png" alt="Uma cidade murada cai"><br><sub>Uma cidade murada cai</sub></td>
<td align="center"><img src="../media/images/screenshot-20261224-194659.png" alt="Seis dados contra quatro na planície"><br><sub>Seis dados contra quatro na planície</sub></td>
</tr>
</table>

## Como manter os exércitos pequenos

Em muitos jogos de conquista, os exércitos crescem até cada batalha levar minutos. Aqui nada
escala:

- Não há cartas, combinações nem bônus que cresça com o tempo.
- Os reforços param em 5, mesmo com 20 territórios.
- Um território comporta 6 dados, e uma cidade, 4.
- Dados não usados não ficam guardados.

Em 300 partidas simuladas por fase e nível de jogador, um território terminou com **1,4 a 2,5
dados** em média.

## Sem limite de rodadas e sem impasse

Uma partida que só termina com o mapa inteiro precisa de regras que não travem:

- **Um ataque perdido ainda custa 1 dado ao defensor**, então insistir funciona.
- **O limite da cidade (4) é menor que o do campo aberto (6).** Atacar uma cidade exige mais dados
  do que ela tem. Se os limites fossem iguais, uma cidade cheia nunca poderia ser atacada.
- **Toda cidade encosta em campo aberto, e o campo aberto é conectado.** Duas cidades vizinhas e
  cheias não podem se atacar, então uma cidade cercada só por cidades estaria segura para sempre.
  `MapGenerator.KeepsLandOpen` proíbe isso.
- **Mínimo de 1 reforço, não 2.** Com 2, um jogador com um território recebia o mesmo que outro
  com cinco, e mapas pequenos levavam mais de 200 rodadas.
- **Os jogadores do computador perdem a paciência** depois da rodada 15
  ([capítulo 4](../04-campaign/README.pt-BR.md)).

As duas primeiras vieram do raciocínio; as outras, de simulações que não terminavam.

## Hexágonos

Um quadrado tem quatro vizinhos pelos lados e mais quatro pelos cantos, e todo jogo precisa
decidir o que os cantos significam. Um hexágono tem seis vizinhos iguais. `HexGrid` desloca as
linhas ímpares em meia célula e acha a célula sob o mouse procurando o centro mais próximo.

## Como um mapa cresce

`MapGenerator` põe o primeiro território no meio. Cada novo começa em uma célula livre que
encosta na terra, então o mapa é sempre conectado, sem conserto. Formas compactas têm
preferência, porque os dados precisam de espaço e o jogador precisa de um alvo fácil de clicar. Se
o crescimento trava, ele recomeça com a próxima sequência aleatória, e o resultado continua sendo
função pura da receita.

Anterior: [1. Arquitetura](../01-architecture/README.pt-BR.md) · Próximo: [3. Receitas](../03-how-to/README.pt-BR.md)
