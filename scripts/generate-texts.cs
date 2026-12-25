#:property PublishAot=false
// Generates src/DiceConquest/Content/Lang/{en,pt-BR,es,it,de}.json from the table below.
// Every text lives in one place with all five languages side by side, so a key can never be
// added to one language and forgotten in another. Run from the repository root:
//
//     dotnet run scripts/generate-texts.cs
//
// Rules (checked by the tests): Latin-1 characters only (the fonts have nothing else), and
// placeholders {0}, {1}... must match across languages.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

var codes = new[] { "en", "pt-BR", "es", "it", "de" };

// Key, English, Portuguese (Brazil), Spanish, Italian, German.
var texts = new (string Key, string En, string Pt, string Es, string It, string De)[]
{
    ("language.choose", "Choose your language", "Escolha seu idioma", "Elige tu idioma", "Scegli la tua lingua", "Wähle deine Sprache"),

    // Main menu.
    ("menu.subtitle", "The High Roller's War", "A guerra do grande apostador", "La guerra del gran apostador", "La guerra del grande giocatore", "Der Krieg der Würfelfürsten"),
    ("menu.campaign", "Campaign", "Campanha", "Campaña", "Campagna", "Kampagne"),
    ("menu.quickPlay", "Quick play", "Jogo rápido", "Partida rápida", "Partita veloce", "Schnelles Spiel"),
    ("menu.help", "How to play", "Como jogar", "Cómo jugar", "Come si gioca", "Spielanleitung"),
    ("menu.options", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),
    ("menu.quit", "Quit", "Sair", "Salir", "Esci", "Beenden"),
    ("menu.hint", "WASD/mouse: navigate and change values  ·  Enter/click: select  ·  Esc: back", "WASD/mouse: navegar e mudar valores  ·  Enter/clique: escolher  ·  Esc: voltar", "WASD/ratón: navegar y cambiar valores  ·  Enter/clic: elegir  ·  Esc: volver", "WASD/mouse: naviga e cambia valori  ·  Invio/clic: scegli  ·  Esc: indietro", "WASD/Maus: bewegen und Werte ändern  ·  Enter/Klick: wählen  ·  Esc: zurück"),

    // How to play: one rule per line.
    ("help.1", "Conquer the whole map to win. You lose if you run out of territories. There is no round limit.", "Conquiste o mapa inteiro para vencer. Você perde se ficar sem territórios. Não há limite de rodadas.", "Conquista todo el mapa para ganar. Pierdes si te quedas sin territorios. No hay límite de rondas.", "Conquista tutta la mappa per vincere. Perdi se resti senza territori. Non c'è limite di turni.", "Erobere die ganze Karte, um zu gewinnen. Ohne Gebiete verlierst du. Es gibt kein Rundenlimit."),
    ("help.2", "Each turn you get 1 die for every 2 territories, from 1 to 5. Click your territories to place them; right click takes one back.", "A cada turno você recebe 1 dado para cada 2 territórios, de 1 a 5. Clique nos seus territórios para colocar; o botão direito devolve.", "Cada turno recibes 1 dado por cada 2 territorios, de 1 a 5. Haz clic en tus territorios para colocarlos; el botón derecho los quita.", "Ogni turno ricevi 1 dado ogni 2 territori, da 1 a 5. Clicca sui tuoi territori per piazzarli; il tasto destro li riprende.", "Pro Zug gibt es 1 Würfel je 2 Gebiete, mindestens 1 und höchstens 5. Klicke zum Setzen auf deine Gebiete; Rechtsklick nimmt zurück."),
    ("help.3", "To attack, click a territory of yours with 2 or more dice, then a neighbor. Attack as often as you like.", "Para atacar, clique em um território seu com 2 ou mais dados e depois em um vizinho. Ataque quantas vezes quiser.", "Para atacar, haz clic en un territorio tuyo con 2 o más dados y luego en un vecino. Ataca cuantas veces quieras.", "Per attaccare, clicca un tuo territorio con almeno 2 dadi e poi un vicino. Attacca quante volte vuoi.", "Zum Angreifen klicke auf ein eigenes Gebiet mit mindestens 2 Würfeln, dann auf ein Nachbargebiet. So oft du willst."),
    ("help.4", "Both sides roll all their dice and compare the sums. A tie goes to the defender.", "Os dois lados rolam todos os dados e comparam as somas. O empate é do defensor.", "Ambos lados tiran todos sus dados y comparan las sumas. El empate es del defensor.", "Entrambi tirano tutti i dadi e confrontano le somme. In parità vince il difensore.", "Beide Seiten werfen alle Würfel und vergleichen die Summen. Bei Gleichstand gewinnt der Verteidiger."),
    ("help.5", "If you win, your dice move in and 1 stays behind. If you lose, you keep 1 die and the defender loses 1.", "Se vencer, seus dados avançam e 1 fica para trás. Se perder, sobra 1 dado seu e o defensor perde 1.", "Si ganas, tus dados avanzan y 1 se queda atrás. Si pierdes, te queda 1 dado y el defensor pierde 1.", "Se vinci, i tuoi dadi avanzano e 1 resta indietro. Se perdi, ti resta 1 dado e il difensore ne perde 1.", "Bei einem Sieg rücken deine Würfel vor und 1 bleibt zurück. Sonst bleibt dir 1 Würfel und der Verteidiger verliert 1."),
    ("help.6", "Terrain helps the defender: forest +1, hills +2, mountain +3.", "O terreno ajuda o defensor: floresta +1, colina +2, montanha +3.", "El terreno ayuda al defensor: bosque +1, colinas +2, montaña +3.", "Il terreno aiuta il difensore: foresta +1, colline +2, montagna +3.", "Das Gelände hilft dem Verteidiger: Wald +1, Hügel +2, Berge +3."),
    ("help.7", "Walls add +2 per level, and a fortified city can only be attacked with more dice than it holds.", "Muros somam +2 por nível, e uma cidade fortificada só pode ser atacada com mais dados do que ela tem.", "Las murallas suman +2 por nivel, y una ciudad fortificada solo se ataca con más dados de los que tiene.", "Le mura danno +2 per livello, e una città fortificata si attacca solo con più dadi di quanti ne ha.", "Mauern geben +2 pro Stufe. Eine befestigte Stadt kann nur mit mehr Würfeln angegriffen werden, als sie hat."),
    ("help.8", "A territory holds up to 6 dice and a city up to 4. Dice you do not place are lost.", "Um território comporta até 6 dados, e uma cidade, até 4. Dados não colocados são perdidos.", "Un territorio admite hasta 6 dados y una ciudad hasta 4. Los dados sin colocar se pierden.", "Un territorio contiene fino a 6 dadi e una città fino a 4. I dadi non piazzati vanno persi.", "Ein Gebiet fasst bis zu 6 Würfel, eine Stadt bis zu 4. Nicht gesetzte Würfel verfallen."),

    // Options.
    ("options.title", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),
    ("options.language", "Language", "Idioma", "Idioma", "Lingua", "Sprache"),
    ("options.masterVolume", "Master volume", "Volume geral", "Volumen general", "Volume generale", "Gesamtlautstärke"),
    ("options.musicVolume", "Music", "Música", "Música", "Musica", "Musik"),
    ("options.sfxVolume", "Sound effects", "Efeitos sonoros", "Efectos de sonido", "Effetti sonori", "Soundeffekte"),
    ("options.speed", "Battle speed", "Velocidade das batalhas", "Velocidad de las batallas", "Velocità delle battaglie", "Kampftempo"),
    ("speed.Normal", "Normal", "Normal", "Normal", "Normale", "Normal"),
    ("speed.Fast", "Fast", "Rápida", "Rápida", "Veloce", "Schnell"),
    ("options.display", "Display", "Tela", "Pantalla", "Schermo", "Anzeige"),
    ("options.theme", "Theme", "Tema", "Tema", "Tema", "Farbschema"),
    ("options.visualEffects", "Motion effects", "Efeitos de movimento", "Efectos de movimiento", "Effetti di movimento", "Bewegungseffekte"),
    ("options.visualEffects.help", "Dice that grow when they land. Turn it off if motion bothers you.", "Dados que crescem ao cair no mapa. Desligue se o movimento incomodar.", "Dados que crecen al caer en el mapa. Desactívalo si el movimiento te molesta.", "Dadi che crescono quando atterrano. Disattivalo se il movimento ti disturba.", "Würfel wachsen beim Landen. Schalte es aus, wenn Bewegung dich stört."),
    ("options.on", "On", "Ligado", "Sí", "Sì", "An"),
    ("options.off", "Off", "Desligado", "No", "No", "Aus"),
    ("options.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
    ("display.windowed", "Window", "Janela", "Ventana", "Finestra", "Fenster"),
    ("display.fullscreen", "Fullscreen", "Tela cheia", "Pantalla completa", "Schermo intero", "Vollbild"),
    ("theme.Ocean", "Ocean", "Oceano", "Océano", "Oceano", "Ozean"),
    ("theme.RetroGreen", "Retro green", "Verde retrô", "Verde retro", "Verde retrò", "Retro-Grün"),
    ("theme.Sunset", "Sunset", "Pôr do sol", "Atardecer", "Tramonto", "Sonnenuntergang"),
    ("theme.Paper", "Paper", "Papel", "Papel", "Carta", "Papier"),

    // Screenshot and video capture (F2, F3).
    ("capture.screenshotSaved", "Screenshot saved", "Captura de tela salva", "Captura guardada", "Screenshot salvato", "Screenshot gespeichert"),
    ("capture.recordingStarted", "Recording... (F3 to stop)", "Gravando... (F3 para parar)", "Grabando... (F3 para parar)", "Registrazione... (F3 per fermare)", "Aufnahme... (F3 zum Beenden)"),
    ("capture.videoSaved", "Video saved", "Vídeo salvo", "Vídeo guardado", "Video salvato", "Video gespeichert"),
    ("capture.ffmpegMissing", "Recording needs ffmpeg installed", "A gravação precisa do ffmpeg instalado", "La grabación necesita ffmpeg instalado", "La registrazione richiede ffmpeg installato", "Die Aufnahme braucht installiertes ffmpeg"),
    ("capture.failed", "Capture failed", "A captura falhou", "La captura falló", "Cattura non riuscita", "Aufnahme fehlgeschlagen"),
    ("saves.temporary", "Saves are in a temporary folder and may be lost", "Os saves estão em uma pasta temporária e podem se perder", "Las partidas están en una carpeta temporal y pueden perderse", "I salvataggi sono in una cartella temporanea e possono andare persi", "Spielstände liegen in einem temporären Ordner und können verloren gehen"),
    ("debug.hint", "F9: win  ·  F10: lose", "F9: vencer  ·  F10: perder", "F9: ganar  ·  F10: perder", "F9: vinci  ·  F10: perdi", "F9: gewinnen  ·  F10: verlieren"),

    // Pause.
    ("pause.title", "Paused", "Pausado", "Pausa", "Pausa", "Pause"),
    ("pause.resume", "Resume", "Continuar", "Continuar", "Riprendi", "Weiter"),
    ("pause.restart", "Restart", "Recomeçar", "Reiniciar", "Ricomincia", "Neu starten"),
    ("pause.quit", "Give up", "Desistir", "Rendirse", "Arrenditi", "Aufgeben"),

    // Campaign.
    ("campaign.title", "Campaign", "Campanha", "Campaña", "Campagna", "Kampagne"),
    ("campaign.locked", "Locked", "Bloqueada", "Bloqueada", "Bloccata", "Gesperrt"),
    ("campaign.reset", "Reset campaign", "Reiniciar campanha", "Reiniciar campaña", "Azzera campagna", "Kampagne zurücksetzen"),
    ("campaign.resetConfirm", "Click again to erase everything", "Clique de novo para apagar tudo", "Haz clic otra vez para borrar todo", "Clicca di nuovo per cancellare tutto", "Noch einmal klicken: alles löschen"),
    ("campaign.reset.help", "Erases every star and record. It cannot be undone.", "Apaga todas as estrelas e recordes. Não pode ser desfeito.", "Borra todas las estrellas y récords. No se puede deshacer.", "Cancella tutte le stelle e i record. Non si può annullare.", "Löscht alle Sterne und Rekorde. Das lässt sich nicht rückgängig machen."),
    ("campaign.help", "Win a stage to open the next one. Fewer rounds, more stars.", "Vença uma fase para abrir a próxima. Menos rodadas, mais estrelas.", "Gana una fase para abrir la siguiente. Menos rondas, más estrellas.", "Vinci un livello per aprire il successivo. Meno turni, più stelle.", "Gewinne eine Stufe, um die nächste zu öffnen. Weniger Runden, mehr Sterne."),
    ("campaign.territories", "{0} territories against:", "{0} territórios contra:", "{0} territorios contra:", "{0} territori contro:", "{0} Gebiete gegen:"),
    ("campaign.goal", "up to {0} rounds", "até {0} rodadas", "hasta {0} rondas", "entro {0} turni", "bis {0} Runden"),
    ("campaign.best", "Best: {0} rounds", "Recorde: {0} rodadas", "Récord: {0} rondas", "Record: {0} turni", "Rekord: {0} Runden"),
    ("stage.GreenValley", "Green Valley", "Vale Verde", "Valle Verde", "Valle Verde", "Grünes Tal"),
    ("stage.GreenValley.description", "Open fields and a timid neighbor. A good place to learn: gather dice, look at the odds and advance.", "Campos abertos e um vizinho tímido. Bom lugar para aprender: junte dados, olhe as chances e avance.", "Campos abiertos y un vecino tímido. Buen lugar para aprender: junta dados, mira las probabilidades y avanza.", "Campi aperti e un vicino timido. Il posto giusto per imparare: raduna dadi, guarda le probabilità e avanza.", "Offene Felder und ein schüchterner Nachbar. Hier lernst du: Würfel sammeln, Chancen prüfen, vorrücken."),
    ("stage.OldForest", "Old Forest", "Floresta Antiga", "Bosque Antiguo", "Foresta Antica", "Alter Wald"),
    ("stage.OldForest.description", "The trees give the defender one extra point. One point decides many ties.", "As árvores dão um ponto extra ao defensor. Um ponto decide muitos empates.", "Los árboles dan un punto extra al defensor. Un punto decide muchos empates.", "Gli alberi danno un punto in più al difensore. Un punto decide molte parità.", "Die Bäume geben dem Verteidiger einen Punkt. Ein Punkt entscheidet oft bei Gleichstand."),
    ("stage.WindyHills", "Windy Hills", "Colinas Ventosas", "Colinas Ventosas", "Colline Ventose", "Windige Hügel"),
    ("stage.WindyHills.description", "Whoever holds the high ground gets two extra points. Take the hills, then make them attack you.", "Quem ocupa o alto ganha dois pontos. Tome as colinas e faça o rival atacar você.", "Quien ocupa la altura gana dos puntos. Toma las colinas y haz que el rival te ataque.", "Chi tiene le alture ha due punti in più. Prendi le colline e fatti attaccare lì.", "Wer die Höhen hält, bekommt zwei Punkte. Nimm die Hügel und lass den Gegner angreifen."),
    ("stage.FirstWall", "The First Wall", "O Primeiro Muro", "La Primera Muralla", "Il Primo Muro", "Die erste Mauer"),
    ("stage.FirstWall.description", "Fortified cities only fall to more dice than they hold. Concentrate your forces before knocking.", "Cidades fortificadas só caem com mais dados do que elas têm. Concentre forças antes de bater à porta.", "Las ciudades fortificadas solo caen con más dados de los que tienen. Concentra fuerzas antes de llamar.", "Le città fortificate cadono solo con più dadi di quanti ne hanno. Concentra le forze prima di bussare.", "Befestigte Städte fallen nur mit mehr Würfeln, als sie haben. Sammle deine Kräfte, bevor du anklopfst."),
    ("stage.TwoCrowns", "Two Crowns", "Duas Coroas", "Dos Coronas", "Due Corone", "Zwei Kronen"),
    ("stage.TwoCrowns.description", "Two rivals who also fight each other. Let them wear themselves out, but not for too long.", "Dois rivais que também lutam entre si. Deixe que se desgastem, mas não por muito tempo.", "Dos rivales que también luchan entre sí. Deja que se desgasten, pero no demasiado.", "Due rivali che si combattono anche tra loro. Lascia che si logorino, ma non troppo a lungo.", "Zwei Rivalen, die auch einander bekämpfen. Lass sie sich abnutzen, aber nicht zu lange."),
    ("stage.HighPass", "The High Pass", "O Passo Alto", "El Paso Alto", "Il Passo Alto", "Der hohe Pass"),
    ("stage.HighPass.description", "Mountains add three points to the defense. Going around is often cheaper than climbing.", "Montanhas somam três pontos à defesa. Contornar costuma ser mais barato que escalar.", "Las montañas suman tres puntos a la defensa. Rodear suele costar menos que escalar.", "Le montagne danno tre punti alla difesa. Aggirarle costa spesso meno che scalarle.", "Berge geben der Verteidigung drei Punkte. Umgehen ist oft billiger als klettern."),
    ("stage.IronRing", "The Iron Ring", "O Anel de Ferro", "El Anillo de Hierro", "L'Anello di Ferro", "Der eiserne Ring"),
    ("stage.IronRing.description", "A builder has filled the land with cities. Break the ring at its weakest link.", "Uma construtora encheu a terra de cidades. Quebre o anel no elo mais fraco.", "Una constructora llenó la tierra de ciudades. Rompe el anillo por el eslabón más débil.", "Una costruttrice ha riempito la terra di città. Spezza l'anello nel punto più debole.", "Eine Baumeisterin hat das Land mit Städten gefüllt. Sprenge den Ring am schwächsten Glied."),
    ("stage.BrokenCoast", "Broken Coast", "Costa Partida", "Costa Quebrada", "Costa Spezzata", "Zerklüftete Küste"),
    ("stage.BrokenCoast.description", "Four armies and very little room. Choose one front at a time.", "Quatro exércitos e pouco espaço. Escolha uma frente de cada vez.", "Cuatro ejércitos y poco espacio. Elige un frente a la vez.", "Quattro eserciti e poco spazio. Scegli un fronte alla volta.", "Vier Armeen und wenig Platz. Wähle immer nur eine Front."),
    ("stage.StoneCrown", "The Stone Crown", "A Coroa de Pedra", "La Corona de Piedra", "La Corona di Pietra", "Die Steinkrone"),
    ("stage.StoneCrown.description", "The highest walls of the realm are worth six points. A failed siege still wears the garrison down.", "Os muros mais altos do reino valem seis pontos. Mesmo um cerco fracassado desgasta a guarnição.", "Las murallas más altas del reino valen seis puntos. Incluso un asedio fallido desgasta la guarnición.", "Le mura più alte del regno valgono sei punti. Anche un assedio fallito logora la guarnigione.", "Die höchsten Mauern des Reichs zählen sechs Punkte. Auch eine gescheiterte Belagerung schwächt die Garnison."),
    ("stage.HighRollersThrone", "The High Roller's Throne", "O Trono do Apostador", "El Trono del Apostador", "Il Trono del Giocatore", "Der Würfelthron"),
    ("stage.HighRollersThrone.description", "Three masters, mountains, forests and walls. Everything you have learned, on a single map.", "Três mestres, montanhas, florestas e muros. Tudo o que você aprendeu, em um só mapa.", "Tres maestros, montañas, bosques y murallas. Todo lo que aprendiste, en un solo mapa.", "Tre maestri, montagne, foreste e mura. Tutto ciò che hai imparato, in una sola mappa.", "Drei Meister, Berge, Wälder und Mauern. Alles, was du gelernt hast, auf einer Karte."),

    // Rivals, terrain and levels.
    ("player.you", "You", "Você", "Tú", "Tu", "Du"),
    ("style.Cautious", "Cautious", "Cautelosa", "Cautelosa", "Prudente", "Vorsichtige"),
    ("style.Aggressive", "Aggressive", "Agressiva", "Agresiva", "Aggressiva", "Angreiferin"),
    ("style.Opportunist", "Opportunist", "Oportunista", "Oportunista", "Opportunista", "Opportunistin"),
    ("style.Builder", "Builder", "Construtora", "Constructora", "Costruttrice", "Baumeisterin"),
    ("skill.Novice", "Novice", "Novato", "Novato", "Principiante", "Anfänger"),
    ("skill.Easy", "Easy", "Fácil", "Fácil", "Facile", "Leicht"),
    ("skill.Normal", "Normal", "Normal", "Normal", "Normale", "Normal"),
    ("skill.Hard", "Hard", "Difícil", "Difícil", "Difficile", "Schwer"),
    ("terrain.Plains", "Plains", "Planície", "Llanura", "Pianura", "Ebene"),
    ("terrain.Forest", "Forest", "Floresta", "Bosque", "Foresta", "Wald"),
    ("terrain.Hills", "Hills", "Colina", "Colinas", "Colline", "Hügel"),
    ("terrain.Mountain", "Mountain", "Montanha", "Montaña", "Montagna", "Berge"),

    // Quick play.
    ("quick.size", "Map size", "Tamanho do mapa", "Tamaño del mapa", "Dimensione mappa", "Kartengröße"),
    ("size.Small", "Small", "Pequeno", "Pequeño", "Piccola", "Klein"),
    ("size.Medium", "Medium", "Médio", "Mediano", "Media", "Mittel"),
    ("size.Large", "Large", "Grande", "Grande", "Grande", "Groß"),
    ("quick.rivals", "Rivals", "Rivais", "Rivales", "Rivali", "Gegner"),
    ("quick.skill", "Difficulty", "Dificuldade", "Dificultad", "Difficoltà", "Schwierigkeit"),
    ("quick.map", "Map number", "Número do mapa", "Número del mapa", "Numero della mappa", "Kartennummer"),
    ("quick.randomMap", "Pick another map", "Sortear outro mapa", "Sortear otro mapa", "Estrai un'altra mappa", "Andere Karte auslosen"),
    ("quick.start", "Start", "Começar", "Empezar", "Inizia", "Starten"),
    ("quick.help", "The same map number and options always give the same map and rivals. The dice are always new.", "O mesmo número e as mesmas opções sempre dão o mesmo mapa e os mesmos rivais. Os dados são sempre novos.", "El mismo número y las mismas opciones dan siempre el mismo mapa y rivales. Los dados son siempre nuevos.", "Lo stesso numero e le stesse opzioni danno sempre la stessa mappa e gli stessi rivali. I dadi sono sempre nuovi.", "Gleiche Nummer und gleiche Optionen ergeben immer dieselbe Karte und dieselben Gegner. Die Würfel sind immer neu."),

    // Match.
    ("hud.numbers", "Lands {0} · Dice {1}", "Terras {0} · Dados {1}", "Tierras {0} · Dados {1}", "Terre {0} · Dadi {1}", "Land {0} · Würfel {1}"),
    ("hud.out", "Eliminated", "Fora da guerra", "Eliminado", "Eliminato", "Besiegt"),
    ("hud.round", "Round {0}", "Rodada {0}", "Ronda {0}", "Turno {0}", "Runde {0}"),
    ("turn.reinforce", "Reinforce: {0}", "Reforço: {0}", "Refuerzos: {0}", "Rinforzi: {0}", "Verstärkung: {0}"),
    ("turn.reinforce.help", "Click your territories to place dice. Right click takes one back.", "Clique nos seus territórios para colocar dados. O botão direito devolve.", "Haz clic en tus territorios para colocar dados. Botón derecho: quitar.", "Clicca sui tuoi territori per piazzare dadi. Tasto destro: riprendi.", "Klicke auf deine Gebiete, um Würfel zu setzen. Rechtsklick: zurück."),
    ("turn.placed.help", "All placed. Choose who attacks, or right click to take a die back.", "Tudo colocado. Escolha quem ataca ou devolva um dado com o botão direito.", "Todo colocado. Elige quién ataca o quita un dado con el botón derecho.", "Tutti piazzati. Scegli chi attacca o riprendi un dado col tasto destro.", "Alles gesetzt. Wähle, wer angreift, oder nimm per Rechtsklick zurück."),
    ("turn.attack", "Attack!", "Ataque!", "¡Ataca!", "Attacca!", "Angriff!"),
    ("turn.attack.help", "Click a territory with 2 or more dice, then an outlined neighbor.", "Clique em um território com 2 ou mais dados e depois em um vizinho destacado.", "Haz clic en un territorio con 2 o más dados y luego en un vecino marcado.", "Clicca un territorio con almeno 2 dadi e poi un vicino evidenziato.", "Klicke auf ein Gebiet mit 2 oder mehr Würfeln, dann auf ein markiertes."),
    ("turn.nothing.help", "No attack is possible. End your turn.", "Nenhum ataque é possível. Encerre o turno.", "No hay ataques posibles. Termina tu turno.", "Nessun attacco possibile. Termina il turno.", "Kein Angriff möglich. Beende deinen Zug."),
    ("turn.begin", "Start attacking", "Iniciar ataques", "Iniciar ataques", "Inizia gli attacchi", "Angriffe beginnen"),
    ("turn.skip", "Attack now (lose dice: {0})", "Atacar já (perde dados: {0})", "Atacar ya (pierdes {0})", "Attacca ora (dadi persi: {0})", "Jetzt angreifen (Verlust: {0})"),
    ("turn.end", "End turn", "Encerrar turno", "Terminar turno", "Termina turno", "Zug beenden"),
    ("turn.rival", "{0} is playing...", "{0} está jogando...", "{0} está jugando...", "{0} sta giocando...", "{0} ist am Zug..."),
    ("battle.conquered", "Territory conquered!", "Território conquistado!", "¡Territorio conquistado!", "Territorio conquistato!", "Gebiet erobert!"),
    ("battle.repelled", "Attack repelled", "Ataque repelido", "Ataque rechazado", "Attacco respinto", "Angriff abgewehrt"),
    ("battle.tie", "Tie: the defense holds", "Empate: a defesa resiste", "Empate: la defensa resiste", "Parità: la difesa regge", "Gleichstand: Abwehr hält"),
    ("tip.city", "City, wall level {0}", "Cidade, muro nível {0}", "Ciudad, muralla nivel {0}", "Città, mura livello {0}", "Stadt, Mauerstufe {0}"),
    ("tip.defense", "Defense +{0} · Holds {1} dice", "Defesa +{0} · Até {1} dados", "Defensa +{0} · Hasta {1} dados", "Difesa +{0} · Fino a {1} dadi", "Abwehr +{0} · Bis {1} Würfel"),
    ("tip.odds", "Chance to win: {0}%", "Chance de vencer: {0}%", "Probabilidad: {0}%", "Probabilità: {0}%", "Siegchance: {0}%"),
    ("check.WrongOwner", "Not a valid target", "Alvo inválido", "Objetivo no válido", "Bersaglio non valido", "Kein gültiges Ziel"),
    ("check.NotAdjacent", "Not a neighbor", "Não é vizinho", "No es vecino", "Non è confinante", "Kein Nachbargebiet"),
    ("check.TooFewDice", "Needs at least 2 dice", "Precisa de pelo menos 2 dados", "Necesita al menos 2 dados", "Servono almeno 2 dadi", "Braucht mindestens 2 Würfel"),
    ("check.WallsNeedMoreDice", "The walls require more dice than the defender has", "Os muros exigem mais dados que o defensor", "Las murallas exigen más dados que el defensor", "Le mura richiedono più dadi del difensore", "Mauern erfordern mehr Würfel als der Verteidiger"),

    // Result.
    ("result.victory", "Victory!", "Vitória!", "¡Victoria!", "Vittoria!", "Sieg!"),
    ("result.defeat", "Defeat", "Derrota", "Derrota", "Sconfitta", "Niederlage"),
    ("result.victory.text", "The whole map is yours.", "O mapa inteiro é seu.", "Todo el mapa es tuyo.", "Tutta la mappa è tua.", "Die ganze Karte gehört dir."),
    ("result.defeat.text", "Your last territory has fallen. The dice will be kinder next time.", "Seu último território caiu. Os dados serão mais gentis na próxima.", "Tu último territorio ha caído. Los dados serán más amables la próxima vez.", "Il tuo ultimo territorio è caduto. I dadi saranno più gentili la prossima volta.", "Dein letztes Gebiet ist gefallen. Nächstes Mal sind die Würfel gnädiger."),
    ("result.rounds", "Rounds: {0}", "Rodadas: {0}", "Rondas: {0}", "Turni: {0}", "Runden: {0}"),
    ("result.attacks", "Successful attacks: {0} of {1}", "Ataques bem-sucedidos: {0} de {1}", "Ataques exitosos: {0} de {1}", "Attacchi riusciti: {0} su {1}", "Erfolgreiche Angriffe: {0} von {1}"),
    ("result.newBest", "New record!", "Novo recorde!", "¡Nuevo récord!", "Nuovo record!", "Neuer Rekord!"),
    ("result.unlocked", "Unlocked: {0}", "Desbloqueada: {0}", "Desbloqueada: {0}", "Sbloccato: {0}", "Freigeschaltet: {0}"),
    ("result.next", "Next: {0}", "Próxima: {0}", "Siguiente: {0}", "Prossimo: {0}", "Weiter: {0}"),
    ("result.retry", "Play again", "Jogar de novo", "Jugar otra vez", "Gioca ancora", "Noch einmal"),
};

var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var folder = Path.Combine(root, "src", "DiceConquest", "Content", "Lang");
Directory.CreateDirectory(folder);

var seen = new HashSet<string>();
foreach (var entry in texts)
{
    if (!seen.Add(entry.Key))
    {
        throw new InvalidOperationException($"Duplicate key: {entry.Key}");
    }
}

// Keep accents readable in the files instead of \u00e9 escapes.
var options = new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
for (var language = 0; language < codes.Length; language++)
{
    var table = new Dictionary<string, string>();
    foreach (var entry in texts)
    {
        table[entry.Key] = language switch
        {
            0 => entry.En,
            1 => entry.Pt,
            2 => entry.Es,
            3 => entry.It,
            _ => entry.De,
        };
    }

    var path = Path.Combine(folder, $"{codes[language]}.json");
    File.WriteAllText(path, JsonSerializer.Serialize(table, options) + "\n");
    Console.WriteLine($"{path}: {table.Count} texts");
}
