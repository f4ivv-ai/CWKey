// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using HfSunSdr.Dsp;
using HfSunSdr.Settings;
using HfSunSdr.Rig;
using HfSunSdr.Tci;

namespace HfSunSdr.App
{
    /// <summary>
    /// Collega il TCI alla catena di ricezione (decodificatore sul pitch e skimmer sul flusso IQ).
    /// L'audio arriva sul thread del WebSocket; l'interfaccia legge le code a ogni passo del suo timer.
    /// </summary>
    public sealed class Engine : IDisposable
    {
        public AppSettings Settings { get; }
        /// <summary>La radio: TCI (SunKey, SunKeyMB1) o API SmartSDR (SunKey_Flex).</summary>
        public IRadio? Tci { get; private set; }
        public CwReceiver Receiver { get; }
        public Skimmer? Skimmer { get; private set; }

        public readonly ConcurrentQueue<string> RxText = new();
        public readonly ConcurrentQueue<string> TxEcho = new();
        public readonly ConcurrentQueue<string> LogLines = new();
        public readonly ConcurrentQueue<(float[] row, double t)> Rows = new();
        /// <summary>Lettere di DeepCW con il loro istante, per la cascata.</summary>
        public readonly ConcurrentQueue<IReadOnlyList<DeepCwChar>> DeepChars = new();
        public DeepCwModel? Model { get; }
        /// <summary>Testo provvisorio di DeepCW (ultimi 2 s), sostituito a ogni passo.</summary>
        public volatile object? PendingBox;
        public (string text, IReadOnlyList<DeepCwChar> chars)? Pending
        {
            get => PendingBox as (string, IReadOnlyList<DeepCwChar>)?;
            set => PendingBox = value;
        }
        /// <summary>Database dei nominativi (SCP), se trovato.</summary>
        public volatile Morse.CallDatabase? Calls;

        /// <summary>Prefissi DXCC (cty.dat) per controllare i nominativi presi dal testo.</summary>
        public volatile Morse.CtyDat? Cty;

