// HF-Sun-SDR — decodificatore e keyer CW per SunSDR2 DX via TCI
// Copyright (C) 2026 IZ0JNY
// Scheda delle macro ispirata a IP-TRX-CTRL (UI/KeyerWindows.cs), Copyright (C) 2026 Costantino Cerrotta IC8TEM
// SPDX-License-Identifier: GPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using HfSunSdr.Settings;

namespace HfSunSdr.App
{
    /// <summary>
    /// Scheda MACRO: i messaggi dei tasti F1–F8 e Maiusc + F1–F8 (nome sul tasto e testo) e i dati che le macro usano
    /// ({MYCALL}, {NAME}, {RST}). Si salva da sola mentre si scrive.
    /// </summary>
    public sealed class MacroEditor : UserControl
    {
        public event Action? Changed;
        private readonly AppSettings _s;
        private readonly TextBox _my, _name, _rst;

        /// <summary>Rilegge nominativo, nome e rapporto dalle impostazioni (cambiati in ⚙ mentre la scheda era già pronta).</summary>
        public void Reload()
        {
            if (_my.Text != _s.MyCall) _my.Text = _s.MyCall;
            if (_name.Text != _s.Name) _name.Text = _s.Name;
            if (_rst.Text != _s.Rst) _rst.Text = _s.Rst;
        }

