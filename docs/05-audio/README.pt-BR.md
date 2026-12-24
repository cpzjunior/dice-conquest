| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Áudio: sons e música sem arquivos de áudio

O jogo não traz nenhum arquivo `.wav` ou `.mp3`. Todo som é **sintetizado no código** quando o
jogo abre e entregue ao MonoGame como um `SoundEffect`.

## Como um som é feito

Som é uma lista de números (*amostras*), dezenas de milhares por segundo, que descrevem como
o alto-falante se mexe. `ToneGenerator` escreve esses números:

1. **Oscilador:** uma onda que se repete. A onda *quadrada* soa áspera (o fliperama
   clássico); a *triangular* soa suave, mais perto de uma flauta.
2. **Deslize de altura:** a frequência vai de um valor inicial a um final. Subindo soa alegre;
   descendo soa como uma perda.
3. **Envelope:** o volume ao longo do tempo. Uma subida de 4 ms evita estalos; o desvanecer
   linear dá o "blip".
4. **PCM de 16 bits:** cada amostra vira um número entre -32768 e 32767, o formato que o
   MonoGame toca.

Exemplo: `ToneGenerator.Generate(392f, 784f, 0.22f, Waveform.Triangle, 0.4f)` dura 220 ms,
então tem `44100 x 0,22 = 9702` amostras, e sua altura sobe uma oitava (de 392 Hz a 784 Hz): o
som de um território conquistado.

## Os sons da guerra

| Som | Receita | Sensação |
|---|---|---|
| `Place` | Triangular, 300 → 240 Hz, 50 ms | Um dado na mesa; mais agudo conforme a pilha cresce |
| `Select` | Triangular, 440 → 520 Hz, 60 ms | Pronto |
| `Roll` | Quadrada suave, 210 → 150 Hz, 35 ms | Repetido com pequenas variações: um chacoalhar |
| `Conquer` | Triangular, 392 → 784 Hz, 220 ms | Uma oitava acima: deu certo |
| `Repelled` | Triangular, 260 → 130 Hz, 220 ms | Uma oitava abaixo: não deu |
| `Eliminated` | Triangular, 520 → 130 Hz, 500 ms | Alguém saiu da guerra |
| `YourTurn` | Triangular, 523 → 659 Hz, 180 ms | Um chamado educado, não um alarme |
| `Victory`, `Defeat` | Subida longa, descida longa | O fim da partida |
| `Star` | Subida curta, mais aguda a cada estrela | Estrelas aparecendo uma a uma |

## A música

`Audio/Music/` guarda um pequeno sintetizador:

- `Song` e `Note` descrevem a música como dados (altura, início, duração, instrumento).
- `MenuTheme` é a partitura: uma marcha calma de 16 compassos a 96 BPM em ré menor, com uma parte
  central que começa em fá e não tem bateria.
- O baixo alterna fundamental e quinta a cada tempo, o passo de uma marcha.
- `SongRenderer` transforma a partitura em amostras e as suaviza com um filtro passa-baixas.

### Regras que a mantêm agradável por horas

| Regra | Motivo | Verificada por |
|---|---|---|
| Melodia só em ré, fá, sol, lá, dó (pentatônica de ré menor) | Sem notas dissonantes | `MusicTests` |
| Nada acima de G5 (784 Hz) | Sons agudos cansam o ouvido | `MusicTests` |
| Um ciclo de exatos 64 tempos | Ele nunca tropeça | `MusicTests` |
| Toda nota termina dentro do ciclo | Nenhuma nota é cortada | `MusicTests` |
| Pico de 0,55 | Nunca mais alta que o jogo | `MusicTests` |
| Ondas triangulares, pausas, uma parte sem bateria | O ouvido descansa | — |

`MusicService` toca nos menus e na pausa, some aos poucos durante as partidas e retoma de onde
parou.

Anterior: [4. Campanha e equilíbrio](../04-campaign/README.pt-BR.md) · Voltar ao [README](../../README.pt-BR.md)