        public void LoadCty() => System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                var c = Morse.CtyDat.Load();
                Cty = c;
                LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} cty.dat: {c.EntityCount} paesi, {c.Version} ({c.Source})", $"{DateTime.Now:HH:mm:ss} cty.dat: {c.EntityCount} entities, {c.Version} ({c.Source})"));
            }
            catch (Exception ex) { LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} cty.dat non letto: {ex.Message}", $"{DateTime.Now:HH:mm:ss} cty.dat not read: {ex.Message}")); }
        });

        public void LoadCalls()
        {
            string path = Settings.ScpPath;
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    var db = Morse.CallDatabase.Find(path);
                    if (db == null && string.IsNullOrWhiteSpace(path)) db = DownloadScp();
                    Calls = db;
                    LogLines.Enqueue(db != null
                        ? Lang.T($"{DateTime.Now:HH:mm:ss} Database nominativi: {db.Count} da {System.IO.Path.GetFileName(db.Path)}", $"{DateTime.Now:HH:mm:ss} Callsign database: {db.Count} from {System.IO.Path.GetFileName(db.Path)}")
                        : Lang.T($"{DateTime.Now:HH:mm:ss} Nessun database nominativi (SCP.DB o MASTER.SCP)", $"{DateTime.Now:HH:mm:ss} No callsign database (SCP.DB or MASTER.SCP)"));
                }
                catch (Exception ex) { LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} Database nominativi non letto: {ex.Message}", $"{DateTime.Now:HH:mm:ss} Callsign database not read: {ex.Message}")); }
            });
        }
        /// <summary>
        /// Nessun database nominativi: si scarica MASTER.SCP da supercheckpartial.com (gratuito, aggiornato ogni
        /// settimana) in Documenti/SunKey, dove SunKey lo trova anche le volte successive.
        /// </summary>
        private Morse.CallDatabase? DownloadScp()
        {
            try
            {
                string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), HfSunSdr.Brand.DocsFolder);
                System.IO.Directory.CreateDirectory(dir);
                string file = System.IO.Path.Combine(dir, "MASTER.SCP");
                using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(30) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd(HfSunSdr.Brand.Name + "/" + (typeof(Engine).Assembly.GetName().Version?.ToString(3) ?? "0"));
                byte[] data = http.GetByteArrayAsync("https://www.supercheckpartial.com/MASTER.SCP").GetAwaiter().GetResult();
                if (data.Length < 10000) return null;
                System.IO.File.WriteAllBytes(file + ".tmp", data);
                System.IO.File.Move(file + ".tmp", file, true);
                LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} Scaricato MASTER.SCP in {dir}", $"{DateTime.Now:HH:mm:ss} Downloaded MASTER.SCP to {dir}"));
                return Morse.CallDatabase.Load(file);
            }
            catch (Exception ex)
            {
                LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} MASTER.SCP non scaricato: {ex.Message}", $"{DateTime.Now:HH:mm:ss} MASTER.SCP not downloaded: {ex.Message}"));
                return null;
            }
        }

        public string? ModelError { get; }
        /// <summary>Il testo viene da DeepCW (modello caricato e acceso).</summary>
        public bool DeepActive => Receiver.Deep != null && Receiver.UseDeep;
        public bool SkimmerOn { get; private set; }
        /// <summary>Rapporti 599 decodificati dallo skimmer: frequenza e nominativo del canale.</summary>
        public readonly ConcurrentQueue<(long hz, string call)> Reports = new();
        /// <summary>Ultima riga dello spettro dello skimmer (dB, da -Fs/2 a +Fs/2).</summary>
        public volatile float[]? LastSkimmerRow;
        public Spots.SpotServer? SpotServer { get; private set; }
        public Spots.ClusterClient? Cluster { get; private set; }

        /// <summary>Collegamento al DX cluster (server cluster di Log4OM o un altro), se acceso.</summary>
        public void StartCluster()
        {
            Cluster?.Dispose();
            Cluster = null;
            if (!Settings.ClusterOn || string.IsNullOrWhiteSpace(Settings.ClusterHost)) return;
            var c = new Spots.ClusterClient(Settings.ClusterHost.Trim(), Settings.ClusterPort, Settings.MyCall);
            c.Start();
            Cluster = c;
        }

        public void StartSpotServer()
        {
            SpotServer?.Dispose();
            SpotServer = null;
            if (!Settings.SpotServerOn) return;
            try
            {
                var srv = new Spots.SpotServer(Settings.SpotServerPort, Settings.MyCall);
                srv.Start();
                SpotServer = srv;
                LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} Spot per i programmi di log su telnet://localhost:{Settings.SpotServerPort}", $"{DateTime.Now:HH:mm:ss} Spots for logging programs on telnet://localhost:{Settings.SpotServerPort}"));
            }
            catch (Exception ex) { LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} Server degli spot non avviato: {ex.Message}", $"{DateTime.Now:HH:mm:ss} Spot server not started: {ex.Message}")); }
        }
        public volatile bool TxQueueEmpty = true;

        public Engine(AppSettings s)
        {
            Settings = s;
            HfSunSdr.Brand.Flex = s.IsFlex;
            try { Model = DeepCwModel.TryLoad(); if (Model == null) ModelError = Lang.T("modello DeepCW non trovato", "DeepCW model not found"); }
            catch (Exception ex) { ModelError = ex.Message; }
            Receiver = new CwReceiver(s.PitchHz, s.FilterHz, Model) { AutoTrack = s.AutoTrack, UseDeep = s.UseDeep };
            Receiver.Decoder.ThresholdFactor = s.Threshold;
            Receiver.Decoder.FixedWpm = s.FixedRxWpm;
            Receiver.Decoder.Text += t => { if (!DeepActive) RxText.Enqueue(t); };
            if (Receiver.Deep is { } deep)
            {
                deep.Text += t => { if (DeepActive) RxText.Enqueue(t); };
                deep.CharsDecoded += l => DeepChars.Enqueue(l);
                deep.PendingChanged += (t, l) => { if (DeepActive) Pending = (t, l); };
            }
            Receiver.SpectrumRow += (r, t) => { if (Rows.Count < 128) Rows.Enqueue(((float[])r.Clone(), t)); };
            if (ModelError != null) LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} DeepCW non disponibile ({ModelError}): uso il decodificatore classico", $"{DateTime.Now:HH:mm:ss} DeepCW not available ({ModelError}): using the classic decoder"));
        }

        /// <summary>
        /// Registro del collegamento con la radio in Documenti › CWKey › cwkey-log.txt (si riparte da capo oltre 1 MB):
        /// è il file da mandare quando qualcosa non va.
        /// </summary>
        public static string LogFolder => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), HfSunSdr.Brand.DocsFolder);
        public static string LogPath => System.IO.Path.Combine(LogFolder, HfSunSdr.Brand.Name.ToLowerInvariant() + "-log.txt");

        public static void LogToFile(string line)
        {
            try
            {
                string dir = LogFolder;
                System.IO.Directory.CreateDirectory(dir);
                string f = LogPath;
                lock (LogLock)
                {
                    if (System.IO.File.Exists(f) && new System.IO.FileInfo(f).Length > 1_000_000) System.IO.File.Delete(f);
                    System.IO.File.AppendAllText(f, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
                }
            }
            catch { }
        }
        private static readonly object LogLock = new();

        /// <summary>Chiude il collegamento con la radio senza chiudere il programma (tasto Scollega).</summary>
        public void Disconnect()
        {
            var t = Tci;
            Tci = null;
            Skimmer = null;
            t?.Dispose();
            LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} Radio scollegata", $"{DateTime.Now:HH:mm:ss} Radio disconnected"));
        }

        public void Connect()
        {
            Tci?.Dispose();
            HfSunSdr.Brand.Flex = Settings.IsFlex;
            IRadio t = Settings.IsFlex
                ? new HfSunSdr.Flex.FlexClient(Settings.FlexHost, Settings.FlexPort, Settings.FlexSlice, Settings.DaxChannel) { IqWanted = SkimmerOn ? Settings.IqRate : 0 }
                : new TciClient(Settings.TciHost, Settings.TciPort, Settings.Receiver) { AudioWanted = true, IqWanted = SkimmerOn && !Settings.IsYaesu ? Settings.IqRate : 0 };
            t.Log += l => { LogLines.Enqueue($"{DateTime.Now:HH:mm:ss} {l}"); LogToFile(l); };
            if (t is HfSunSdr.Flex.FlexClient fc) fc.Trace += LogToFile;
            t.RxAudio += (x, n, r) => Receiver.Process(x, n, r);
            _audioIq = Settings.IsYaesu ? new AudioToIq() : null;
            if (_audioIq != null) t.RxAudio += OnAudioForSkimmer;
            t.IqData += OnIq;
            t.CwMonitor += c => TxEcho.Enqueue(c);
            t.CwQueueEmpty += () => TxQueueEmpty = true;
            Tci = t;
            t.Start();
        }

        private AudioToIq? _audioIq;

        /// <summary>
        /// Yaesu via FT-Control: no IQ, so the skimmer reads every CW signal in the receive audio
        /// (open the RX filter to 3–4 kHz). Each audio tone becomes an RF frequency from dial, pitch and CW-U/CW-L.
        /// </summary>
        private void OnAudioForSkimmer(float[] audio, int count, int rate)
        {
            var conv = _audioIq;
            var t = Tci;
            if (!SkimmerOn || conv == null || t == null || !t.Ready) return;
            bool lower = t.IsCwLower;
            var iq = conv.Process(audio, count, rate, out int pairs);
            if (pairs == 0) return;
            FeedSkimmer(iq, pairs, AudioToIq.OutRate, AudioToIq.CenterHz(t.FreqA, Settings.YaesuPitchHz, lower), lower != Settings.SkimmerMirror);
        }

        private void OnIq(float[] iq, int pairs, int rate, long center) => FeedSkimmer(iq, pairs, rate, center, null);

        private void FeedSkimmer(float[] iq, int pairs, int rate, long center, bool? mirror)
        {
            if (!SkimmerOn) return;
            var sk = Skimmer;
            if (sk == null || sk.SampleRate != rate)
            {
                sk = new Skimmer(rate) { CenterHz = center, DetectDb = Settings.SkimmerDetectDb, Mirror = Settings.SkimmerMirror, DeepModel = Settings.UseDeep ? Model : null, MaxDeepChannels = Settings.SkimmerDeepChannels };
                sk.SpectrumRow += r => LastSkimmerRow = (float[])r.Clone();
                sk.Report599 += (ch, _) => Reports.Enqueue((ch.FrequencyHz, Morse.Callsign.Find(ch.Text) ?? ""));
                Skimmer = sk;
            }
            if (mirror is bool m && sk.Mirror != m) { sk.Clear(); sk.Mirror = m; }
            if (sk.CenterHz != center) { sk.Clear(); sk.SetCenter(center); }
            sk.Process(iq, pairs);
        }

        /// <summary>
        /// Pitch CW della radio. Il TCI non ha un comando per il pitch: si usa il filtro di ricezione
        /// (RX_FILTER_BAND) se è espresso in Hz audio, altrimenti il centro del filtro visto nell'audio.
        /// </summary>
        public double? RadioPitch(out string source)
        {
            source = "";
            var t = Tci;
            if (t != null && t.Ready && t.IsCw && t.CwPitchHz is >= 200 and <= 1500)
            {
                // SmartSDR dice il pitch CW (transmit pitch=)
                source = Lang.T($"pitch CW di {t.LinkName}", $"{t.LinkName} CW pitch");
                return t.CwPitchHz;
            }
            if (t != null && t.Ready && t.RxFilterKnown && t.IsCw && t is TciClient)
            {
                int lo = t.RxFilterLo, hi = t.RxFilterHi;
                if ((lo > 0 && hi > 0) || (lo < 0 && hi < 0))
                {
                    double c = Math.Abs((lo + hi) / 2.0);
                    if (c >= 200 && c <= 1500) { source = Lang.T($"filtro di {HfSunSdr.Brand.RadioApp}", $"{HfSunSdr.Brand.RadioApp} filter"); return Math.Round(c); }
                }
            }
            double p = Receiver.Passband.CenterHz;
            if (!double.IsNaN(p) && p >= 200 && p <= 1500) { source = Lang.T("centro del filtro nell'audio", "filter centre in the audio"); return p; }
            return null;
        }

        public async void SetSkimmer(bool on)
        {
            SkimmerOn = on;
            if (Tci == null) return;
            if (Settings.IsYaesu) { if (!on) Skimmer = null; return; }   // fed from the audio, no IQ to ask for
            if (on) await Tci.StartIqAsync(Settings.IqRate);
            else { await Tci.StopIqAsync(); Skimmer = null; }
        }