        public MacroEditor(AppSettings s)
        {
            _s = s;
            var mono = new FontFamily("Cascadia Mono, Consolas, Menlo, DejaVu Sans Mono, monospace");
            TextBox Box(string? text, double width = double.NaN, string watermark = "")
            {
                var t = new TextBox { Text = text, Watermark = watermark, FontFamily = mono, Padding = new Thickness(4, 1), MinHeight = 22, FontSize = 12, Margin = new Thickness(0, 1, 4, 1) };
                if (!double.IsNaN(width)) t.Width = width;
                return t;
            }
            var my = Box(s.MyCall, 90, "IZ0JNY");
            var name = Box(s.Name, 80, Lang.T("nome", "name"));
            var rst = Box(s.Rst, 50, "599");
            _my = my; _name = name; _rst = rst;
            my.TextChanged += (_, _) => { s.MyCall = (my.Text ?? "").Trim().ToUpperInvariant(); Changed?.Invoke(); };
            name.TextChanged += (_, _) => { s.Name = (name.Text ?? "").Trim().ToUpperInvariant(); Changed?.Invoke(); };
            rst.TextChanged += (_, _) => { s.Rst = (rst.Text ?? "").Trim().ToUpperInvariant(); Changed?.Invoke(); };
            var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 4) };
            TextBlock L(string t) => new() { Text = t, VerticalAlignment = VerticalAlignment.Center, FontSize = 11, Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 4, 0) };
            head.Children.AddRange(new Control[] { L("{MYCALL}"), my, L("{NAME}"), name, L("{RST}"), rst });

            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,82,*") };
            for (int i = 0; i < AppSettings.MacroCount; i++)
            {
                int idx = i;
                g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var l = new TextBlock { Text = i < 8 ? $"F{i + 1}" : $"⇧F{i - 7}", VerticalAlignment = VerticalAlignment.Center, FontSize = 11, Margin = new Thickness(0, i == 8 ? 8 : 0, 4, 0), Foreground = i < 8 ? Brushes.White : Brushes.LightSkyBlue };
                var n = Box(s.Macros[i].Name);
                var t = Box(s.Macros[i].Text);
                n.TextChanged += (_, _) => { s.Macros[idx].Name = (n.Text ?? "").Trim(); Changed?.Invoke(); };
                t.TextChanged += (_, _) => { s.Macros[idx].Text = (t.Text ?? "").ToUpperInvariant(); Changed?.Invoke(); };
                Grid.SetRow(l, i); Grid.SetRow(n, i); Grid.SetRow(t, i);
                Grid.SetColumn(n, 1); Grid.SetColumn(t, 2);
                g.Children.Add(l); g.Children.Add(n); g.Children.Add(t);
            }
            var help = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap, FontSize = 10, Foreground = Brushes.Gray, Margin = new Thickness(0, 4, 0, 0),
                Text = Lang.T("{MYCALL} il mio nominativo · {CALL} il corrispondente (casella in basso) · {RST} rapporto · {NR} numero progressivo · {NAME} il mio nome. ", "{MYCALL} my callsign · {CALL} the other station (box at the bottom) · {RST} report · {NR} serial number · {NAME} my name. ") +
                       Lang.T("⇧F1–⇧F8: secondo banco, con Maiusc + F1…F8 o Maiusc + clic sul tasto (tenendo premuto Maiusc i tasti mostrano il secondo banco). ", "⇧F1–⇧F8: second bank, with Shift + F1…F8 or Shift + click on the key (holding Shift shows the second bank on the keys). ") +
                       Lang.T("|SK| |KN| |AR| |BT| abbreviazioni unite; > alza e < abbassa la velocità di 2 WPM da quel punto (5NN >TU<), alla fine della macro si torna alla velocità di base.", "|SK| |KN| |AR| |BT| joined prosigns; > raises and < lowers the speed by 2 WPM from that point (5NN >TU<); at the end of the macro the base speed comes back.")
            };
            var root = new StackPanel();
            root.Children.AddRange(new Control[] { head, g, help });
            Content = new ScrollViewer { Content = root };
        }
    }

    /// <summary>Log QSO: dati del collegamento da mandare al programma di log (Log4OM) in ADIF.</summary>
    /// <summary>Autori, licenza e componenti di terzi.</summary>
    public sealed class CreditsWindow : Window
    {
        public static Version AppVersion => typeof(CreditsWindow).Assembly.GetName().Version ?? new Version(0, 0, 0);

        /// <summary>Apre un indirizzo nel browser del sistema.</summary>
        public static void Open(Visual from, string url)
        {
            try { _ = TopLevel.GetTopLevel(from)?.Launcher.LaunchUriAsync(new Uri(url)); } catch { }
        }

        public CreditsWindow()
        {
            Title = "Credits";
            Width = 460; SizeToContent = SizeToContent.Height;
            FontSize = 12;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            string ver = AppVersion.ToString(3);
            var p = new StackPanel { Margin = new Thickness(16), Spacing = 6 };
            TextBlock T(string s, double size = 12, FontWeight w = FontWeight.Normal, IBrush? fg = null) =>
                new() { Text = s, FontSize = size, FontWeight = w, TextWrapping = TextWrapping.Wrap, Foreground = fg ?? Brushes.White };
            var grey = new SolidColorBrush(Color.FromRgb(170, 180, 190));
            p.Children.Add(T($"{HfSunSdr.Brand.Name} {ver}", 18, FontWeight.Bold));
            p.Children.Add(T(Lang.T("Decodificatore, skimmer e keyer CW per SunSDR (TCI) e FlexRadio serie 6000 e 8000 (API SmartSDR)", "CW decoder, skimmer and keyer for SunSDR (TCI) and FlexRadio 6000 and 8000 series (SmartSDR API)")));
            p.Children.Add(T(Lang.T("Sviluppato da IZ0JNY, con IC8TEM (Costantino Cerrotta) come co-sviluppatore: collegamento TCI, decodificatore, cascata e macro vengono dal suo IP-TRX-CTRL.", "Developed by IZ0JNY, with IC8TEM (Costantino Cerrotta) as co-developer: TCI link, decoder, waterfall and macros come from his IP-TRX-CTRL."), 12, FontWeight.SemiBold));
            p.Children.Add(T(Lang.T("Software libero sotto licenza GNU General Public License 3.0 o successiva (GPL 3.0). Senza alcuna garanzia.\nCodice sorgente: https://github.com/IZ0JNY/HF-Sun-SDR", "Free software under the GNU General Public License 3.0 or later (GPL 3.0). No warranty.\nSource code: https://github.com/IZ0JNY/HF-Sun-SDR")));
            p.Children.Add(T(Lang.T("Componenti di terzi", "Third-party components"), 13, FontWeight.Bold));
            p.Children.Add(T("• IP-TRX-CTRL — IC8TEM: github.com/ic8tem/IP-TRX-CTRL\n" +
                             Lang.T("• DeepCW, rete neurale per il CW — e04, licenza MIT: github.com/e04/web-deep-cw-decoder e github.com/e04/deepcw-engine (modello model_narrow.onnx)\n", "• DeepCW, neural network for CW — e04, MIT license: github.com/e04/web-deep-cw-decoder and github.com/e04/deepcw-engine (model model_narrow.onnx)\n") +
                             Lang.T("• cty.dat (prefissi DXCC) — AD1C, country-files.com\n", "• cty.dat (DXCC prefixes) — AD1C, country-files.com\n") +
                             Lang.T("• Specifica TCI — Expert Electronics, MIT\n", "• TCI specification — Expert Electronics, MIT\n") +
                             Lang.T("• Avalonia UI, .NET, ONNX Runtime, Microsoft.Data.Sqlite — MIT; SQLite — pubblico dominio", "• Avalonia UI, .NET, ONNX Runtime, Microsoft.Data.Sqlite — MIT; SQLite — public domain"), 11, FontWeight.Normal, grey));
            var result = T("", 11, FontWeight.Normal, grey);
            var check = new Button { Content = Lang.T("Controlla aggiornamenti", "Check for updates") };
            var get = new Button { Content = Lang.T("Vai alla release", "Go to the release"), IsVisible = false, Background = new SolidColorBrush(Color.FromRgb(40, 110, 60)) };
            var page = new Button { Content = Lang.T("Pagina del progetto", "Project page") };
            page.Click += (_, _) => Open(this, "https://github.com/IZ0JNY/HF-Sun-SDR");
            string? url = null;
            get.Click += (_, _) => { if (url != null) Open(this, url); };
            check.Click += async (_, _) =>
            {
                result.Text = Lang.T("Controllo su GitHub…", "Checking GitHub…"); check.IsEnabled = false;
                try
                {
                    var u = await HfSunSdr.Update.UpdateCheck.CheckAsync(AppVersion);
                    if (u == null) result.Text = Lang.T($"Hai già l'ultima versione ({ver}).", $"You already have the latest version ({ver}).");
                    else { url = u.PageUrl; get.IsVisible = true; result.Text = Lang.T($"È uscita la versione {u.Version.ToString(3)}", $"Version {u.Version.ToString(3)} is out"); }
                }
                catch (Exception ex) { result.Text = Lang.T("GitHub non risponde: ", "GitHub is not answering: ") + ex.Message; }
                check.IsEnabled = true;
            };
            var ok = new Button { Content = Lang.T("Chiudi", "Close"), IsDefault = true, IsCancel = true };
            ok.Click += (_, _) => Close();
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 8, 0, 0) };
            row.Children.AddRange(new Control[] { check, get, page, ok });
            p.Children.Add(row);
            p.Children.Add(result);
            Content = p;
        }
    }

    public sealed class QsoWindow : Window
    {
        public QsoWindow(HfSunSdr.Logging.Qso q)
        {
            Title = "Log QSO";
            Width = 340; SizeToContent = SizeToContent.Height;
            FontSize = 12;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var mono = new FontFamily("Cascadia Mono, Consolas, Menlo, DejaVu Sans Mono, monospace");
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("110,*"), Margin = new Thickness(12) };
            int row = 0;
            TextBox Add(string label, string value)
            {
                g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var l = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 3, 8, 3) };
                var t = new TextBox { Text = value, FontFamily = mono, Margin = new Thickness(0, 2) };
                Grid.SetRow(l, row); Grid.SetRow(t, row); Grid.SetColumn(t, 1);
                g.Children.Add(l); g.Children.Add(t);
                row++;
                return t;
            }
            var call = Add(Lang.T("Nominativo", "Callsign"), q.Call);
            var sent = Add(Lang.T("RST dato", "RST sent"), q.RstSent);
            var rcvd = Add(Lang.T("RST ricevuto", "RST received"), q.RstRcvd);
            var name = Add(Lang.T("Nome", "Name"), q.Name);
            var comment = Add(Lang.T("Note", "Notes"), q.Comment);
            string qrg = (q.FrequencyHz / 1000.0).ToString("0.00", CultureInfo.InvariantCulture);
            string split = q.TxFrequencyHz > 0 && q.TxFrequencyHz != q.FrequencyHz ? $" (TX {(q.TxFrequencyHz / 1000.0).ToString("0.00", CultureInfo.InvariantCulture)})" : "";
            var info = new TextBlock
            {
                Text = Lang.T($"{qrg} kHz{split} {HfSunSdr.Logging.Adif.Band(q.TxFrequencyHz > 0 ? q.TxFrequencyHz : q.FrequencyHz)} {q.Mode} · inizio {q.StartUtc:HH:mm} UTC, fine {q.EndUtc:HH:mm} UTC", $"{qrg} kHz{split} {HfSunSdr.Logging.Adif.Band(q.TxFrequencyHz > 0 ? q.TxFrequencyHz : q.FrequencyHz)} {q.Mode} · start {q.StartUtc:HH:mm} UTC, end {q.EndUtc:HH:mm} UTC"),
                Foreground = Brushes.Gray, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(12, 0, 12, 8)
            };
            var ok = new Button { Content = "Log", IsDefault = true, Margin = new Thickness(0, 0, 6, 0) };
            var cancel = new Button { Content = Lang.T("Annulla", "Cancel"), IsCancel = true };
            ok.Click += (_, _) =>
            {
                q.Call = (call.Text ?? "").Trim().ToUpperInvariant();
                q.RstSent = (sent.Text ?? "").Trim().ToUpperInvariant();
                q.RstRcvd = (rcvd.Text ?? "").Trim().ToUpperInvariant();
                q.Name = (name.Text ?? "").Trim();
                q.Comment = (comment.Text ?? "").Trim();
                if (q.Call.Length == 0) { call.Focus(); return; }
                Close(true);
            };
            cancel.Click += (_, _) => Close(false);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(12, 0, 12, 12) };
            buttons.Children.AddRange(new Control[] { ok, cancel });
            var root = new StackPanel();
            root.Children.AddRange(new Control[] { g, info, buttons });
            Content = root;
            Opened += (_, _) => { (call.Text?.Length > 0 ? rcvd : call).Focus(); };
        }
    }

    /// <summary>Impostazioni: collegamento TCI, decodificatore, skimmer, dati dell'operatore.</summary>
    public sealed class SettingsWindow : Window
    {
        /// <summary>Colori proposti in ⚙ (testo e spot).</summary>
        private static readonly (string name, uint argb)[] Palette =
        {
            (Lang.T("Bianco", "White"), 0xFFFFFFFF), (Lang.T("Grigio chiaro", "Light grey"), 0xFFC8C8C8),
            (Lang.T("Verde", "Green"), 0xFF22A447), (Lang.T("Verde chiaro", "Light green"), 0xFF7CFC00),
            (Lang.T("Giallo", "Yellow"), 0xFFFFE135), (Lang.T("Oro", "Gold"), 0xFFFFD700),
            (Lang.T("Arancione", "Orange"), 0xFFFFAA28), (Lang.T("Rosso", "Red"), 0xFFFF4040),
            (Lang.T("Rosa", "Pink"), 0xFFFF77C8), (Lang.T("Viola", "Purple"), 0xFFB070FF),
            (Lang.T("Blu", "Blue"), 0xFF3C8CFF), (Lang.T("Azzurro", "Light blue"), 0xFF87CEFA),
            (Lang.T("Ciano", "Cyan"), 0xFF00E5FF), (Lang.T("Ambra", "Amber"), 0xFFFFBF00),
        };

        public SettingsWindow(AppSettings s)
        {
            Title = Lang.T("Impostazioni", "Settings");
            Width = 420; SizeToContent = SizeToContent.Height;
            FontSize = 12;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("170,*"), Margin = new Thickness(12) };
            int row = 0;
            var labels = new System.Collections.Generic.Dictionary<Control, TextBlock>();
            T Add<T>(string label, T c) where T : Control
            {
                g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var l = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 3, 8, 3) };
                Grid.SetRow(l, row); Grid.SetRow(c, row); Grid.SetColumn(c, 1);
                c.Margin = new Thickness(0, 2);
                g.Children.Add(l); g.Children.Add(c);
                labels[c] = l;
                row++;
                return c;
            }
            TextBlock Head(string text)
            {
                g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var h = new TextBlock { Text = text, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, row == 0 ? 0 : 10, 0, 2), Foreground = Brushes.LightSkyBlue };
                Grid.SetRow(h, row); Grid.SetColumnSpan(h, 2);
                g.Children.Add(h);
                row++;
                return h;
            }
            // righe che si vedono solo per un tipo di radio (con la loro etichetta)
            void SetRowVisible(Control c, bool v)
            {
                c.IsVisible = v;
                if (labels.TryGetValue(c, out var l)) l.IsVisible = v;
            }
            NumericUpDown Num(double v, double min, double max, double inc, string fmt = "0") =>
                new() { Value = (decimal)v, Minimum = (decimal)min, Maximum = (decimal)max, Increment = (decimal)inc, FormatString = fmt };

            Head("Lingua / Language");
            var lang = Add("Lingua / Language", new ComboBox { ItemsSource = new[] { "Automatica / Automatic", "Italiano", "English" }, SelectedIndex = s.Language switch { "it" => 1, "en" => 2, _ => 0 } });
            ToolTip.SetTip(lang, Lang.T($"La nuova lingua vale dal prossimo avvio di {HfSunSdr.Brand.Name}", $"The new language applies from the next start of {HfSunSdr.Brand.Name}"));

            Head(Lang.T("Radio", "Radio"));
            var radio = Add(Lang.T("Tipo di radio", "Radio type"), new ComboBox { ItemsSource = new[] { Lang.T("SunSDR (ExpertSDR3, TCI)", "SunSDR (ExpertSDR3, TCI)"), "FlexRadio (SmartSDR)", "Yaesu FTDX101 / FTDX10 (FT-Control, TCI)" }, SelectedIndex = s.IsFlex ? 1 : s.IsYaesu ? 2 : 0 });
            ToolTip.SetTip(radio, Lang.T("SunSDR2 DX/PRO/QRP e MB1 con ExpertSDR3 (collegamento TCI), oppure FLEX-6400/6500/6600/6700, FLEX-8400/8600 e Aurora con SmartSDR v3 o v4 (API in rete)", "SunSDR2 DX/PRO/QRP and MB1 with ExpertSDR3 (TCI link), or FLEX-6400/6500/6600/6700, FLEX-8400/8600 and Aurora with SmartSDR v3 or v4 (network API)"));

            var tciHead = Head(Lang.T("Collegamento TCI (ExpertSDR3 › Opzioni › TCI)", "TCI connection (ExpertSDR3 › Options › TCI)"));
            var host = Add(Lang.T("Indirizzo", "Address"), new TextBox { Text = s.TciHost });
            var port = Add(Lang.T("Porta", "Port"), Num(s.TciPort, 1, 65535, 1));
            var rx = Add(Lang.T("Ricevitore (TRX)", "Receiver (TRX)"), Num(s.Receiver, 0, 3, 1));
            var yPitch = Add(Lang.T("Pitch CW dello Yaesu (Hz)", "Yaesu CW pitch (Hz)"), Num(s.YaesuPitchHz, 300, 1050, 10));
            ToolTip.SetTip(yPitch, Lang.T("Lo stesso valore del menu CW PITCH della radio. Lo skimmer legge tutti i segnali CW nell'audio: apri il filtro di ricezione a 3–4 kHz", "Same value as the radio's CW PITCH menu. The skimmer reads every CW signal in the audio: open the receive filter to 3–4 kHz"));

            var flexHead = Head(Lang.T("Collegamento SmartSDR (FlexRadio)", "SmartSDR connection (FlexRadio)"));
            var flexHost = Add(Lang.T("Indirizzo della radio", "Radio address"), new TextBox { Text = s.FlexHost, Watermark = Lang.T("vuoto = la trovo in rete", "empty = find it on the network") });
            ToolTip.SetTip(flexHost, Lang.T($"Indirizzo IP del FlexRadio (lo vedi in SmartSDR nella finestra di scelta della radio). Vuoto: {HfSunSdr.Brand.Name} cerca la radio sulla rete locale", $"IP address of the FlexRadio (shown in SmartSDR's radio chooser). Empty: {HfSunSdr.Brand.Name} looks for the radio on the local network"));
            var flexPort = Add(Lang.T("Porta", "Port"), Num(s.FlexPort, 1, 65535, 1));
            var sliceNames = new[] { Lang.T("Automatica (slice TX)", "Automatic (TX slice)"), "A", "B", "C", "D", "E", "F", "G", "H" };
            var slice = Add("Slice", new ComboBox { ItemsSource = sliceNames, SelectedIndex = Math.Clamp(s.FlexSlice, 0, 8) });
            ToolTip.SetTip(slice, Lang.T($"La slice che {HfSunSdr.Brand.Name} ascolta e accorda. Automatica: quella con la trasmissione (TX) in SmartSDR", $"The slice {HfSunSdr.Brand.Name} listens to and tunes. Automatic: the one with transmit (TX) in SmartSDR"));
            var dax = Add(Lang.T("Canale DAX", "DAX channel"), Num(Math.Clamp(s.DaxChannel, 1, 8), 1, 8, 1));
            ToolTip.SetTip(dax, Lang.T("Canale DAX per l'audio del decodificatore, se la slice non ne ha già uno (l'audio arriva in rete, non serve il programma DAX). Lo skimmer usa il DAX IQ con lo stesso numero (1–4)", "DAX channel for the decoder audio, if the slice has none yet (the audio comes over the network, the DAX program is not needed). The skimmer uses DAX IQ with the same number (1–4)"));

            var tciRows = new Control[] { tciHead, host, port, rx };
            var flexRows = new Control[] { flexHead, flexHost, flexPort, slice, dax };
            void ShowRadio()
            {
                bool flex = radio.SelectedIndex == 1;
                foreach (var c in tciRows) SetRowVisible(c, !flex);
                SetRowVisible(yPitch, radio.SelectedIndex == 2);
                foreach (var c in flexRows) SetRowVisible(c, flex);
            }
            radio.SelectionChanged += (_, _) => ShowRadio();
            ShowRadio();

