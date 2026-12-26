| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 3. Receitas

Guias passo a passo para as mudanças mais comuns, com os arquivos que cada uma toca. Os
comentários do código continuam em inglês, como no resto do projeto.

## Adicionar uma tela (cena)

1. Crie `Scenes/MyScene.cs`, derivando de `Scene`.
2. Monte um `Menu` no construtor e receba a tela para onde voltar.
3. Implemente `Update` (chamando `_menu.Update(Input, Services.Audio)`) e `Draw`.
4. Abra a tela a partir de outra: `Services.Scenes.Switch(new MyScene(Services, this));`

```csharp
/// <summary>Example screen with a single button.</summary>
public sealed class MyScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    public MyScene(GameServices services, IScene back)
        : base(services)
    {
        _menu = new Menu { OnBack = () => Services.Scenes.Switch(back) }
            .Add(new ButtonItem(() => Text.Get("options.back"), () => Services.Scenes.Switch(back)));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds) => _menu.Update(Input, Services.Audio);

    /// <inheritdoc />
    public override void Draw(Renderer renderer) => _menu.Draw(renderer);
}
```

A troca acontece no começo do próximo update (`SceneManager`), então uma tela pode pedir uma
troca no meio do próprio `Update` com segurança.

## Adicionar um texto traduzido

Todos os textos ficam em **um** lugar: a tabela de `scripts/generate-texts.cs`, com os cinco
idiomas lado a lado.

1. Adicione uma linha: `("my.key", "English", "Português", "Español", "Italiano", "Deutsch"),`.
2. Rode `dotnet run scripts/generate-texts.cs` na raiz do repositório. Ele reescreve
   `src/DiceConquest/Content/Lang/*.json`.
3. Use o texto: `Text.Get("my.key")`, ou `Text.Format("my.key", valor)` para os marcadores
   `{0}`.
4. Rode `dotnet test`. Ele falha se faltar uma chave em algum idioma, se os marcadores forem
   diferentes entre os idiomas, se faltar uma chave montada a partir dos dados do jogo (por
   exemplo `stage.{StageId}` para uma fase nova) ou se um texto usar um caractere que as fontes
   não desenham (só o Latin-1 está incluído).

Mantenha os textos curtos: as linhas de menu têm largura fixa. Textos longos (história,
dicas) são desenhados com `Renderer.DrawWrapped`, que os quebra em linhas.

## Adicionar um idioma

1. Adicione uma coluna à tabela de `scripts/generate-texts.cs` e o código em `codes`.
2. Registre o idioma em `Localization/LanguageCatalog.cs` (`All` e, se quiser,
   `FromCulture`).
3. Se o idioma precisar de caracteres além do Latin-1, adicione uma `CharacterRegion` aos
   arquivos `.spritefont` em `Content/Fonts/` e use uma fonte que os tenha.

## Adicionar uma opção

1. Adicione a propriedade em `Settings/GameSettings.cs` e limite o valor em `Sanitize`.
2. Adicione um método em `Scenes/GameServices.cs` que altera, aplica e salva.
3. Adicione uma linha em `Scenes/OptionsScene.cs` (`ChoiceItem`, `SliderItem` ou
   `ButtonItem`).
4. Adicione o rótulo à tabela de textos e gere de novo.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261224-194633.png" alt="Opções"><br><sub>Opções</sub></td>
</tr>
</table>

## Criar uma fase da campanha

Uma fase é um dado em `Core/Stages/StageCatalog.cs`:

1. Adicione um valor a `StageId`, na ordem da campanha.
2. Adicione a linha dela a `StageCatalog.All`: a receita do mapa, as regras (alteradas com
   `with`), os territórios extras do jogador, as rodadas para duas e três estrelas e os rivais.
3. Adicione os textos `stage.{Id}` e `stage.{Id}.description`.
4. Meça a fase (próxima receita) e teste outras sementes até a dificuldade combinar com o lugar
   dela.

`MapTests` e `CampaignTests` verificam o mapa novo sem nenhuma mudança.

## Ajustar a dificuldade

`BalanceSimulator` joga partidas inteiras com um computador na sua cadeira. Em um teste ou em um
pequeno projeto de console que referencie o jogo:

