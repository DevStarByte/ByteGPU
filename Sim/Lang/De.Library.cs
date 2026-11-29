namespace ByteGPU.Sim;

static partial class De_
{
    public static readonly Dictionary<string, string> Library = new()
    {
        // ---------- Chapter names (Level.Chapter; compare in English, show via Loc.T) ----------
        ["Basics"] = "Grundlagen",
        ["Memory"] = "Speicher",
        ["Graphics"] = "Grafik",
        ["Memory (after the basics)"] = "Speicher (nach den Grundlagen)",
        ["{0} (after the basics)"] = "{0} (nach den Grundlagen)",

        // ---------- Chip summaries ----------
        ["Y is 0 only when A and B are both 1, otherwise 1. \"Not AND\": every other gate can be built from NANDs."] =
            "Y ist nur dann 0, wenn A und B beide 1 sind, sonst 1. „Nicht UND“: Jedes andere Gatter lässt sich aus NANDs bauen.",
        ["Flips the signal: Y is 1 when A is 0, and 0 when A is 1."] =
            "Kehrt das Signal um: Y ist 1, wenn A 0 ist, und 0, wenn A 1 ist.",
        ["Y is 1 only when A and B are both 1."] =
            "Y ist nur dann 1, wenn A und B beide 1 sind.",
        ["Y is 1 when A or B (or both) is 1."] =
            "Y ist 1, wenn A oder B (oder beide) 1 ist.",
        ["Y is 1 only when A and B are both 0. \"Not OR\": like NAND, every other gate can be built from NORs."] =
            "Y ist nur dann 1, wenn A und B beide 0 sind. „Nicht ODER“: Wie bei NAND lässt sich jedes andere Gatter aus NORs bauen.",
        ["Y is 1 when A and B differ, 0 when they are the same."] =
            "Y ist 1, wenn sich A und B unterscheiden, und 0, wenn sie gleich sind.",
        ["Y is 1 when A and B are the same, 0 when they differ. An equality check for one bit."] =
            "Y ist 1, wenn A und B gleich sind, und 0, wenn sie sich unterscheiden. Ein Gleichheitstest für ein Bit.",
        ["Adds two bits. SUM is the low bit of A + B, CARRY is 1 when both are 1 (1 + 1 = 10 in binary)."] =
            "Addiert zwei Bits. SUM ist das niedrige Bit von A + B, CARRY ist 1, wenn beide 1 sind (1 + 1 = 10 im Binärsystem).",
        ["Adds three bits: A + B + CIN. SUM is the low bit, COUT the carry into the next column."] =
            "Addiert drei Bits: A + B + CIN. SUM ist das niedrige Bit, COUT der Übertrag in die nächste Stelle.",
        ["A switch: OUT follows A when SEL is 0, and B when SEL is 1."] =
            "Ein Umschalter: OUT folgt A, wenn SEL 0 ist, und B, wenn SEL 1 ist.",
        ["Adds two 2-bit numbers (0 to 3 each). A0 and B0 are the low bits; S2 S1 S0 is the sum (0 to 6)."] =
            "Addiert zwei 2-Bit-Zahlen (jeweils 0 bis 3). A0 und B0 sind die niedrigen Bits; S2 S1 S0 ist die Summe (0 bis 6).",
        ["EQ is 1 when the 3-bit numbers A and B are equal."] =
            "EQ ist 1, wenn die 3-Bit-Zahlen A und B gleich sind.",
        ["Shader: ON for every other 2-by-2 square of the 8-by-8 screen, giving a checkerboard."] =
            "Shader: ON für jedes zweite 2×2-Feld des 8×8-Bildschirms – ergibt ein Schachbrett.",
        ["Shader: ON where X equals Y, drawing a diagonal line."] =
            "Shader: ON, wo X gleich Y ist – zeichnet eine diagonale Linie.",
        ["Shader: ON along the outer edge of the screen (X or Y is 0 or 7)."] =
            "Shader: ON entlang des äußeren Bildschirmrands (X oder Y ist 0 oder 7).",
        ["Shader: diagonal stripes two pixels wide."] =
            "Shader: diagonale Streifen, zwei Pixel breit.",
        ["Shader: lights the column X that equals the frame number F, so a line sweeps across over time."] =
            "Shader: leuchtet in der Spalte X, die der Frame-Nummer F entspricht, sodass eine Linie mit der Zeit über den Bildschirm wandert.",
        ["Shader: stripes that move one step each frame."] =
            "Shader: Streifen, die sich mit jedem Frame einen Schritt weiterbewegen.",
        ["Memory: on each clock tick, stores D. Q shows what D was one tick ago."] =
            "Speicher: Speichert bei jedem Takt D. Q zeigt, was D einen Takt zuvor war.",
        ["Memory: on each clock tick where T is 1, Q flips. When T is 0, Q stays."] =
            "Speicher: Bei jedem Takt, in dem T 1 ist, kippt Q. Ist T 0, bleibt Q, wie es ist.",
        ["Memory: on a tick where LOAD is 1, stores D. Otherwise Q keeps its value."] =
            "Speicher: Speichert D in einem Takt, in dem LOAD 1 ist. Sonst behält Q seinen Wert.",
        ["Memory: a 2-bit counter. On each tick where EN is 1, Q1 Q0 counts up by one (0, 1, 2, 3, then back to 0)."] =
            "Speicher: ein 2-Bit-Zähler. Bei jedem Takt, in dem EN 1 ist, zählt Q1 Q0 um eins hoch (0, 1, 2, 3, dann wieder 0).",
        ["The clock signal: 0 while the logic settles, then a short pulse of 1 on every tick. With it, NAND gates wired in loops can remember, just like a REG."] =
            "Das Taktsignal: 0, während sich die Logik einschwingt, dann bei jedem Takt ein kurzer 1-Impuls. Damit können NAND-Gatter, die in Schleifen verschaltet sind, sich etwas merken – genau wie ein REG.",

        // ---------- Level titles ----------
        ["Delay line"] = "Verzögerungsleitung",
        ["Fridge door module"] = "Kühlschranktür-Modul",
        ["Espresso interlock"] = "Espresso-Verriegelung",
        ["Compressor control"] = "Kompressorsteuerung",
        ["Garage door safety"] = "Garagentor-Sicherung",
        ["Keypad lock"] = "Tastenschloss",
        ["Floor arrival"] = "Stockwerk erreicht",
        ["Ice dispenser"] = "Eisspender",
        ["Coin counter"] = "Münzzähler",
        ["Pedestrian crossing"] = "Fußgängerampel",
        ["Seatbelt chime"] = "Gurtwarner",
        ["Three-way stair light"] = "Treppenhaus-Kreuzschaltung",
        ["Smart doorbell"] = "Smarte Türklingel",
        ["Garden sprinkler"] = "Rasensprenger",
        ["Washer door lock"] = "Waschmaschinen-Türsperre",
        ["Microwave interlock"] = "Mikrowellen-Verriegelung",
        ["Battery charger"] = "Akku-Ladegerät",
        ["Return-to-home"] = "Rückkehr nach Hause",
        ["Pool gate alarm"] = "Pooltor-Alarm",
        ["Triple-redundant sensor"] = "Dreifach redundanter Sensor",
        ["Parity bit"] = "Paritätsbit",
        ["Sign segment decoder"] = "Schilder-Decoder",
        ["Greenhouse climate"] = "Gewächshausklima",
        ["4-way data selector"] = "4-fach-Datenwähler",
        ["Score adder"] = "Punkte-Addierer",
        ["Two-person vault"] = "Vier-Augen-Tresor",
        ["Press detector"] = "Tastendruck-Erkennung",
        ["Turn signal"] = "Blinker",
        ["Metro turnstile"] = "U-Bahn-Drehkreuz",
        ["Traffic light cycle"] = "Ampelzyklus",
        ["Coin credit"] = "Münzguthaben",
        ["Splash screen"] = "Startbildschirm",
        ["Loading bar"] = "Ladebalken",
        ["HUD border"] = "HUD-Rahmen",
        ["Speed lines"] = "Speed-Lines",
        ["First frame (RGB)"] = "Erster Frame (RGB)",
        ["Frame timer"] = "Frame-Zähler",
        ["Scrolling column"] = "Wandernde Spalte",
        ["Marching stripes"] = "Laufende Streifen",
        ["Blinking cursor"] = "Blinkender Cursor",
        ["Animated title (RGB)"] = "Animierter Titel (RGB)",
        ["Sandbox"] = "Sandbox",

        // ---------- Contract contacts (names stay, roles translated) ----------
        ["Mara Lind, product lead"] = "Mara Lind, Produktleitung",
        ["Teo Vance, hardware"] = "Teo Vance, Hardware",
        ["Ruth Okafor, safety engineer"] = "Ruth Okafor, Sicherheitsingenieurin",
        ["Ines Duarte, field ops"] = "Ines Duarte, Außendienst",
        ["Jun Park, controls"] = "Jun Park, Steuerungstechnik",
        ["Sal Moreno, owner"] = "Sal Moreno, Inhaber",
        ["Dana Wiik, traffic systems"] = "Dana Wiik, Verkehrstechnik",
        ["Ola Brandt, cabin electronics"] = "Ola Brandt, Innenraumelektronik",
        ["Pia Romero, installer"] = "Pia Romero, Elektroinstallation",
        ["Eli Hart, firmware"] = "Eli Hart, Firmware",
        ["Noor Aziz, irrigation"] = "Noor Aziz, Bewässerung",
        ["Lena Voss, appliance safety"] = "Lena Voss, Gerätesicherheit",
        ["Omar Said, product safety"] = "Omar Said, Produktsicherheit",
        ["Tariq Lund, power systems"] = "Tariq Lund, Energietechnik",
        ["Mei Tan, flight software"] = "Mei Tan, Flugsoftware",
        ["Ivo Petrov, safety"] = "Ivo Petrov, Sicherheit",
        ["Freya Holm, avionics"] = "Freya Holm, Avionik",
        ["Sana Iqbal, protocols"] = "Sana Iqbal, Protokolle",
        ["Rafael Cruz, LED signs"] = "Rafael Cruz, LED-Schilder",
        ["Bea Lindqvist, cabinet hardware"] = "Bea Lindqvist, Gehäuse-Hardware",
        ["Victor Hale, security"] = "Victor Hale, Sicherheitsdienst",
        ["Kira Sato, tech art"] = "Kira Sato, Tech-Art",

        // ---------- Lesson descriptions ----------
        ["Every chip starts with a single gate. A NAND outputs 0 only when both of its inputs are 1.\n\nBuild a NOT: OUT must always be the opposite of A. The coach on the board will walk you through it."] =
            "Jeder Chip beginnt mit einem einzigen Gatter. Ein NAND gibt nur dann 0 aus, wenn beide Eingänge 1 sind.\n\nBau ein NOT: OUT muss immer das Gegenteil von A sein. Der Coach auf der Platine führt dich Schritt für Schritt durch.",
        ["OUT is 1 only when A and B are both 1.\n\nYou now have NOT. NAND means \"not AND\"..."] =
            "OUT ist nur dann 1, wenn A und B beide 1 sind.\n\nDu hast jetzt NOT. NAND bedeutet „nicht UND“ …",
        ["OUT is 1 when A or B (or both) is 1.\n\nHint: A OR B is the same as NOT(NOT A AND NOT B)."] =
            "OUT ist 1, wenn A oder B (oder beide) 1 ist.\n\nTipp: A OR B ist dasselbe wie NOT(NOT A AND NOT B).",
        ["OUT is 1 only when A and B are both 0.\n\nNOR means \"not OR\", just as NAND means \"not AND\"."] =
            "OUT ist nur dann 1, wenn A und B beide 0 sind.\n\nNOR bedeutet „nicht ODER“, so wie NAND „nicht UND“ bedeutet.",
        ["OUT is 1 when A and B differ.\n\nXOR is the heart of binary addition."] =
            "OUT ist 1, wenn sich A und B unterscheiden.\n\nXOR ist das Herzstück der binären Addition.",
        ["OUT is 1 when A and B are the same.\n\nXNOR is the opposite of XOR: a one-bit equality check."] =
            "OUT ist 1, wenn A und B gleich sind.\n\nXNOR ist das Gegenteil von XOR: ein Gleichheitstest für ein Bit.",
        ["Add two 1-bit numbers. 1 + 1 = 10 in binary: SUM is the low bit, CARRY the high bit."] =
            "Addiere zwei 1-Bit-Zahlen. 1 + 1 = 10 im Binärsystem: SUM ist das niedrige Bit, CARRY das hohe Bit.",
        ["Add three bits: A + B + CIN. Chain these and you can add numbers of any width.\n\nHint: two half adders and one more gate."] =
            "Addiere drei Bits: A + B + CIN. Schaltest du mehrere davon hintereinander, kannst du Zahlen beliebiger Breite addieren.\n\nTipp: zwei Halbaddierer und ein weiteres Gatter.",
        ["A multiplexer routes data. When SEL is 0, OUT = A. When SEL is 1, OUT = B."] =
            "Ein Multiplexer leitet Daten weiter. Ist SEL 0, gilt OUT = A. Ist SEL 1, gilt OUT = B.",
        ["Add two 2-bit numbers (0 to 3). A0 and B0 are the low bits. The result S2 S1 S0 goes up to 6."] =
            "Addiere zwei 2-Bit-Zahlen (0 bis 3). A0 und B0 sind die niedrigen Bits. Das Ergebnis S2 S1 S0 geht bis 6.",
        ["EQ is 1 when the 3-bit numbers A and B are equal.\n\nTwo bits are equal when they are NOT different. Finish this and the contract board opens."] =
            "EQ ist 1, wenn die 3-Bit-Zahlen A und B gleich sind.\n\nZwei Bits sind gleich, wenn sie NICHT verschieden sind. Schließ diese Lektion ab, und die Auftragstafel öffnet sich.",
        ["Until now every circuit answered instantly. Real chips also remember.\n\nThis board runs on a clock. On every tick the logic settles, then each REG stores what's on its D input and shows it on Q until the next tick.\n\nMake OUT show what IN was one tick ago.\n\nFeeling brave? Skip the REG: the CLK part hands you the clock signal, and NAND gates wired in loops can hold a bit. Two latches in a row, one open while CLK is 0 and one while it is 1, make a flip-flop."] =
            "Bisher hat jede Schaltung sofort geantwortet. Echte Chips können sich aber auch etwas merken.\n\nDiese Platine läuft mit einem Takt. Bei jedem Takt schwingt sich die Logik ein, dann speichert jedes REG, was an seinem Eingang D anliegt, und zeigt es bis zum nächsten Takt an Q.\n\nSorge dafür, dass OUT zeigt, was IN einen Takt zuvor war.\n\nMutig? Lass das REG weg: Das Bauteil CLK liefert dir das Taktsignal, und NAND-Gatter, die in Schleifen verschaltet sind, können ein Bit halten. Zwei Latches hintereinander, eines offen, solange CLK 0 ist, und eines, solange es 1 ist, ergeben ein Flipflop.",
        ["Q starts at 0. On every tick where T is 1, Q flips for the next tick. When T is 0 it keeps its value.\n\nHint: feed the REG's own output back into it, through a gate that flips it only when T is 1."] =
            "Q startet bei 0. Bei jedem Takt, in dem T 1 ist, kippt Q für den nächsten Takt. Ist T 0, behält Q seinen Wert.\n\nTipp: Führe den Ausgang des REG auf seinen eigenen Eingang zurück, über ein Gatter, das den Wert nur umkehrt, wenn T 1 ist.",
        ["A register that only listens when told to.\n\nOn a tick where LOAD is 1, store D. Otherwise keep the old value. Q shows what's stored.\n\nHint: a selector can choose between the old value and the new one."] =
            "Ein Register, das nur auf Befehl zuhört.\n\nIn einem Takt, in dem LOAD 1 ist, speichere D. Sonst behalte den alten Wert. Q zeigt, was gespeichert ist.\n\nTipp: Ein Umschalter kann zwischen dem alten und dem neuen Wert wählen.",
        ["Count clock ticks. Q1 Q0 is a 2-bit number that goes up by one on every tick where EN is 1, wrapping from 3 back to 0.\n\nHint: two REGs hold the count. Adding 1 is a job for a half adder."] =
            "Zähle Takte. Q1 Q0 ist eine 2-Bit-Zahl, die bei jedem Takt, in dem EN 1 ist, um eins steigt und von 3 wieder auf 0 springt.\n\nTipp: Zwei REGs halten den Zählerstand. 1 addieren ist ein Job für einen Halbaddierer.",

        // ---------- Contract descriptions ----------
        ["Our new smart fridge needs its door logic.\n\nWhen the DOOR is open (1), the LIGHT comes on. TIMER goes to 1 once the door has been open for 30 seconds: if the door is open and the timer has run out, sound the ALARM. Owners can silence the alarm with the MUTE button."] =
            "Unser neuer smarter Kühlschrank braucht seine Türlogik.\n\nWenn die Tür offen ist (DOOR = 1), geht das Licht an (LIGHT). TIMER wird 1, sobald die Tür 30 Sekunden offen steht: Ist die Tür offen und der Timer abgelaufen, löse den Alarm aus (ALARM). Mit der Stummtaste (MUTE) lässt sich der Alarm abschalten.",
        ["Customers keep brewing onto the drip tray.\n\nOnly BREW when there is WATER, there are BEANS, a CUP is in place and the BUTTON is pressed. Light the REFILL lamp whenever the water or the beans run out. If someone presses the BUTTON without a CUP, light the NO_CUP lamp so they know why nothing happens."] =
            "Unsere Kunden brühen ständig direkt auf die Abtropfschale.\n\nBrühe nur (BREW), wenn Wasser da ist (WATER), Bohnen da sind (BEANS), eine Tasse steht (CUP) und die Taste gedrückt ist (BUTTON). Lass die Nachfüll-Lampe (REFILL) leuchten, sobald Wasser oder Bohnen ausgehen. Drückt jemand die Taste ohne Tasse, leuchtet die Lampe NO_CUP, damit klar ist, warum nichts passiert.",
        ["The door module was perfect. Now the cooling.\n\nRun the compressor (COOL) when the temperature is too high (TEMP_HI), but never during a DEFROST cycle. The FAN runs whenever the compressor does, and also while the DOOR is open so cold air keeps circulating, except during a defrost, when it would blow warm air onto the food."] =
            "Das Türmodul war perfekt. Jetzt die Kühlung.\n\nLass den Kompressor laufen (COOL), wenn die Temperatur zu hoch ist (TEMP_HI), aber nie während eines Abtauzyklus (DEFROST). Der Lüfter (FAN) läuft immer, wenn der Kompressor läuft, und auch, solange die Tür offen ist (DOOR), damit die kalte Luft weiter zirkuliert, außer beim Abtauen, denn dann würde er warme Luft auf die Lebensmittel blasen.",
        ["Safety first. The door has two buttons and a light beam that reports BLOCKED when something is under it.\n\nDrive the motor UP when OPEN is pressed, or when CLOSE is pressed but the path is blocked (back off!). Drive it DOWN only when CLOSE is pressed, nothing is blocking, and OPEN is not pressed."] =
            "Sicherheit geht vor. Das Tor hat zwei Tasten und eine Lichtschranke, die BLOCKED meldet, wenn etwas darunter ist.\n\nFahre den Motor hoch (UP), wenn OPEN gedrückt ist oder wenn CLOSE gedrückt ist, der Weg aber blockiert ist (zurück!). Fahre ihn nur runter (DOWN), wenn CLOSE gedrückt ist, nichts im Weg ist und OPEN nicht gedrückt ist.",
        ["Our warehouse keypad sends a 3-bit code on K0 (low bit) to K2. The secret code is 5, which is 101 in binary.\n\nUNLOCK when the code is exactly 5. If the system is ARMED and the code is wrong, raise the ALARM."] =
            "Das Tastenfeld unseres Lagers sendet einen 3-Bit-Code auf K0 (niedriges Bit) bis K2. Der Geheimcode ist 5, also 101 im Binärsystem.\n\nEntriegle (UNLOCK), wenn der Code genau 5 ist. Ist die Anlage scharf geschaltet (ARMED) und der Code falsch, löse den Alarm aus (ALARM).",
        ["Our lifts serve 8 floors. The car reports its current floor on CUR (3 bits, CUR0 is the low bit) and the passenger's destination on DST.\n\nSignal STOP when the car has arrived at the destination floor."] =
            "Unsere Aufzüge fahren 8 Stockwerke an. Die Kabine meldet ihr aktuelles Stockwerk auf CUR (3 Bits, CUR0 ist das niedrige Bit) und das Ziel des Fahrgasts auf DST.\n\nMelde STOP, wenn die Kabine das Zielstockwerk erreicht hat.",
        ["Premium models dispense two kinds of ice.\n\nMODE picks the type: 0 means cubed, 1 means crushed. Open the CHUTE when the selected type is requested (CUBED or CRUSHED), unless the child LOCK is on."] =
            "Unsere Premium-Modelle geben zwei Sorten Eis aus.\n\nMODE wählt die Sorte: 0 heißt Würfel, 1 heißt Crushed Ice. Öffne den Schacht (CHUTE), wenn die gewählte Sorte angefordert wird (CUBED oder CRUSHED), außer die Kindersicherung (LOCK) ist an.",
        ["Our machines take coins in two slots. Each slot reports how many coins it holds, 0 to 3, as a 2-bit number (A1 A0 and B1 B0).\n\nShow the TOTAL on T2 T1 T0 and VEND once the total reaches 3 coins, the price of a snack."] =
            "Unsere Automaten nehmen Münzen in zwei Schlitzen an. Jeder Schlitz meldet als 2-Bit-Zahl, wie viele Münzen er enthält, 0 bis 3 (A1 A0 und B1 B0).\n\nZeige die Gesamtzahl auf T2 T1 T0 an und gib aus (VEND), sobald die Summe 3 Münzen erreicht – der Preis eines Snacks.",
        ["A crossing for a busy street.\n\nPedestrians get WALK_GO when someone pressed WALK, except at NIGHT (the crossing is closed) and whenever an emergency SIREN is near. Cars get CAR_GO whenever pedestrians don't, except during a siren: then every light shows ALL_RED."] =
            "Eine Fußgängerampel für eine belebte Straße.\n\nFußgänger bekommen WALK_GO, wenn jemand WALK gedrückt hat – außer nachts (NIGHT, dann ist der Übergang geschlossen) und immer dann, wenn eine Einsatzsirene (SIREN) in der Nähe ist. Autos bekommen CAR_GO, wann immer die Fußgänger es nicht bekommen, außer bei einer Sirene: Dann zeigen alle Ampeln ALL_RED.",
        ["Every car needs one.\n\nSound the CHIME when the IGNITION is on and someone is in the SEAT, but their BELT isn't buckled. With the ignition on, it also chimes while a DOOR is open."] =
            "Jedes Auto braucht einen.\n\nLass den Warnton (CHIME) ertönen, wenn die Zündung an ist (IGNITION) und jemand auf dem Sitz sitzt (SEAT), aber nicht angeschnallt ist (BELT). Bei eingeschalteter Zündung ertönt er außerdem, solange eine Tür offen ist (DOOR).",
        ["A light switch at the bottom of the stairs, one on the landing and one at the top. Flipping any one of them must toggle the LIGHT.\n\nThe house also has a MASTER off switch: when it's on, the light stays off whatever the stair switches say."] =
            "Ein Lichtschalter unten an der Treppe, einer auf dem Absatz und einer oben. Jeder von ihnen muss das Licht (LIGHT) umschalten.\n\nDas Haus hat außerdem einen Hauptschalter (MASTER): Ist er an, bleibt das Licht aus, egal was die Treppenschalter sagen.",
        ["Our doorbell does three things.\n\nCHIME when the button is PRESSed. Turn the CAMERA on when the button is pressed or there is MOTION on the porch. Switch the porch LAMP on for motion or a press, but only at NIGHT."] =
            "Unsere Türklingel kann drei Dinge.\n\nKlingle (CHIME), wenn der Knopf gedrückt wird (PRESS). Schalte die Kamera (CAMERA) ein, wenn der Knopf gedrückt wird oder sich vor der Tür etwas bewegt (MOTION). Schalte bei Bewegung oder Klingeln die Außenlampe (LAMP) ein, aber nur nachts (NIGHT).",
        ["Water the lawn only when it needs it.\n\nOpen the valve (WATER) when the soil is DRY, it isn't RAINing, and it isn't DAYtime (watering at night wastes less). The gardener can also turn it on by hand with MANUAL, but never while it's raining."] =
            "Bewässere den Rasen nur, wenn er es braucht.\n\nÖffne das Ventil (WATER), wenn der Boden trocken ist (DRY), es nicht regnet (RAIN) und es nicht Tag ist (DAY) – nachts zu gießen verschwendet weniger. Mit MANUAL kann der Gärtner es auch von Hand einschalten, aber nie, solange es regnet.",
        ["Nobody wants a flooded laundry room.\n\nKeep the door LOCKED while the drum is RUNNING or there is still WATER inside. When the HANDLE is pulled and the door isn't locked, OPEN it."] =
            "Niemand will eine überflutete Waschküche.\n\nHalte die Tür verriegelt (LOCKED), solange die Trommel läuft (RUNNING) oder noch Wasser drin ist (WATER). Wird am Griff gezogen (HANDLE) und die Tür ist nicht verriegelt, öffne sie (OPEN).",
        ["The magnetron must never run with the door open.\n\nHEAT only when the door is SHUT, START was pressed and there is TIME_LEFT on the timer. The inside LAMP is on while the door is open, and while heating."] =
            "Das Magnetron darf niemals bei offener Tür laufen.\n\nHeize nur (HEAT), wenn die Tür geschlossen ist (SHUT), START gedrückt wurde und noch Zeit auf dem Timer ist (TIME_LEFT). Die Innenlampe (LAMP) ist an, solange die Tür offen ist, und während geheizt wird.",
        ["A charger for our power banks.\n\nCHARGE while PLUGGED in, unless the battery is already FULL or running HOT. Light the GREEN lamp when it's plugged in and full. Light the RED lamp whenever it's too hot."] =
            "Ein Ladegerät für unsere Powerbanks.\n\nLade (CHARGE), solange eingesteckt (PLUGGED), außer der Akku ist schon voll (FULL) oder wird zu heiß (HOT). Lass die grüne Lampe (GREEN) leuchten, wenn eingesteckt und voll. Lass die rote Lampe (RED) leuchten, wann immer es zu heiß ist.",
        ["Our drones keep flying away.\n\nFly home (RETURN) when the battery is low (BATT_LOW) or the controller signal is lost (NO_SIG), unless the pilot has taken MANUAL control. BEEP whenever the battery is low."] =
            "Unsere Drohnen fliegen ständig davon.\n\nFliege nach Hause (RETURN), wenn der Akku schwach ist (BATT_LOW) oder das Signal der Fernsteuerung verloren geht (NO_SIG), außer der Pilot hat die manuelle Steuerung übernommen (MANUAL). Piepe (BEEP), wann immer der Akku schwach ist.",
        ["Kids and pools don't mix.\n\nSound the ALARM when the pool GATE opens and no ADULT is nearby. At NIGHT the alarm sounds for any open gate, adult or not."] =
            "Kinder und Pools passen nicht zusammen.\n\nLöse den Alarm aus (ALARM), wenn das Pooltor aufgeht (GATE) und kein Erwachsener in der Nähe ist (ADULT). Nachts (NIGHT) ertönt der Alarm bei jedem offenen Tor, ob mit Erwachsenem oder ohne.",
        ["Aircraft carry three copies of every critical sensor.\n\nVOTE is whatever at least two of A, B and C agree on. Raise FAULT when the three sensors don't all agree.\n\nHint: count the ones. You have a chip that counts three bits."] =
            "Flugzeuge haben jeden kritischen Sensor dreifach an Bord.\n\nVOTE ist der Wert, bei dem mindestens zwei von A, B und C übereinstimmen. Melde FAULT, wenn die drei Sensoren nicht alle übereinstimmen.\n\nTipp: Zähle die Einsen. Du hast einen Chip, der drei Bits zusammenzählt.",
        ["We add a check bit to every packet so we can spot flipped bits.\n\nPARITY must be 1 when an odd number of D0 to D3 are 1, so the total count of ones (data plus parity) is always even."] =
            "Wir hängen an jedes Paket ein Prüfbit an, damit wir gekippte Bits erkennen.\n\nPARITY muss 1 sein, wenn eine ungerade Anzahl von D0 bis D3 auf 1 steht, damit die Gesamtzahl der Einsen (Daten plus Parität) immer gerade ist.",
        ["Our shop sign has four lamps. The controller sends a lamp number on S1 S0 (0 to 3).\n\nLight exactly that lamp (L0 to L3) while the sign is ENabled, and none of them when it isn't."] =
            "Unser Ladenschild hat vier Lampen. Die Steuerung sendet eine Lampennummer auf S1 S0 (0 bis 3).\n\nLass genau diese Lampe (L0 bis L3) leuchten, solange das Schild aktiviert ist (EN), und keine, wenn nicht.",
        ["The sprinklers worked out. Now the greenhouse.\n\nThe thermometer reports a temperature level from 0 (cold) to 3 (hot) on T1 T0. Open the VENT at level 2 or above, but never in strong WIND. Run the HEATER at level 0."] =
            "Die Rasensprenger haben funktioniert. Jetzt das Gewächshaus.\n\nDas Thermometer meldet eine Temperaturstufe von 0 (kalt) bis 3 (heiß) auf T1 T0. Öffne die Lüftungsklappe (VENT) ab Stufe 2, aber nie bei starkem Wind (WIND). Lass die Heizung (HEATER) bei Stufe 0 laufen.",
        ["Our router picks one of four data lines.\n\nSEL1 SEL0 is a line number from 0 to 3. Pass that data line (D0 to D3) through to OUT."] =
            "Unser Router wählt eine von vier Datenleitungen.\n\nSEL1 SEL0 ist eine Leitungsnummer von 0 bis 3. Leite diese Datenleitung (D0 bis D3) an OUT durch.",
        ["Our score counter is built from 2-bit slices chained together.\n\nAdd A (A1 A0) and B (B1 B0) plus the carry coming in from the slice below (CIN). Output the 2-bit sum on S1 S0 and the carry out to the next slice on COUT."] =
            "Unser Punktezähler besteht aus hintereinandergeschalteten 2-Bit-Scheiben.\n\nAddiere A (A1 A0) und B (B1 B0) plus den Übertrag aus der Scheibe darunter (CIN). Gib die 2-Bit-Summe auf S1 S0 aus und den Übertrag zur nächsten Scheibe auf COUT.",
        ["Our vault needs two managers turning their keys at the same time.\n\nOPEN only when KEY_A and KEY_B are both turned and the TIMELOCK isn't active. If anyone turns a key while the time lock is active, send an ALERT to the security desk."] =
            "Unser Tresor braucht zwei Manager, die gleichzeitig ihre Schlüssel drehen.\n\nÖffne (OPEN) nur, wenn KEY_A und KEY_B beide gedreht sind und das Zeitschloss (TIMELOCK) nicht aktiv ist. Dreht jemand einen Schlüssel, während das Zeitschloss aktiv ist, schicke einen Alarm (ALERT) an den Sicherheitsdienst.",
        ["Holding the doorbell button rings it over and over. We only want one ring per press.\n\nSend a PULSE on the tick the button goes from released to PRESSed, and only on that tick."] =
            "Wer den Klingelknopf gedrückt hält, lässt es immer wieder klingeln. Wir wollen nur ein Klingeln pro Druck.\n\nSende einen Impuls (PULSE) in dem Takt, in dem der Knopf von losgelassen zu gedrückt (PRESS) wechselt, und nur in diesem Takt.",
        ["The seatbelt chime was spot on. Now the indicator.\n\nWhile the TURN stalk is on, the LAMP blinks: on one tick, off the next, starting with off. When the stalk goes back, the lamp turns off and the next blink starts from off again."] =
            "Der Gurtwarner war ein Volltreffer. Jetzt der Blinker.\n\nSolange der Blinkerhebel an ist (TURN), blinkt die Lampe (LAMP): einen Takt an, den nächsten aus, beginnend mit aus. Geht der Hebel zurück, geht die Lampe aus, und das nächste Blinken beginnt wieder mit aus.",
        ["The classic.\n\nThe turnstile starts locked. A COIN unlocks it (OPEN from the next tick). Pushing through (PUSH) while it's open locks it again. Pushing a locked turnstile does nothing, and a coin always wins if both happen at once."] =
            "Der Klassiker.\n\nDas Drehkreuz startet verriegelt. Eine Münze (COIN) entriegelt es (OPEN ab dem nächsten Takt). Wer hindurchgeht (PUSH), während es offen ist, verriegelt es wieder. Drücken gegen ein verriegeltes Drehkreuz bewirkt nichts, und passiert beides gleichzeitig, gewinnt immer die Münze.",
        ["A four-phase traffic light: GREEN, then AMBER, then RED, then RED and AMBER together, then back to GREEN.\n\nThe light moves to the next phase on every tick while RUN is on, and stays put while it's off. It starts on GREEN."] =
            "Eine Ampel mit vier Phasen: Grün (GREEN), dann Gelb (AMBER), dann Rot (RED), dann Rot und Gelb zusammen, dann wieder Grün.\n\nDie Ampel wechselt bei jedem Takt in die nächste Phase, solange RUN an ist, und bleibt stehen, solange es aus ist. Sie startet auf Grün.",
        ["The coin counter was a hit. The new machines take one coin at a time.\n\nCount the coins as they come in. On the tick the third coin arrives, VEND, and start counting from zero again."] =
            "Der Münzzähler war ein Erfolg. Die neuen Automaten nehmen eine Münze nach der anderen.\n\nZähle die Münzen, während sie eingeworfen werden. In dem Takt, in dem die dritte Münze ankommt, gib aus (VEND) und fang wieder bei null an zu zählen.",
        ["Draw a 1-pixel border around the screen for the HUD: X is 0 or 7, or Y is 0 or 7.\n\n7 is 111 in binary, 0 is 000."] =
            "Zeichne für das HUD einen 1 Pixel breiten Rahmen um den Bildschirm: X ist 0 oder 7, oder Y ist 0 oder 7.\n\n7 ist 111 im Binärsystem, 0 ist 000.",
        ["Racing mode needs diagonal speed lines: a pixel is ON when bit 1 of (X + Y) is set.\n\nOnly the low two bits of X and Y matter. Your adder can help."] =
            "Der Rennmodus braucht diagonale Speed-Lines: Ein Pixel ist ON, wenn Bit 1 von (X + Y) gesetzt ist.\n\nNur die zwei niedrigen Bits von X und Y zählen. Dein Addierer kann helfen.",
        ["The big one: the first full-colour frame from our own chip. Each pixel now has three outputs.\n\nR = border\nG = diagonal\nB = speed lines, but not on the border\n\nYour shader chips will make this quick."] =
            "Der große Moment: der erste vollfarbige Frame aus unserem eigenen Chip. Jedes Pixel hat jetzt drei Ausgänge.\n\nR = Rahmen\nG = Diagonale\nB = Speed-Lines, aber nicht auf dem Rahmen\n\nMit deinen Shader-Chips geht das schnell.",
        ["The still frame shipped. Now we want things to move.\n\nThe screen sends VSYNC each time it finishes drawing a frame. Count frames on F2 F1 F0: go up by one on every tick with VSYNC, wrapping from 7 back to 0. Your shaders will get this frame number as an input."] =
            "Das Standbild ist ausgeliefert. Jetzt soll sich etwas bewegen.\n\nDer Bildschirm sendet VSYNC, jedes Mal wenn er einen Frame fertig gezeichnet hat. Zähle die Frames auf F2 F1 F0: Erhöhe bei jedem Takt mit VSYNC um eins und springe von 7 wieder auf 0. Deine Shader bekommen diese Frame-Nummer als Eingang.",
        ["Your first animated shader. Besides X and Y, it now gets the frame number F (3 bits, 0 to 7) and runs for every pixel of all 8 frames.\n\nLight the column where X equals F, so a bar sweeps from left to right."] =
            "Dein erster animierter Shader. Neben X und Y bekommt er jetzt die Frame-Nummer F (3 Bits, 0 bis 7) und läuft für jedes Pixel aller 8 Frames.\n\nLass die Spalte leuchten, in der X gleich F ist, sodass ein Balken von links nach rechts wandert.",
        ["Loading screens need marching stripes.\n\nA pixel is ON when bit 1 of (X + F) is set, using only the low two bits of X and F. The stripes shuffle along by one column every frame."] =
            "Ladebildschirme brauchen laufende Streifen.\n\nEin Pixel ist ON, wenn Bit 1 von (X + F) gesetzt ist, wobei nur die zwei niedrigen Bits von X und F zählen. Die Streifen rücken mit jedem Frame eine Spalte weiter.",
        ["The text console needs a cursor.\n\nDraw a 2×2 block in the bottom-left corner (X is 0 or 1, Y is 6 or 7) that blinks: visible on even frames (F0 is 0), hidden on odd ones."] =
            "Die Textkonsole braucht einen Cursor.\n\nZeichne einen 2×2-Block in die untere linke Ecke (X ist 0 oder 1, Y ist 6 oder 7), der blinkt: sichtbar in geraden Frames (F0 ist 0), unsichtbar in ungeraden.",
        ["The console's boot animation, in full colour.\n\nR = border\nG = the scrolling column\nB = marching stripes, but not on the border\n\nYour shader chips will do most of the work."] =
            "Die Boot-Animation der Konsole, in voller Farbe.\n\nR = Rahmen\nG = die wandernde Spalte\nB = laufende Streifen, aber nicht auf dem Rahmen\n\nDeine Shader-Chips erledigen den Großteil der Arbeit.",
        ["Free build with every chip you've unlocked. No tests: click inputs to toggle them and watch the signals flow."] =
            "Freies Bauen mit allen Chips, die du freigeschaltet hast. Keine Tests: Klick auf Eingänge, um sie umzuschalten, und sieh zu, wie die Signale fließen.",

        // ---------- Graphics chapter ----------
        ["Top half"] = "Obere Hälfte",
        ["Corner square"] = "Eckquadrat",
        ["Quarters"] = "Viertel",
        ["Colours"] = "Farben",
        ["Your circuit is now a pixel shader. It runs once for every pixel of an 8×8 screen, given that pixel's X and Y (3 bits each), and decides whether the pixel lights up.\n\nLight the top half of the screen."] =
            "Deine Schaltung ist jetzt ein Pixel-Shader. Sie läuft einmal für jedes Pixel eines 8×8-Bildschirms, bekommt dessen X und Y (je 3 Bits) und entscheidet, ob das Pixel leuchtet.\n\nLass die obere Hälfte des Bildschirms leuchten.",
        ["Light the 4×4 square in the top-left corner: the pixels where X is less than 4 and Y is less than 4."] =
            "Lass das 4×4-Quadrat in der oberen linken Ecke leuchten: die Pixel, bei denen X kleiner als 4 und Y kleiner als 4 ist.",
        ["Light the top-right and bottom-left quarters, so the screen becomes a big checkerboard of four squares."] =
            "Lass das obere rechte und das untere linke Viertel leuchten, sodass der Bildschirm ein großes Schachbrett aus vier Feldern wird.",
        ["Pixels have colour. With three outputs, R, G and B, each pixel mixes red, green and blue light.\n\nR = the top half\nG = the right half\nB = the top-left corner square"] =
            "Pixel haben Farbe. Mit drei Ausgängen, R, G und B, mischt jedes Pixel rotes, grünes und blaues Licht.\n\nR = die obere Hälfte\nG = die rechte Hälfte\nB = das Eckquadrat oben links",
        ["Lumen Games is building a game console and wants its own graphics chip. Before they hire anyone, they ask for a test piece: the boot screen.\n\nRender a checkerboard of 2×2 squares."] =
            "Lumen Games baut eine Spielkonsole und will einen eigenen Grafikchip. Bevor sie jemanden einstellen, wollen sie ein Probestück sehen: den Startbildschirm.\n\nZeichne ein Schachbrett aus 2×2-Feldern.",
        ["Your splash screen won us over. We're building a console and we want our own graphics chip, and you're the first engineer we've hired for it.\n\nThe loading screen needs a diagonal sweep: light up the pixels where X equals Y. You built something for this already."] =
            "Dein Startbildschirm hat uns überzeugt. Wir bauen eine Konsole und wollen einen eigenen Grafikchip, und du bist die erste Person, die wir als Ingenieur dafür einstellen.\n\nDer Ladebildschirm braucht einen diagonalen Strich: Lass die Pixel leuchten, bei denen X gleich Y ist. Dafür hast du schon etwas gebaut.",

        // ---------- More board jobs ----------
        ["Bike light"] = "Fahrradlicht",
        ["Hand dryer"] = "Händetrockner",
        ["Rotary encoder"] = "Drehgeber",
        ["Button debouncer"] = "Tasten-Entpreller",
        ["Finn Ekberg, e-bikes"] = "Finn Ekberg, E-Bikes",
        ["Kim Sandoval, product design"] = "Kim Sandoval, Produktdesign",
        ["Hugo Feld, sensors"] = "Hugo Feld, Sensorik",
        ["Our e-bike lights should look after themselves.\n\nSwitch the LIGHT on when it's DARK and the bike is MOVING. The rider can also force it on with the BUTTON at any time. The REAR light is on whenever the headlight is, and also while the BRAKE is pulled."] =
            "Unsere E-Bike-Beleuchtung soll sich selbst kümmern.\n\nSchalte das LIGHT ein, wenn es DARK ist und das Rad MOVING, also in Fahrt ist. Mit dem BUTTON kann die fahrende Person es außerdem jederzeit einschalten. Das Rücklicht (REAR) leuchtet, wann immer der Scheinwerfer an ist, und außerdem, solange die BRAKE gezogen ist.",
        ["A dryer for public washrooms.\n\nRun the FAN while HANDS are under it. The HEATER runs too, except when the element is already too HOT. While the element is too hot, keep the FAN running to cool it down, even with no hands there."] =
            "Ein Trockner für öffentliche Waschräume.\n\nLass den FAN laufen, solange HANDS darunter sind. Der HEATER läuft mit, außer wenn das Heizelement schon zu HOT ist. Solange es zu heiß ist, läuft der FAN weiter, um es abzukühlen, auch ohne Hände darunter.",
        ["Our volume knob reports its position as a 3-bit number on B2 B1 B0. When two bits flip at once, the reader sometimes catches one before the other and the volume jumps.\n\nConvert the position to Gray code, where only one bit changes per step: G2 = B2, G1 = B2 XOR B1 and G0 = B1 XOR B0."] =
            "Unser Lautstärkeregler meldet seine Stellung als 3-Bit-Zahl auf B2 B1 B0. Wenn zwei Bits gleichzeitig kippen, erwischt der Leser manchmal eins vor dem anderen, und die Lautstärke springt.\n\nWandle die Stellung in Gray-Code um, bei dem sich pro Schritt nur ein Bit ändert: G2 = B2, G1 = B2 XOR B1 und G0 = B1 XOR B0.",
        ["Our flipper buttons chatter: one press flickers on and off for a moment before it settles.\n\nOnly pass a press through when it's real: OUT is 1 on a tick where IN is 1 and was also 1 on the tick before."] =
            "Unsere Flippertasten prellen: Ein Druck flackert kurz an und aus, bevor er sich beruhigt.\n\nLass einen Druck nur durch, wenn er echt ist: OUT ist in einem Takt 1, in dem IN 1 ist und auch im Takt davor 1 war.",

        // ---------- Bitsy Robotics story ----------
        ["Bumpers"] = "Stoßfänger",
        ["Line follower"] = "Linienfolger",
        ["Battery check"] = "Akkuprüfung",
        ["Safe distance"] = "Sicherheitsabstand",
        ["Bump memory"] = "Rempler-Speicher",
        ["Parcel slots"] = "Paketfächer",
        ["Juno Reyes, founder"] = "Juno Reyes, Gründerin",
        ["We're two people in a garage building Bitsy, a little robot that carries parcels around offices. Our prototype keeps driving into walls.\n\nBitsy has a bumper on each side. STOP whenever either one is pressed. If only the left bumper (BUMP_L) hits, TURN_R away from it; if only the right one hits, TURN_L. If both hit, just stop."] =
            "Wir sind zu zweit in einer Garage und bauen Bitsy, einen kleinen Roboter, der Pakete durch Büros trägt. Unser Prototyp fährt ständig gegen Wände.\n\nBitsy hat auf jeder Seite einen Stoßfänger. STOP, sobald einer davon gedrückt wird. Trifft nur der linke (BUMP_L), dreh mit TURN_R von ihm weg; trifft nur der rechte, TURN_L. Treffen beide, einfach anhalten.",
        ["No more dents in the walls, thank you! Next, Bitsy should follow the tape lines we stuck on the office floor.\n\nThree sensors look down: SEN_L, SEN_C and SEN_R are 1 when they see the line. Run the left motor (MOTOR_L) when the centre or right sensor sees it, and the right motor (MOTOR_R) when the centre or left one does. That steers Bitsy back onto the line. If no sensor sees it, Bitsy is LOST."] =
            "Keine Dellen mehr in den Wänden, danke! Als Nächstes soll Bitsy den Klebebandlinien folgen, die wir auf den Büroboden geklebt haben.\n\nDrei Sensoren schauen nach unten: SEN_L, SEN_C und SEN_R sind 1, wenn sie die Linie sehen. Lass den linken Motor (MOTOR_L) laufen, wenn der mittlere oder rechte Sensor sie sieht, und den rechten Motor (MOTOR_R), wenn der mittlere oder linke sie sieht. So lenkt Bitsy zurück auf die Linie. Sieht kein Sensor sie, ist Bitsy LOST.",
        ["We showed Bitsy to our first real customer, and it ran out of power halfway across their office. Embarrassing.\n\nThe battery reports its level from 0 (empty) to 3 (full) on B1 B0. At level 1 or below, GO_HOME unless Bitsy is already DOCKED. While docked, CHARGE until the level reaches 3. Light the LOW lamp at level 0."] =
            "Wir haben Bitsy unserem ersten echten Kunden gezeigt, und mitten im Büro ging ihm der Strom aus. Peinlich.\n\nDer Akku meldet seinen Stand von 0 (leer) bis 3 (voll) auf B1 B0. Bei Stand 1 oder weniger: GO_HOME, außer Bitsy ist schon DOCKED. In der Ladestation: CHARGE, bis der Stand 3 erreicht. Bei Stand 0 leuchtet die LOW-Lampe.",
        ["Good news: we signed our first customer, and Bitsy now drives between real people with real coffee.\n\nThe front sensor reports the distance to whatever is ahead on D1 D0 (0 to 3), and the wheels report the speed on S1 S0 (0 to 3). BRAKE when the distance is less than the speed."] =
            "Gute Nachrichten: Wir haben unseren ersten Kunden, und Bitsy fährt jetzt zwischen echten Menschen mit echtem Kaffee herum.\n\nDer Frontsensor meldet den Abstand zum nächsten Hindernis auf D1 D0 (0 bis 3), die Räder melden die Geschwindigkeit auf S1 S0 (0 bis 3). BRAKE, wenn der Abstand kleiner ist als die Geschwindigkeit.",
        ["A customer says Bitsy nudged their desk while nobody was watching. They want to know when it happens.\n\nWhen HIT is 1, turn the WARN lamp on from the next tick and keep it on, even after the bump is over, until someone presses RESET. If both happen on the same tick, RESET wins."] =
            "Ein Kunde sagt, Bitsy habe seinen Schreibtisch angerempelt, als niemand hingeschaut hat. Er will wissen, wann so etwas passiert.\n\nWenn HIT 1 ist, schalte die WARN-Lampe ab dem nächsten Takt ein und lass sie an, auch wenn der Rempler vorbei ist, bis jemand RESET drückt. Passiert beides im selben Takt, gewinnt RESET.",
        ["Bitsy is going into production! One last job before the first hundred roll off the line.\n\nBitsy carries up to 3 parcels. Keep count: LOAD adds one and DROP takes one away. The count can't go above 3 or below 0, and if both happen on the same tick it stays the same. Light FULL at 3 parcels and EMPTY at 0. The count starts at 0."] =
            "Bitsy geht in Serie! Ein letzter Auftrag, bevor die ersten hundert vom Band rollen.\n\nBitsy trägt bis zu 3 Pakete. Zähl mit: LOAD fügt eins hinzu, DROP nimmt eins weg. Der Zähler geht nicht über 3 und nicht unter 0, und passiert beides im selben Takt, bleibt er gleich. Bei 3 Paketen leuchtet FULL, bei 0 EMPTY. Der Zähler startet bei 0.",
    };
}