#if MB1
            Head(Lang.T("CAT Kenwood su porta COM (amplificatore)", "Kenwood CAT on COM port (amplifier)"));
            var catOn = Add(Lang.T("Porta CAT", "CAT port"), new CheckBox { IsChecked = s.CatEnabled, Content = Lang.T("accesa (emula una radio Kenwood)", "on (emulates a Kenwood radio)") });
            ToolTip.SetTip(catOn, Lang.T("Per amplificatori come SPE Expert 1K / 1.5K: sull'ampli scegli CAT KENWOOD e la stessa velocità. La frequenza arriva da ExpertSDR3 via TCI", "For amplifiers such as SPE Expert 1K / 1.5K: on the amp choose CAT KENWOOD and the same speed. The frequency comes from ExpertSDR3 via TCI"));
            var ports = new System.Collections.Generic.List<string> { "COM1", "COM2", "COM3", "COM4" };
            foreach (var pn in CatSerial.Ports()) if (!System.Linq.Enumerable.Contains(ports, pn, StringComparer.OrdinalIgnoreCase)) ports.Add(pn);
            if (!string.IsNullOrWhiteSpace(s.CatPort) && !System.Linq.Enumerable.Contains(ports, s.CatPort, StringComparer.OrdinalIgnoreCase)) ports.Add(s.CatPort);
            var catPort = Add(Lang.T("Porta COM", "COM port"), new ComboBox { ItemsSource = ports, SelectedIndex = Math.Max(0, ports.FindIndex(x => string.Equals(x, s.CatPort, StringComparison.OrdinalIgnoreCase))) });
            int[] bauds = { 1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200 };
            var catBaud = Add(Lang.T("Velocità (baud)", "Speed (baud)"), new ComboBox { ItemsSource = bauds, SelectedIndex = Math.Max(0, Array.IndexOf(bauds, s.CatBaud)) });
            if (catBaud.SelectedIndex == 0 && s.CatBaud != 1200) catBaud.SelectedIndex = 2;
            ToolTip.SetTip(catBaud, Lang.T("8 bit, nessuna parità, 1 bit di stop, senza controllo di flusso", "8 bits, no parity, 1 stop bit, no flow control"));
            string[] ids = { "TS-2000 (ID019)", "TS-480 (ID020)", "TS-590S (ID021)", "TS-590SG (ID023)" };
            string[] idVals = { "019", "020", "021", "023" };
            var catId = Add(Lang.T("Radio emulata", "Emulated radio"), new ComboBox { ItemsSource = ids, SelectedIndex = Math.Max(0, Array.IndexOf(idVals, s.CatId)) });
            var catAuto = Add(Lang.T("Invio automatico", "Automatic send"), new CheckBox { IsChecked = s.CatAutoSend, Content = Lang.T("manda la frequenza a ogni cambio", "send the frequency on every change") });
            ToolTip.SetTip(catAuto, Lang.T("Oltre a rispondere quando l'ampli chiede (FA; IF;), manda IF; da solo quando cambi frequenza, modo o banda: serve agli apparati che ascoltano senza chiedere", "Besides answering when the amp asks (FA; IF;), sends IF; by itself when you change frequency, mode or band: needed by devices that listen without asking"));