```csharp
var setup = StageCatalog.Get(StageId.IronRing).Setup;
var report = BalanceSimulator.Measure(setup, AiProfile.Create(AiStyle.Opportunist, AiSkill.Normal), runs: 300);
Console.WriteLine($"{report.WinRate:P0}, median {report.WinRoundsAt(0.5)} rounds, {report.Unfinished} unfinished");
```

Os ajustes, do mais forte ao mais suave: a semente do mapa, o nível dos rivais, a quantidade
deles e `PlayerExtraDice`. `Unfinished` precisa ser sempre zero: o jogo não tem limite de rodadas,
então uma simulação sem fim é um impasse nas regras. Depois, atualize a tabela do
[capítulo 4](../04-campaign/README.pt-BR.md).

## Criar um terreno

1. Adicione um valor a `Terrain` e o bônus dele a `TerrainInfo.DefenseBonus`.
2. Adicione uma quantidade a `MapRecipe` e distribua o terreno em `MapGenerator.Build`.
3. Desenhe-o em `MapArt.AddTerrain`.
4. Adicione o texto `terrain.{Nome}` e cite o terreno em `help.6`.
5. Meça a campanha de novo: o gerador consome os números aleatórios em outra ordem, então todos
   os mapas mudam.

## Criar uma personalidade

1. Adicione um valor a `AiStyle` e a linha dele à tabela em `AiProfile`.
2. Adicione o texto `style.{Nome}`.
3. Use-a em uma fase. O jogo rápido já sorteia entre todos os estilos.

## Criar um efeito sonoro

1. Adicione um valor a `SoundCue` e sintetize-o no construtor de `AudioService`.
2. Toque-o em um tratador de eventos de `MatchScene`: `Services.Audio.Play(SoundCue.MyCue);`

## Mudar o ícone

Mude as formas em `scripts/make-icon.cs` e rode `dotnet run scripts/make-icon.cs` na raiz do
repositório. Ele reescreve `src/DiceConquest/Icon.ico` e `Icon.bmp`.

## Capturar telas e vídeo

Ambos funcionam nos builds de Debug e de Release. As capturas vão para
`Pictures/Dice Conquest/` e os vídeos para `Videos/Dice Conquest/` (ou para a pasta pessoal,
onde essas pastas não existem).

- **F2** salva um PNG da tela virtual de 1280x720, sem as barras pretas, qualquer que seja o
  tamanho da janela.
- **F3** começa e termina uma gravação em MP4 (H.264, 60 fps). Um ponto vermelho piscando
  aparece na janela durante a gravação; ele não entra no vídeo.

Uma mensagem curta no rodapé da janela confirma que cada captura foi salva, ou explica uma
falha (ffmpeg não encontrado, arquivo não salvo). Como o ponto vermelho, ela é desenhada só na
janela e nunca aparece nas capturas nem nos vídeos.

A gravação precisa do [ffmpeg](https://ffmpeg.org) no `PATH` (no Windows:
`winget install Gyan.FFmpeg`, depois reabra o terminal ou a IDE). Sem ele, o F3 só mostra uma
mensagem.

Como funciona (`Rendering/FrameCapture.cs`): depois de `Renderer.EndFrame`, o quadro continua
no `RenderTarget2D` do renderer. A captura de tela chama `SaveAsPng` nele; o gravador copia o
quadro com `GetData` e escreve os pixels crus na entrada padrão de um processo `ffmpeg`, que
os codifica. Bom saber:

