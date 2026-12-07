// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// Macro e variabili derivate da IP-TRX-CTRL (Core/AppSettings.cs), Copyright (C) 2026 Costantino Cerrotta IC8TEM
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace HfSunSdr.Settings
{
    public sealed class CwMacro
    {
        public string Name { get; set; } = "";
        public string Text { get; set; } = "";
    }

    /// <summary>Impostazioni salvate in settings.json nella cartella dei dati (Windows: %APPDATA%\HF-Sun-SDR).</summary>
    public sealed class AppSettings
    {
        /// <summary>Radio: «sunsdr» (ExpertSDR3 via TCI) o «flex» (FlexRadio serie 6000/8000 via API SmartSDR).</summary>
        public string Radio { get; set; } = "sunsdr";
        public bool IsFlex => string.Equals(Radio, "flex", StringComparison.OrdinalIgnoreCase);
        /// <summary>Yaesu FTDX101 / FTDX10 via FT-Control (TCI, receive audio only): the skimmer reads the audio passband.</summary>
        public bool IsYaesu => string.Equals(Radio, "yaesu", StringComparison.OrdinalIgnoreCase);
        /// <summary>CW pitch set on the Yaesu (menu CW PITCH): audio tone of a signal sitting on the dial frequency.</summary>
        public double YaesuPitchHz { get; set; } = 700;

        public string TciHost { get; set; } = "127.0.0.1";
        public int TciPort { get; set; } = 40001;
        public int Receiver { get; set; }

        /// <summary>FlexRadio: indirizzo della radio (vuoto = trovata in rete) e porta dell'API (4992).</summary>
        public string FlexHost { get; set; } = "";
        public int FlexPort { get; set; } = 4992;
        /// <summary>FlexRadio: slice seguita, 0 = quella di trasmissione, 1…8 = A…H.</summary>
        public int FlexSlice { get; set; }
        /// <summary>FlexRadio: canale DAX per l'audio del decodificatore (1…8) e per l'IQ dello skimmer (1…4).</summary>
        public int DaxChannel { get; set; } = 1;

        public double PitchHz { get; set; } = 600;
        public double FilterHz { get; set; } = 100;
        public double Threshold { get; set; } = 0.45;
        public bool AutoTrack { get; set; } = true;
        /// <summary>Decodifica con la rete neurale DeepCW (se no, il decodificatore classico).</summary>
        public bool UseDeep { get; set; } = true;
        /// <summary>Segnali dello skimmer decodificati anche con DeepCW (i più forti).</summary>
        public int SkimmerDeepChannels { get; set; } = 48;
        /// <summary>Pitch preso dalla radio (filtro di ricezione).</summary>
        public bool AutoPitch { get; set; } = true;
        /// <summary>Autocentratura: la radio si sposta perché il segnale decodificato cada sul pitch.</summary>
        public bool AutoCenter { get; set; }
        /// <summary>Secondi visibili nella cascata (rotella del mouse sulla cascata).</summary>
        public double WaterfallSeconds { get; set; } = 10;
        /// <summary>File del database dei nominativi (SCP.DB di SQLite o MASTER.SCP di testo); vuoto = cerca da solo.</summary>
        public string ScpPath { get; set; } = "";
        /// <summary>0 = velocità di ricezione automatica.</summary>
        public int FixedRxWpm { get; set; }
        public double Intensity { get; set; } = 50;
        /// <summary>Bianco dei segnali forti nella cascata (0 = niente bianco, i picchi restano verdi; 100 = fino al bianco).</summary>
        public double WaterfallWhite { get; set; } = 40;
        /// <summary>Altezza della cascata in punti (si trascina il bordo sotto la cascata).</summary>
        public double WaterfallHeight { get; set; } = 110;
        /// <summary>Ingrandimento dell'interfaccia (1 = 100 %); 0 = automatico secondo lo schermo.</summary>
        public double UiScale { get; set; }
        /// <summary>Frequenza del flusso IQ per lo skimmer: 48000, 96000 o 192000.</summary>
        public int IqRate { get; set; } = 96000;
        public double SkimmerDetectDb { get; set; } = 5;
        /// <summary>Versione delle impostazioni salvate (per aggiornare i valori predefiniti cambiati).</summary>
        public int SettingsVersion { get; set; } = 4;
        public bool SkimmerMirror { get; set; }
        /// <summary>Dove si vedono i nominativi decodificati: 0 solo SunKey, 1 solo ExpertSDR3 (SPOT), 2 entrambi.</summary>
        public int SpotsWhere { get; set; } = ShowBoth;
        /// <summary>Dove si vedono l'ultimo e il penultimo 599: 0 solo SunKey, 1 solo ExpertSDR3 (SPOT rosso/arancione), 2 entrambi.</summary>
        public int Where599 { get; set; } = ShowBoth;

        // ---- CAT Kenwood su porta seriale (solo SunKeyMB1: amplificatore sulle COM del retro dell'MB1)
        /// <summary>Porta CAT accesa all'avvio.</summary>
        public bool CatEnabled { get; set; }
        /// <summary>Porta seriale del CAT (COM1…COM4 sul retro dell'MB1).</summary>
        public string CatPort { get; set; } = "COM1";
        public int CatBaud { get; set; } = 4800;
        /// <summary>Identità Kenwood restituita a ID; (019 TS-2000, 020 TS-480, 021 TS-590S, 023 TS-590SG).</summary>
        public string CatId { get; set; } = "019";
        /// <summary>Manda la frequenza da solo a ogni cambio (per chi ascolta senza chiedere), oltre a rispondere alle domande.</summary>
        public bool CatAutoSend { get; set; } = true;
        public const int ShowSunKey = 0, ShowExpert = 1, ShowBoth = 2;
        public static bool InSunKey(int where) => where != ShowExpert;
        public static bool InExpert(int where) => where != ShowSunKey;
        public bool SkimmerOn { get; set; }
        /// <summary>Server Telnet degli spot per i programmi di log (localhost).</summary>
        public bool SpotServerOn { get; set; } = true;
        public int SpotServerPort { get; set; } = 7300;
        /// <summary>Opacità dello sfondo della finestra (0,15–1): il testo resta pieno, sotto si vede ExpertSDR3.</summary>
        public double BackgroundOpacity { get; set; } = 0.85;
        public bool Topmost { get; set; } = true;
        public double WinX { get; set; } = double.NaN;
        public double WinY { get; set; } = double.NaN;
        public double WinW { get; set; } = 520;
        public double WinH { get; set; } = 380;

        public int TxWpm { get; set; } = 22;
        /// <summary>Ritardo tra PTT e primo segno CW in ms (CW_MACROS_DELAY di ExpertSDR3).</summary>
        public int PttDelayMs { get; set; } = 30;
        /// <summary>Piccolo split per i pileup (XIT): spostamento della trasmissione in Hz e se è acceso.</summary>
        public int XitHz { get; set; } = 20;
        public bool XitOn { get; set; }
        /// <summary>Spot del DX cluster (di solito il server cluster interno di Log4OM) sulla cascata e sulla striscia.</summary>
        public bool ClusterOn { get; set; } = true;
        public string ClusterHost { get; set; } = "127.0.0.1";
        public int ClusterPort { get; set; } = 7373;
        /// <summary>All'avvio controlla su GitHub se c'è una versione nuova.</summary>
        public bool CheckUpdates { get; set; } = true;
        /// <summary>Lingua dell'interfaccia: «it», «en» o vuoto (scelta dell'installer, poi lingua del sistema).</summary>
        public string Language { get; set; } = "";
        /// <summary>Pulisce lo schermo di decodifica quando il VFO cambia frequenza (spostamenti da 300 Hz in su).</summary>
        public bool ClearOnQsy { get; set; } = true;
        /// <summary>Split massimo in trasmissione (±Hz).</summary>
        public const int MaxXitHz = 50;
        /// <summary>Log QSO: manda il QSO via UDP al programma di log.</summary>
        public bool LogUdpOn { get; set; } = true;
        /// <summary>
        /// Formato dell'invio UDP: 0 = protocollo WSJT-X «Logged ADIF» (Log4OM: connessione JT_MESSAGE, come JTDX),
        /// 1 = protocollo WSJT-X «QSO Logged», 2 = ADIF in testo (Log4OM: connessione ADIF_MESSAGE).
        /// </summary>
        public int LogFormat { get; set; }
        public string LogUdpHost { get; set; } = "127.0.0.1";
        public int LogUdpPort { get; set; } = 2237;
        /// <summary>Log QSO: file .adi a cui si aggiungono i QSO; vuoto = Documenti\SunKey\sunkey.adi.</summary>
        public string LogFile { get; set; } = "";
        // ---- aspetto del testo (⚙ › Aspetto)
        /// <summary>Carattere del testo di decodifica, skimmer, macro e trasmissione; vuoto = monospazio predefinito.</summary>
        public string TextFont { get; set; } = "";
        public double DecodeFontSize { get; set; } = 15;
        public double SkimFontSize { get; set; } = 12;
        public double MacroFontSize { get; set; } = 11;
        /// <summary>Colore del testo decodificato (ARGB).</summary>
        public uint TextColor { get; set; } = 0xFFFFFFFF;
        /// <summary>Colori degli spot mandati al programma della radio (ARGB): nominativi decodificati, ultimo e penultimo 599.</summary>
        public uint SpotColor { get; set; } = 0xFF22A447;
        public uint Spot599LastColor { get; set; } = 0xFFFF4040;
        public uint Spot599PrevColor { get; set; } = 0xFFFFAA28;

        public string MyCall { get; set; } = "IZ0JNY";
        public string Call { get; set; } = "";
        public string Rst { get; set; } = "599";
        public int Nr { get; set; } = 1;
        public string Name { get; set; } = "";
        public List<CwMacro> Macros { get; set; } = DefaultMacros();

        public static List<CwMacro> DefaultMacros() => new()
        {
            new() { Name = "CQ", Text = "CQ CQ DE {MYCALL} {MYCALL} K" },
            new() { Name = "{MYCALL}", Text = "{MYCALL}" },
            new() { Name = "599", Text = "599 TU" },
            new() { Name = "73", Text = "TU 73 |SK|" },
            new() { Name = "Risposta", Text = "{CALL} DE {MYCALL} {MYCALL} K" },
            new() { Name = "Rapporto", Text = "{CALL} DE {MYCALL} TNX FER CALL UR RST {RST} {RST} = OP {NAME} = HW? {CALL} DE {MYCALL} K" },
            new() { Name = "AGN?", Text = "AGN?" },
            new() { Name = "QRZ?", Text = "QRZ? DE {MYCALL} K" },
            // secondo banco, Maiusc + F1…F8
            new() { Name = "TEST", Text = "TEST {MYCALL} {MYCALL}" },
            new() { Name = "Scambio", Text = "{CALL} 5NN {NR}" },
            new() { Name = "TU", Text = "TU" },
            new() { Name = "R", Text = "R" },
            new() { Name = "NR?", Text = "NR?" },
            new() { Name = "CALL?", Text = "CL?" },
            new() { Name = "QRL?", Text = "QRL?" },
            new() { Name = "Nome/QTH", Text = "{CALL} DE {MYCALL} = NAME {NAME} = HW? {CALL} DE {MYCALL} KN" },
        };

        /// <summary>Nomi di partenza delle macro nella lingua scelta (quelli cambiati dall'utente restano com'erano).</summary>
        public void LocalizeMacroNames()
        {
            var pairs = new[] { ("Risposta", "Answer"), ("Rapporto", "Report"), ("Scambio", "Exchange"), ("Nome/QTH", "Name/QTH") };
            foreach (var m in Macros)
                foreach (var (it, en) in pairs)
                    if (m.Name == it || m.Name == en) m.Name = Lang.T(it, en);
        }

        /// <summary>Macro in tutto: F1–F8 e Maiusc + F1–F8.</summary>
        public const int MacroCount = 16;

        /// <summary>Sostituisce {MYCALL}, {CALL}, {RST}, {NR} (tre cifre) e {NAME}.</summary>
        public string Expand(string text)
        {
            return (text ?? "")
                .Replace("{MYCALL}", MyCall, StringComparison.OrdinalIgnoreCase)
                .Replace("{CALL}", Call, StringComparison.OrdinalIgnoreCase)
                .Replace("{RST}", Rst, StringComparison.OrdinalIgnoreCase)
                .Replace("{NR}", Nr.ToString("D3"), StringComparison.OrdinalIgnoreCase)
                .Replace("{NAME}", Name, StringComparison.OrdinalIgnoreCase)
                .ToUpperInvariant();
        }

        public static string Folder
        {
            get
            {
                string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create), Brand.SettingsFolder);
                Directory.CreateDirectory(f);
                return f;
            }
        }

        // WinX e WinY valgono NaN finché la finestra non è stata chiusa una volta: senza i letterali NaN
        // il salvataggio fallirebbe (in silenzio) fino alla prima chiusura
        private static readonly JsonSerializerOptions Json = new()
        {
            WriteIndented = true,
            NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals,
        };

        public static AppSettings Load(string? path = null)
        {
            path ??= Path.Combine(Folder, "settings.json");
            AppSettings s;
            try { s = File.Exists(path) ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Json) ?? new() : new(); }
            catch { s = new(); }
            var def = DefaultMacros();
            while (s.Macros.Count < MacroCount) s.Macros.Add(def[s.Macros.Count]);
            if (s.Macros.Count > MacroCount) s.Macros.RemoveRange(MacroCount, s.Macros.Count - MacroCount);
            if (s.SettingsVersion < 2)
            {
                // 0.2: con DeepCW lo skimmer trova e decodifica segnali più deboli (soglia da 8 a 5 dB)
                if (s.SkimmerDetectDb >= 8) s.SkimmerDetectDb = 5;
                s.SettingsVersion = 2;
            }
            if (s.SettingsVersion < 3)
            {
                // 0.3.0: in ricezione la radio non si tocca più (il decodificatore insegue la stazione da solo)
                s.AutoCenter = false;
                s.SettingsVersion = 3;
            }
            if (s.SettingsVersion < 4)
            {
                // 0.5.1: spot e 599 su SunKey e anche sul panorama di ExpertSDR3
                s.SpotsWhere = ShowBoth;
                s.Where599 = ShowBoth;
                s.SettingsVersion = 4;
            }
            s.PitchHz = Math.Clamp(s.PitchHz, 200, 1500);
            s.YaesuPitchHz = Math.Clamp(s.YaesuPitchHz, 300, 1050);
            s.FilterHz = Math.Clamp(s.FilterHz, 25, 400);
            s.Threshold = Math.Clamp(s.Threshold, 0.25, 0.75);
            s.TxWpm = Math.Clamp(s.TxWpm, 5, 60);
            s.PttDelayMs = Math.Clamp(s.PttDelayMs, 0, 1000);
            s.XitHz = Math.Clamp(s.XitHz, -MaxXitHz, MaxXitHz);
            s.LogFormat = Math.Clamp(s.LogFormat, 0, 2);
            s.SpotsWhere = Math.Clamp(s.SpotsWhere, 0, 2);
            s.Where599 = Math.Clamp(s.Where599, 0, 2);
            s.BackgroundOpacity = Math.Clamp(s.BackgroundOpacity, 0.15, 1);
            s.WaterfallWhite = Math.Clamp(s.WaterfallWhite, 0, 100);
            s.WaterfallHeight = Math.Clamp(s.WaterfallHeight, 60, 600);
            if (s.UiScale != 0) s.UiScale = Math.Clamp(s.UiScale, 0.8, 3);
            if (s.IqRate is not (48000 or 96000 or 192000)) s.IqRate = 96000;
            return s;
        }

        public void Save(string? path = null)
        {
            path ??= Path.Combine(Folder, "settings.json");
            try { File.WriteAllText(path, JsonSerializer.Serialize(this, Json)); } catch { }
        }
    }
}