#endif

            Head(Lang.T("Operatore", "Operator"));
            var my = Add(Lang.T("Il mio nominativo", "My callsign"), new TextBox { Text = s.MyCall });
            var name = Add(Lang.T("Il mio nome", "My name"), new TextBox { Text = s.Name });
            var rst = Add(Lang.T("Rapporto {RST}", "Report {RST}"), new TextBox { Text = s.Rst });
            var nr = Add(Lang.T("Numero {NR}", "Serial {NR}"), Num(s.Nr, 1, 99999, 1));
            var ptt = Add(Lang.T("Ritardo PTT → CW (ms)", "PTT → CW delay (ms)"), Num(s.PttDelayMs, 0, 1000, 5));

            Head("Log QSO (Log4OM)");
            var logUdp = Add(Lang.T("Invio UDP", "UDP send"), new CheckBox { IsChecked = s.LogUdpOn, Content = Lang.T("manda il QSO al programma di log", "send the QSO to the logging program") });
            var logFmt = Add(Lang.T("Formato", "Format"), new ComboBox { ItemsSource = new[] { Lang.T("come WSJT-X/JTDX (Logged ADIF)", "like WSJT-X/JTDX (Logged ADIF)"), Lang.T("come WSJT-X (QSO Logged)", "like WSJT-X (QSO Logged)"), Lang.T("ADIF in testo", "plain ADIF text") }, SelectedIndex = s.LogFormat });
            ToolTip.SetTip(logFmt, Lang.T("Come WSJT-X/JTDX: va bene la connessione UDP in ingresso di Log4OM che già usi per JTDX (tipo JT_MESSAGE, di solito porta 2237). ", "Like WSJT-X/JTDX: works with the Log4OM inbound UDP connection you already use for JTDX (type JT_MESSAGE, usually port 2237). ") +
                Lang.T("ADIF in testo: serve una connessione di tipo ADIF_MESSAGE (per esempio sulla porta 2333)", "Plain ADIF text: needs a connection of type ADIF_MESSAGE (for example on port 2333)"));
            var logHost = Add(Lang.T("Indirizzo", "Address"), new TextBox { Text = s.LogUdpHost });
            var logPort = Add(Lang.T("Porta UDP", "UDP port"), Num(s.LogUdpPort, 1, 65535, 1));
            var logFile = Add(Lang.T("File ADIF", "ADIF file"), new TextBox { Text = s.LogFile, Watermark = Lang.T($"Documenti › {HfSunSdr.Brand.Name} › {HfSunSdr.Brand.AdiFile}", $"Documents › {HfSunSdr.Brand.Name} › {HfSunSdr.Brand.AdiFile}") });
            ToolTip.SetTip(logFile, Lang.T("Ogni QSO si aggiunge anche a questo file: si importa in qualunque log se l'invio UDP non è arrivato", "Every QSO is also appended to this file: any logger can import it if the UDP send did not arrive"));
            ToolTip.SetTip(ptt, Lang.T("Attesa tra il passaggio in trasmissione e il primo segno CW, per dare tempo ai relè di amplificatore e antenna (" + (s.IsFlex ? "su un Flex si regola in SmartSDR: Settings › Radio Setup › TX › TX Delay" : "CW_MACROS_DELAY di ExpertSDR3") + ")", "Wait between switching to transmit and the first CW element, to give amplifier and antenna relays time (" + (s.IsFlex ? "on a Flex it is set in SmartSDR: Settings › Radio Setup › TX › TX Delay" : "ExpertSDR3 CW_MACROS_DELAY") + ")"));

            Head(Lang.T("Decodificatore", "Decoder"));
            var deep = Add(Lang.T("Motore", "Engine"), new CheckBox { IsChecked = s.UseDeep, Content = Lang.T("DeepCW, rete neurale (se no: classico)", "DeepCW neural network (otherwise: classic)") });
            ToolTip.SetTip(deep, Lang.T("DeepCW sbaglia molto meno con rumore, QSB e stazioni vicine; il testo arriva con circa 2 secondi di ritardo", "DeepCW makes far fewer errors with noise, QSB and nearby stations; the text arrives about 2 seconds late"));
            var autoPitch = Add(Lang.T("Pitch dalla radio", "Pitch from the radio"), new CheckBox { IsChecked = s.AutoPitch, Content = s.IsFlex ? Lang.T("dal pitch CW di SmartSDR", "from the SmartSDR CW pitch") : Lang.T("dal filtro di ricezione di ExpertSDR3", "from the ExpertSDR3 receive filter") });
            var pitch = Add("Pitch CW (Hz)", Num(s.PitchHz, 200, 1500, 10));
            var track = Add(Lang.T("Aggancio automatico", "Automatic lock"), new CheckBox { IsChecked = s.AutoTrack, Content = Lang.T("segue il segnale vicino al pitch", "follows the signal near the pitch") });
            var thr = Add(Lang.T("Soglia (classico, 0,25–0,75)", "Threshold (classic, 0.25–0.75)"), Num(s.Threshold, 0.25, 0.75, 0.05, "0.00"));
            var afc = Add(Lang.T("Autocentratura (AFC)", "Auto-centering (AFC)"), new CheckBox { IsChecked = s.AutoCenter, Content = Lang.T("sposta il VFO per tenere il segnale sul pitch (spenta: il decodificatore insegue da solo)", "moves the VFO to keep the signal on the pitch (off: the decoder follows by itself)") });
            var wpm = Add(Lang.T("Velocità RX fissa (classico)", "Fixed RX speed (classic)"), Num(s.FixedRxWpm, 0, 60, 1));
            ToolTip.SetTip(wpm, Lang.T("Solo per il decodificatore classico; 0 = automatica. DeepCW trova la velocità da solo", "Classic decoder only; 0 = automatic. DeepCW finds the speed by itself"));
            var inten = Add(Lang.T("Intensità cascata", "Waterfall intensity"), new Slider { Minimum = 0, Maximum = 100, Value = s.Intensity });
            ToolTip.SetTip(inten, Lang.T("Anche con Ctrl + rotella sulla cascata; la rotella da sola cambia la velocità", "Also with Ctrl + wheel on the waterfall; the wheel alone changes the speed"));
            var white = Add(Lang.T("Bianco dei segnali forti", "White of strong signals"), new Slider { Minimum = 0, Maximum = 100, Value = s.WaterfallWhite });
            ToolTip.SetTip(white, Lang.T("A sinistra i segnali fortissimi restano verdi e non abbagliano; anche con Maiusc + rotella sulla cascata", "To the left very strong signals stay green and do not dazzle; also with Shift + wheel on the waterfall"));
            var zoom = Add(Lang.T("Zoom interfaccia", "Interface zoom"), new ComboBox { ItemsSource = new[] { Lang.T("Automatico", "Automatic"), "100 %", "125 %", "150 %", "175 %", "200 %", "250 %" }, SelectedIndex = s.UiScale switch { <= 0 => 0, < 1.13 => 1, < 1.38 => 2, < 1.63 => 3, < 1.88 => 4, < 2.25 => 5, _ => 6 } });
            ToolTip.SetTip(zoom, Lang.T("Per gli schermi grandi ad alta risoluzione; anche con Ctrl + «+», Ctrl + «−» e Ctrl + 0", "For large high-resolution screens; also with Ctrl + \"+\", Ctrl + \"−\" and Ctrl + 0"));

            // colori a scelta: un quadratino del colore e il nome; un colore fuori elenco resta come «attuale»
            ComboBox ColorBox(uint current)
            {
                var list = new List<(string name, uint argb)>(Palette);
                int idx = list.FindIndex(x => (x.argb | 0xFF000000u) == (current | 0xFF000000u));
                if (idx < 0) { list.Add((Lang.T("attuale", "current"), current)); idx = list.Count - 1; }
                var items = new List<Control>();
                foreach (var (name, argb) in list)
                {
                    var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Tag = argb };
                    row.Children.Add(new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(Color.FromUInt32(argb | 0xFF000000u)), BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1) });
                    row.Children.Add(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center });
                    items.Add(row);
                }
                return new ComboBox { ItemsSource = items, SelectedIndex = idx, MinWidth = 170 };
            }
            static uint ColorOf(ComboBox c, uint fallback) => c.SelectedItem is Control { Tag: uint v } ? v : fallback;

            Head(Lang.T("Aspetto del testo", "Text appearance"));
            var fonts = new List<string> { Lang.T("Predefinito (monospazio)", "Default (monospace)") };
            try { foreach (var ff in Avalonia.Media.FontManager.Current.SystemFonts) fonts.Add(ff.Name); } catch { }
            fonts = fonts.Take(1).Concat(fonts.Skip(1).Distinct().OrderBy(x => x, StringComparer.OrdinalIgnoreCase)).ToList();
            int fi = string.IsNullOrWhiteSpace(s.TextFont) ? 0 : fonts.FindIndex(x => string.Equals(x, s.TextFont, StringComparison.OrdinalIgnoreCase));
            if (fi < 0) { fonts.Add(s.TextFont); fi = fonts.Count - 1; }
            var font = Add(Lang.T("Carattere", "Font"), new ComboBox { ItemsSource = fonts, SelectedIndex = fi, MaxDropDownHeight = 400 });
            ToolTip.SetTip(font, Lang.T("Per il testo decodificato, l'elenco dello skimmer, i tasti delle macro e la casella di trasmissione. Un carattere monospazio tiene allineate le colonne", "For the decoded text, the skimmer list, the macro buttons and the transmit box. A monospaced font keeps the columns aligned"));
            var decSize = Add(Lang.T("Dimensione decodifica", "Decode size"), Num(s.DecodeFontSize, 8, 48, 1));
            var skimSize = Add(Lang.T("Dimensione skimmer", "Skimmer size"), Num(s.SkimFontSize, 8, 36, 1));
            var macroSize = Add(Lang.T("Dimensione tasti macro", "Macro button size"), Num(s.MacroFontSize, 8, 28, 1));
            var textColor = Add(Lang.T("Colore del testo", "Text colour"), ColorBox(s.TextColor));
            ToolTip.SetTip(textColor, Lang.T("Testo decodificato e testo dell'elenco dello skimmer", "Decoded text and the text in the skimmer list"));

            Head(Lang.T("Skimmer (flusso IQ)", "Skimmer (IQ stream)"));
            var iq = Add(Lang.T("Larghezza di banda", "Bandwidth"), new ComboBox { ItemsSource = new[] { "48 kHz", "96 kHz", "192 kHz" }, SelectedIndex = s.IqRate switch { 48000 => 0, 192000 => 2, _ => 1 } });
            var det = Add(Lang.T("Soglia di rilevamento (dB)", "Detection threshold (dB)"), Num(s.SkimmerDetectDb, 4, 20, 1));
            var deepN = Add(Lang.T("Segnali con DeepCW", "Signals with DeepCW"), Num(s.SkimmerDeepChannels, 0, 200, 4));
            ToolTip.SetTip(deepN, Lang.T("I segnali più forti dello skimmer decodificati con la rete neurale; ognuno costa circa lo 0,6 % di un core (i calcoli si dividono sui core del PC)", "The strongest skimmer signals decoded with the neural network; each costs about 0.6 % of one core (the work is spread over the PC cores)"));
            var mir = Add(Lang.T("Spettro rovesciato", "Inverted spectrum"), new CheckBox { IsChecked = s.SkimmerMirror, Content = Lang.T("scambia I e Q", "swap I and Q") });
            string[] where = { Lang.T($"solo su {HfSunSdr.Brand.Name}", $"on {HfSunSdr.Brand.Name} only"), Lang.T($"solo su {HfSunSdr.Brand.RadioApp}", $"on {HfSunSdr.Brand.RadioApp} only"), Lang.T($"su {HfSunSdr.Brand.Name} ed {HfSunSdr.Brand.RadioApp}", $"on {HfSunSdr.Brand.Name} and {HfSunSdr.Brand.RadioApp}") };
            var spotsWhere = Add(Lang.T("Nominativi decodificati", "Decoded callsigns"), new ComboBox { ItemsSource = where, SelectedIndex = s.SpotsWhere });
            ToolTip.SetTip(spotsWhere, Lang.T($"{HfSunSdr.Brand.Name}: in verde sulla cascata. {HfSunSdr.Brand.RadioApp}: spot verdi sul panorama della radio (via {HfSunSdr.Brand.Link})", $"{HfSunSdr.Brand.Name}: in green on the waterfall. {HfSunSdr.Brand.RadioApp}: green spots on the radio panorama (via {HfSunSdr.Brand.Link})"));
            var where599 = Add(Lang.T("Ultimo e penultimo 599", "Last and previous 599"), new ComboBox { ItemsSource = where, SelectedIndex = s.Where599 });
            ToolTip.SetTip(where599, Lang.T($"{HfSunSdr.Brand.Name}: frecce rossa e arancione nello skimmer. {HfSunSdr.Brand.RadioApp}: spot «599-NOMINATIVO» rosso e arancione sul panorama", $"{HfSunSdr.Brand.Name}: red and orange arrows in the skimmer. {HfSunSdr.Brand.RadioApp}: red and orange \"599-CALL\" spots on the panorama"));
            var spotColor = Add(Lang.T($"Colore spot su {HfSunSdr.Brand.RadioApp}", $"Spot colour on {HfSunSdr.Brand.RadioApp}"), ColorBox(s.SpotColor));
            ToolTip.SetTip(spotColor, Lang.T($"Colore dei nominativi decodificati sul panorama di {HfSunSdr.Brand.RadioApp}. Carattere e dimensione li decide {HfSunSdr.Brand.RadioApp}", $"Colour of the decoded callsigns on the {HfSunSdr.Brand.RadioApp} panorama. Font and size are set by {HfSunSdr.Brand.RadioApp}"));
            var last599Color = Add(Lang.T("Colore ultimo 599", "Last 599 colour"), ColorBox(s.Spot599LastColor));
            var prev599Color = Add(Lang.T("Colore penultimo 599", "Previous 599 colour"), ColorBox(s.Spot599PrevColor));
            var spotOn = Add(Lang.T("Spot ai programmi di log", "Spots to logging programs"), new CheckBox { IsChecked = s.SpotServerOn, Content = Lang.T("server Telnet su localhost", "Telnet server on localhost") });
            var spotPort = Add(Lang.T("Porta Telnet", "Telnet port"), Num(s.SpotServerPort, 1, 65535, 1));
            Head(Lang.T("DX cluster (nominativi sulla cascata)", "DX cluster (callsigns on the waterfall)"));
            var clOn = Add("Cluster", new CheckBox { IsChecked = s.ClusterOn, Content = Lang.T("mostra gli spot del cluster", "show the cluster spots") });
            var clHost = Add(Lang.T("Indirizzo", "Address"), new TextBox { Text = s.ClusterHost, Watermark = Lang.T("127.0.0.1 = Log4OM su questo PC", "127.0.0.1 = Log4OM on this PC") });
            var clPort = Add(Lang.T("Porta Telnet", "Telnet port"), Num(s.ClusterPort, 1, 65535, 1));
            ToolTip.SetTip(clHost, Lang.T("In Log4OM: Impostazioni › Cluster › attiva il «Cluster server» interno (rimanda gli spot che Log4OM riceve) e scrivi qui la sua porta. Va bene anche un DX cluster qualunque (host e porta telnet): il login è il tuo nominativo", "In Log4OM: Settings › Cluster › enable the internal \"Cluster server\" (it forwards the spots Log4OM receives) and enter its port here. Any DX cluster works too (telnet host and port): the login is your callsign"));
            var qsyClear = Add(Lang.T("Cambio di frequenza", "Frequency change"), new CheckBox { IsChecked = s.ClearOnQsy, Content = Lang.T("pulisci lo schermo di decodifica", "clear the decode screen") });
            ToolTip.SetTip(qsyClear, Lang.T("Quando giri la manopola o cambi banda (spostamenti da 300 Hz in su, a manopola ferma) il testo decodificato si cancella. Non vale per i clic sulla cascata e per il doppio clic nello skimmer", "When you turn the knob or change band (moves of 300 Hz or more, once the knob stops) the decoded text is cleared. Clicks on the waterfall and skimmer double-clicks do not count"));
            var upd = Add(Lang.T("Aggiornamenti", "Updates"), new CheckBox { IsChecked = s.CheckUpdates, Content = Lang.T("controlla su GitHub all'avvio e ogni 2 ore", "check GitHub at startup and every 2 hours") });
            var logBtn = new Button { Content = Lang.T("Apri la cartella del registro", "Open the log folder"), Padding = new Thickness(8, 2) };
            ToolTip.SetTip(logBtn, Lang.T($"Se qualcosa non va, manda allo sviluppatore il file {System.IO.Path.GetFileName(Engine.LogPath)} che trovi in questa cartella ({Engine.LogFolder})", $"If something goes wrong, send the developer the file {System.IO.Path.GetFileName(Engine.LogPath)} found in this folder ({Engine.LogFolder})"));
            logBtn.Click += (_, _) =>
            {
                try
                {
                    System.IO.Directory.CreateDirectory(Engine.LogFolder);
                    _ = Avalonia.Platform.Storage.LauncherExtensions.LaunchDirectoryInfoAsync(Launcher, new System.IO.DirectoryInfo(Engine.LogFolder));
                }
                catch { }
            };
            Add(Lang.T("Registro per lo sviluppatore", "Log for the developer"), logBtn);
            var scp = Add(Lang.T("Database nominativi", "Callsign database"), new TextBox { Text = s.ScpPath, Watermark = Lang.T("SCP.DB o MASTER.SCP (vuoto: accanto al programma)", "SCP.DB or MASTER.SCP (empty: next to the program)") });
            ToolTip.SetTip(scp, Lang.T("Percorso del file SCP.DB (SQLite) o MASTER.SCP: lo skimmer preferisce i nominativi noti e corregge quelli quasi giusti", "Path of the SCP.DB (SQLite) or MASTER.SCP file: the skimmer prefers known callsigns and fixes nearly-right ones"));

            var ok = new Button { Content = Lang.T("Salva", "Save"), IsDefault = true, Margin = new Thickness(0, 0, 6, 0) };
            var cancel = new Button { Content = Lang.T("Annulla", "Cancel"), IsCancel = true };
            ok.Click += (_, _) =>
            {
                s.Radio = radio.SelectedIndex switch { 1 => "flex", 2 => "yaesu", _ => "sunsdr" };
                s.YaesuPitchHz = (double)(yPitch.Value ?? 700);
                s.TciHost = (host.Text ?? "127.0.0.1").Trim();
                s.TciPort = (int)(port.Value ?? 40001);
                s.Receiver = (int)(rx.Value ?? 0);
                s.FlexHost = (flexHost.Text ?? "").Trim();
                s.FlexPort = (int)(flexPort.Value ?? 4992);
                s.FlexSlice = Math.Max(0, slice.SelectedIndex);
                s.DaxChannel = (int)(dax.Value ?? 1);
#if MB1
                s.CatEnabled = catOn.IsChecked == true;
                s.CatPort = catPort.SelectedItem as string ?? "COM1";
                s.CatBaud = catBaud.SelectedItem is int b ? b : 4800;
                s.CatId = idVals[Math.Max(0, catId.SelectedIndex)];
                s.CatAutoSend = catAuto.IsChecked == true;
#endif
                s.MyCall = (my.Text ?? "").Trim().ToUpperInvariant();
                s.Name = (name.Text ?? "").Trim().ToUpperInvariant();
                s.Rst = (rst.Text ?? "599").Trim().ToUpperInvariant();
                s.Nr = (int)(nr.Value ?? 1);
                s.PttDelayMs = (int)(ptt.Value ?? 30);
                s.LogUdpOn = logUdp.IsChecked == true;
                s.LogFormat = Math.Max(0, logFmt.SelectedIndex);
                s.LogUdpHost = string.IsNullOrWhiteSpace(logHost.Text) ? "127.0.0.1" : logHost.Text.Trim();
                s.LogUdpPort = (int)(logPort.Value ?? 2237);
                s.LogFile = (logFile.Text ?? "").Trim().Trim('"');
                s.PitchHz = (double)(pitch.Value ?? 600);
                s.UseDeep = deep.IsChecked == true;
                s.AutoPitch = autoPitch.IsChecked == true;
                s.ScpPath = (scp.Text ?? "").Trim().Trim('"');
                s.AutoTrack = track.IsChecked == true;
                s.AutoCenter = afc.IsChecked == true;
                s.Threshold = (double)(thr.Value ?? 0.45m);
                s.FixedRxWpm = (int)(wpm.Value ?? 0);
                s.Intensity = inten.Value;
                s.WaterfallWhite = Math.Round(white.Value);
                s.UiScale = zoom.SelectedIndex switch { 0 => 0, 1 => 1, 2 => 1.25, 3 => 1.5, 4 => 1.75, 5 => 2, _ => 2.5 };
                s.IqRate = iq.SelectedIndex switch { 0 => 48000, 2 => 192000, _ => 96000 };
                s.SkimmerDetectDb = (double)(det.Value ?? 8);
                s.SkimmerMirror = mir.IsChecked == true;
                s.SkimmerDeepChannels = (int)(deepN.Value ?? 48);
                s.SpotsWhere = Math.Max(0, spotsWhere.SelectedIndex);
                s.Where599 = Math.Max(0, where599.SelectedIndex);
                s.SpotServerOn = spotOn.IsChecked == true;
                s.SpotServerPort = (int)(spotPort.Value ?? 7300);
                s.ClusterOn = clOn.IsChecked == true;
                s.CheckUpdates = upd.IsChecked == true;
                s.ClearOnQsy = qsyClear.IsChecked == true;
                s.Language = lang.SelectedIndex switch { 1 => "it", 2 => "en", _ => "" };
                s.ClusterHost = string.IsNullOrWhiteSpace(clHost.Text) ? "127.0.0.1" : clHost.Text.Trim();
                s.ClusterPort = (int)(clPort.Value ?? 7373);
                s.TextFont = font.SelectedIndex <= 0 ? "" : font.SelectedItem as string ?? "";
                s.DecodeFontSize = (double)(decSize.Value ?? 15);
                s.SkimFontSize = (double)(skimSize.Value ?? 12);
                s.MacroFontSize = (double)(macroSize.Value ?? 11);
                s.TextColor = ColorOf(textColor, s.TextColor);
                s.SpotColor = ColorOf(spotColor, s.SpotColor);
                s.Spot599LastColor = ColorOf(last599Color, s.Spot599LastColor);
                s.Spot599PrevColor = ColorOf(prev599Color, s.Spot599PrevColor);
                Close(true);
            };
            cancel.Click += (_, _) => Close(false);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(12, 0, 12, 12) };
            buttons.Children.Add(ok); buttons.Children.Add(cancel);
            var root = new StackPanel();
            root.Children.Add(g); root.Children.Add(buttons);
            Content = new ScrollViewer { Content = root, MaxHeight = 700 };
        }
    }
}
