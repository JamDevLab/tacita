using System.Globalization;

namespace Tacita.App;

/// <summary>
/// Tiny translation layer: the English text is the key, so a missing German entry shows English.
/// Language comes from settings.json ("language": "auto", "en" or "de"); auto follows Windows.
/// </summary>
internal static class Loc
{
    private static bool _german = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";

    public static void Use(string? language)
    {
        _german = language?.ToLowerInvariant() switch
        {
            "de" => true,
            "en" => false,
            _ => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de",
        };
    }

    public static string T(string english) => _german && De.TryGetValue(english, out var german) ? german : english;

    public static string F(string english, params object[] args) => string.Format(T(english), args);

    private static readonly Dictionary<string, string> De = new()
    {
        // settings dialog
        ["Tacita settings"] = "Tacita-Einstellungen",
        ["Hotkeys"] = "Tastenkürzel",
        ["Remove"] = "Entfernen",
        ["Add"] = "Hinzufügen",
        ["Click here, then press a key combination"] = "Hier klicken, dann eine Tastenkombination drücken",
        ["Press a key combination..."] = "Tastenkombination drücken...",
        ["Single keys work for F1-F24, the numpad, Pause, ScrollLock and media keys. "] = "Einzelne Tasten gehen bei F1-F24, Ziffernblock, Pause, Rollen und Medientasten. ",
        ["Letters, digits and Space need Ctrl, Alt, Shift or Win."] = "Buchstaben, Ziffern und Leertaste brauchen Strg, Alt, Umschalt oder Win.",
        ["Microphone and behaviour"] = "Mikrofon und Verhalten",
        ["(System default)"] = "(Systemstandard)",
        ["(Chosen microphone, not connected)"] = "(Gewähltes Mikrofon, nicht verbunden)",
        ["Toggle mute on each press"] = "Bei jedem Druck umschalten",
        ["Push to talk (hold the key)"] = "Push-to-Talk (Taste halten)",
        ["Same as last time"] = "Wie beim letzten Mal",
        ["Unmuted"] = "Offen",
        ["Muted"] = "Stumm",
        ["Re-apply mute when another app unmutes the microphone"] = "Stumm erneut setzen, wenn eine andere App das Mikrofon freigibt",
        ["Show a short on-screen notice when the state changes"] = "Kurzen Hinweis einblenden, wenn sich der Zustand ändert",
        ["Start with Windows"] = "Mit Windows starten",
        ["Place..."] = "Platzieren...",
        ["Microphone"] = "Mikrofon",
        ["Mode"] = "Modus",
        ["On start"] = "Beim Start",
        ["Keep the notice on screen while muted"] = "Hinweis stehen lassen, solange stumm",
        ["Notice position"] = "Position des Hinweises",
        ["Custom spot"] = "Eigene Stelle",
        ["Configure..."] = "Konfigurieren...",
        ["Remote control"] = "Fernsteuerung",
        ["Sound"] = "Ton",
        ["Play a sound on mute and unmute"] = "Ton beim Stummschalten und Freigeben abspielen",
        ["Play mute"] = "Stumm anhören",
        ["Play unmute"] = "Offen anhören",
        ["Browse..."] = "Durchsuchen...",
        ["Style"] = "Stil",
        ["Volume"] = "Lautstärke",
        ["Mute sound"] = "Stumm-Ton",
        ["Unmute sound"] = "Offen-Ton",
        ["Save"] = "Speichern",
        ["Saved"] = "Gespeichert",
        ["Close"] = "Schließen",
        ["Cancel"] = "Abbrechen",
        ["Off"] = "Aus",
        ["On, network, port {0}"] = "An, Netzwerk, Port {0}",
        ["On, this PC only, port {0}"] = "An, nur dieser PC, Port {0}",
        ["The microphone is muted while idle and opens only while the hotkey is held. It always starts muted; \"On start\" is ignored."] = "Das Mikrofon ist im Ruhezustand stumm und öffnet nur, solange die Taste gehalten wird. Es startet immer stumm; „Beim Start“ wird ignoriert.",
        ["Each press flips the microphone between muted and open."] = "Jeder Druck schaltet das Mikrofon zwischen stumm und offen um.",
        ["Please press a key combination first."] = "Bitte zuerst eine Tastenkombination drücken.",
        ["Added. Press another key for more hotkeys, or Save to finish."] = "Hinzugefügt. Weitere Taste drücken oder mit Speichern abschließen.",
        ["This hotkey is already in the list."] = "Dieses Tastenkürzel steht schon in der Liste.",
        ["This key cannot be used as a hotkey. Please choose another one."] = "Diese Taste geht nicht als Tastenkürzel. Bitte eine andere wählen.",
        ["This key alone would no longer work in other programs. Add Ctrl, Alt, Shift or Win, or use F1-F24, a numpad key or a media key."] = "Diese Taste allein würde in anderen Programmen nicht mehr funktionieren. Nimm Strg, Alt, Umschalt oder Win dazu, oder F1-F24, eine Taste vom Ziffernblock oder eine Medientaste.",
        ["The hotkey {0} could not be registered (Windows error {1}). Another program may already use it."] = "Das Tastenkürzel {0} konnte nicht registriert werden (Windows-Fehler {1}). Vielleicht nutzt es schon ein anderes Programm.",
        ["Drag me, double-click to save"] = "Zieh mich, Doppelklick speichert",
        ["At least one hotkey is required. Press a key combination and click Add."] = "Mindestens ein Tastenkürzel ist nötig. Kombination drücken und auf Hinzufügen klicken.",
        ["Select mute sound"] = "Stumm-Ton auswählen",
        ["Select unmute sound"] = "Offen-Ton auswählen",
        ["WAV files (*.wav)|*.wav|All files (*.*)|*.*"] = "WAV-Dateien (*.wav)|*.wav|Alle Dateien (*.*)|*.*",
        ["{0} ... press a real key."] = "{0} ... jetzt eine echte Taste drücken.",
        ["Click 'Add' to add this hotkey, or press another key."] = "Auf „Hinzufügen“ klicken oder eine andere Taste drücken.",
        ["No modifier"] = "Kein Modifikator",
        ["Ctrl"] = "Strg",
        ["Shift"] = "Umschalt",
        // overlay positions, anchors, sound styles
        ["Bottom centre"] = "Unten Mitte",
        ["Top centre"] = "Oben Mitte",
        ["Centre"] = "Mitte",
        ["Bottom left"] = "Unten links",
        ["Bottom right"] = "Unten rechts",
        ["Top left"] = "Oben links",
        ["Top right"] = "Oben rechts",
        ["Custom (placed by you)"] = "Eigene (von dir gesetzt)",
        ["Left edge"] = "Linke Kante",
        ["Right edge"] = "Rechte Kante",
        ["Microphone muted"] = "Mikrofon stumm",
        ["Microphone on"] = "Mikrofon an",
        ["Custom files..."] = "Eigene Dateien...",
        // remote dialog
        ["Allow control over HTTP"] = "Steuerung über HTTP erlauben",
        ["Reachable from other devices on the network"] = "Von anderen Geräten im Netzwerk erreichbar",
        ["Allow remote unmute"] = "Fern-Freigabe des Mikrofons erlauben",
        ["Off by default. Tacita restarts to apply a change."] = "Standardmäßig aus. Tacita startet neu, um eine Änderung zu übernehmen.",
        ["Without this, only programs on this PC can connect."] = "Ohne dies können sich nur Programme auf diesem PC verbinden.",
        ["Muting always works. Unmuting lets anyone with the token open the microphone."] = "Stummschalten geht immer. Freigeben erlaubt jedem mit dem Token, das Mikrofon zu öffnen.",
        ["Copy"] = "Kopieren",
        ["New"] = "Neu",
        ["Port"] = "Port",
        ["Token"] = "Token",
        ["Send the token as \"Authorization: Bearer <token>\". GET /state returns {\"muted\":true}; POST /mute, /unmute and /toggle change it. Over the network the connection is not encrypted, so use it only in a network you trust."] = "Token als „Authorization: Bearer <token>“ senden. GET /state liefert {\"muted\":true}; POST /mute, /unmute und /toggle ändern den Zustand. Im Netzwerk ist die Verbindung nicht verschlüsselt, nur in einem vertrauten Netz nutzen.",
        ["The port must be a number from 1024 to 65535."] = "Der Port muss eine Zahl von 1024 bis 65535 sein.",
        // tray
        ["Toggle mute"] = "Stumm umschalten",
        ["Toggle mute (manual)"] = "Stumm umschalten (manuell)",
        ["Settings..."] = "Einstellungen...",
        ["Enforce mute"] = "Stumm erzwingen",
        ["On-screen notice"] = "Einblendung",
        ["Push to talk"] = "Push-to-Talk",
        ["Open log"] = "Protokoll öffnen",
        ["Exit"] = "Beenden",
        ["(unavailable)"] = "(nicht verfügbar)",
        ["{0} (hold)"] = "{0} (halten)",
        [" +{0} more"] = " +{0} weitere",
        ["The settings could not be opened:\n\n{0}"] = "Die Einstellungen konnten nicht geöffnet werden:\n\n{0}",
        ["Hotkey not registered"] = "Tastenkürzel nicht registriert",
        ["{0} Open Settings to choose another one."] = "{0} In den Einstellungen ein anderes wählen.",
        ["{0} The previous hotkeys stay active."] = "{0} Die bisherigen Kürzel bleiben aktiv.",
        ["Could not change the autostart entry. See the log."] = "Der Autostart-Eintrag konnte nicht geändert werden. Siehe Protokoll.",
        ["Tacita has to restart to apply the remote control settings. Restart now?"] = "Tacita muss neu starten, um die Fernsteuerung zu übernehmen. Jetzt neu starten?",
        ["Remote control not started"] = "Fernsteuerung nicht gestartet",
        ["Port {0} is not available. Pick another one in the settings."] = "Port {0} ist nicht verfügbar. In den Einstellungen einen anderen wählen.",
        ["Could not restart. Please close and start Tacita again."] = "Neustart nicht möglich. Bitte Tacita beenden und neu starten.",
        ["muted"] = "stumm",
        ["state unknown"] = "Zustand unbekannt",
        ["open"] = "offen",
        ["Microphone {0}{1}"] = "Mikrofon {0}{1}",
        ["{0} (error, see log)"] = "{0} (Fehler, siehe Protokoll)",
        ["Tacita failed to start:\n\n{0}"] = "Tacita konnte nicht starten:\n\n{0}",
    };
}
