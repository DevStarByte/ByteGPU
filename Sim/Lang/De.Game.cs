namespace ByteGPU.Sim;

static partial class De_
{
    public static readonly Dictionary<string, string> Game = new()
    {
        // Buttons and tooltips
        ["Save chip"] = "Chip speichern",
        ["All chips"] = "Alle Chips",
        ["Run tests"] = "Tests starten",
        ["Clear board"] = "Platine leeren",
        ["Next lesson"] = "Nächste Lektion",
        ["Menu (Esc)"] = "Menü (Esc)",
        ["Controls (F1)"] = "Steuerung (F1)",
        ["Lesson guide: how it works, tips and the quiz"] = "Lektionsleitfaden: so funktioniert's, Tipps und das Quiz",
        ["Undo (Ctrl+Z)"] = "Rückgängig (Strg+Z)",
        ["Redo (Ctrl+Shift+Z)"] = "Wiederholen (Strg+Umschalt+Z)",
        ["Add a note to the board"] = "Notiz auf die Platine setzen",
        ["Copy this board as a code to share"] = "Diese Platine als Code zum Teilen kopieren",
        ["Import a board from a code on your clipboard"] = "Platine aus einem Code in der Zwischenablage importieren",
        ["Reset the clock: clear all memory"] = "Takt zurücksetzen: gesamten Speicher löschen",
        ["Step"] = "Schritt",
        ["Advance the clock by one tick"] = "Den Takt um einen Schritt weiterschalten",
        ["Run the clock (two ticks a second)"] = "Takt laufen lassen (zwei Takte pro Sekunde)",
        ["tick {0}"] = "Takt {0}",
        ["Type a note, Enter to finish"] = "Notiz eingeben, Enter zum Beenden",
        ["Turn sound on"] = "Ton einschalten",
        ["Mute sound"] = "Ton ausschalten",
        ["Test playback: {0}. Click to change, even during a run."] = "Testwiedergabe: {0}. Klicken zum Ändern, auch während eines Laufs.",
        ["Skip"] = "Sofort",
        ["Fast"] = "Schnell",
        ["Skip playback"] = "Wiedergabe überspringen",
        ["Slow"] = "Langsam",
        ["Normal"] = "Normal",

        // Header readouts and panels
        ["Parts"] = "Bauteile",
        ["Cost"] = "Kosten",
        ["Passing"] = "Bestanden",
        ["Best"] = "Bestwert",
        ["Coach"] = "Coach",
        ["Frame"] = "Frame",
        ["Truth table"] = "Wahrheitstabelle",
        ["Timing"] = "Zeitverlauf",
        ["none"] = "keiner",
        ["no tests"] = "keine Tests",
        ["not run"] = "nicht getestet",
        ["not run yet"] = "noch nicht getestet",
        ["loop"] = "Schleife",
        ["loop!"] = "Schleife!",
        ["memory at tick {0}"] = "Speicher bei Takt {0}",
        ["{0} rows"] = "{0} Zeilen",
        ["{0} ticks, not run yet"] = "{0} Takte, noch nicht getestet",
        ["{0}/{1} ticks"] = "{0}/{1} Takte",
        ["{0}/{1} cases"] = "{0}/{1} Fälle",
        ["{0}/{1} pixels"] = "{0}/{1} Pixel",
        ["{0}/{1} pixels, {2} frames"] = "{0}/{1} Pixel, {2} Frames",
        ["run tests to render"] = "Tests starten zum Rendern",
        ["run tests to render, {0} frames"] = "Tests starten zum Rendern, {0} Frames",

        // Brief / inspector
        ["Lesson {0} of {1}"] = "Lektion {0} von {1}",
        ["Contract for {0}"] = "Auftrag für {0}",
        ["Chip workshop"] = "Chip-Werkstatt",
        ["Free build"] = "Freies Bauen",
        ["From {0}"] = "Von {0}",
        ["Pays {0} cr"] = "Zahlt {0} cr",
        ["Best profit {0} cr"] = "Bester Gewinn {0} cr",
        ["Unlocks {0}"] = "Schaltet {0} frei",
        ["{0} in, {1} out"] = "{0} ein, {1} aus",
        ["{0} in, {1} out. Costs {2} cr per part."] = "{0} rein, {1} raus. Kostet {2} cr pro Bauteil.",

        // Sidebar
        ["Tutorial"] = "Tutorial",
        ["Contracts"] = "Aufträge",
        ["Delivered"] = "Abgeliefert",
        ["Workshop"] = "Werkstatt",
        ["Top rank reached"] = "Höchster Rang erreicht",
        ["{0} at {1} cr"] = "{0} ab {1} cr",
        ["Tutorial {0}/{1} lessons"] = "Tutorial: {0}/{1} Lektionen",

        // Workshop
        ["Can't save yet"] = "Noch nicht speicherbar",
        ["{0} updated"] = "{0} aktualisiert",
        ["{0} saved"] = "{0} gespeichert",
        ["Every board and chip that uses it now runs the new version. It costs {0} cr per part."] = "Jede Platine und jeder Chip, der ihn nutzt, läuft jetzt mit der neuen Version. Er kostet {0} cr pro Bauteil.",
        ["It's in your parts bar for contracts and the sandbox, at {0} cr per part."] = "Er ist jetzt in deiner Bauteilleiste für Aufträge und die Sandbox, für {0} cr pro Bauteil.",

        // Share codes
        ["Code copied"] = "Code kopiert",
        ["Paste it anywhere to share this board. Anyone with the level open can import it with the import button. It's {0} characters long."] = "Füge ihn irgendwo ein, um diese Platine zu teilen. Wer das Level geöffnet hat, kann ihn mit dem Import-Knopf importieren. Er ist {0} Zeichen lang.",
        ["Can't import"] = "Import nicht möglich",
        ["the {0} chip in the workshop"] = "den Chip {0} in der Werkstatt",
        ["another level"] = "ein anderes Level",
        ["Code is for another level"] = "Code gehört zu einem anderen Level",
        ["This code is for {0}. Open that first, then import it."] = "Dieser Code ist für {0}. Öffne das zuerst und importiere ihn dann.",
        ["The code's inputs and outputs don't match this level."] = "Die Ein- und Ausgänge des Codes passen nicht zu diesem Level.",
        ["1 part you haven't unlocked here ({0}) was left out."] = "1 Bauteil, das du hier noch nicht freigeschaltet hast ({0}), wurde weggelassen.",
        ["{0} parts you haven't unlocked here ({1}) were left out."] = "{0} Bauteile, die du hier noch nicht freigeschaltet hast ({1}), wurden weggelassen.",
        ["You already have a different chip called {0}, so yours was kept."] = "Du hast schon einen anderen Chip namens {0}, deshalb wurde deiner behalten.",
        ["Custom chips in the code were added to your workshop."] = "Eigene Chips aus dem Code wurden deiner Werkstatt hinzugefügt.",
        ["Board imported"] = "Platine importiert",
        ["Undo puts your previous board back."] = "Mit Rückgängig bekommst du deine vorherige Platine zurück.",

        // Test runs
        ["Rendering animation"] = "Animation wird gerendert",
        ["Rendering frame"] = "Frame wird gerendert",
        ["Running your shader for every pixel of all {0} frames, {1} runs in all."] = "Dein Shader läuft für jedes Pixel aller {0} Frames, insgesamt {1} Durchläufe.",
        ["Running your shader once for each of the 64 pixels."] = "Dein Shader läuft einmal für jedes der 64 Pixel.",
        ["Running tests"] = "Tests laufen",
        ["Feeding all {0} input combinations through your circuit."] = "Alle {0} Eingangskombinationen laufen durch deine Schaltung.",
        ["Feeding {0} test cases through your circuit."] = "{0} Testfälle laufen durch deine Schaltung.",
        ["All {0} cases pass"] = "Alle {0} Fälle bestanden",
        ["{0} of {1} cases pass"] = "{0} von {1} Fällen bestanden",
        ["Mismatched pixels are outlined in red. The board now shows the first one:"] = "Falsche Pixel sind rot umrandet. Die Platine zeigt jetzt das erste davon:",
        ["The board now shows the first failing case:"] = "Die Platine zeigt jetzt den ersten fehlgeschlagenen Fall:",
        ["{0}\nwanted  {1}\nyours   {2}"] = "{0}\nsoll    {1}\nist     {2}",
        ["Running the clock"] = "Takt läuft",
        ["Stepping your circuit through {0} ticks, starting with all memory at zero."] = "Deine Schaltung wird {0} Takte lang durchgeschaltet, beginnend mit dem gesamten Speicher auf null.",
        ["All {0} ticks match"] = "Alle {0} Takte stimmen",
        ["{0} of {1} ticks match"] = "{0} von {1} Takten stimmen",
        ["Wrong ticks are marked red in the timing diagram. The first one:"] = "Falsche Takte sind im Zeitverlauf rot markiert. Der erste:",
        ["tick {0}: {1}\nwanted  {2}\nyours   {3}"] = "Takt {0}: {1}\nsoll    {2}\nist     {3}",
        ["{0} is now in your parts. Built with {1} parts."] = "{0} ist jetzt bei deinen Bauteilen. Gebaut mit {1} Bauteilen.",
        ["A full RGB frame, rendered by a GPU you built from a single NAND gate. Built with {0} parts."] = "Ein kompletter RGB-Frame, gerendert von einer GPU, die du aus einem einzigen NAND-Gatter gebaut hast. Gebaut mit {0} Bauteilen.",
        ["Built with {0} parts."] = "Gebaut mit {0} Bauteilen.",
        ["Signal loop"] = "Signalschleife",
        ["A trace feeds back into its own chain without passing through a memory part, so the output never settles. Remove that trace, or put a REG in the loop."] = "Eine Leitung führt in ihre eigene Kette zurück, ohne durch ein Speicherbauteil zu gehen, deshalb kommt der Ausgang nie zur Ruhe. Entferne diese Leitung oder setze ein REG in die Schleife.",

        // ---- Debugger (sandbox and workshop) ----
        ["Debug"] = "Debuggen",
        ["Step through your circuit and watch the signal reach one part at a time (F10)"] =
            "Geh deine Schaltung Schritt für Schritt durch und sieh zu, wie das Signal ein Bauteil nach dem anderen erreicht (F10)",
        ["Back to the inputs"] = "Zurück zu den Eingängen",
        ["Move the signal one part further (F10)"] = "Signal ein Bauteil weiter (F10)",
        ["Show the settled board"] = "Fertig berechnete Platine zeigen",
        ["Stop debugging"] = "Debuggen beenden",
        ["step {0}/{1}"] = "Schritt {0}/{1}",
        ["The inputs are set. Step to see which parts they reach first."] =
            "Die Eingänge stehen fest. Geh einen Schritt weiter, um zu sehen, welche Bauteile sie zuerst erreichen.",
        ["1 part settles on this step (outlined)."] = "In diesem Schritt steht 1 Bauteil fest (umrandet).",
        ["{0} parts settle on this step (outlined)."] = "In diesem Schritt stehen {0} Bauteile fest (umrandet).",
        ["Every part has settled. Step again to tick the clock."] =
            "Alle Bauteile stehen fest. Noch ein Schritt lässt den Takt weiterlaufen.",
        ["Every part has settled: this is what the board shows."] =
            "Alle Bauteile stehen fest: So sieht die Platine am Ende aus.",
        ["Fee paid up front"] = "Honorar im Voraus bezahlt",
        ["Paid when you take it"] = "Wird bei Annahme bezahlt",

        // ---- Run all inputs (sandbox and workshop) ----
        ["Run all inputs"] = "Alle Eingänge durchspielen",
        ["Feed every input combination through your circuit and fill in its truth table"] =
            "Spiel jede Kombination der Eingänge durch deine Schaltung und füll ihre Wahrheitstabelle aus",
        ["Running all inputs"] = "Alle Eingänge werden durchgespielt",
        ["All {0} combinations done"] = "Alle {0} Kombinationen durchgespielt",
        ["{0} is always 0"] = "{0} ist immer 0",
        ["{0} is always 1"] = "{0} ist immer 1",
        ["{0} is 1 in {1} of {2} rows"] = "{0} ist in {1} von {2} Zeilen 1",
        ["Part of the board loops back on itself without memory, so some outputs never settle. The table shows where they ended up."] =
            "Ein Teil der Platine führt ohne Speicher auf sich selbst zurück, deshalb kommen manche Ausgänge nie zur Ruhe. Die Tabelle zeigt, wo sie gelandet sind.",
        ["The truth table shows what your circuit outputs for each one."] =
            "Die Wahrheitstabelle zeigt, was deine Schaltung bei jeder davon ausgibt.",
    };
}