- O vídeo é mudo: o MonoGame não expõe o áudio mixado. Use o
  [OBS Studio](https://obsproject.com) quando um trailer precisar de som.
- Ler a GPU a cada quadro custa alguns milissegundos, e o jogo espera se o ffmpeg ficar para
  trás. Nenhum quadro é perdido, mas uma máquina lenta roda mais devagar durante a gravação.
- Fechar o jogo encerra a gravação e ainda deixa um arquivo que toca. Parar o jogo com o botão
  Stop do depurador mata o processo e pode deixar um arquivo quebrado: pare com F3 antes.

Uma captura de tela (F2) e um vídeo (F3) feitos assim:

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261224-194624.png" alt="Menu principal"><br><sub>Menu principal</sub></td>
<td align="center"><a href="../media/videos/video-20261224-193528.mp4"><img src="../media/images/video-20261224-193528.png" alt="Vale Verde: conquistado em 2 rodadas"></a><br><sub>▶ Vale Verde: conquistado em 2 rodadas</sub></td>
</tr>
</table>

## Gerar as versões de navegador e Android

As duas compilam os mesmos arquivos do jogo de desktop; cada projeto só acrescenta um ponto de
entrada e uma classe de plataforma. Elas não estão na solution, porque precisam de ferramentas
extras e o jogo de desktop não.

### Navegador

**Usa:** o projeto `src/DiceConquest.Web`, o .NET compilado para WebAssembly e uma prévia do
MonoGame, a primeira com suporte à web.

**Instale**, só uma vez (o `dotnet-serve` é um pequeno servidor web para testar):

```bash
dotnet workload restore src/DiceConquest.Web/DiceConquest.Web.csproj
dotnet tool install -g dotnet-serve
```

**Gere e teste:**

```bash
dotnet publish src/DiceConquest.Web -c Release -o artifacts/web
dotnet serve -d artifacts/web/wwwroot -p 8080
```

Abra `http://localhost:8080`. Abrir o `index.html` direto do disco não funciona. Para publicar,
envie o conteúdo de `artifacts/web/wwwroot` para o itch.io ou o GitHub Pages como está. Os saves
ficam no navegador do jogador.

### Android

**Usa:** o projeto `src/DiceConquest.Android`, o MonoGame estável, o Android SDK e um JDK. O Visual
Studio não é necessário.

**Instale**, só uma vez. O segundo comando baixa o Android SDK e o JDK para `C:\android` e aceita
as licenças do Android; os dois últimos dizem ao build onde eles estão. No Linux e no macOS, troque
as pastas e defina as duas variáveis no seu shell.

```powershell
dotnet workload install android
dotnet build src/DiceConquest.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:\android\sdk" "-p:JavaSdkDirectory=C:\android\jdk" -p:AcceptAndroidSDKLicenses=True
[Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\android\sdk', 'User')
[Environment]::SetEnvironmentVariable('JAVA_HOME', 'C:\android\jdk', 'User')
```

Depois, abra um novo terminal. Se você usa o Visual Studio, a carga de trabalho "Desenvolvimento de
interface do usuário de aplicativo multiplataforma do .NET" substitui este passo.

**Gere e teste**, com um celular conectado (depuração USB ligada) ou um emulador aberto:

```bash
dotnet build src/DiceConquest.Android -t:Run
```

Para ter um `.apk` e copiar para o celular, use `./scripts/publish.ps1 -Android`
([Publicar uma versão](#publicar-uma-versão)).

Para atender outro sistema, implemente `Platform/IGamePlatform.cs` em um projeto como esses.

## Publicar uma versão

`scripts/publish.ps1` gera os pacotes que os jogadores baixam. Ele roda no PowerShell 7.4+
(Windows, Linux ou macOS):

1. Mude a versão em **dois** lugares: `<Version>` no `DiceConquest.csproj` e
   `GameInfo.Version` (mostrada no menu). O script para se os dois não baterem.
2. Rode `./scripts/publish.ps1` na raiz do repositório. Ele roda os testes, publica um build
   Release autocontido por sistema (o jogador não precisa do .NET) e empacota cada um em
   `artifacts/release/<versão>/`.
3. Crie a tag `v<versão>` (por exemplo `v1.1.0`) no GitHub e anexe os pacotes na release.

O padrão são todos os sistemas desktop que o MonoGame suporta: Windows, Linux e macOS, cada um
em x64 e ARM64. Escolha menos com `-Runtimes win-x64, linux-x64`. Builds Release não têm as
teclas de debug (F9/F10). Os pacotes de Windows são `.zip`; os de Linux e macOS são `.tar.gz`,
que guarda a permissão de executar o jogo. O build de macOS não é notarizado pela Apple, então
na primeira abertura o jogador precisa autorizá-lo nos ajustes de privacidade e segurança do
sistema.

O script vem da skill e encontra sozinho o projeto, o nome e a versão. `-Web` acrescenta a
versão de navegador em `.zip` e `-Android` acrescenta um `.apk`, assinado com a chave de debug
do computador que o gera: o celular só atualiza o jogo se o `.apk` novo tiver a mesma chave.

Anterior: [2. Regras e batalha](../02-rules-and-battle/README.pt-BR.md) · Próximo: [4. Campanha e equilíbrio](../04-campaign/README.pt-BR.md)
