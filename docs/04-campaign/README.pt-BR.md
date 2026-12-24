| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Campanha e equilíbrio

## Dez fases, uma ideia por vez

Uma fase é uma linha de dados: a receita do mapa, regras, rivais e metas de estrelas. A ordem
ensina o jogo: dados e chances, depois florestas, colinas, muros, dois rivais, montanhas, muitas
cidades, três rivais, os muros mais altos e, por fim, tudo junto.

Vencer uma fase abre a próxima. As estrelas só premiam a rapidez e nunca são exigidas, então
ninguém precisa repetir uma fase para ver o final.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261224-194637.png" alt="Campanha"><br><sub>Campanha</sub></td>
</tr>
</table>

## Como o computador pensa

`AiPlayer` dá uma nota a cada opção e fica com a melhor. Ele sabe o que você sabe: donos, dados e
chances, nunca o próximo lançamento.

- **Colocar um dado:** quanto isso melhora o melhor ataque dali, mais o quanto aquela fronteira
  está ameaçada.
- **Atacar:** a chance, mais o valor do alvo, se a chance alcança o mínimo dele.

Um **estilo** muda os pesos: a cautelosa exige 68% e guarda as fronteiras, a agressiva aceita 46%,
a oportunista caça quem tem poucos territórios, e a construtora adora cidades. Um **nível** muda o
ruído somado a cada nota e os ataques por turno. Ruído é um bom jeito de jogar mal: o novato
comete erros plausíveis em vez de bobagens.

Duas regras mantêm as guerras longas em movimento:

- Um território cheio aceita chances bem piores, porque esperar não traz ganho.
- Depois da rodada 15, todos aceitam chances piores e atacam mais, um pouco mais a cada rodada.

## Equilíbrio por simulação

`BalanceSimulator` jogou 300 partidas por fase com três jogadores do computador na cadeira do
humano: um iniciante (cauteloso, fácil), um médio (oportunista, normal) e um experiente
(oportunista, difícil). A tabela mostra as vitórias e, entre parênteses, a mediana de rodadas de
uma vitória.

| Fase | Territórios | Iniciante | Médio | Experiente | Rodadas para 3 / 2 estrelas |
|---|---|---|---|---|---|
| 1. Vale Verde | 9 | 100% (6) | 100% (5) | 100% (5) | 4 / 8 |
| 2. Floresta Antiga | 10 | 99% (7) | 100% (5) | 100% (5) | 5 / 8 |
| 3. Colinas Ventosas | 12 | 87% (8) | 99% (3) | 100% (3) | 4 / 7 |
| 4. O Primeiro Muro | 13 | 81% (9) | 99% (4) | 99% (3) | 4 / 8 |
| 5. Duas Coroas | 15 | 71% (13) | 89% (7) | 93% (6) | 7 / 11 |
| 6. O Passo Alto | 16 | 22% (18) | 93% (5) | 97% (4) | 5 / 9 |
| 7. O Anel de Ferro | 18 | 30% (14) | 80% (8) | 74% (8) | 8 / 12 |
| 8. Costa Partida | 20 | 26% (22) | 62% (8) | 74% (7) | 8 / 14 |
| 9. A Coroa de Pedra | 22 | 19% (22) | 53% (11) | 58% (9) | 10 / 16 |
| 10. O Trono do Apostador | 26 | 18% (28) | 52% (13) | 56% (11) | 12 / 20 |

Como ler:

- A primeira fase é bem fácil, e a última é quase cara ou coroa para um bom jogador.
- O iniciante sofre em O Passo Alto: quem só aceita boas chances espera demais diante das
  montanhas. As pessoas costumam ser menos teimosas.
- A sorte importa. O experiente nem sempre supera o médio, porque os dois escolhem bem o bastante
  e os dados fazem o resto.
- São computadores, não pessoas. A tabela compara fases; ela não prevê o seu resultado.

Todas as partidas da tabela terminaram, assim como 5.400 partidas de jogo rápido com todos os
tamanhos, níveis e quantidades de rivais. A mais longa levou 75 rodadas. `BalanceTests` repete uma
versão pequena disso a cada execução dos testes.

## Fases em vídeo

> **Nota:** os vídeos não têm som. O MonoGame não expõe a mixagem de áudio, então o gravador do
> jogo (F3) captura só a imagem.

<table>
<tr>
<td align="center"><a href="../media/videos/video-20261224-193528.mp4"><img src="../media/images/video-20261224-193528.png" alt="Vale Verde: conquistado em 2 rodadas"></a><br><sub>▶ Vale Verde: conquistado em 2 rodadas</sub></td>
<td align="center"><a href="../media/videos/video-20261224-193741.mp4"><img src="../media/images/video-20261224-193741.png" alt="O Primeiro Muro: conquistado em 2 rodadas"></a><br><sub>▶ O Primeiro Muro: conquistado em 2 rodadas</sub></td>
<td align="center"><a href="../media/videos/video-20261224-194132.mp4"><img src="../media/images/video-20261224-194132.png" alt="O Anel de Ferro: dois rivais, 5 rodadas"></a><br><sub>▶ O Anel de Ferro: dois rivais, 5 rodadas</sub></td>
</tr>
</table>

## Modo de depuração

Em builds Debug (o padrão do `dotnet run`), **F9** conquista o mapa e **F10** perde a partida, pelo
encerramento normal. É o jeito rápido de visitar as últimas fases.

Anterior: [3. Receitas](../03-how-to/README.pt-BR.md) · Próximo: [5. Áudio](../05-audio/README.pt-BR.md)