#if MB1
        /// <summary>SunKeyMB1: porta CAT Kenwood aperta (null se spenta o non aperta).</summary>
        public CatSerial? Cat { get; private set; }
        public string CatError { get; private set; } = "";

        /// <summary>Apre (o riapre con le nuove impostazioni) la porta CAT Kenwood.</summary>
        public void StartCat()
        {
            Cat?.Dispose();
            Cat = null;
            CatError = "";
            if (!Settings.CatEnabled) return;
            try
            {
                var c = new CatSerial(new Cat.TciCatRig(() => Tci), Settings.CatPort, Settings.CatBaud, Settings.CatId, Settings.CatAutoSend);
                c.Log += l => LogLines.Enqueue($"{DateTime.Now:HH:mm:ss} {l}");
                Cat = c;
                LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} CAT Kenwood su {c.PortName} a {c.Baud} baud", $"{DateTime.Now:HH:mm:ss} Kenwood CAT on {c.PortName} at {c.Baud} baud"));
            }
            catch (Exception ex)
            {
                CatError = ex.Message;
                LogLines.Enqueue(Lang.T($"{DateTime.Now:HH:mm:ss} CAT: non riesco ad aprire {Settings.CatPort} ({ex.Message})", $"{DateTime.Now:HH:mm:ss} CAT: cannot open {Settings.CatPort} ({ex.Message})"));
            }
        }
#endif

        public void Dispose()
        {
            Tci?.Dispose(); SpotServer?.Dispose(); Cluster?.Dispose();
#if MB1
            Cat?.Dispose();
#endif
        }
    }
}
