namespace ByteGPU.Sim;

static partial class De_
{
    public static readonly Dictionary<string, string> Screens = new()
    {
        // ---------- pause menu ----------
        ["Resume"] = "Fortsetzen",
        ["Restart level"] = "Level neu starten",
        ["How to play"] = "Spielanleitung",
        ["Controls"] = "Steuerung",
        ["Settings"] = "Einstellungen",
        ["Main menu"] = "Hauptmenü",
        ["Quit game"] = "Spiel beenden",
        ["Free build"] = "Freies Bauen",
        ["Paused"] = "Pausiert",

        // ---------- settings ----------
        ["Slow"] = "Langsam",
        ["Normal"] = "Normal",
        ["Fast"] = "Schnell",
        ["Instant"] = "Sofort",
        ["You're on version {0}."] = "Du hast Version {0}.",
        ["Check now"] = "Jetzt prüfen",
        ["Done"] = "Fertig",
        ["Sound effects"] = "Soundeffekte",
        ["Volume"] = "Lautstärke",
        ["Signal animation"] = "Signal-Animation",
        ["Dots flowing along live wires"] = "Punkte fließen über aktive Leitungen",
        ["Straight wires"] = "Gerade Leitungen",
        ["Pin to pin in a straight line instead of routed traces"] = "Von Pin zu Pin in gerader Linie statt verlegter Bahnen",
        ["Test playback"] = "Test-Wiedergabe",
        ["How fast a test run steps through cases"] = "Wie schnell ein Testlauf die Fälle durchgeht",
        ["Fullscreen"] = "Vollbild",
        ["F11 also toggles it"] = "F11 schaltet es auch um",
        ["Updates"] = "Updates",
        ["Download new versions in the background"] = "Neue Versionen im Hintergrund laden",
        ["Version {0}"] = "Version {0}",

        // ---------- controls list ----------
        ["Pin to pin"] = "Pin zu Pin",
        ["Drag to connect a wire"] = "Ziehen, um eine Leitung zu verbinden",
        ["Ctrl + drop on a pin"] = "Strg + auf Pin loslassen",
        ["Connect and keep the wire for more pins"] = "Verbinden und die Leitung für weitere Pins behalten",
        ["Click input"] = "Eingang anklicken",
        ["Flip it between 0 and 1, or count a bus up"] = "Zwischen 0 und 1 umschalten oder einen Bus hochzählen",
        ["Ctrl + click input"] = "Strg + Klick auf Eingang",
        ["Count a bus down"] = "Einen Bus herunterzählen",
        ["Right-click"] = "Rechtsklick",
        ["Remove a part or wire"] = "Bauteil oder Leitung entfernen",
        ["Drag empty space"] = "Auf freier Fläche ziehen",
        ["Select parts (Shift adds to the selection)"] = "Bauteile auswählen (Umschalt erweitert die Auswahl)",
        ["Right-drag"] = "Rechts ziehen",
        ["Pan the board"] = "Platine verschieben",
        ["Ctrl + Z / Shift + Z"] = "Strg + Z / Umschalt + Z",
        ["Undo / redo"] = "Rückgängig / Wiederholen",
        ["Ctrl + C / X / V"] = "Strg + C / X / V",
        ["Copy, cut and paste parts"] = "Bauteile kopieren, ausschneiden und einfügen",
        ["Ctrl + D"] = "Strg + D",
        ["Duplicate the selection"] = "Auswahl duplizieren",
        ["Remove the selected parts"] = "Ausgewählte Bauteile entfernen",
        ["C over a wire / part"] = "C über Leitung / Bauteil",
        ["Cycle its color (over a selected part: all selected)"] = "Farbe wechseln (über ausgewähltem Bauteil: alle ausgewählten)",
        ["Share buttons"] = "Teilen-Buttons",
        ["Copy a board as a code, or import one"] = "Platine als Code kopieren oder einen importieren",
        ["Double-click a part"] = "Doppelklick auf Bauteil",
        ["Look inside it: see how it's built"] = "Hineinschauen: sehen, wie es gebaut ist",
        ["Pencil button"] = "Stift-Button",
        ["Add a note; double-click a note to edit it"] = "Notiz hinzufügen; Doppelklick auf eine Notiz bearbeitet sie",
        ["Shift + click"] = "Umschalt + Klick",
        ["Place several of the same part"] = "Mehrere gleiche Bauteile platzieren",
        ["Scroll / Home"] = "Mausrad / Pos1",
        ["Zoom the board / fit it to the view"] = "Platine zoomen / an die Ansicht anpassen",
        ["Pause menu"] = "Pausenmenü",
        ["Show these controls"] = "Diese Steuerung anzeigen",
        ["Got it"] = "Verstanden",

        // ---------- how to play ----------
        ["The goal"] = "Das Ziel",
        ["Each level asks for a circuit. Wire parts between the inputs on the left and the outputs on the right so every input combination gives the wanted output."] =
            "Jedes Level verlangt eine Schaltung. Verbinde Bauteile zwischen den Eingängen links und den Ausgängen rechts, sodass jede Eingangskombination die gewünschte Ausgabe liefert.",
        ["Building"] = "Bauen",
        ["Pick a part from the bar above the board and click to drop it. Drag from one pin to another to wire them. An input pin takes one wire; an output can feed as many as you like."] =
            "Wähle ein Bauteil aus der Leiste über der Platine und klicke, um es abzulegen. Ziehe von einem Pin zum anderen, um sie zu verbinden. Ein Eingangspin nimmt eine Leitung; ein Ausgang kann beliebig viele speisen.",
        ["Testing"] = "Testen",
        ["Run tests plays every input combination through your circuit. Results only show once the run has finished."] =
            "„Tests starten“ schickt jede Eingangskombination durch deine Schaltung. Ergebnisse erscheinen erst, wenn der Lauf fertig ist.",
        ["Unlocking"] = "Freischalten",
        ["Each tutorial lesson turns the circuit you built into a chip in your parts bar, so you build on your own earlier work."] =
            "Jede Tutorial-Lektion macht aus deiner Schaltung einen Chip in deiner Bauteilleiste, so baust du auf deiner eigenen früheren Arbeit auf.",
        ["Memory and the clock"] = "Speicher und Takt",
        ["After the basics, the Memory chapter adds REG, a part that remembers. Clocked boards run in ticks: each tick the logic settles, then every memory part stores its input. Use Step and Play on the board to run the clock, and the timing diagram to check every tick. For the brave: CLK gives you the bare clock signal, so you can build memory yourself from NAND gates wired in loops."] =
            "Nach den Grundlagen bringt das Kapitel Speicher REG, ein Bauteil, das sich etwas merkt. Getaktete Platinen laufen in Takten: In jedem Takt stabilisiert sich die Logik, dann speichert jedes Speicherbauteil seinen Eingang. Mit Schritt und Abspielen auf der Platine lässt du den Takt laufen, und im Zeitdiagramm prüfst du jeden Takt. Für Mutige: CLK liefert das nackte Taktsignal, damit kannst du Speicher selbst aus NAND-Gattern in Schleifen bauen.",
        ["Chip workshop"] = "Chip-Werkstatt",
        ["After the tutorial you can design your own parts: name a chip, pick its pins, build what's inside and save it. Your chips show up in the parts bar for contracts and the sandbox, priced at what their insides cost. Chips can hold memory too, up to 6 bits."] =
            "Nach dem Tutorial kannst du eigene Bauteile entwerfen: Gib einem Chip einen Namen, wähle seine Pins, baue sein Inneres und speichere ihn. Deine Chips erscheinen in der Bauteilleiste für Aufträge und die Sandbox, zum Preis ihres Innenlebens. Chips können auch Speicher enthalten, bis zu 6 Bit.",
        ["Achievements"] = "Erfolge",
        ["Milestones for your progress and for clever or frugal builds, a few of them secret. See them all from the main menu."] =
            "Meilensteine für deinen Fortschritt und für clevere oder sparsame Bauten, ein paar davon geheim. Alle findest du im Hauptmenü.",
        ["Shaders"] = "Shader",
        ["In the Graphics chapter and on shader jobs your circuit runs once for every pixel of an 8×8 screen, given that pixel's X and Y. That is exactly what a GPU does, millions of times per frame."] =
            "Im Kapitel „Grafik“ und bei Shader-Aufträgen läuft deine Schaltung einmal für jedes Pixel eines 8×8-Bildschirms und bekommt dessen X und Y. Genau das macht eine GPU, millionenfach pro Frame.",
        ["Contracts"] = "Aufträge",
        ["Once the tutorial is done, clients post jobs on the contract board: fridges, coffee machines, lifts, game consoles. Delivered contracts pay credits, and credits raise your rank so bigger clients will hire you."] =
            "Nach dem Tutorial stellen Kunden Aufträge auf die Auftragstafel: Kühlschränke, Kaffeemaschinen, Aufzüge, Spielkonsolen. Abgelieferte Aufträge bringen Credits, und Credits heben deinen Rang, damit dich größere Kunden engagieren.",
        ["Press F1 at any time to see every mouse and keyboard control."] = "Drück jederzeit F1, um die gesamte Maus- und Tastatursteuerung zu sehen.",

        // ---------- new chip ----------
        ["e.g. MAJORITY"] = "z. B. MAJORITY",
        ["e.g. A, B, C"] = "z. B. A, B, C",
        ["e.g. OUT"] = "z. B. OUT",
        ["Create chip"] = "Chip erstellen",
        ["Cancel"] = "Abbrechen",
        ["New chip"] = "Neuer Chip",
        ["Name your part and list its pins. You'll build what's inside on the next screen."] =
            "Gib deinem Bauteil einen Namen und liste seine Pins auf. Das Innere baust du auf dem nächsten Bildschirm.",
        ["Name"] = "Name",
        ["Up to {0} characters. It's shown on the part."] = "Bis zu {0} Zeichen. Er steht auf dem Bauteil.",
        ["Inputs"] = "Eingänge",
        ["Outputs"] = "Ausgänge",

        // ---------- chip actions / delete ----------
        ["{0} cr per part"] = "{0} cr pro Bauteil",
        ["Inputs: {0}"] = "Eingänge: {0}",
        ["Outputs: {0}"] = "Ausgänge: {0}",
        ["Built from: {0}"] = "Gebaut aus: {0}",
        ["Used inside: {0}"] = "Verwendet in: {0}",
        ["Edit chip"] = "Chip bearbeiten",
        ["Delete chip"] = "Chip löschen",
        ["{0} uses this chip. Delete that first."] = "{0} verwendet diesen Chip. Lösche das zuerst.",
        ["Back"] = "Zurück",
        ["Keep it"] = "Behalten",
        ["Delete {0}"] = "{0} löschen",
        ["Delete {0}?"] = "{0} löschen?",
        ["Boards that use this chip lose those parts the next time you open them. This can't be undone."] =
            "Platinen mit diesem Chip verlieren diese Bauteile, wenn du sie das nächste Mal öffnest. Das lässt sich nicht rückgängig machen.",

        // ---------- inside a part ----------
        ["Inside {0}"] = "In {0}",
        ["Close"] = "Schließen",
        ["Step clock"] = "Takt-Schritt",
        ["Advance the clock by one tick"] = "Den Takt um einen Schritt weiterschalten",
        ["Reset"] = "Zurücksetzen",
        ["Clear all memory"] = "Gesamten Speicher löschen",
        ["Click an input to flip it. Double-click a part to look inside that one too. Scroll to zoom, right-drag to pan."] =
            "Klick auf einen Eingang schaltet ihn um. Doppelklick auf ein Bauteil zeigt auch dessen Inneres. Mausrad zoomt, rechts ziehen verschiebt.",

        // ---------- contract brief ----------
        ["From {0}"] = "Von {0}",
        ["Fee"] = "Honorar",
        ["Your best profit"] = "Dein bester Gewinn",
        ["Rebuild it cheaper"] = "Günstiger neu bauen",
        ["Accept contract"] = "Auftrag annehmen",
        ["Decline offer"] = "Angebot ablehnen",
        ["Back to the board"] = "Zurück zur Tafel",

        // ---------- level complete ----------
        ["Tutorial complete"] = "Tutorial abgeschlossen",
        ["Lesson complete"] = "Lektion abgeschlossen",
        ["You've built every basic chip from a single NAND gate. Clients have noticed: the contract board is open."] =
            "Du hast jeden Grundchip aus einem einzigen NAND-Gatter gebaut. Die Kunden sind aufmerksam geworden: Die Auftragstafel ist offen.",
        ["Built with {0} parts."] = "Mit {0} Bauteilen gebaut.",
        ["Open the contract board"] = "Auftragstafel öffnen",
        ["Next lesson"] = "Nächste Lektion",
        ["Keep building"] = "Weiterbauen",
        ["New part: {0}"] = "Neues Bauteil: {0}",
        ["It's in your parts bar from now on."] = "Ab jetzt ist es in deiner Bauteilleiste.",
        ["Parts ({0})"] = "Bauteile ({0})",
        ["Profit"] = "Gewinn",
        ["No change"] = "Keine Änderung",
        ["Balance {0} cr"] = "Kontostand {0} cr",
        ["Your GPU is complete"] = "Deine GPU ist fertig",
        ["Contract delivered"] = "Auftrag abgeliefert",
        ["Credits earned"] = "Verdiente Credits",
        ["Credits gained over your last build"] = "Credits mehr als bei deinem letzten Bau",
        ["Your best build for this job made {0} cr. Beat that with cheaper parts to earn more."] =
            "Dein bester Bau für diesen Auftrag brachte {0} cr. Schlag das mit günstigeren Bauteilen, um mehr zu verdienen.",
        ["Promoted to {0}"] = "Befördert zum {0}",
        ["New clients will hire you now. Check the contract board."] = "Jetzt engagieren dich neue Kunden. Schau auf die Auftragstafel.",
        ["{0} writes: \"It works. Our own chip, rendering our own frame. Welcome to the team.\""] =
            "{0} schreibt: „Es funktioniert. Unser eigener Chip rendert unser eigenes Frame. Willkommen im Team.“",
        ["{0} signed off on it."] = "{0} hat es abgenommen.",
        ["Back to the contract board"] = "Zurück zur Auftragstafel",

        // ---------- career screen ----------
        ["Milestones from your career as a chip designer. Some are for progress, some reward clever or frugal builds, and a few are secret until you find them."] =
            "Meilensteine deiner Karriere als Chipdesigner. Manche gibt es für Fortschritt, manche belohnen clevere oder sparsame Bauten, und ein paar bleiben geheim, bis du sie findest.",
        ["Unlocked"] = "Freigeschaltet",
        ["Still to earn"] = "Noch zu verdienen",
        ["Nothing yet. Start the tutorial and the first one comes quickly."] = "Noch nichts. Starte das Tutorial, dann kommt der erste schnell.",
        ["Design your own parts. Name a chip, choose its pins and build what's inside from the parts you have. Saved chips appear in your parts bar for contracts and the sandbox, priced at what their insides cost."] =
            "Entwirf eigene Bauteile. Gib einem Chip einen Namen, wähle seine Pins und baue sein Inneres aus deinen Bauteilen. Gespeicherte Chips erscheinen in deiner Bauteilleiste für Aufträge und die Sandbox, zum Preis ihres Innenlebens.",
        ["Chips"] = "Chips",
        ["Tutorial"] = "Tutorial",
        ["Learn the trade by building the basic chips yourself. Each lesson adds its chip to your parts. Finish all of them and clients start sending you contracts."] =
            "Lerne das Handwerk, indem du die Grundchips selbst baust. Jede Lektion fügt ihren Chip zu deinen Bauteilen hinzu. Schaffst du alle, schicken dir Kunden Aufträge.",
        ["Lessons"] = "Lektionen",
        ["Basics"] = "Grundlagen",
        ["{0} (after the basics)"] = "{0} (nach den Grundlagen)",
        ["Contract board"] = "Auftragstafel",
        ["Featured"] = "Empfohlen",
        ["Offers"] = "Angebote",
        ["No new offers right now. Deliver more jobs or rank up and clients will get in touch."] =
            "Gerade keine neuen Angebote. Liefere mehr Aufträge ab oder steig im Rang auf, dann melden sich Kunden.",
        ["Delivered"] = "Abgeliefert",
        ["Lesson {0:00}"] = "Lektion {0:00}",
        ["Builds {0}"] = "Baut {0}",
        ["{0} cr profit"] = "{0} cr Gewinn",
        ["Improve it"] = "Verbessern",
        ["Needs earlier jobs"] = "Braucht frühere Aufträge",
        ["Locked"] = "Gesperrt",
        ["Secret"] = "Geheim",
        ["You're on your way to something…"] = "Du bist auf dem Weg zu etwas …",
        ["Keep playing to discover this one."] = "Spiel weiter, um diesen zu entdecken.",
        ["Design a new part"] = "Ein neues Bauteil entwerfen",
        ["{0} in, {1} out"] = "{0} ein, {1} aus",
        ["Debugging"] = "Debuggen",
        ["In the sandbox and the chip workshop, press Debug on the board (or F10) to step through your circuit. Each step moves the signal one part further: parts it hasn't reached are greyed out, and the ones it just reached are outlined. With memory on the board, stepping past the end ticks the clock."] =
            "In der Sandbox und in der Chip-Werkstatt kannst du auf der Platine „Debuggen“ drücken (oder F10), um deine Schaltung Schritt für Schritt durchzugehen. Jeder Schritt bringt das Signal ein Bauteil weiter: Bauteile, die es noch nicht erreicht hat, sind ausgegraut, und die gerade erreichten sind umrandet. Ist Speicher auf der Platine, lässt ein Schritt nach dem Ende den Takt weiterlaufen.",

        // ---- Company name ----
        ["Found your company"] = "Gründe deine Firma",
        ["Rename your company"] = "Firma umbenennen",
        ["Clients don't hire people, they hire companies. Name yours before you take your first contract."] =
            "Kunden beauftragen keine Personen, sondern Firmen. Gib deiner einen Namen, bevor du den ersten Auftrag annimmst.",
        ["Pick a new name. Your contracts, credits and rank stay as they are."] =
            "Wähle einen neuen Namen. Deine Aufträge, Credits und dein Rang bleiben, wie sie sind.",
        ["Company name"] = "Firmenname",
        ["e.g. Northwind Silicon"] = "z. B. Nordwind Silizium",
        ["Up to {0} characters. Clients see it on every contract."] = "Bis zu {0} Zeichen. Kunden sehen ihn bei jedem Auftrag.",
        ["Found company"] = "Firma gründen",
        ["Rename company"] = "Firma umbenennen",
        ["Not now"] = "Nicht jetzt",
        ["Give your company a name of at least {0} characters."] = "Gib deiner Firma einen Namen mit mindestens {0} Zeichen.",
        ["Company names can be up to {0} characters."] = "Firmennamen dürfen höchstens {0} Zeichen haben.",
        ["Use letters, numbers and punctuation only."] = "Verwende nur Buchstaben, Zahlen und Satzzeichen.",
        ["Company"] = "Firma",
        ["Rename"] = "Umbenennen",
        ["{0}, {1}"] = "{0}, {1}",

        // ---- Company money: fees up front, parts paid on delivery ----
        ["Clients post jobs here and new offers turn up as you deliver. Take a job and the client pays the fee up front; the parts you build with are paid from your company's money when you deliver. Give a job back unfinished and you repay the fee. Higher ranks bring bigger clients."] =
            "Hier stellen Kunden Aufträge ein, und mit jeder Lieferung kommen neue Angebote. Nimmst du einen Auftrag an, zahlt der Kunde das Honorar sofort; die Bauteile bezahlst du bei der Lieferung aus der Firmenkasse. Gibst du einen Auftrag unfertig zurück, zahlst du das Honorar zurück. Höhere Ränge bringen größere Kunden.",
        ["Your company's money"] = "Das Geld deiner Firma",
        ["In progress"] = "In Arbeit",
        ["paid up front"] = "Vorauszahlung",
        ["Your money"] = "Deine Kasse",
        ["Continue the job"] = "Auftrag fortsetzen",
        ["Accept contract (+{0} cr now)"] = "Auftrag annehmen (+{0} cr sofort)",
        ["Give the job back (repay {0} cr)"] = "Auftrag zurückgeben ({0} cr zurückzahlen)",
        ["You've delivered this one. A cheaper build raises your best profit, which counts toward your rank. It costs nothing to try."] =
            "Diesen Auftrag hast du schon geliefert. Ein günstigerer Aufbau erhöht deinen besten Gewinn, und der zählt für deinen Rang. Ausprobieren kostet nichts.",
        ["The client has paid the fee. Your parts are paid from your company's money when you deliver. Give the job back and you repay the fee."] =
            "Der Kunde hat das Honorar bezahlt. Deine Bauteile bezahlst du bei der Lieferung aus der Firmenkasse. Gibst du den Auftrag zurück, zahlst du das Honorar zurück.",
        ["The client pays the fee as soon as you accept. Your parts are paid from your company's money when you deliver, so cheaper builds keep more. Prices are on the part buttons."] =
            "Der Kunde zahlt das Honorar, sobald du annimmst. Deine Bauteile bezahlst du bei der Lieferung aus der Firmenkasse, mit günstigeren Aufbauten bleibt also mehr übrig. Die Preise stehen auf den Bauteil-Buttons.",
        ["Fee (paid up front)"] = "Honorar (im Voraus bezahlt)",

        // ---- Look inside: your results ----
        ["Your results"] = "Deine Ergebnisse",
        ["How it behaves"] = "So verhält es sich",
        ["All {0} ticks pass"] = "Alle {0} Takte bestanden",
        ["{0} of {1} ticks pass"] = "{0} von {1} Takten bestanden",
        ["Built with {0} parts"] = "Gebaut mit {0} Bauteilen",
        ["Your best: {0} parts"] = "Dein Bestwert: {0} Bauteile",
        ["Solved with nothing but NAND gates"] = "Nur mit NAND-Gattern gelöst",
        ["Parts cost {0} cr"] = "Bauteile kosten {0} cr",

        // ---------- Buses (shared with ByteCPU) ----------
        ["Different widths"] = "Unterschiedliche Breiten",
        ["That output carries {0} bits and the input takes {1}. A bus only connects to a bus of the same width: use SPLIT4 to get at its wires, or JOIN4 to make wires into a bus."] =
            "Dieser Ausgang trägt {0} Bits, der Eingang nimmt {1}. Ein Bus verbindet sich nur mit einem Bus derselben Breite: Mit SPLIT4 kommst du an seine Leitungen, mit JOIN4 machst du aus Leitungen einen Bus.",
        ["Pin names separated by commas, up to {0}. Write A:4 for a 4-bit bus."] = "Pin-Namen durch Kommas getrennt, bis zu {0}. Schreib A:4 für einen 4-Bit-Bus.",
        ["A bus pin carries 1 to {0} bits, like A:4."] = "Ein Bus-Pin trägt 1 bis {0} Bits, zum Beispiel A:4.",
        ["A chip can have at most {0} input bits in all."] = "Ein Chip kann insgesamt höchstens {0} Eingangsbits haben.",
        ["A chip can have at most {0} output bits in all."] = "Ein Chip kann insgesamt höchstens {0} Ausgangsbits haben.",
        ["Splits a 4-bit bus into its four wires: B0 is the low bit (worth 1), B3 the high bit (worth 8)."] =
            "Teilt einen 4-Bit-Bus in seine vier Leitungen auf: B0 ist das niedrigste Bit (zählt 1), B3 das höchste (zählt 8).",
        ["Joins four wires into a 4-bit bus: B0 is the low bit (worth 1), B3 the high bit (worth 8)."] =
            "Bündelt vier Leitungen zu einem 4-Bit-Bus: B0 ist das niedrigste Bit (zählt 1), B3 das höchste (zählt 8).",
        ["Always 1. Wire it to an input that should stay on, like a LOAD that stores on every tick. An input with nothing wired to it reads 0."] =
            "Immer 1. Verbinde es mit einem Eingang, der immer an sein soll, etwa einem LOAD, das in jedem Takt speichert. Ein Eingang, an dem nichts hängt, liest 0.",
    };
}
