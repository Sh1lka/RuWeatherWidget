using System;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Markup;
using Microsoft.Win32;

[assembly: AssemblyTitle("RuWeatherWidget")]
[assembly: AssemblyDescription("Нативный виджет погоды, Яндекс.Радар и предупреждения для панели задач Windows 10/11")]
[assembly: AssemblyProduct("RuWeatherWidget")]
[assembly: AssemblyVersion(RuWeatherWidget.Program.AppVersion + ".0")]
[assembly: AssemblyFileVersion(RuWeatherWidget.Program.AppVersion + ".0")]
[assembly: AssemblyInformationalVersion(RuWeatherWidget.Program.AppVersion)]

namespace RuWeatherWidget
{
    public class WeatherData
    {
        public string City = "Санкт-Петербург";
        public string CitySlug = "sankt_peterburg";
        public double Lat = 59.9343;
        public double Lon = 30.3351;
        public string Temp = "0°C";
        public string Condition = "Переменная облачность";
        public string FeelsLike = "-3°C";
        public string Humidity = "88%";
        public string Pressure = "748 мм рт. ст.";
        public string Sunrise = "";
        public string Sunset = "";
        public string DateText = "";
        public string IconType = "partly_cloudy";
        public string ProviderName = "Яндекс.Погода";

        public List<DailyPoint> Daily = new List<DailyPoint>();
        public WeatherAlert Alert = null;
        public WeatherAlert Threat = null;
    }

    public class WeatherAlert
    {
        public string Title = "";
        public string Subtitle = "";
        public string Description = "";
        public string Category = "fog"; // fog, wind, thunder, snow, rain, ice, heat, cold
        public int Severity = 1;        // 1 = Yellow, 2 = Orange, 3 = Red
    }

    public class DailyPoint
    {
        public string DayName;
        public string Condition;
        public string TempMinMax;
        public string IconType;
    }

    public class AppConfig
    {
        public string City = "Санкт-Петербург";
        public string CitySlug = "sankt_peterburg";
        public double Lat = 59.9343;
        public double Lon = 30.3351;
        public bool AutoStart = true;
        public string PositionMode = "OnTaskbar";
        public string TaskbarAnchor = "Auto"; // "Auto", "Left", "Right"
        public string RadarLocationMode = "City"; // "City", "Geolocation"
        public int RefreshIntervalMinutes = 15;
        public string WeatherProvider = "Yandex"; // "Yandex", "AccuWeather", "MailRu"
        public string AccuWeatherApiKey = "";
        public bool ShowWeatherAlerts = true;
        public bool ShowThreatAlerts = true;
        public List<string> RecentCities = new List<string>() { "Санкт-Петербург", "Москва", "Новосибирск" };
    }

    public class CitySuggestion
    {
        public string Name;
        public string Subtitle;
        public string Slug;
        public double Lat;
        public double Lon;
        public bool HasCoords;
    }

    public static class CityResolver
    {
        private static readonly Dictionary<string, Tuple<double, double, string>> KnownCities = 
            new Dictionary<string, Tuple<double, double, string>>(StringComparer.OrdinalIgnoreCase)
        {
            { "Санкт-Петербург", Tuple.Create(59.9343, 30.3351, "sankt_peterburg") },
            { "Москва", Tuple.Create(55.7558, 37.6173, "moskva") },
            { "Новосибирск", Tuple.Create(55.0084, 82.9357, "novosibirsk") },
            { "Екатеринбург", Tuple.Create(56.8389, 60.6057, "ekaterinburg") },
            { "Казань", Tuple.Create(55.7887, 49.1221, "kazan") },
            { "Нижний Новгород", Tuple.Create(56.3269, 44.0059, "nizhniy_novgorod") },
            { "Самара", Tuple.Create(53.1959, 50.1002, "samara") },
            { "Челябинск", Tuple.Create(55.1644, 61.4368, "chelyabinsk") },
            { "Красноярск", Tuple.Create(56.0153, 92.8932, "krasnoyarsk") },
            { "Уфа", Tuple.Create(54.7388, 55.9721, "ufa") },
            { "Ростов-на-Дону", Tuple.Create(47.2357, 39.7015, "rostov_na_donu") },
            { "Краснодар", Tuple.Create(45.0355, 38.9753, "krasnodar") },
            { "Омск", Tuple.Create(54.9885, 73.3242, "omsk") },
            { "Воронеж", Tuple.Create(51.6720, 39.1843, "voronezh") },
            { "Пермь", Tuple.Create(58.0105, 56.2502, "perm") },
            { "Волгоград", Tuple.Create(48.7080, 44.5133, "volgograd") },
            { "Саратов", Tuple.Create(51.5336, 46.0343, "saratov") },
            { "Тюмень", Tuple.Create(57.1522, 65.5272, "tyumen") },
            { "Тольятти", Tuple.Create(53.5303, 49.3461, "tolyatti") },
            { "Ижевск", Tuple.Create(56.8498, 53.2045, "izhevsk") },
            { "Барнаул", Tuple.Create(53.3606, 83.7636, "barnaul") },
            { "Ульяновск", Tuple.Create(54.3142, 48.4031, "ulyanovsk") },
            { "Иркутск", Tuple.Create(52.2870, 104.3050, "irkutsk") },
            { "Хабаровск", Tuple.Create(48.4827, 135.0840, "khabarovsk") },
            { "Ярославль", Tuple.Create(57.6261, 39.8845, "yaroslavl") },
            { "Владивосток", Tuple.Create(43.1198, 131.8869, "vladivostok") },
            { "Махачкала", Tuple.Create(42.9849, 47.5047, "makhachkala") },
            { "Томск", Tuple.Create(56.5010, 84.9924, "tomsk") },
            { "Оренбург", Tuple.Create(51.7727, 55.0988, "orenburg") },
            { "Кемерово", Tuple.Create(55.3547, 86.0872, "kemerovo") },
            { "Новокузнецк", Tuple.Create(53.7596, 87.1216, "novokuznetsk") },
            { "Рязань", Tuple.Create(54.6269, 39.7425, "ryazan") },
            { "Астрахань", Tuple.Create(46.3497, 48.0408, "astrakhan") },
            { "Пенза", Tuple.Create(53.2007, 45.0046, "penza") },
            { "Липецк", Tuple.Create(52.6103, 39.5947, "lipetsk") },
            { "Тула", Tuple.Create(54.1961, 37.6182, "tula") },
            { "Киров", Tuple.Create(58.6035, 49.6679, "kirov") },
            { "Чебоксары", Tuple.Create(56.1428, 47.2547, "cheboksary") },
            { "Калининград", Tuple.Create(54.7104, 20.4522, "kaliningrad") },
            { "Курск", Tuple.Create(51.7304, 36.1927, "kursk") },
            { "Сочи", Tuple.Create(43.6028, 39.7342, "sochi") },
            { "Ставрополь", Tuple.Create(45.0428, 41.9734, "stavropol") },
            { "Тверь", Tuple.Create(56.8587, 35.9176, "tver") },
            { "Магнитогорск", Tuple.Create(53.4186, 58.9813, "magnitogorsk") },
            { "Иваново", Tuple.Create(56.9972, 40.9714, "ivanovo") },
            { "Брянск", Tuple.Create(53.2521, 34.3717, "bryansk") },
            { "Белгород", Tuple.Create(50.5997, 36.5982, "belgorod") },
            { "Сургут", Tuple.Create(61.2559, 73.4178, "surgut") },
            { "Владимир", Tuple.Create(56.1290, 40.4070, "vladimir") },
            { "Чита", Tuple.Create(52.0340, 113.5009, "chita") },
            { "Архангельск", Tuple.Create(64.5473, 40.5433, "arkhangelsk") },
            { "Калуга", Tuple.Create(54.5293, 36.2754, "kaluga") },
            { "Смоленск", Tuple.Create(54.7818, 32.0401, "smolensk") },
            { "Мурманск", Tuple.Create(68.9585, 33.0827, "murmansk") },
            { "Петрозаводск", Tuple.Create(61.7849, 34.3469, "petrozavodsk") },
            { "Кострома", Tuple.Create(57.7665, 40.9269, "kostroma") },
            { "Новороссийск", Tuple.Create(44.7154, 37.7619, "novorossiysk") },
            { "Якутск", Tuple.Create(62.0355, 129.6755, "yakutsk") },
            { "Норильск", Tuple.Create(69.3558, 88.1893, "norilsk") }
        };

        public static string Transliterate(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var map = new Dictionary<char, string>()
            {
                {'а',"a"}, {'б',"b"}, {'в',"v"}, {'г',"g"}, {'д',"d"}, {'е',"e"}, {'ё',"e"}, {'ж',"zh"},
                {'з',"z"}, {'и',"i"}, {'й',"y"}, {'к',"k"}, {'л',"l"}, {'м',"m"}, {'н',"n"}, {'о',"o"},
                {'п',"p"}, {'р',"r"}, {'с',"s"}, {'т',"t"}, {'у',"u"}, {'ф',"f"}, {'х',"kh"}, {'ц',"ts"},
                {'ч',"ch"}, {'ш',"sh"}, {'щ',"shch"}, {'ъ',""}, {'ы',"y"}, {'ь',""}, {'э',"e"}, {'ю',"yu"}, {'я',"ya"},
                {' ',"_"}, {'-',"_"}
            };
            var sb = new StringBuilder();
            foreach (char c in text.ToLower())
            {
                string repl;
                if (map.TryGetValue(c, out repl)) sb.Append(repl);
                else if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
            }
            return sb.ToString();
        }

        private static string NormalizeCityKey(string s)
        {
            return (s ?? "").Trim().ToLowerInvariant().Replace('ё', 'е');
        }

        public static List<CitySuggestion> GetLocalSuggestions(string query, int maxResults = 6)
        {
            var res = new List<CitySuggestion>();
            string q = NormalizeCityKey(query);
            if (q.Length == 0) return res;

            var starts = new List<CitySuggestion>();
            var contains = new List<CitySuggestion>();
            foreach (var kv in KnownCities)
            {
                string nk = NormalizeCityKey(kv.Key);
                if (nk.StartsWith(q))
                {
                    starts.Add(new CitySuggestion
                    {
                        Name = kv.Key,
                        Subtitle = "Россия",
                        Lat = kv.Value.Item1,
                        Lon = kv.Value.Item2,
                        Slug = kv.Value.Item3,
                        HasCoords = true
                    });
                }
                else if (q.Length >= 2 && nk.Contains(q))
                {
                    contains.Add(new CitySuggestion
                    {
                        Name = kv.Key,
                        Subtitle = "Россия",
                        Lat = kv.Value.Item1,
                        Lon = kv.Value.Item2,
                        Slug = kv.Value.Item3,
                        HasCoords = true
                    });
                }
            }
            foreach (var item in starts)
            {
                if (res.Count >= maxResults) break;
                res.Add(item);
            }
            foreach (var item in contains)
            {
                if (res.Count >= maxResults) break;
                res.Add(item);
            }
            return res;
        }

        public static List<CitySuggestion> FetchOnlineSuggestions(string query, int maxResults = 7)
        {
            var res = new List<CitySuggestion>();
            string q = (query ?? "").Trim();
            if (q.Length < 2) return res;
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                string url = "https://geocoding-api.open-meteo.com/v1/search?name=" + Uri.EscapeDataString(q) + "&count=" + maxResults + "&language=ru&format=json";
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.UserAgent = "RuWeatherWidget/" + Program.AppVersion;
                req.Timeout = 4000;
                string json;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    json = sr.ReadToEnd();
                }

                int rIdx = json.IndexOf("\"results\"");
                if (rIdx < 0) return res;
                string arrPart = json.Substring(rIdx);
                var objMatches = Regex.Matches(arrPart, "\\{[^{}]*\"name\"\\s*:\\s*\"[^\"]+\"[^{}]*\\}");
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (Match m in objMatches)
                {
                    string obj = m.Value;
                    var mName = Regex.Match(obj, "\"name\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                    var mLat = Regex.Match(obj, "\"latitude\"\\s*:\\s*([\\d\\.\\-]+)");
                    var mLon = Regex.Match(obj, "\"longitude\"\\s*:\\s*([\\d\\.\\-]+)");
                    if (!mName.Success || !mLat.Success || !mLon.Success) continue;

                    string name = Regex.Unescape(mName.Groups[1].Value);
                    var mAdmin = Regex.Match(obj, "\"admin1\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                    var mCountry = Regex.Match(obj, "\"country\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                    string admin = mAdmin.Success ? Regex.Unescape(mAdmin.Groups[1].Value) : "";
                    string country = mCountry.Success ? Regex.Unescape(mCountry.Groups[1].Value) : "";

                    string sub = "";
                    if (!string.IsNullOrEmpty(admin) && !string.Equals(admin, name, StringComparison.OrdinalIgnoreCase))
                        sub = admin;
                    if (!string.IsNullOrEmpty(country))
                        sub = string.IsNullOrEmpty(sub) ? country : (sub + ", " + country);

                    string dedupKey = NormalizeCityKey(name) + "|" + NormalizeCityKey(sub);
                    if (!seen.Add(dedupKey)) continue;

                    double lat, lon;
                    if (!double.TryParse(mLat.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out lat)) continue;
                    if (!double.TryParse(mLon.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out lon)) continue;

                    string slug = Transliterate(name);
                    Tuple<double, double, string> known;
                    if (KnownCities.TryGetValue(name, out known)) slug = known.Item3;

                    res.Add(new CitySuggestion
                    {
                        Name = name,
                        Subtitle = sub,
                        Lat = lat,
                        Lon = lon,
                        Slug = slug,
                        HasCoords = true
                    });
                    if (res.Count >= maxResults) break;
                }
            }
            catch { }
            return res;
        }

        public static bool ResolveCity(string cityName, out string displayName, out string slug, out double lat, out double lon)
        {
            cityName = (cityName ?? "").Trim();
            if (cityName.Length == 0)
            {
                displayName = "Санкт-Петербург"; slug = "sankt_peterburg"; lat = 59.9343; lon = 30.3351;
                return false;
            }

            displayName = char.ToUpper(cityName[0]) + (cityName.Length > 1 ? cityName.Substring(1) : "");

            Tuple<double, double, string> known;
            if (KnownCities.TryGetValue(cityName, out known))
            {
                lat = known.Item1;
                lon = known.Item2;
                slug = known.Item3;
                return true;
            }

            slug = Transliterate(cityName);
            lat = 55.7558; lon = 37.6173;

            // Try geocoding online
            try
            {
                string url = "https://geocoding-api.open-meteo.com/v1/search?name=" + Uri.EscapeDataString(cityName) + "&count=1&language=ru";
                var wc = new WebClient();
                wc.Encoding = Encoding.UTF8;
                wc.Headers["User-Agent"] = "Mozilla/5.0";
                string json = wc.DownloadString(url);
                var mLat = Regex.Match(json, "\"latitude\":\\s*([\\d\\.\\-]+)");
                var mLon = Regex.Match(json, "\"longitude\":\\s*([\\d\\.\\-]+)");
                var mName = Regex.Match(json, "\"name\":\\s*\"([^\"]+)\"");
                if (mLat.Success && mLon.Success)
                {
                    lat = double.Parse(mLat.Groups[1].Value, CultureInfo.InvariantCulture);
                    lon = double.Parse(mLon.Groups[1].Value, CultureInfo.InvariantCulture);
                    if (mName.Success && !string.IsNullOrEmpty(mName.Groups[1].Value))
                    {
                        displayName = mName.Groups[1].Value;
                    }
                    return true;
                }
            }
            catch { }

            return true;
        }
    }

    public class Program : Application
    {
        public const string AppVersion = "1.5.8";

        [DllImport("user32.dll")]
        private static extern IntPtr OpenWindowStation(string lpszWinSta, bool fInherit, uint dwDesiredAccess);
        [DllImport("user32.dll")]
        private static extern bool SetProcessWindowStation(IntPtr hWinSta);
        [DllImport("user32.dll")]
        private static extern IntPtr OpenDesktop(string lpszDesktop, uint dwFlags, bool fInherit, uint dwDesiredAccess);
        [DllImport("user32.dll")]
        private static extern bool SetThreadDesktop(IntPtr hDesktop);
        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, UIntPtr wParam, string lParam, uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);

        public static void DisableNativeWindowsWidgets()
        {
            try
            {
                int taskbarDa = 1;
                try
                {
                    using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced"))
                    {
                        if (key != null)
                        {
                            object val = key.GetValue("TaskbarDa");
                            if (val is int) taskbarDa = (int)val;
                        }
                    }
                }
                catch { }

                if (taskbarDa != 0)
                {
                    Log("TaskbarDa=" + taskbarDa + ", applying native widget suppression...");
                    using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced"))
                    {
                        if (key != null) key.SetValue("TaskbarDa", 0, RegistryValueKind.DWord);
                    }
                    using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Policies\Microsoft\Dsh"))
                    {
                        if (key != null) key.SetValue("AllowNewsAndInterests", 0, RegistryValueKind.DWord);
                    }
                    using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Policies\Microsoft\Windows\Widgets"))
                    {
                        if (key != null) key.SetValue("AllowWidgets", 0, RegistryValueKind.DWord);
                    }

                    try
                    {
                        using (var key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Policies\Microsoft\Dsh"))
                        {
                            if (key != null) key.SetValue("AllowNewsAndInterests", 0, RegistryValueKind.DWord);
                        }
                    }
                    catch { }
                    try
                    {
                        using (var key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Policies\Microsoft\Windows\Widgets"))
                        {
                            if (key != null) key.SetValue("AllowWidgets", 0, RegistryValueKind.DWord);
                        }
                    }
                    catch { }

                    string[] procs = new string[] { "Widgets", "WidgetService", "WindowsWidgets", "NewsAndInterests" };
                    foreach (var pName in procs)
                    {
                        try
                        {
                            foreach (var p in Process.GetProcessesByName(pName))
                            {
                                try { p.Kill(); } catch { }
                            }
                        }
                        catch { }
                    }

                    UIntPtr dummy;
                    SendMessageTimeout((IntPtr)0xFFFF, 0x001A, UIntPtr.Zero, "TraySettings", 0x0002, 1000, out dummy);
                    SendMessageTimeout((IntPtr)0xFFFF, 0x001A, UIntPtr.Zero, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", 0x0002, 1000, out dummy);
                    SendMessageTimeout((IntPtr)0xFFFF, 0x001A, UIntPtr.Zero, "Policy", 0x0002, 1000, out dummy);
                    Log("DisableNativeWindowsWidgets finished.");
                }
            }
            catch (Exception ex)
            {
                Log("DisableNativeWindowsWidgets Exception: " + ex);
            }
        }

        public static void ForceDisableNativeWidgetsAndRestartExplorer()
        {
            try
            {
                var psi = new ProcessStartInfo()
                {
                    FileName = "cmd.exe",
                    Arguments = "/c reg add \"HKLM\\SOFTWARE\\Policies\\Microsoft\\Dsh\" /v \"AllowNewsAndInterests\" /t REG_DWORD /d 0 /f >nul 2>&1 & reg add \"HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\Widgets\" /v \"AllowWidgets\" /t REG_DWORD /d 0 /f >nul 2>&1 & reg add \"HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\" /v \"TaskbarDa\" /t REG_DWORD /d 0 /f >nul 2>&1 & taskkill /f /im Widgets.exe >nul 2>&1 & taskkill /f /im WidgetService.exe >nul 2>&1 & taskkill /f /im explorer.exe >nul 2>&1 & start explorer.exe",
                    Verb = "runas",
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                var proc = Process.Start(psi);
                if (proc != null) proc.WaitForExit(7000);
            }
            catch (Exception ex)
            {
                Log("ForceDisableNativeWidgetsAndRestartExplorer error: " + ex);
                try
                {
                    Process.Start(new ProcessStartInfo("ms-settings:taskbar") { UseShellExecute = true });
                }
                catch { }
            }
        }

        public static void Log(string msg)
        {
            try
            {
                string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RuWeatherWidget");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.AppendAllText(System.IO.Path.Combine(dir, "widget.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + ": " + msg + "\r\n");
            }
            catch { }
        }

        [STAThread]
        public static void Main()
        {
            try
            {
                Log("Application Main entry");
                bool createdNew;
                using (var mutex = new Mutex(true, "RuWeatherWidget_SingleInstance_Mutex", out createdNew))
                {
                    Log("Mutex createdNew=" + createdNew);
                    if (!createdNew) return;

                    DisableNativeWindowsWidgets();

                    var app = new Program();
                    app.DispatcherUnhandledException += (s, e) => {
                        Log("Dispatcher Exception: " + e.Exception);
                        e.Handled = true;
                    };
                    AppDomain.CurrentDomain.UnhandledException += (s, e) => {
                        Log("AppDomain Exception: " + e.ExceptionObject);
                    };
                    app.Run();
                }
            }
            catch (Exception ex)
            {
                Log("Fatal Main Exception: " + ex);
            }
        }

        private TaskbarWidgetWindow _taskbarWindow;
        private FlyoutWindow _flyoutWindow;
        private WeatherData _currentData = new WeatherData();
        private AppConfig _config = new AppConfig();
        private DispatcherTimer _refreshTimer;
        private DispatcherTimer _retryTimer;
        private DispatcherTimer _updateCheckTimer;
        private int _retryAttempt = 0;
        private bool _hasValidWeather = false;
        private bool _lastFetchFailed = false;
        private int _isFetching = 0;
        private int _isCheckingUpdates = 0;
        private string _configPath;
        private DateTime _lastToggle = DateTime.MinValue;
        public bool UpdateAvailable { get; private set; }
        public string AvailableUpdateVersion { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            try
            {
                Log("OnStartup begin");
                string appDir = AppDomain.CurrentDomain.BaseDirectory;
                string localConfig = System.IO.Path.Combine(appDir, "config.json");
                if (File.Exists(localConfig))
                {
                    _configPath = localConfig;
                }
                else
                {
                    string appDataDir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RuWeatherWidget");
                    if (!Directory.Exists(appDataDir)) Directory.CreateDirectory(appDataDir);
                    _configPath = System.IO.Path.Combine(appDataDir, "config.json");
                }

                LoadConfig();
                Log("LoadConfig done: City=" + _config.City + ", Interval=" + _config.RefreshIntervalMinutes + "m");

                _flyoutWindow = new FlyoutWindow(this);
                _taskbarWindow = new TaskbarWidgetWindow(this);
                _taskbarWindow.Show();
                Log("_taskbarWindow.Show() done");

                SystemEvents.PowerModeChanged += OnPowerModeChanged;
                NetworkChange.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;

                AppDomain.CurrentDomain.ProcessExit += delegate {
                    try { SystemEvents.PowerModeChanged -= OnPowerModeChanged; } catch { }
                    try { NetworkChange.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged; } catch { }
                    if (_taskbarWindow != null) _taskbarWindow.RestoreTaskbar();
                };

                FetchWeatherAsync();

                _refreshTimer = new DispatcherTimer();
                _refreshTimer.Interval = TimeSpan.FromMinutes(_config.RefreshIntervalMinutes > 0 ? _config.RefreshIntervalMinutes : 15);
                _refreshTimer.Tick += (s, args) => FetchWeatherAsync();
                _refreshTimer.Start();

                _updateCheckTimer = new DispatcherTimer();
                _updateCheckTimer.Interval = TimeSpan.FromSeconds(12);
                _updateCheckTimer.Tick += (s, args) =>
                {
                    if (_updateCheckTimer.Interval.TotalMinutes < 60)
                        _updateCheckTimer.Interval = TimeSpan.FromHours(6);
                    CheckForUpdatesBackgroundAsync();
                };
                _updateCheckTimer.Start();
            }
            catch (Exception ex)
            {
                Log("OnStartup Exception: " + ex);
            }
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume)
            {
                Log("PowerModes.Resume detected, scheduling weather refresh");
                _retryAttempt = 0;
                ScheduleRetry(4);
            }
        }

        private void OnNetworkAvailabilityChanged(object sender, NetworkAvailabilityEventArgs e)
        {
            if (e.IsAvailable && _lastFetchFailed)
            {
                Log("Network became available, scheduling weather refresh");
                _retryAttempt = 0;
                ScheduleRetry(2);
            }
        }

        private void ScheduleRetry(int explicitDelaySeconds = -1)
        {
            int delaySeconds = explicitDelaySeconds;
            if (delaySeconds <= 0)
            {
                int[] delays = new int[] { 5, 10, 20, 30, 60 };
                int idx = Math.Min(_retryAttempt, delays.Length - 1);
                delaySeconds = delays[idx];
                _retryAttempt++;
            }

            Dispatcher.BeginInvoke((Action)delegate
            {
                if (_retryTimer == null)
                {
                    _retryTimer = new DispatcherTimer();
                    _retryTimer.Tick += (s, args) =>
                    {
                        _retryTimer.Stop();
                        FetchWeatherAsync();
                    };
                }
                _retryTimer.Stop();
                _retryTimer.Interval = TimeSpan.FromSeconds(delaySeconds);
                _retryTimer.Start();
            });
        }

        public void LoadConfig()
        {
            try
            {
                if (File.Exists(_configPath))
                {
                    string txt = File.ReadAllText(_configPath, Encoding.UTF8);
                    var mCity = Regex.Match(txt, "\"City\":\\s*\"([^\"]+)\"");
                    if (mCity.Success) _config.City = mCity.Groups[1].Value;

                    var mSlug = Regex.Match(txt, "\"CitySlug\":\\s*\"([^\"]+)\"");
                    if (mSlug.Success) _config.CitySlug = mSlug.Groups[1].Value;

                    var mLat = Regex.Match(txt, "\"Lat\":\\s*([\\d\\.\\-]+)");
                    if (mLat.Success) double.TryParse(mLat.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out _config.Lat);

                    var mLon = Regex.Match(txt, "\"Lon\":\\s*([\\d\\.\\-]+)");
                    if (mLon.Success) double.TryParse(mLon.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out _config.Lon);

                    var mAuto = Regex.Match(txt, "\"AutoStart\":\\s*(true|false)");
                    if (mAuto.Success) _config.AutoStart = bool.Parse(mAuto.Groups[1].Value);

                    var mPos = Regex.Match(txt, "\"PositionMode\":\\s*\"([^\"]+)\"");
                    if (mPos.Success) _config.PositionMode = mPos.Groups[1].Value;

                    var mAnchor = Regex.Match(txt, "\"TaskbarAnchor\":\\s*\"([^\"]+)\"");
                    if (mAnchor.Success) _config.TaskbarAnchor = mAnchor.Groups[1].Value;

                    var mRadarLoc = Regex.Match(txt, "\"RadarLocationMode\":\\s*\"([^\"]+)\"");
                    if (mRadarLoc.Success) _config.RadarLocationMode = mRadarLoc.Groups[1].Value;

                    var mInterval = Regex.Match(txt, "\"RefreshIntervalMinutes\":\\s*(\\d+)");
                    if (mInterval.Success) _config.RefreshIntervalMinutes = int.Parse(mInterval.Groups[1].Value);
                    if (_config.RefreshIntervalMinutes < 1) _config.RefreshIntervalMinutes = 15;

                    var mProvider = Regex.Match(txt, "\"WeatherProvider\":\\s*\"([^\"]+)\"");
                    if (mProvider.Success) _config.WeatherProvider = mProvider.Groups[1].Value;

                    var mAccuKey = Regex.Match(txt, "\"AccuWeatherApiKey\":\\s*\"([^\"]+)\"");
                    if (mAccuKey.Success) _config.AccuWeatherApiKey = mAccuKey.Groups[1].Value;

                    var mAlerts = Regex.Match(txt, "\"ShowWeatherAlerts\":\\s*(true|false)");
                    if (mAlerts.Success) _config.ShowWeatherAlerts = bool.Parse(mAlerts.Groups[1].Value);

                    var mThreats = Regex.Match(txt, "\"ShowThreatAlerts\":\\s*(true|false)");
                    if (mThreats.Success) _config.ShowThreatAlerts = bool.Parse(mThreats.Groups[1].Value);
                }
            }
            catch { }
        }

        public void SaveConfig()
        {
            try
            {
                string json = string.Format(CultureInfo.InvariantCulture,
                    "{{\r\n  \"City\": \"{0}\",\r\n  \"CitySlug\": \"{1}\",\r\n  \"Lat\": {2:F4},\r\n  \"Lon\": {3:F4},\r\n  \"AutoStart\": {4},\r\n  \"PositionMode\": \"{5}\",\r\n  \"TaskbarAnchor\": \"{6}\",\r\n  \"RadarLocationMode\": \"{7}\",\r\n  \"RefreshIntervalMinutes\": {8},\r\n  \"WeatherProvider\": \"{9}\",\r\n  \"AccuWeatherApiKey\": \"{10}\",\r\n  \"ShowWeatherAlerts\": {11},\r\n  \"ShowThreatAlerts\": {12}\r\n}}",
                    _config.City, _config.CitySlug, _config.Lat, _config.Lon, _config.AutoStart ? "true" : "false", _config.PositionMode, _config.TaskbarAnchor ?? "Auto", _config.RadarLocationMode ?? "City", _config.RefreshIntervalMinutes, _config.WeatherProvider ?? "Yandex", _config.AccuWeatherApiKey ?? "", _config.ShowWeatherAlerts ? "true" : "false", _config.ShowThreatAlerts ? "true" : "false");
                File.WriteAllText(_configPath, json, Encoding.UTF8);

                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key != null)
                    {
                        string exePath = Process.GetCurrentProcess().MainModule.FileName;
                        if (_config.AutoStart)
                            key.SetValue("RuWeatherWidget", "\"" + exePath + "\"");
                        else
                            key.DeleteValue("RuWeatherWidget", false);
                    }
                }
            }
            catch { }
        }

        public AppConfig Config { get { return _config; } }
        public WeatherData CurrentData { get { return _currentData; } }
        public TaskbarWidgetWindow TaskbarWindow { get { return _taskbarWindow; } }
        public FlyoutWindow Flyout { get { return _flyoutWindow; } }
        public bool IsContextMenuOpen = false;
        private string _dismissedAlertKey = "";
        private string _dismissedThreatKey = "";

        public static string GetAlertKey(WeatherData d)
        {
            if (d == null || d.Alert == null) return "";
            return (d.City ?? "") + "|" + (d.Alert.Category ?? "") + "|" + (d.Alert.Title ?? "");
        }

        public static string GetThreatKey(WeatherData d)
        {
            if (d == null || d.Threat == null) return "";
            return (d.City ?? "") + "|" + (d.Threat.Category ?? "") + "|" + (d.Threat.Title ?? "");
        }

        public bool ShouldShowAlertOnTaskbar(WeatherData d)
        {
            if (!_config.ShowWeatherAlerts || d == null || d.Alert == null) return false;
            string key = GetAlertKey(d);
            if (!string.IsNullOrEmpty(key) && _dismissedAlertKey == key) return false;
            if (d.Alert.Severity <= 1 && _lastAlertFirstSeenUtc != DateTime.MinValue &&
                (DateTime.UtcNow - _lastAlertFirstSeenUtc).TotalMinutes > 90.0)
            {
                return false;
            }
            return true;
        }

        public bool ShouldShowThreatOnTaskbar(WeatherData d)
        {
            if (!_config.ShowThreatAlerts || d == null || d.Threat == null) return false;
            string key = GetThreatKey(d);
            if (!string.IsNullOrEmpty(key) && _dismissedThreatKey == key) return false;
            return true;
        }

        public void ResetDismissedAlert()
        {
            _dismissedAlertKey = "";
            if (_currentData != null && _currentData.Alert != null)
            {
                _lastAlertFirstSeenUtc = DateTime.UtcNow;
                _currentData.Alert.Subtitle = "Только выпущено";
            }
        }

        public void ResetDismissedThreat()
        {
            _dismissedThreatKey = "";
        }

        public void SetUpdateAvailability(bool available, string latestVersion)
        {
            UpdateAvailable = available;
            AvailableUpdateVersion = available ? (latestVersion ?? "") : "";
            try
            {
                if (_flyoutWindow != null) _flyoutWindow.UpdateUpdateBadge();
            }
            catch { }
        }

        public void CheckForUpdatesBackgroundAsync()
        {
            if (Interlocked.CompareExchange(ref _isCheckingUpdates, 1, 0) != 0) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                    var req = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/Sh1lka/RuWeatherWidget/releases/latest");
                    req.UserAgent = "RuWeatherWidget/" + AppVersion;
                    req.Accept = "application/vnd.github.v3+json";
                    req.Timeout = 8000;

                    string json;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        json = sr.ReadToEnd();
                    }

                    var mTag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                    var mUrl = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]*RuWeatherWidget_Setup\\.exe)\"");

                    string tag = mTag.Success ? mTag.Groups[1].Value.TrimStart('v', 'V') : "";
                    string dlUrl = mUrl.Success ? mUrl.Groups[1].Value : "";

                    Version curV, remV;
                    bool hasUpdate = !string.IsNullOrEmpty(tag) &&
                                     !string.IsNullOrEmpty(dlUrl) &&
                                     Version.TryParse(AppVersion, out curV) &&
                                     Version.TryParse(tag, out remV) &&
                                     remV > curV;

                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        SetUpdateAvailability(hasUpdate, hasUpdate ? tag : "");
                    }));
                }
                catch { }
                finally
                {
                    Interlocked.Exchange(ref _isCheckingUpdates, 0);
                }
            });
        }

        public void SetWeatherProvider(string provider)
        {
            _config.WeatherProvider = provider;
            SaveConfig();
            FetchWeatherAsync();
        }

        public void ToggleFlyout(int startPage = 0)
        {
            if (IsContextMenuOpen) return;
            Log("ToggleFlyout called: startPage=" + startPage + ", isVis=" + (_flyoutWindow != null && _flyoutWindow.IsVisible));
            if ((DateTime.UtcNow - _lastToggle).TotalMilliseconds < 250) return;
            _lastToggle = DateTime.UtcNow;

            if (_flyoutWindow.IsVisible)
            {
                _flyoutWindow.Hide();
            }
            else
            {
                _flyoutWindow.LastOpenTime = DateTime.UtcNow;
                _flyoutWindow.UpdateData(_currentData);
                _flyoutWindow.PositionAbove(_taskbarWindow);
                _flyoutWindow.Show();
                _flyoutWindow.SetPage(startPage);
                _flyoutWindow.Activate();
                _flyoutWindow.Focus();

                if (_currentData != null && (_currentData.Alert != null || _currentData.Threat != null))
                {
                    if (_currentData.Alert != null) _dismissedAlertKey = GetAlertKey(_currentData);
                    if (_currentData.Threat != null) _dismissedThreatKey = GetThreatKey(_currentData);
                    if (_taskbarWindow != null) _taskbarWindow.UpdateWeather(_currentData);
                }
            }
        }

        public void CloseFlyout()
        {
            if (_flyoutWindow != null && _flyoutWindow.IsVisible)
            {
                _flyoutWindow.Hide();
            }
        }

        public void SetCity(string displayName, string slug, double lat = 0, double lon = 0)
        {
            _config.City = displayName;
            _config.CitySlug = slug;
            if (lat != 0 && lon != 0)
            {
                _config.Lat = lat;
                _config.Lon = lon;
            }
            else
            {
                double gLat, gLon;
                string d, s;
                CityResolver.ResolveCity(displayName, out d, out s, out gLat, out gLon);
                _config.Lat = gLat;
                _config.Lon = gLon;
            }

            if (_config.RecentCities.Contains(displayName))
            {
                _config.RecentCities.Remove(displayName);
            }
            _config.RecentCities.Insert(0, displayName);
            while (_config.RecentCities.Count > 3)
            {
                _config.RecentCities.RemoveAt(_config.RecentCities.Count - 1);
            }

            SaveConfig();
            FetchWeatherAsync();
        }

        public void SetRefreshInterval(int minutes)
        {
            if (minutes < 1) minutes = 1;
            if (minutes > 1440) minutes = 1440;
            _config.RefreshIntervalMinutes = minutes;
            SaveConfig();

            if (_refreshTimer != null)
            {
                _refreshTimer.Interval = TimeSpan.FromMinutes(minutes);
            }
        }

        public void FetchWeatherAsync()
        {
            if (Interlocked.CompareExchange(ref _isFetching, 1, 0) != 0)
            {
                return;
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                    WeatherData data = null;

                    string provider = _config.WeatherProvider ?? "Yandex";
                    if (string.Equals(provider, "Yandex", StringComparison.OrdinalIgnoreCase))
                    {
                        try { data = FetchWeatherYandex(); } catch (Exception ex) { Log("Yandex fetch failed: " + ex.Message); }
                    }
                    else if (string.Equals(provider, "AccuWeather", StringComparison.OrdinalIgnoreCase))
                    {
                        try { data = FetchWeatherAccuWeather(); } catch (Exception ex) { Log("AccuWeather fetch failed: " + ex.Message); }
                    }
                    else if (string.Equals(provider, "MailRu", StringComparison.OrdinalIgnoreCase))
                    {
                        try { data = FetchWeatherMailRu(); } catch (Exception ex) { Log("MailRu fetch failed: " + ex.Message); }
                    }

                    if (data == null)
                    {
                        try { data = FetchWeatherYandex(); }
                        catch
                        {
                            try { data = FetchWeatherMailRu(); } catch { }
                        }
                    }

                    if (data != null)
                    {
                        WeatherIcons.ApplyNightIcon(data);
                        try { DetectWeatherAlert(data); } catch (Exception ex) { Log("DetectWeatherAlert err: " + ex.Message); }
                        try { DetectThreatAlert(data); } catch (Exception ex) { Log("DetectThreatAlert err: " + ex.Message); }
                        _currentData = data;
                        _hasValidWeather = true;
                        _lastFetchFailed = false;
                        _retryAttempt = 0;
                        Dispatcher.Invoke(delegate
                        {
                            if (_retryTimer != null) _retryTimer.Stop();
                            _taskbarWindow.UpdateWeather(data);
                            if (_flyoutWindow.IsVisible) _flyoutWindow.UpdateData(data);
                        });
                    }
                    else
                    {
                        _lastFetchFailed = true;
                        Dispatcher.Invoke(delegate
                        {
                            if (!_hasValidWeather)
                            {
                                _taskbarWindow.ShowError("Сеть...");
                            }
                        });
                        ScheduleRetry();
                    }
                }
                catch (Exception ex)
                {
                    Log("FetchWeatherAsync error: " + ex.Message);
                    _lastFetchFailed = true;
                    Dispatcher.Invoke(delegate
                    {
                        if (!_hasValidWeather)
                        {
                            _taskbarWindow.ShowError("Сеть...");
                        }
                    });
                    ScheduleRetry();
                }
                finally
                {
                    Interlocked.Exchange(ref _isFetching, 0);
                }
            });
        }

        private string _lastAlertKey = "";
        private DateTime _lastAlertFirstSeenUtc = DateTime.MinValue;

        private static double[] ParseJsonNumberArray(string block, string fieldName)
        {
            var m = Regex.Match(block, "\"" + Regex.Escape(fieldName) + "\"\\s*:\\s*\\[([^\\]]*)\\]");
            if (!m.Success) return new double[0];
            string[] parts = m.Groups[1].Value.Split(',');
            var list = new List<double>();
            foreach (string p in parts)
            {
                double v;
                if (double.TryParse(p.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out v))
                    list.Add(v);
                else
                    list.Add(double.NaN);
            }
            return list.ToArray();
        }

        private static string[] ParseJsonStringArray(string block, string fieldName)
        {
            var m = Regex.Match(block, "\"" + Regex.Escape(fieldName) + "\"\\s*:\\s*\\[([^\\]]*)\\]");
            if (!m.Success) return new string[0];
            var list = new List<string>();
            foreach (Match sm in Regex.Matches(m.Groups[1].Value, "\"([^\"]*)\""))
            {
                list.Add(sm.Groups[1].Value);
            }
            return list.ToArray();
        }

        private void DetectWeatherAlert(WeatherData data)
        {
            if (data == null) return;
            WeatherAlert alert = null;

            // 1. Check Open-Meteo forecast for visibility, gusts, extreme temp & hazardous WMO codes
            if (data.Lat != 0 || data.Lon != 0)
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                    string omUrl = string.Format(CultureInfo.InvariantCulture,
                        "https://api.open-meteo.com/v1/forecast?latitude={0:F4}&longitude={1:F4}&current=temperature_2m,weather_code,wind_gusts_10m&hourly=weather_code,visibility,wind_gusts_10m,temperature_2m&forecast_days=1&timezone=auto",
                        data.Lat, data.Lon);
                    var req = (HttpWebRequest)WebRequest.Create(omUrl);
                    req.Timeout = 4000;
                    req.UserAgent = "RuWeatherWidget/" + AppVersion;
                    string json;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        json = sr.ReadToEnd();
                    }

                    int curIdxBlock = json.IndexOf("\"current\":{", StringComparison.Ordinal);
                    int hourlyIdxBlock = json.IndexOf("\"hourly\":{", StringComparison.Ordinal);
                    if (hourlyIdxBlock >= 0)
                    {
                        string curTimePrefix = "";
                        if (curIdxBlock >= 0)
                        {
                            string curSub = json.Substring(curIdxBlock, hourlyIdxBlock - curIdxBlock);
                            var mt = Regex.Match(curSub, "\"time\"\\s*:\\s*\"([^\"]{13})");
                            if (mt.Success) curTimePrefix = mt.Groups[1].Value;
                        }

                        string hourlySub = json.Substring(hourlyIdxBlock);
                        string[] times = ParseJsonStringArray(hourlySub, "time");
                        double[] codes = ParseJsonNumberArray(hourlySub, "weather_code");
                        double[] vis = ParseJsonNumberArray(hourlySub, "visibility");
                        double[] gusts = ParseJsonNumberArray(hourlySub, "wind_gusts_10m");
                        double[] temps = ParseJsonNumberArray(hourlySub, "temperature_2m");

                        int startIdx = 0;
                        if (!string.IsNullOrEmpty(curTimePrefix))
                        {
                            for (int i = 0; i < times.Length; i++)
                            {
                                if (times[i].StartsWith(curTimePrefix, StringComparison.Ordinal))
                                {
                                    startIdx = i;
                                    break;
                                }
                            }
                        }
                        int endIdx = Math.Min(times.Length - 1, startIdx + 9);

                        int bestPri = 0;
                        int firstHitIdx = -1;
                        double minVis = 99999;
                        double maxGustKm = 0;
                        double extremeTemp = 0;

                        // Priority order: Thunder(6) > Ice(5) > Wind(4) > Snow/Rain(3) > Fog(2) > ExtremeTemp(1)
                        for (int i = startIdx; i <= endIdx; i++)
                        {
                            int code = i < codes.Length && !double.IsNaN(codes[i]) ? (int)codes[i] : 0;
                            double v = i < vis.Length && !double.IsNaN(vis[i]) ? vis[i] : 99999;
                            double g = i < gusts.Length && !double.IsNaN(gusts[i]) ? gusts[i] : 0;
                            double t = i < temps.Length && !double.IsNaN(temps[i]) ? temps[i] : 0;

                            if ((code == 95 || code == 96 || code == 99) && bestPri < 6)
                            {
                                bestPri = 6;
                                firstHitIdx = i;
                                bool isHail = (code == 96 || code == 99);
                                alert = new WeatherAlert
                                {
                                    Title = isHail ? "Предупреждение о грозе с градом" : "Предупреждение о грозе",
                                    Category = isHail ? "hail" : "thunder",
                                    Severity = isHail ? 3 : 2
                                };
                            }
                            else if ((code == 56 || code == 57 || code == 66 || code == 67) && bestPri < 5)
                            {
                                bestPri = 5;
                                firstHitIdx = i;
                                alert = new WeatherAlert
                                {
                                    Title = "Предупреждение о гололёде",
                                    Category = "ice",
                                    Severity = 2
                                };
                            }
                            else if (g >= 54.0 && bestPri <= 4) // >= 15 m/s
                            {
                                if (bestPri < 4) firstHitIdx = i;
                                if (g > maxGustKm) maxGustKm = g;
                                bestPri = 4;
                                double ms = Math.Round(maxGustKm / 3.6);
                                alert = new WeatherAlert
                                {
                                    Title = maxGustKm >= 72.0 ? "Штормовое предупреждение" : "Предупреждение о сильном ветре",
                                    Category = "wind",
                                    Severity = maxGustKm >= 85.0 ? 3 : (maxGustKm >= 72.0 ? 2 : 1),
                                    Description = string.Format("Ожидаются порывы ветра до {0} м/с", ms)
                                };
                            }
                            else if ((code == 75 || code == 86 || code == 65 || code == 82) && bestPri < 3)
                            {
                                bestPri = 3;
                                firstHitIdx = i;
                                bool isSnow = (code == 75 || code == 86);
                                alert = new WeatherAlert
                                {
                                    Title = isSnow ? "Предупреждение о сильном снегопаде" : "Предупреждение о сильном дожде",
                                    Category = isSnow ? "snow" : "rain",
                                    Severity = 2
                                };
                            }
                            else if ((code == 45 || code == 48 || v < 1000.0) && bestPri <= 2)
                            {
                                if (bestPri < 2) firstHitIdx = i;
                                if (v < minVis) minVis = v;
                                bestPri = 2;
                                string visText = minVis < 99999
                                    ? string.Format("Ожидается снижение видимости до {0} м", (int)(Math.Max(50, Math.Round(minVis / 10.0) * 10)))
                                    : "Ожидается густой туман и ухудшение видимости";
                                alert = new WeatherAlert
                                {
                                    Title = "Предупреждение о тумане",
                                    Category = "fog",
                                    Severity = 1,
                                    Description = visText
                                };
                            }
                            else if ((t >= 32.0 || t <= -25.0) && bestPri < 1)
                            {
                                bestPri = 1;
                                firstHitIdx = i;
                                extremeTemp = t;
                                bool isHeat = t >= 32.0;
                                alert = new WeatherAlert
                                {
                                    Title = isHeat ? "Предупреждение о сильной жаре" : "Предупреждение о сильном морозе",
                                    Category = isHeat ? "heat" : "cold",
                                    Severity = (t >= 36.0 || t <= -32.0) ? 2 : 1,
                                    Description = string.Format(CultureInfo.InvariantCulture, "Ожидается температура около {0:0}°C", extremeTemp)
                                };
                            }
                        }

                        if (alert != null && firstHitIdx >= 0 && firstHitIdx < times.Length)
                        {
                            string startHour = times[firstHitIdx].Length >= 16 ? times[firstHitIdx].Substring(11, 5) : "";
                            if (string.IsNullOrEmpty(alert.Description))
                            {
                                alert.Description = firstHitIdx == startIdx
                                    ? "Неблагоприятные погодные условия в вашем районе"
                                    : ("Ожидается с " + startHour + " по местному времени");
                            }
                            else if (firstHitIdx > startIdx && !string.IsNullOrEmpty(startHour))
                            {
                                alert.Description += " (с " + startHour + ")";
                            }
                        }
                    }
                }
                catch { }
            }

            // 2. Fallback: direct condition text & temperature inspection (Yandex / MailRu)
            if (alert == null && !string.IsNullOrEmpty(data.Condition))
            {
                string c = data.Condition.ToLower();
                if (c.Contains("град"))
                    alert = new WeatherAlert { Title = "Предупреждение о граде", Category = "hail", Severity = 3, Description = data.Condition };
                else if (c.Contains("гроз"))
                    alert = new WeatherAlert { Title = "Предупреждение о грозе", Category = "thunder", Severity = 2, Description = data.Condition };
                else if (c.Contains("ледян") || c.Contains("гололед") || c.Contains("гололёд"))
                    alert = new WeatherAlert { Title = "Предупреждение о гололёде", Category = "ice", Severity = 2, Description = data.Condition };
                else if (c.Contains("ураган") || c.Contains("шторм") || c.Contains("шквал"))
                    alert = new WeatherAlert { Title = "Штормовое предупреждение", Category = "wind", Severity = 2, Description = data.Condition };
                else if (c.Contains("метел") || c.Contains("сильный снег"))
                    alert = new WeatherAlert { Title = "Предупреждение о метели", Category = "snow", Severity = 2, Description = data.Condition };
                else if (c.Contains("ливень") || c.Contains("сильный дожд"))
                    alert = new WeatherAlert { Title = "Предупреждение о сильном дожде", Category = "rain", Severity = 2, Description = data.Condition };
                else if (c.Contains("туман"))
                    alert = new WeatherAlert { Title = "Предупреждение о тумане", Category = "fog", Severity = 1, Description = "Ограниченная видимость: " + data.Condition };
                else if (!string.IsNullOrEmpty(data.Temp))
                {
                    var mTmp = Regex.Match(data.Temp, @"([+-]?\d+)");
                    int curT;
                    if (mTmp.Success && int.TryParse(mTmp.Groups[1].Value, out curT))
                    {
                        if (curT >= 32)
                            alert = new WeatherAlert { Title = "Предупреждение о сильной жаре", Category = "heat", Severity = curT >= 36 ? 2 : 1, Description = "Текущая температура: " + data.Temp };
                        else if (curT <= -25)
                            alert = new WeatherAlert { Title = "Предупреждение о сильном морозе", Category = "cold", Severity = curT <= -32 ? 2 : 1, Description = "Текущая температура: " + data.Temp };
                    }
                }
            }

            if (alert != null)
            {
                string key = (data.City ?? "") + "|" + alert.Category;
                if (_lastAlertKey != key)
                {
                    _lastAlertKey = key;
                    _lastAlertFirstSeenUtc = DateTime.UtcNow;
                }
                double mins = (DateTime.UtcNow - _lastAlertFirstSeenUtc).TotalMinutes;
                alert.Subtitle = mins <= 45.0 ? "Только выпущено" : "Действует";
                data.Alert = alert;
            }
            else
            {
                _lastAlertKey = "";
            }
        }

        private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
        {
            double R = 6371.0;
            double dLat = (lat2 - lat1) * Math.PI / 180.0;
            double dLon = (lon2 - lon1) * Math.PI / 180.0;
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return R * 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1.0 - a));
        }

        private static readonly Dictionary<string, string[]> CityToRegionHints =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "Санкт-Петербург", new string[] { "Санкт-Петербург", "Ленинградск" } },
            { "Москва", new string[] { "Москва", "Московск" } },
            { "Краснодар", new string[] { "Краснодарск" } },
            { "Сочи", new string[] { "Краснодарск" } },
            { "Анапа", new string[] { "Краснодарск" } },
            { "Новороссийск", new string[] { "Краснодарск" } },
            { "Симферополь", new string[] { "Крым" } },
            { "Ялта", new string[] { "Крым" } },
            { "Керчь", new string[] { "Крым" } },
            { "Феодосия", new string[] { "Крым" } },
            { "Евпатория", new string[] { "Крым" } },
            { "Севастополь", new string[] { "Севастополь" } },
            { "Ростов-на-Дону", new string[] { "Ростовск" } },
            { "Таганрог", new string[] { "Ростовск" } },
            { "Казань", new string[] { "Татарстан" } },
            { "Набережные Челны", new string[] { "Татарстан" } },
            { "Уфа", new string[] { "Башкортостан" } },
            { "Екатеринбург", new string[] { "Свердловск" } },
            { "Нижний Новгород", new string[] { "Нижегородск" } },
            { "Самара", new string[] { "Самарск" } },
            { "Тольятти", new string[] { "Самарск" } },
            { "Донецк", new string[] { "Донецк" } },
            { "Луганск", new string[] { "Луганск" } },
            { "Мариуполь", new string[] { "Донецк" } },
            { "Мелитополь", new string[] { "Запорожск" } },
            { "Бердянск", new string[] { "Запорожск" } },
            { "Геническ", new string[] { "Херсонск" } },
            { "Петрозаводск", new string[] { "Карели" } },
            { "Сыктывкар", new string[] { "Коми" } },
            { "Ставрополь", new string[] { "Ставропольск" } },
            { "Пятигорск", new string[] { "Ставропольск" } },
            { "Нальчик", new string[] { "Кабардино" } },
            { "Грозный", new string[] { "Чеченск" } },
            { "Махачкала", new string[] { "Дагестан" } },
            { "Владикавказ", new string[] { "Осети" } },
            { "Саранск", new string[] { "Мордови" } },
            { "Ижевск", new string[] { "Удмурт" } },
            { "Чебоксары", new string[] { "Чуваш" } },
            { "Йошкар-Ола", new string[] { "Марий" } },
            { "Калининград", new string[] { "Калининградск" } }
        };

        private static bool IsCityMatchingRegion(string city, double cityLat, double cityLon, string region, double regLat, double regLon)
        {
            if (string.IsNullOrEmpty(region)) return false;
            string regLow = region.ToLower();
            string cityLow = (city ?? "").Trim().ToLower();

            if (!string.IsNullOrEmpty(cityLow))
            {
                if (regLow.Contains(cityLow)) return true;
                if (cityLow.Length >= 5 && regLow.Contains(cityLow.Substring(0, 5))) return true;

                string[] hints;
                if (CityToRegionHints.TryGetValue(city.Trim(), out hints))
                {
                    foreach (string h in hints)
                    {
                        if (regLow.Contains(h.ToLower())) return true;
                    }
                }
            }

            if (cityLat != 0 && cityLon != 0 && regLat != 0 && regLon != 0)
            {
                double dist = HaversineKm(cityLat, cityLon, regLat, regLon);
                if (dist <= 115.0) return true;
            }
            return false;
        }

        private void DetectThreatAlert(WeatherData data)
        {
            if (data == null) return;
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                var req = (HttpWebRequest)WebRequest.Create("https://radar-russia.ru/api/state");
                req.Timeout = 4500;
                req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/120.0.0.0 Safari/537.36";
                req.Accept = "application/json, text/plain, */*";
                req.Referer = "https://radar-russia.ru/";

                string json;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    json = sr.ReadToEnd();
                }

                int actIdx = json.IndexOf("\"active\":[", StringComparison.Ordinal);
                if (actIdx < 0) return;
                string activePart = json.Substring(actIdx);

                string[] chunks = activePart.Split(new string[] { "{\"region\":" }, StringSplitOptions.RemoveEmptyEntries);
                WeatherAlert bestThreat = null;
                int bestPri = 0;

                for (int i = 1; i < chunks.Length; i++)
                {
                    string chunk = "{\"region\":" + chunks[i];
                    var mReg = Regex.Match(chunk, "\"region\"\\s*:\\s*\"([^\"]+)\"");
                    if (!mReg.Success) continue;
                    string region = Regex.Unescape(mReg.Groups[1].Value);

                    var mStatus = Regex.Match(chunk, "\"status\"\\s*:\\s*\"([^\"]+)\"");
                    string status = mStatus.Success ? mStatus.Groups[1].Value.ToLower() : "";
                    if (status == "clear" || status == "ok" || status == "safe") continue;

                    var mKind = Regex.Match(chunk, "\"kind\"\\s*:\\s*\"([^\"]+)\"");
                    string kind = mKind.Success ? mKind.Groups[1].Value.ToLower() : "uav";

                    double regLat = 0, regLon = 0;
                    var mCoords = Regex.Match(chunk, "\"coordinates\"\\s*:\\s*\\[\\s*([0-9\\.\\-]+)\\s*,\\s*([0-9\\.\\-]+)\\s*\\]");
                    if (mCoords.Success)
                    {
                        double.TryParse(mCoords.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out regLat);
                        double.TryParse(mCoords.Groups[2].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out regLon);
                    }

                    if (!IsCityMatchingRegion(data.City, data.Lat, data.Lon, region, regLat, regLon))
                    {
                        continue;
                    }

                    string desc = "";
                    var mRegText = Regex.Match(chunk, "\"regionText\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                    var mDispText = Regex.Match(chunk, "\"displayText\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                    if (mRegText.Success && !string.IsNullOrWhiteSpace(mRegText.Groups[1].Value))
                        desc = Regex.Unescape(mRegText.Groups[1].Value);
                    else if (mDispText.Success && !string.IsNullOrWhiteSpace(mDispText.Groups[1].Value))
                        desc = Regex.Unescape(mDispText.Groups[1].Value);
                    else
                        desc = region + " — объявлена опасность";

                    desc = Regex.Replace(desc, "\\s+", " ").Trim();

                    string lowerAll = (kind + " " + desc).ToLower();
                    bool isMissile = kind.Contains("missile") || kind.Contains("ballistic") || kind.Contains("rocket") ||
                                     lowerAll.Contains("ракет") || lowerAll.Contains("баллист");
                    bool isShelling = kind.Contains("artil") || kind.Contains("shell") ||
                                      lowerAll.Contains("обстрел") || lowerAll.Contains("артил");
                    bool isPvo = kind == "pvo" || lowerAll.Contains("пво") || lowerAll.Contains("воздушн");

                    int pri = isMissile ? 4 : (isShelling ? 3 : (isPvo ? 2 : 1));
                    if (pri > bestPri)
                    {
                        bestPri = pri;
                        string subtitle = "Действует";
                        var mUpd = Regex.Match(chunk, "\"updatedAt\"\\s*:\\s*\"([^\"]+)\"");
                        if (mUpd.Success)
                        {
                            DateTime dt;
                            if (DateTime.TryParse(mUpd.Groups[1].Value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out dt))
                            {
                                if ((DateTime.UtcNow - dt).TotalMinutes <= 45.0) subtitle = "Только выпущено";
                            }
                        }

                        string tTitle = isMissile ? "Ракетная опасность"
                            : (isShelling ? "Угроза обстрела"
                            : (isPvo ? "Воздушная тревога / ПВО" : "Угроза атаки БПЛА"));
                        string tCat = isMissile ? "missile"
                            : (isShelling ? "shelling"
                            : (isPvo ? "pvo" : "uav"));

                        bestThreat = new WeatherAlert
                        {
                            Title = tTitle,
                            Subtitle = subtitle,
                            Description = desc,
                            Category = tCat,
                            Severity = 3
                        };
                    }
                }

                data.Threat = bestThreat;
            }
            catch (Exception ex)
            {
                Log("DetectThreatAlert error: " + ex.Message);
            }
        }

        private WeatherData FetchWeatherYandex()
        {
            var data = new WeatherData();
            data.City = _config.City;
            data.CitySlug = _config.CitySlug;
            data.Lat = _config.Lat;
            data.Lon = _config.Lon;
            data.ProviderName = "Яндекс.Погода";

            string url;
            if (_config.Lat != 0 && _config.Lon != 0)
            {
                url = string.Format(CultureInfo.InvariantCulture, "https://yandex.ru/pogoda/?lat={0:F4}&lon={1:F4}", _config.Lat, _config.Lon);
            }
            else
            {
                url = "https://yandex.ru/pogoda/" + (_config.CitySlug ?? "saint-petersburg");
            }

            var wc = new WebClient();
            wc.Encoding = Encoding.UTF8;
            wc.Headers["User-Agent"] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/120.0.0.0 Safari/537.36";
            wc.Headers["Accept-Language"] = "ru-RU,ru;q=0.9";
            string html = wc.DownloadString(url);

            var mSummary = Regex.Match(html, "погода сейчас:\\s*([^.]+)\\..*?Температура воздуха\\s*([^,]+),\\s*ощущается как\\s*([^.]+)\\..*?Давление\\s*([^.]+)\\..*?Влажность\\s*(\\d+%).*?Восход\\s*(\\d{1,2}:\\d{2}),\\s*Закат\\s*(\\d{1,2}:\\d{2})", RegexOptions.Singleline);
            if (mSummary.Success)
            {
                data.Condition = Capitalize(mSummary.Groups[1].Value.Trim());
                string t = mSummary.Groups[2].Value.Trim().Replace("−", "-");
                if (!t.EndsWith("°C") && !t.EndsWith("°")) t += "°C";
                else if (t.EndsWith("°")) t += "C";
                data.Temp = t;

                string fl = mSummary.Groups[3].Value.Trim().Replace("−", "-");
                if (!fl.EndsWith("°")) fl += "°";
                data.FeelsLike = fl;
                string p = mSummary.Groups[4].Value.Trim();
                if (p.IndexOf("мм рт. ст.", StringComparison.OrdinalIgnoreCase) < 0) p = Regex.Replace(p, "мм.*", "мм рт. ст.");
                data.Pressure = p;
                data.Humidity = mSummary.Groups[5].Value.Trim();
                data.Sunrise = mSummary.Groups[6].Value.Trim();
                data.Sunset = mSummary.Groups[7].Value.Trim();
            }
            else
            {
                var mTemp = Regex.Match(html, "Температура воздуха\\s*([^,]+)");
                if (mTemp.Success)
                {
                    string t = mTemp.Groups[1].Value.Trim().Replace("−", "-");
                    if (!t.EndsWith("°C") && !t.EndsWith("°")) t += "°C";
                    else if (t.EndsWith("°")) t += "C";
                    data.Temp = t;
                }

                var mCond = Regex.Match(html, "погода сейчас:\\s*([^.]+)");
                if (mCond.Success) data.Condition = Capitalize(mCond.Groups[1].Value.Trim());

                var mFeels = Regex.Match(html, "ощущается как\\s*([^.]+)");
                if (mFeels.Success)
                {
                    string fl = mFeels.Groups[1].Value.Trim().Replace("−", "-");
                    if (!fl.EndsWith("°")) fl += "°";
                    data.FeelsLike = fl;
                }

                var mPress = Regex.Match(html, "Давление\\s*([\\d\\s]+мм\\s*рт\\.\\s*ст\\.)");
                if (mPress.Success) data.Pressure = mPress.Groups[1].Value.Trim();

                var mHum = Regex.Match(html, "Влажность\\s*(\\d+%)");
                if (mHum.Success) data.Humidity = mHum.Groups[1].Value.Trim();

                var mSun = Regex.Match(html, "Восход\\s*(\\d{1,2}:\\d{2})");
                if (mSun.Success) data.Sunrise = mSun.Groups[1].Value.Trim();

                var mSet = Regex.Match(html, "Закат\\s*(\\d{1,2}:\\d{2})");
                if (mSet.Success) data.Sunset = mSet.Groups[1].Value.Trim();
            }

            var now = DateTime.Now;
            string[] days = new string[] { "Воскресенье", "Понедельник", "Вторник", "Среда", "Четверг", "Пятница", "Суббота" };
            string[] months = new string[] { "", "января", "февраля", "марта", "апреля", "мая", "июня", "июля", "августа", "сентября", "октября", "ноября", "декабря" };
            data.DateText = days[(int)now.DayOfWeek] + ", " + now.Day + " " + months[now.Month];
            data.IconType = WeatherIcons.DetermineIconType(data.Condition);

            var seenDays = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var dailyCards = Regex.Matches(html, "(?s)<p class=\"[^\"]*visuallyHidden[^\"]*\">((?:Сегодня|Завтра|[А-Яа-я]+),\\s*\\d+\\s*[а-я]+):<br />(.*?)</p>");
            foreach (Match dm in dailyCards)
            {
                string header = dm.Groups[1].Value.Trim();
                if (seenDays.Contains(header)) continue;
                seenDays.Add(header);

                string dayName;
                if (header.StartsWith("Сегодня", StringComparison.OrdinalIgnoreCase))
                    dayName = "Сегодня";
                else if (header.StartsWith("Завтра", StringComparison.OrdinalIgnoreCase))
                    dayName = "Завтра";
                else
                {
                    string[] parts = header.Split(',');
                    dayName = Capitalize(parts[0].Trim());
                }

                string body = dm.Groups[2].Value;
                string dayTemp = "";
                string dayCond = "";
                string nightTemp = "";

                var mDay = Regex.Match(body, "днём\\s*([−\\-\\+]?\\d+)°.*?([а-я\\s,]+),\\s*скорость", RegexOptions.IgnoreCase);
                if (mDay.Success)
                {
                    dayTemp = mDay.Groups[1].Value.Replace("−", "-");
                    dayCond = mDay.Groups[2].Value.Trim().Trim(',', ' ');
                }
                else
                {
                    var mDayAlt = Regex.Match(body, "днём\\s*([−\\-\\+]?\\d+)°", RegexOptions.IgnoreCase);
                    if (mDayAlt.Success) dayTemp = mDayAlt.Groups[1].Value.Replace("−", "-");
                }

                var mNight = Regex.Match(body, "ночью\\s*([−\\-\\+]?\\d+)°", RegexOptions.IgnoreCase);
                if (mNight.Success) nightTemp = mNight.Groups[1].Value.Replace("−", "-");

                if (string.IsNullOrEmpty(dayCond))
                {
                    var mAny = Regex.Match(body, ",\\s*([а-я\\s]{4,30}?),\\s*скорость", RegexOptions.IgnoreCase);
                    if (mAny.Success) dayCond = mAny.Groups[1].Value.Trim();
                    else dayCond = "Пасмурно";
                }

                string tempRange;
                if (!string.IsNullOrEmpty(nightTemp) && !string.IsNullOrEmpty(dayTemp))
                    tempRange = nightTemp + " / " + dayTemp + "°";
                else if (!string.IsNullOrEmpty(dayTemp))
                    tempRange = dayTemp + "°";
                else
                    tempRange = "0°";

                var dp = new DailyPoint();
                dp.DayName = dayName;
                dp.Condition = Capitalize(dayCond);
                dp.TempMinMax = tempRange;
                dp.IconType = WeatherIcons.DetermineIconType(dp.Condition);
                data.Daily.Add(dp);
                if (data.Daily.Count >= 5) break;
            }

            if (data.Daily.Count == 0)
            {
                try
                {
                    var fallback = FetchWeatherMailRu();
                    data.Daily = fallback.Daily;
                }
                catch { }
            }

            return data;
        }

        private WeatherData FetchWeatherAccuWeather()
        {
            var data = new WeatherData();
            data.City = _config.City;
            data.CitySlug = _config.CitySlug;
            data.Lat = _config.Lat;
            data.Lon = _config.Lon;
            data.ProviderName = "AccuWeather";

            if (!string.IsNullOrEmpty(_config.AccuWeatherApiKey))
            {
                try
                {
                    string apiKey = _config.AccuWeatherApiKey.Trim();
                    string geoUrl = string.Format(CultureInfo.InvariantCulture,
                        "https://dataservice.accuweather.com/locations/v1/cities/geoposition/search?apikey={0}&q={1:F4}%2C{2:F4}&language=ru-ru",
                        apiKey, _config.Lat, _config.Lon);

                    var wc = new WebClient();
                    wc.Encoding = Encoding.UTF8;
                    string locJson = wc.DownloadString(geoUrl);
                    var mKey = Regex.Match(locJson, "\"Key\":\\s*\"(\\d+)\"");
                    if (mKey.Success)
                    {
                        string locKey = mKey.Groups[1].Value;
                        string curUrl = string.Format("https://dataservice.accuweather.com/currentconditions/v1/{0}?apikey={1}&language=ru-ru&details=true", locKey, apiKey);
                        string curJson = wc.DownloadString(curUrl);

                        var mTemp = Regex.Match(curJson, "\"Metric\":\\s*\\{[^}]*\"Value\":\\s*([\\d\\.\\-]+)");
                        if (mTemp.Success) data.Temp = Math.Round(double.Parse(mTemp.Groups[1].Value, CultureInfo.InvariantCulture)) + "°C";

                        var mCond = Regex.Match(curJson, "\"WeatherText\":\\s*\"([^\"]+)\"");
                        if (mCond.Success) data.Condition = Capitalize(mCond.Groups[1].Value);

                        var mFeel = Regex.Match(curJson, "\"RealFeelTemperature\":\\s*\\{[^}]*\"Metric\":\\s*\\{[^}]*\"Value\":\\s*([\\d\\.\\-]+)");
                        if (mFeel.Success) data.FeelsLike = Math.Round(double.Parse(mFeel.Groups[1].Value, CultureInfo.InvariantCulture)) + "°";

                        var mHum = Regex.Match(curJson, "\"RelativeHumidity\":\\s*(\\d+)");
                        if (mHum.Success) data.Humidity = mHum.Groups[1].Value + "%";

                        var mPress = Regex.Match(curJson, "\"Pressure\":\\s*\\{[^}]*\"Metric\":\\s*\\{[^}]*\"Value\":\\s*([\\d\\.\\-]+)");
                        if (mPress.Success)
                        {
                            double mb = double.Parse(mPress.Groups[1].Value, CultureInfo.InvariantCulture);
                            data.Pressure = Math.Round(mb * 0.750062) + " мм рт. ст.";
                        }

                        string fcUrl = string.Format("https://dataservice.accuweather.com/forecasts/v1/daily/5day/{0}?apikey={1}&language=ru-ru&metric=true", locKey, apiKey);
                        string fcJson = wc.DownloadString(fcUrl);
                        var fcMatches = Regex.Matches(fcJson, "\"Date\":\\s*\"([^\"]+)\".*?\"Minimum\":\\s*\\{[^}]*\"Value\":\\s*([\\d\\.\\-]+).*?\"Maximum\":\\s*\\{[^}]*\"Value\":\\s*([\\d\\.\\-]+).*?\"IconPhrase\":\\s*\"([^\"]+)\"", RegexOptions.Singleline);
                        foreach (Match fm in fcMatches)
                        {
                            DateTime dt;
                            if (DateTime.TryParse(fm.Groups[1].Value, out dt))
                            {
                                var dp = new DailyPoint();
                                string[] shortDays = new string[] { "Вс", "Пн", "Вт", "Ср", "Чт", "Пт", "Сб" };
                                dp.DayName = shortDays[(int)dt.DayOfWeek];
                                double min = Math.Round(double.Parse(fm.Groups[2].Value, CultureInfo.InvariantCulture));
                                double max = Math.Round(double.Parse(fm.Groups[3].Value, CultureInfo.InvariantCulture));
                                dp.TempMinMax = (min > 0 ? "+" : "") + min + "° / " + (max > 0 ? "+" : "") + max + "°";
                                dp.Condition = Capitalize(fm.Groups[4].Value);
                                dp.IconType = WeatherIcons.DetermineIconType(dp.Condition);
                                data.Daily.Add(dp);
                            }
                        }

                        data.IconType = WeatherIcons.DetermineIconType(data.Condition);
                        var now1 = DateTime.Now;
                        string[] d1 = new string[] { "Воскресенье", "Понедельник", "Вторник", "Среда", "Четверг", "Пятница", "Суббота" };
                        string[] m1 = new string[] { "", "января", "февраля", "марта", "апреля", "мая", "июня", "июля", "августа", "сентября", "октября", "ноября", "декабря" };
                        data.DateText = d1[(int)now1.DayOfWeek] + ", " + now1.Day + " " + m1[now1.Month];
                        return data;
                    }
                }
                catch (Exception ex)
                {
                    Log("AccuWeather API fetch failed: " + ex.Message);
                }
            }

            try
            {
                var yx = FetchWeatherYandex();
                yx.ProviderName = "AccuWeather (Global)";
                return yx;
            }
            catch
            {
                return FetchWeatherMailRu();
            }
        }

        private WeatherData FetchWeatherMailRu()
        {
            string url = "https://pogoda.mail.ru/prognoz/" + _config.CitySlug + "/";
            var wc = new WebClient();
            wc.Encoding = Encoding.UTF8;
            wc.Headers["User-Agent"] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/120.0.0.0 Safari/537.36";
            wc.Headers["Accept-Language"] = "ru-RU,ru;q=0.9";
            string html = wc.DownloadString(url);

            var data = new WeatherData();
            data.City = _config.City;
            data.CitySlug = _config.CitySlug;
            data.Lat = _config.Lat;
            data.Lon = _config.Lon;
            data.ProviderName = "Погода Mail.ru";

            var mTitle = Regex.Match(html, "В ([^,\\(]+).*?(\\-?\\+?\\d+)&deg;C,\\s*([^\"<\\r\\n]+)");
            if (mTitle.Success)
            {
                data.Temp = mTitle.Groups[2].Value.Trim() + "°C";
                data.Condition = Capitalize(mTitle.Groups[3].Value.Trim());
            }

            var mFeels = Regex.Match(html, "ощущается как\\s*(?:<!--.*?-->)?\\s*<[^>]+>([^<]+)<", RegexOptions.IgnoreCase);
            if (!mFeels.Success)
                mFeels = Regex.Match(html, "ощущается как\\s*([^\\s<\"]+)", RegexOptions.IgnoreCase);
            if (mFeels.Success)
                data.FeelsLike = mFeels.Groups[1].Value.Trim() + "°";

            var mPress = Regex.Match(html, "(\\d+)\\s*мм\\s*рт");
            if (mPress.Success)
                data.Pressure = mPress.Groups[1].Value + " мм рт. ст.";

            var mHum = Regex.Match(html, "(\\d+)%");
            if (mHum.Success)
                data.Humidity = mHum.Groups[1].Value + "%";

            var mSunrise = Regex.Match(html, "Восход.*?<span>(\\d{1,2}:\\d{2})</span>", RegexOptions.Singleline);
            if (mSunrise.Success) data.Sunrise = mSunrise.Groups[1].Value;

            var mSunset = Regex.Match(html, "Заход.*?<span>(\\d{1,2}:\\d{2})</span>", RegexOptions.Singleline);
            if (mSunset.Success) data.Sunset = mSunset.Groups[1].Value;

            var now = DateTime.Now;
            string[] days = new string[] { "Воскресенье", "Понедельник", "Вторник", "Среда", "Четверг", "Пятница", "Суббота" };
            string[] months = new string[] { "", "января", "февраля", "марта", "апреля", "мая", "июня", "июля", "августа", "сентября", "октября", "ноября", "декабря" };
            data.DateText = days[(int)now.DayOfWeek] + ", " + now.Day + " " + months[now.Month];

            data.IconType = WeatherIcons.DetermineIconType(data.Condition);

            var daysMatches = Regex.Matches(html, "data-qa=\"MainForecastDaysItem\".*?data-qa=\"Text\"[^>]*>([^<]+)</div>.*?data-qa=\"Title\"[^>]*>([^<]+)<!--.*?data-qa=\"Text\"[^>]*>([^<]+)<!--.*?data-qa=\"Text\"[^>]*>([^<]+)</div>", RegexOptions.Singleline);
            foreach (Match dm in daysMatches)
            {
                var dp = new DailyPoint();
                dp.DayName = dm.Groups[1].Value.Trim();
                string max = dm.Groups[2].Value.Trim();
                string min = dm.Groups[3].Value.Trim();
                dp.TempMinMax = min + "° / " + max + "°";
                dp.Condition = Capitalize(dm.Groups[4].Value.Trim());
                dp.IconType = WeatherIcons.DetermineIconType(dp.Condition);
                data.Daily.Add(dp);
                if (data.Daily.Count >= 5) break;
            }

            return data;
        }

        private static string Capitalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.Length == 1) return s.ToUpper();
            return char.ToUpper(s[0]) + s.Substring(1);
        }
    }


    public static class ThemeManager
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern uint GetPixel(IntPtr hDC, int nXPos, int nYPos);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        private static bool _cachedIsTaskbarLight = false;
        private static DateTime _lastTaskbarCheck = DateTime.MinValue;

        public static bool IsTaskbarLight()
        {
            if ((DateTime.UtcNow - _lastTaskbarCheck).TotalSeconds < 2.0)
            {
                return _cachedIsTaskbarLight;
            }
            _lastTaskbarCheck = DateTime.UtcNow;
            _cachedIsTaskbarLight = CheckTaskbarLightDirect();
            return _cachedIsTaskbarLight;
        }

        private static bool CheckTaskbarLightDirect()
        {
            try
            {
                // 1. Check screen sampling at taskbar location (sample area to right of widget)
                int screenW = GetSystemMetrics(0);
                int screenH = GetSystemMetrics(1);
                if (screenW > 0 && screenH > 0)
                {
                    int taskbarY = screenH - 20;
                    IntPtr hdc = GetDC(IntPtr.Zero);
                    if (hdc != IntPtr.Zero)
                    {
                        long totR = 0, totG = 0, totB = 0;
                        int cnt = 0;
                        int[] sampleX = new int[] { 220, 260, 300, 340, 380 };
                        for (int i = 0; i < sampleX.Length; i++)
                        {
                            if (sampleX[i] < screenW)
                            {
                                uint c = GetPixel(hdc, sampleX[i], taskbarY);
                                if (c != 0xFFFFFFFF)
                                {
                                    totR += (c & 0xFF);
                                    totG += ((c >> 8) & 0xFF);
                                    totB += ((c >> 16) & 0xFF);
                                    cnt++;
                                }
                            }
                        }
                        ReleaseDC(IntPtr.Zero, hdc);

                        if (cnt > 0)
                        {
                            double lum = 0.299 * (totR / cnt) + 0.587 * (totG / cnt) + 0.114 * (totB / cnt);
                            return lum > 135.0;
                        }
                    }
                }
            }
            catch { }

            // 2. Fallback to Windows Themes registry
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object sysTheme = key.GetValue("SystemUsesLightTheme");
                        if (sysTheme is int && (int)sysTheme == 1) return true;
                    }
                }
            }
            catch { }

            return false;
        }

        public static bool IsAppLight()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        object appTheme = key.GetValue("AppsUseLightTheme");
                        if (appTheme is int && (int)appTheme == 1) return true;
                        if (appTheme is int && (int)appTheme == 0) return false;
                    }
                }
            }
            catch { }
            return IsTaskbarLight();
        }
    }

    public static class FluentTheme
    {
        private static ResourceDictionary _darkDict;
        private static ResourceDictionary _lightDict;

        public static ResourceDictionary GetMenuResources(bool isLight)
        {
            if (isLight)
            {
                if (_lightDict == null) _lightDict = CreateMenuDictionary(true);
                return _lightDict;
            }
            else
            {
                if (_darkDict == null) _darkDict = CreateMenuDictionary(false);
                return _darkDict;
            }
        }

        private static ResourceDictionary CreateMenuDictionary(bool isLight)
        {
            string bg = isLight ? "#F9F9F9" : "#2C2C2C";
            string border = isLight ? "#25000000" : "#35FFFFFF";
            string fg = isLight ? "#1A1A1A" : "#F3F3F3";
            string sep = isLight ? "#15000000" : "#25FFFFFF";
            string hover = isLight ? "#12000000" : "#22FFFFFF";
            string accent = isLight ? "#0078D4" : "#60CDFF";
            string arrow = isLight ? "#80000000" : "#A0FFFFFF";

            string xaml = string.Format(@"
<ResourceDictionary xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
                    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">

    <Style TargetType=""Separator"">
        <Setter Property=""Height"" Value=""1""/>
        <Setter Property=""Margin"" Value=""8,4,8,4""/>
        <Setter Property=""Background"" Value=""{3}""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""Separator"">
                    <Border Height=""1"" Background=""{{TemplateBinding Background}}"" SnapsToDevicePixels=""True""/>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType=""MenuItem"">
        <Setter Property=""Foreground"" Value=""{2}""/>
        <Setter Property=""FontSize"" Value=""12.5""/>
        <Setter Property=""FontFamily"" Value=""Segoe UI Variable Text, Segoe UI""/>
        <Setter Property=""Height"" Value=""32""/>
        <Setter Property=""Margin"" Value=""2,1,2,1""/>
        <Setter Property=""Padding"" Value=""8,0,12,0""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""MenuItem"">
                    <Grid SnapsToDevicePixels=""True"">
                        <Border x:Name=""BgBorder"" CornerRadius=""4"" Background=""Transparent""/>
                        <Grid Margin=""{{TemplateBinding Padding}}"">
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width=""20""/>
                                <ColumnDefinition Width=""*""/>
                                <ColumnDefinition Width=""Auto""/>
                            </Grid.ColumnDefinitions>

                            <TextBlock x:Name=""CheckMark"" Text=""✓"" Foreground=""{5}"" FontSize=""13"" FontWeight=""Bold""
                                       VerticalAlignment=""Center"" HorizontalAlignment=""Left"" Visibility=""Collapsed""/>

                            <ContentPresenter Grid.Column=""1"" ContentSource=""Header"" VerticalAlignment=""Center""/>

                            <Path x:Name=""Arrow"" Grid.Column=""2"" Data=""M 0 0 L 4 4 L 0 8 Z"" Fill=""{6}""
                                  VerticalAlignment=""Center"" HorizontalAlignment=""Right"" Visibility=""Collapsed"" Margin=""8,0,0,0""/>

                            <Popup x:Name=""SubMenuPopup"" AllowsTransparency=""True"" Focusable=""False""
                                   IsOpen=""{{Binding IsSubmenuOpen, RelativeSource={{RelativeSource TemplatedParent}}}}""
                                   Placement=""Right"" PlacementTarget=""{{Binding ElementName=BgBorder}}"">
                                <Border Background=""{0}"" BorderBrush=""{1}"" BorderThickness=""1""
                                        CornerRadius=""8"" Padding=""4,4,4,4"" Margin=""0,0,8,8"">
                                    <Border.Effect>
                                        <DropShadowEffect BlurRadius=""12"" ShadowDepth=""3"" Direction=""270"" Opacity=""0.45""/>
                                    </Border.Effect>
                                    <StackPanel IsItemsHost=""True"" KeyboardNavigation.DirectionalNavigation=""Cycle""/>
                                </Border>
                            </Popup>
                        </Grid>
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsHighlighted"" Value=""True"">
                            <Setter TargetName=""BgBorder"" Property=""Background"" Value=""{4}""/>
                        </Trigger>
                        <Trigger Property=""IsChecked"" Value=""True"">
                            <Setter TargetName=""CheckMark"" Property=""Visibility"" Value=""Visible""/>
                        </Trigger>
                        <Trigger Property=""HasItems"" Value=""True"">
                            <Setter TargetName=""Arrow"" Property=""Visibility"" Value=""Visible""/>
                        </Trigger>
                        <Trigger Property=""IsEnabled"" Value=""False"">
                            <Setter Property=""Foreground"" Value=""#66888888""/>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType=""ContextMenu"">
        <Setter Property=""Background"" Value=""{0}""/>
        <Setter Property=""BorderBrush"" Value=""{1}""/>
        <Setter Property=""BorderThickness"" Value=""1""/>
        <Setter Property=""Foreground"" Value=""{2}""/>
        <Setter Property=""FontSize"" Value=""12.5""/>
        <Setter Property=""FontFamily"" Value=""Segoe UI Variable Text, Segoe UI""/>
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""ContextMenu"">
                    <Border Background=""{{TemplateBinding Background}}""
                            BorderBrush=""{{TemplateBinding BorderBrush}}""
                            BorderThickness=""{{TemplateBinding BorderThickness}}""
                            CornerRadius=""8""
                            Padding=""4,4,4,4""
                            Margin=""0,0,8,8"">
                        <Border.Effect>
                            <DropShadowEffect BlurRadius=""16"" ShadowDepth=""4"" Direction=""270"" Opacity=""0.5""/>
                        </Border.Effect>
                        <StackPanel IsItemsHost=""True"" KeyboardNavigation.DirectionalNavigation=""Cycle""/>
                    </Border>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
</ResourceDictionary>", bg, border, fg, sep, hover, accent, arrow);

            return (ResourceDictionary)XamlReader.Parse(xaml);
        }
    }

    public class AccuWeatherKeyDialog : Window
    {
        private Program _app;
        private TextBox _txtKey;

        public AccuWeatherKeyDialog(Program app)
        {
            _app = app;
            Title = "Ключ AccuWeather API";
            Width = 440;
            Height = 240;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");

            BuildUI();
        }

        private void BuildUI()
        {
            bool isLight = ThemeManager.IsAppLight();
            Background = isLight ? new SolidColorBrush(Color.FromRgb(245, 245, 245)) : new SolidColorBrush(Color.FromRgb(32, 32, 32));
            Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White;

            var root = new Grid();
            root.Margin = new Thickness(20);
            root.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });

            var lblTitle = new TextBlock();
            lblTitle.Text = "🔑  Настройка AccuWeather API";
            lblTitle.FontSize = 16;
            lblTitle.FontWeight = FontWeights.SemiBold;
            root.Children.Add(lblTitle);

            var lblDesc = new TextBlock();
            lblDesc.Text = "Введите API-ключ с сайта developer.accuweather.com.\r\nЕсли оставить пустым, виджет продолжит работу через глобальный сервис.";
            lblDesc.FontSize = 11.5;
            lblDesc.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(100, 100, 100)) : new SolidColorBrush(Color.FromRgb(180, 180, 180));
            lblDesc.Margin = new Thickness(0, 8, 0, 12);
            lblDesc.TextWrapping = TextWrapping.Wrap;
            Grid.SetRow(lblDesc, 1);
            root.Children.Add(lblDesc);

            _txtKey = new TextBox();
            _txtKey.Text = _app.Config.AccuWeatherApiKey ?? "";
            _txtKey.FontSize = 13;
            _txtKey.Padding = new Thickness(8, 6, 8, 6);
            _txtKey.Background = isLight ? Brushes.White : new SolidColorBrush(Color.FromRgb(45, 45, 45));
            _txtKey.Foreground = isLight ? Brushes.Black : Brushes.White;
            _txtKey.BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(200, 200, 200)) : new SolidColorBrush(Color.FromRgb(70, 70, 70));
            Grid.SetRow(_txtKey, 2);
            root.Children.Add(_txtKey);

            var btnPanel = new StackPanel();
            btnPanel.Orientation = Orientation.Horizontal;
            btnPanel.HorizontalAlignment = HorizontalAlignment.Right;
            btnPanel.Margin = new Thickness(0, 14, 0, 0);

            var btnSave = new Button();
            btnSave.Content = "Сохранить";
            btnSave.Width = 100;
            btnSave.Height = 32;
            btnSave.Margin = new Thickness(0, 0, 10, 0);
            btnSave.Background = new SolidColorBrush(Color.FromRgb(0, 120, 215));
            btnSave.Foreground = Brushes.White;
            btnSave.FontWeight = FontWeights.SemiBold;
            btnSave.Click += delegate
            {
                _app.Config.AccuWeatherApiKey = _txtKey.Text.Trim();
                _app.SetWeatherProvider("AccuWeather");
                Close();
            };
            btnPanel.Children.Add(btnSave);

            var btnCancel = new Button();
            btnCancel.Content = "Отмена";
            btnCancel.Width = 90;
            btnCancel.Height = 32;
            btnCancel.Click += delegate { Close(); };
            btnPanel.Children.Add(btnCancel);

            Grid.SetRow(btnPanel, 4);
            root.Children.Add(btnPanel);

            Content = root;
        }
    }

    public class TaskbarWidgetWindow : Window
    {
        private Program _app;
        private Border _hoverBorder;
        private Canvas _iconCanvas;
        private TextBlock _txtTemp;
        private TextBlock _txtCond;
        private DispatcherTimer _posTimer;
        private DispatcherTimer _dayNightTimer;
        private bool _lastNightState = false;
        private DispatcherTimer _alertCycleTimer;
        private bool _showThreatTurn = false;
        private bool _isHovered = false;
        private bool _currentIsLight = false;
        private WeatherData _lastWeatherData = null;

        [DllImport("user32.dll")]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        public static extern IntPtr FindWindowEx(IntPtr hWndParent, IntPtr hWndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
        {
            if (IntPtr.Size == 8) return SetWindowLongPtr64(hWnd, nIndex, dwNewLong);
            return new IntPtr(SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32()));
        }

        public const int GWLP_HWNDPARENT = -8;

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateRoundRectRgn(int x1, int y1, int x2, int y2, int cx, int cy);

        [DllImport("user32.dll")]
        public static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);

        [ComImport]
        [Guid("56FDF342-43D4-11d6-9D06-00A0C90F2732")]
        [ClassInterface(ClassInterfaceType.None)]
        private class CTaskbarList { }

        [ComImport]
        [Guid("56FDF344-43D4-11d6-9D06-00A0C90F2732")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ITaskbarList
        {
            void HrInit();
            void AddTab(IntPtr hWnd);
            void DeleteTab(IntPtr hWnd);
            void ActivateTab(IntPtr hWnd);
            void SetActiveAlt(IntPtr hWnd);
        }

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_HIDEWINDOW = 0x0080;
        public const uint SWP_NOZORDER = 0x0004;

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);
        public const uint GW_HWNDPREV = 3;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        public delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);
        [DllImport("user32.dll")]
        public static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc, WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);
        [DllImport("user32.dll")]
        public static extern bool UnhookWinEvent(IntPtr hWinEventHook);
        public const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        public const uint EVENT_OBJECT_LOCATIONCHANGE = 0x800B;
        public const uint WINEVENT_OUTOFCONTEXT = 0;

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("shell32.dll")]
        public static extern int SHQueryUserNotificationState(out int pquns);

        public const int GWL_STYLE = -16;
        public const int WS_CAPTION = 0x00C00000;

        [StructLayout(LayoutKind.Sequential)]
        public struct WINDOWPOS
        {
            public IntPtr hwnd;
            public IntPtr hwndInsertAfter;
            public int x;
            public int y;
            public int cx;
            public int cy;
            public uint flags;
        }

        public const int WM_WINDOWPOSCHANGING = 0x0046;
        public const int WM_WINDOWPOSCHANGED = 0x0047;
        public const int WM_SHOWWINDOW = 0x0018;
        public const int WM_SYSCOMMAND = 0x0112;
        public const int SC_MINIMIZE = 0xF020;
        public const int WM_SIZE = 0x0005;
        public const int SIZE_MINIMIZED = 1;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);
        public const uint MONITOR_DEFAULTTONEAREST = 2;

        [DllImport("user32.dll")]
        public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int WS_EX_APPWINDOW = 0x00040000;
        public const int WS_EX_TOPMOST = 0x00000008;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern IntPtr WindowFromPoint(POINT pt);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int x; public int y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        public const int WH_MOUSE_LL = 14;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_NCLBUTTONDOWN = 0x00A1;
        public const int WM_NCRBUTTONDOWN = 0x00A4;

        private ContextMenu _activeMenu = null;
        private IntPtr _menuMouseHook = IntPtr.Zero;
        private LowLevelMouseProc _menuMouseProc;

        private void StartMenuMouseHook()
        {
            if (_menuMouseHook == IntPtr.Zero)
            {
                try
                {
                    _menuMouseProc = MenuMouseHookCallback;
                    using (var curProcess = Process.GetCurrentProcess())
                    using (var curModule = curProcess.MainModule)
                    {
                        _menuMouseHook = SetWindowsHookEx(WH_MOUSE_LL, _menuMouseProc, GetModuleHandle(curModule.ModuleName), 0);
                    }
                }
                catch { }
            }
        }

        private void StopMenuMouseHook()
        {
            if (_menuMouseHook != IntPtr.Zero)
            {
                try
                {
                    UnhookWindowsHookEx(_menuMouseHook);
                    _menuMouseHook = IntPtr.Zero;
                }
                catch { }
            }
        }

        private IntPtr MenuMouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (wParam == (IntPtr)WM_LBUTTONDOWN || wParam == (IntPtr)WM_RBUTTONDOWN || wParam == (IntPtr)WM_NCLBUTTONDOWN || wParam == (IntPtr)WM_NCRBUTTONDOWN))
            {
                try
                {
                    var hookStruct = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
                    POINT pt = hookStruct.pt;

                    IntPtr hUnder = WindowFromPoint(pt);
                    uint pid = 0;
                    if (hUnder != IntPtr.Zero)
                    {
                        GetWindowThreadProcessId(hUnder, out pid);
                    }

                    uint myPid = (uint)Process.GetCurrentProcess().Id;
                    if (pid != myPid)
                    {
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            if (_activeMenu != null && _activeMenu.IsOpen)
                            {
                                _activeMenu.IsOpen = false;
                            }
                        }));
                    }
                }
                catch { }
            }
            return CallNextHookEx(_menuMouseHook, nCode, wParam, lParam);
        }

        private IntPtr _lastOwnerTray = IntPtr.Zero;
        private WinEventDelegate _winEventProc;
        private IntPtr _hWinEventHook = IntPtr.Zero;
        private WinEventDelegate _trayLocProc;
        private IntPtr _hTrayLocHook = IntPtr.Zero;
        private bool _inPosFix = false;

        private void OnWinEvent(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            try
            {
                if (eventType == EVENT_OBJECT_LOCATIONCHANGE)
                {
                    if (hwnd == IntPtr.Zero || hwnd != _lastOwnerTray || idObject != 0) return;
                }
                var helper = new System.Windows.Interop.WindowInteropHelper(this);
                if (helper.Handle != IntPtr.Zero)
                {
                    UpdatePosition();
                }
            }
            catch { }
        }

        private static bool IsBehindTray(IntPtr hwnd, IntPtr hTray)
        {
            if (hwnd == IntPtr.Zero) return false;
            IntPtr p = hwnd;
            for (int i = 0; i < 150; i++)
            {
                p = GetWindow(p, GW_HWNDPREV);
                if (p == IntPtr.Zero) break;
                if (hTray != IntPtr.Zero && p == hTray) return true;

                var sb = new StringBuilder(32);
                GetClassName(p, sb, 32);
                string cls = sb.ToString();
                if (cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd") return true;
            }

            // Reverse check from hTray upwards: if widget is visible and not found above hTray, it is behind or in a lower band
            if (hTray != IntPtr.Zero && IsWindowVisible(hwnd) && IsWindowVisible(hTray))
            {
                IntPtr cur = hTray;
                for (int i = 0; i < 100; i++)
                {
                    cur = GetWindow(cur, GW_HWNDPREV);
                    if (cur == IntPtr.Zero) return true;
                    if (cur == hwnd) return false;
                }
            }
            return false;
        }

        private bool _isFullscreenHidden = false;
        private bool _win10RebarReserved = false;
        private static int _cachedWinBuild = -1;

        private static bool IsWindows10()
        {
            if (_cachedWinBuild < 0)
            {
                _cachedWinBuild = 0;
                try
                {
                    using (var verKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                    {
                        if (verKey != null)
                        {
                            var bStr = verKey.GetValue("CurrentBuildNumber") as string;
                            int build;
                            if (int.TryParse(bStr, out build)) _cachedWinBuild = build;
                        }
                    }
                }
                catch { }
            }
            return _cachedWinBuild > 0 && _cachedWinBuild < 22000;
        }

        private void ReserveWin10TaskbarSpace(IntPtr hTray, int widgetLeftPx)
        {
            if (hTray == IntPtr.Zero || !IsWindows10()) return;
            try
            {
                IntPtr hRebar = FindWindowEx(hTray, IntPtr.Zero, "ReBarWindow32", null);
                if (hRebar == IntPtr.Zero) return;

                int maxRight = widgetLeftPx - 6;
                RECT rr;
                if (!GetWindowRect(hRebar, out rr)) return;
                int rebarH = rr.Bottom - rr.Top;
                if (rebarH <= 0) return;

                if (rr.Right > maxRight + 1)
                {
                    int newW = Math.Max(120, maxRight - rr.Left);
                    SetWindowPos(hRebar, IntPtr.Zero, 0, 0, newW, rebarH, SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);
                    _win10RebarReserved = true;
                }

                IntPtr hTaskSw = FindWindowEx(hRebar, IntPtr.Zero, "MSTaskSwWClass", null);
                if (hTaskSw != IntPtr.Zero)
                {
                    RECT tr;
                    if (GetWindowRect(hTaskSw, out tr) && tr.Right > maxRight + 1)
                    {
                        int newSwW = Math.Max(100, maxRight - tr.Left);
                        SetWindowPos(hTaskSw, IntPtr.Zero, 0, 0, newSwW, tr.Bottom - tr.Top, SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);
                        _win10RebarReserved = true;
                    }

                    IntPtr hTaskList = FindWindowEx(hTaskSw, IntPtr.Zero, "MSTaskListWClass", null);
                    if (hTaskList != IntPtr.Zero)
                    {
                        RECT lr;
                        if (GetWindowRect(hTaskList, out lr) && lr.Right > maxRight + 1)
                        {
                            int newListW = Math.Max(100, maxRight - lr.Left);
                            SetWindowPos(hTaskList, IntPtr.Zero, 0, 0, newListW, lr.Bottom - lr.Top, SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);
                            _win10RebarReserved = true;
                        }
                    }
                }
            }
            catch { }
        }

        private void RestoreWin10TaskbarSpace(IntPtr hTray)
        {
            if (!_win10RebarReserved) return;
            _win10RebarReserved = false;
            try
            {
                if (hTray == IntPtr.Zero) hTray = FindWindow("Shell_TrayWnd", null);
                if (hTray == IntPtr.Zero) return;

                IntPtr hRebar = FindWindowEx(hTray, IntPtr.Zero, "ReBarWindow32", null);
                IntPtr hNotify = FindWindowEx(hTray, IntPtr.Zero, "TrayNotifyWnd", null);
                if (hRebar == IntPtr.Zero || hNotify == IntPtr.Zero) return;

                RECT rr, nr;
                if (!GetWindowRect(hRebar, out rr) || !GetWindowRect(hNotify, out nr)) return;
                int fullW = nr.Left - rr.Left;
                if (fullW > (rr.Right - rr.Left) + 2)
                {
                    SetWindowPos(hRebar, IntPtr.Zero, 0, 0, fullW, rr.Bottom - rr.Top, SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);
                    IntPtr hTaskSw = FindWindowEx(hRebar, IntPtr.Zero, "MSTaskSwWClass", null);
                    if (hTaskSw != IntPtr.Zero)
                    {
                        RECT tr;
                        if (GetWindowRect(hTaskSw, out tr))
                        {
                            int swW = nr.Left - tr.Left;
                            if (swW > (tr.Right - tr.Left) + 2)
                            {
                                SetWindowPos(hTaskSw, IntPtr.Zero, 0, 0, swW, tr.Bottom - tr.Top, SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private static bool IsFullscreenActive(IntPtr widgetHwnd)
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero || fg == widgetHwnd) return false;
                if (IsIconic(fg) || !IsWindowVisible(fg)) return false;

                var sb = new StringBuilder(64);
                GetClassName(fg, sb, 64);
                string cls = sb.ToString();

                // Exclude desktop, taskbar, start menu, system overlays, and our own windows
                if (cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" ||
                    cls == "Progman" || cls == "WorkerW" ||
                    cls == "Windows.UI.Core.CoreWindow" ||
                    cls == "XamlExplorerHostIslandWindow" ||
                    cls.StartsWith("HwndWrapper[RuWeatherWidget"))
                {
                    return false;
                }

                IntPtr hMonWidget = MonitorFromWindow(widgetHwnd != IntPtr.Zero ? widgetHwnd : fg, MONITOR_DEFAULTTONEAREST);
                IntPtr hMonFg = MonitorFromWindow(fg, MONITOR_DEFAULTTONEAREST);
                if (hMonWidget == IntPtr.Zero || hMonWidget != hMonFg) return false;

                var mi = new MONITORINFO();
                mi.cbSize = Marshal.SizeOf(mi);
                if (!GetMonitorInfo(hMonWidget, ref mi)) return false;

                RECT r;
                if (!GetWindowRect(fg, out r)) return false;

                bool coversMonitor = r.Left <= mi.rcMonitor.Left &&
                                     r.Top <= mi.rcMonitor.Top &&
                                     r.Right >= mi.rcMonitor.Right &&
                                     r.Bottom >= mi.rcMonitor.Bottom;
                if (!coversMonitor) return false;

                // When auto-hide taskbar is enabled, normal maximized windows with a title bar cover rcMonitor
                // because rcWork == rcMonitor. Distinguish real fullscreen (YouTube, F11, borderless games).
                try
                {
                    int quns;
                    if (SHQueryUserNotificationState(out quns) == 0)
                    {
                        // QUNS_BUSY = 2, QUNS_RUNNING_D3D_FULL_SCREEN = 3, QUNS_PRESENTATION_MODE = 4
                        if (quns == 2 || quns == 3 || quns == 4) return true;
                    }
                }
                catch { }

                int style = GetWindowLong(fg, GWL_STYLE);
                if (IsZoomed(fg) && (style & WS_CAPTION) == WS_CAPTION)
                {
                    return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public TaskbarWidgetWindow(Program app)
        {
            _app = app;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
            ShowInTaskbar = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            Width = 165;
            Height = 40;
            Left = 12;
            Top = SystemParameters.PrimaryScreenHeight - 44;

            BuildUI();

            StateChanged += delegate
            {
                if (WindowState != WindowState.Normal)
                {
                    WindowState = WindowState.Normal;
                }
            };

            IsVisibleChanged += delegate
            {
                if (!_isFullscreenHidden && !IsVisible)
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (!_isFullscreenHidden && !IsVisible)
                        {
                            Show();
                            var h = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                            if (h != IntPtr.Zero)
                            {
                                SetWindowPos(h, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
                            }
                        }
                    }));
                }
            };

            Loaded += delegate
            {
                var helper = new System.Windows.Interop.WindowInteropHelper(this);
                Program.Log("TaskbarWidgetWindow Loaded begin: hwnd=" + helper.Handle);

                int exStyle = GetWindowLong(helper.Handle, GWL_EXSTYLE);
                exStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST;
                exStyle &= ~WS_EX_APPWINDOW;
                SetWindowLong(helper.Handle, GWL_EXSTYLE, exStyle);

                IntPtr hTray = FindWindow("Shell_TrayWnd", null);
                if (hTray != IntPtr.Zero)
                {
                    SetWindowLongPtr(helper.Handle, GWLP_HWNDPARENT, hTray);
                    _lastOwnerTray = hTray;
                }

                try
                {
                    var tb = (ITaskbarList)new CTaskbarList();
                    tb.HrInit();
                    tb.DeleteTab(helper.Handle);
                }
                catch { }

                try
                {
                    var src = System.Windows.Interop.HwndSource.FromHwnd(helper.Handle);
                    if (src != null) src.AddHook(WndProc);
                }
                catch { }

                UpdatePosition();
                Program.Log("TaskbarWidgetWindow Loaded end");

                try
                {
                    _winEventProc = new WinEventDelegate(OnWinEvent);
                    _hWinEventHook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, _winEventProc, 0, 0, WINEVENT_OUTOFCONTEXT);
                    if (hTray != IntPtr.Zero)
                    {
                        uint trayPid = 0;
                        GetWindowThreadProcessId(hTray, out trayPid);
                        if (trayPid != 0)
                        {
                            _trayLocProc = new WinEventDelegate(OnWinEvent);
                            _hTrayLocHook = SetWinEventHook(EVENT_OBJECT_LOCATIONCHANGE, EVENT_OBJECT_LOCATIONCHANGE, IntPtr.Zero, _trayLocProc, trayPid, 0, WINEVENT_OUTOFCONTEXT);
                        }
                    }
                }
                catch { }
            };

            _posTimer = new DispatcherTimer();
            _posTimer.Interval = TimeSpan.FromMilliseconds(100);
            _posTimer.Tick += (s, e) => UpdatePosition();
            _posTimer.Start();

            _alertCycleTimer = new DispatcherTimer();
            _alertCycleTimer.Interval = TimeSpan.FromSeconds(5);
            _alertCycleTimer.Tick += (s, e) =>
            {
                if (_lastWeatherData != null && _app != null && _app.Config != null &&
                    _app.Config.ShowWeatherAlerts && _lastWeatherData.Alert != null &&
                    _app.Config.ShowThreatAlerts && _lastWeatherData.Threat != null)
                {
                    _showThreatTurn = !_showThreatTurn;
                    UpdateWeather(_lastWeatherData);
                }
            };
            _alertCycleTimer.Start();

            // Day/night watcher: switch sun/moon icons right at sunrise/sunset without waiting for next fetch
            _lastNightState = WeatherIcons.IsNightNow(_lastWeatherData);
            _dayNightTimer = new DispatcherTimer();
            _dayNightTimer.Interval = TimeSpan.FromSeconds(60);
            _dayNightTimer.Tick += (s, e) =>
            {
                bool night = WeatherIcons.IsNightNow(_lastWeatherData);
                if (night != _lastNightState)
                {
                    _lastNightState = night;
                    if (_lastWeatherData != null)
                    {
                        UpdateWeather(_lastWeatherData);
                        if (_app != null && _app.Flyout != null && _app.Flyout.IsVisible) _app.Flyout.UpdateData(_lastWeatherData);
                    }
                }
            };
            _dayNightTimer.Start();

            Closed += delegate {
                if (_hWinEventHook != IntPtr.Zero)
                {
                    try { UnhookWinEvent(_hWinEventHook); } catch { }
                    _hWinEventHook = IntPtr.Zero;
                }
                if (_hTrayLocHook != IntPtr.Zero)
                {
                    try { UnhookWinEvent(_hTrayLocHook); } catch { }
                    _hTrayLocHook = IntPtr.Zero;
                }
                StopMenuMouseHook();
                RestoreTaskbar();
            };
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_LBUTTONUP = 0x0202;
            const int WM_RBUTTONUP = 0x0205;
            const int WM_TOGGLE_FLYOUT = 0x0465;

            if (msg == WM_TOGGLE_FLYOUT)
            {
                _app.ToggleFlyout((int)wParam);
                handled = true;
                return (IntPtr)1;
            }

            if (msg == WM_LBUTTONUP)
            {
                if (_app.IsContextMenuOpen)
                {
                    handled = false;
                    return IntPtr.Zero;
                }
                _app.ToggleFlyout(0);
                handled = false;
                return IntPtr.Zero;
            }
            if (msg == WM_RBUTTONUP)
            {
                Dispatcher.BeginInvoke(new Action(() => ShowContextMenu()));
                handled = true;
                return IntPtr.Zero;
            }
            if (msg == WM_SYSCOMMAND && (wParam.ToInt64() & 0xFFF0) == SC_MINIMIZE)
            {
                // Prevent minimization by "Show Desktop" (Win+D, corner button, etc.)
                handled = true;
                return IntPtr.Zero;
            }
            if (msg == WM_SHOWWINDOW && wParam == IntPtr.Zero)
            {
                // Prevent hiding by "Show Desktop" sweep
                handled = true;
                return IntPtr.Zero;
            }
            if (msg == WM_SIZE && wParam.ToInt64() == SIZE_MINIMIZED)
            {
                // Prevent state transition to minimized
                handled = true;
                return IntPtr.Zero;
            }
            if (msg == WM_WINDOWPOSCHANGING && lParam != IntPtr.Zero)
            {
                try
                {
                    var pos = (WINDOWPOS)Marshal.PtrToStructure(lParam, typeof(WINDOWPOS));
                    bool changed = false;
                    if (pos.x <= -30000 || pos.y <= -30000)
                    {
                        pos.flags |= SWP_NOMOVE;
                        changed = true;
                    }
                    if (!_isFullscreenHidden && (pos.flags & SWP_HIDEWINDOW) != 0)
                    {
                        pos.flags &= ~SWP_HIDEWINDOW;
                        pos.flags |= SWP_SHOWWINDOW;
                        changed = true;
                    }
                    // Prevent lowering in Z-order by "Show Desktop" (Win+D, corner button) or taskbar focus
                    if (!_isFullscreenHidden && (pos.flags & SWP_NOZORDER) == 0 && pos.hwndInsertAfter != HWND_TOPMOST && pos.hwndInsertAfter != IntPtr.Zero)
                    {
                        pos.hwndInsertAfter = HWND_TOPMOST;
                        changed = true;
                    }
                    if (changed)
                    {
                        Marshal.StructureToPtr(pos, lParam, false);
                    }
                }
                catch { }
            }
            if (msg == WM_WINDOWPOSCHANGED)
            {
                if (_isFullscreenHidden || _inPosFix) return IntPtr.Zero;
                try
                {
                    _inPosFix = true;
                    IntPtr hTray = FindWindow("Shell_TrayWnd", null);
                    if (IsBehindTray(hwnd, hTray))
                    {
                        SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
                    }
                    else if (lParam != IntPtr.Zero)
                    {
                        var pos = (WINDOWPOS)Marshal.PtrToStructure(lParam, typeof(WINDOWPOS));
                        if ((pos.flags & SWP_NOZORDER) == 0 && pos.hwndInsertAfter != HWND_TOPMOST && pos.hwndInsertAfter != IntPtr.Zero)
                        {
                            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
                        }
                    }
                }
                catch { }
                finally { _inPosFix = false; }
            }
            return IntPtr.Zero;
        }

        private void BuildUI()
        {
            Cursor = Cursors.Hand;

            var outerContainer = new Grid();
            outerContainer.Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
            outerContainer.Cursor = Cursors.Hand;
            outerContainer.HorizontalAlignment = HorizontalAlignment.Stretch;
            outerContainer.VerticalAlignment = VerticalAlignment.Stretch;

            _hoverBorder = new Border();
            _hoverBorder.HorizontalAlignment = HorizontalAlignment.Stretch;
            _hoverBorder.VerticalAlignment = VerticalAlignment.Stretch;
            _hoverBorder.Margin = new Thickness(0);
            _hoverBorder.Padding = new Thickness(6, 2, 8, 2);
            _hoverBorder.Cursor = Cursors.Hand;
            _hoverBorder.CornerRadius = new CornerRadius(5);
            _hoverBorder.Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));

            var stack = new StackPanel();
            stack.Orientation = Orientation.Horizontal;
            stack.VerticalAlignment = VerticalAlignment.Center;
            stack.Cursor = Cursors.Hand;

            _iconCanvas = new Canvas();
            _iconCanvas.Width = 24;
            _iconCanvas.Height = 24;
            _iconCanvas.VerticalAlignment = VerticalAlignment.Center;
            _iconCanvas.Cursor = Cursors.Hand;
            stack.Children.Add(_iconCanvas);

            var textStack = new StackPanel();
            textStack.Orientation = Orientation.Vertical;
            textStack.Margin = new Thickness(7, 0, 0, 0);
            textStack.VerticalAlignment = VerticalAlignment.Center;
            textStack.Cursor = Cursors.Hand;

            _txtTemp = new TextBlock();
            _txtTemp.Text = "...";
            _txtTemp.FontSize = 12;
            _txtTemp.FontWeight = FontWeights.SemiBold;
            _txtTemp.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            _txtTemp.TextTrimming = TextTrimming.CharacterEllipsis;
            _txtTemp.MaxWidth = 122;
            _txtTemp.Cursor = Cursors.Hand;

            _txtCond = new TextBlock();
            _txtCond.Text = "Загрузка...";
            _txtCond.FontSize = 10.5;
            _txtCond.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            _txtCond.TextTrimming = TextTrimming.CharacterEllipsis;
            _txtCond.MaxWidth = 122;
            _txtCond.Cursor = Cursors.Hand;

            textStack.Children.Add(HoverMarquee.Wrap(_txtTemp, false, 122));
            textStack.Children.Add(HoverMarquee.Wrap(_txtCond, false, 122));
            stack.Children.Add(textStack);

            _hoverBorder.Child = stack;
            outerContainer.Children.Add(_hoverBorder);
            Content = outerContainer;

            ApplyStyle();

            // Smooth, reliable hover across the entire widget
            MouseEnter += (s, e) => SetHover(true);
            MouseLeave += (s, e) => SetHover(false);
            MouseMove += (s, e) => { if (!_isHovered) SetHover(true); };

            outerContainer.MouseEnter += (s, e) => SetHover(true);
            outerContainer.MouseLeave += (s, e) =>
            {
                if (!IsMouseOver) SetHover(false);
            };
        }

        private void SetHover(bool hovered)
        {
            if (_isHovered == hovered) return;
            _isHovered = hovered;
            UpdateHoverVisual();
            HoverMarquee.SetHovered(_txtTemp, hovered);
            HoverMarquee.SetHovered(_txtCond, hovered);
        }

        private void UpdateHoverVisual()
        {
            if (_hoverBorder == null) return;
            if (_isHovered)
            {
                if (_currentIsLight)
                {
                    _hoverBorder.Background = new SolidColorBrush(Color.FromArgb(20, 0, 0, 0));
                }
                else
                {
                    _hoverBorder.Background = new SolidColorBrush(Color.FromArgb(25, 255, 255, 255));
                }
            }
            else
            {
                _hoverBorder.Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
            }
        }

        private void ShowContextMenu()
        {
            if (_app.Flyout != null && _app.Flyout.IsVisible)
            {
                _app.Flyout.Hide();
            }

            _app.IsContextMenuOpen = true;
            bool isLight = ThemeManager.IsTaskbarLight();
            var menu = new ContextMenu();
            _activeMenu = menu;
            menu.PlacementTarget = this;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
            menu.Resources = FluentTheme.GetMenuResources(isLight);
            menu.Closed += delegate {
                _app.IsContextMenuOpen = false;
                _activeMenu = null;
                StopMenuMouseHook();
            };

            var mRefresh = new MenuItem();
            mRefresh.Header = "🔄  Обновить погоду";
            mRefresh.Click += delegate { _app.FetchWeatherAsync(); };
            menu.Items.Add(mRefresh);

            menu.Items.Add(new Separator());

            // --- Weather Provider Submenu ---
            var mProviders = new MenuItem();
            string curProv = _app.Config.WeatherProvider ?? "Yandex";
            string provLabel = "Яндекс.Погода";
            if (string.Equals(curProv, "AccuWeather", StringComparison.OrdinalIgnoreCase)) provLabel = "AccuWeather";
            else if (string.Equals(curProv, "MailRu", StringComparison.OrdinalIgnoreCase)) provLabel = "Mail.ru";

            mProviders.Header = "🌐  Сервис погоды (" + provLabel + ")";

            var mProvYandex = new MenuItem();
            mProvYandex.Header = "Яндекс.Погода (рекомендуется)";
            mProvYandex.IsCheckable = true;
            mProvYandex.IsChecked = string.Equals(curProv, "Yandex", StringComparison.OrdinalIgnoreCase);
            mProvYandex.Click += delegate { _app.SetWeatherProvider("Yandex"); };
            mProviders.Items.Add(mProvYandex);

            var mProvAccu = new MenuItem();
            mProvAccu.Header = "AccuWeather (глобальный)";
            mProvAccu.IsCheckable = true;
            mProvAccu.IsChecked = string.Equals(curProv, "AccuWeather", StringComparison.OrdinalIgnoreCase);
            mProvAccu.Click += delegate { _app.SetWeatherProvider("AccuWeather"); };
            mProviders.Items.Add(mProvAccu);

            var mProvMail = new MenuItem();
            mProvMail.Header = "Погода Mail.ru";
            mProvMail.IsCheckable = true;
            mProvMail.IsChecked = string.Equals(curProv, "MailRu", StringComparison.OrdinalIgnoreCase);
            mProvMail.Click += delegate { _app.SetWeatherProvider("MailRu"); };
            mProviders.Items.Add(mProvMail);

            mProviders.Items.Add(new Separator());

            var mAccuKey = new MenuItem();
            mAccuKey.Header = "🔑  Ключ AccuWeather API...";
            mAccuKey.Click += delegate
            {
                var dlg = new AccuWeatherKeyDialog(_app);
                dlg.ShowDialog();
            };
            mProviders.Items.Add(mAccuKey);

            menu.Items.Add(mProviders);

            menu.Items.Add(new Separator());

            var mSearchCity = new MenuItem();
            mSearchCity.Header = "🔍  Выбрать другой город...";
            mSearchCity.FontWeight = FontWeights.SemiBold;
            mSearchCity.Click += delegate
            {
                var dlg = new CitySearchDialog(_app);
                dlg.ShowDialog();
            };
            menu.Items.Add(mSearchCity);

            // Recent cities (max 3)
            int cityCount = 0;
            foreach (var c in _app.Config.RecentCities)
            {
                if (cityCount >= 3) break;
                AddCityItem(menu, c);
                cityCount++;
            }

            menu.Items.Add(new Separator());

            // Refresh interval submenu
            var mIntervals = new MenuItem();
            mIntervals.Header = "⏱️  Интервал обновления (" + _app.Config.RefreshIntervalMinutes + " мин)";
            int[] standardIntervals = new int[] { 5, 10, 15, 30, 60, 120 };
            foreach (int min in standardIntervals)
            {
                int curr = min;
                string label = curr < 60 ? (curr + " минут") : (curr / 60 + " ч");
                if (curr == 15) label += " (стандарт)";
                var item = new MenuItem();
                item.Header = label;
                item.IsCheckable = true;
                item.IsChecked = (_app.Config.RefreshIntervalMinutes == curr);
                item.Click += delegate { _app.SetRefreshInterval(curr); };
                mIntervals.Items.Add(item);
            }
            mIntervals.Items.Add(new Separator());
            var mCustomInterval = new MenuItem();
            mCustomInterval.Header = "Свой интервал...";
            mCustomInterval.Click += delegate
            {
                var dlg = new IntervalDialog(_app);
                dlg.ShowDialog();
            };
            mIntervals.Items.Add(mCustomInterval);
            menu.Items.Add(mIntervals);

            menu.Items.Add(new Separator());

            var mAuto = new MenuItem();
            mAuto.Header = "🚀  Автозапуск с Windows";
            mAuto.IsCheckable = true;
            mAuto.IsChecked = _app.Config.AutoStart;
            mAuto.Click += delegate
            {
                _app.Config.AutoStart = !_app.Config.AutoStart;
                _app.SaveConfig();
            };
            menu.Items.Add(mAuto);

            // Taskbar position submenu
            var mAnchor = new MenuItem();
            string curAnchor = _app.Config.TaskbarAnchor ?? "Auto";
            string anchorLabel = string.Equals(curAnchor, "Right", StringComparison.OrdinalIgnoreCase) ? "Справа" :
                                 (string.Equals(curAnchor, "Left", StringComparison.OrdinalIgnoreCase) ? "Слева" : "Авто");
            mAnchor.Header = "📌  Положение на панели задач (" + anchorLabel + ")";
            var anchorOptions = new[]
            {
                new { Key = "Auto", Title = "Авто (по положению Пуска)" },
                new { Key = "Left", Title = "Закрепить слева" },
                new { Key = "Right", Title = "Закрепить справа (рядом с треем)" }
            };
            foreach (var opt in anchorOptions)
            {
                string optKey = opt.Key;
                var mOpt = new MenuItem();
                mOpt.Header = opt.Title;
                mOpt.IsCheckable = true;
                mOpt.IsChecked = string.Equals(curAnchor, optKey, StringComparison.OrdinalIgnoreCase);
                mOpt.Click += delegate
                {
                    _app.Config.TaskbarAnchor = optKey;
                    _app.SaveConfig();
                    UpdatePosition();
                    if (_app.Flyout != null && _app.Flyout.IsVisible)
                    {
                        _app.Flyout.PositionAbove(this);
                    }
                };
                mAnchor.Items.Add(mOpt);
            }
            menu.Items.Add(mAnchor);

            // Radar map location mode submenu
            var mRadarLoc = new MenuItem();
            string curRadarLoc = _app.Config.RadarLocationMode ?? "City";
            string radarLocLabel = string.Equals(curRadarLoc, "Geolocation", StringComparison.OrdinalIgnoreCase) ? "Геолокация" : "Город";
            mRadarLoc.Header = "🗺️  Карта осадков (" + radarLocLabel + ")";
            var radarLocOptions = new[]
            {
                new { Key = "City", Title = "Город (выбранный по умолчанию)" },
                new { Key = "Geolocation", Title = "Геолокация (текущее местоположение)" }
            };
            foreach (var opt in radarLocOptions)
            {
                string optKey = opt.Key;
                var mOpt = new MenuItem();
                mOpt.Header = opt.Title;
                mOpt.IsCheckable = true;
                mOpt.IsChecked = string.Equals(curRadarLoc, optKey, StringComparison.OrdinalIgnoreCase);
                mOpt.Click += delegate
                {
                    _app.Config.RadarLocationMode = optKey;
                    _app.SaveConfig();
                    if (_app.Flyout != null)
                    {
                        _app.Flyout.OnRadarLocationModeChanged();
                    }
                };
                mRadarLoc.Items.Add(mOpt);
            }
            menu.Items.Add(mRadarLoc);

            var mAlerts = new MenuItem();
            mAlerts.Header = "⚠️  Предупреждения о погоде";
            mAlerts.IsCheckable = true;
            mAlerts.IsChecked = _app.Config.ShowWeatherAlerts;
            mAlerts.Click += delegate
            {
                _app.Config.ShowWeatherAlerts = !_app.Config.ShowWeatherAlerts;
                if (_app.Config.ShowWeatherAlerts) _app.ResetDismissedAlert();
                _app.SaveConfig();
                if (_app.CurrentData != null)
                {
                    UpdateWeather(_app.CurrentData);
                    if (_app.Flyout != null && _app.Flyout.IsVisible)
                    {
                        _app.Flyout.UpdateData(_app.CurrentData);
                    }
                }
            };
            menu.Items.Add(mAlerts);

            var mThreats = new MenuItem();
            mThreats.Header = "🚨  Угроза БПЛА и баллистики";
            mThreats.IsCheckable = true;
            mThreats.IsChecked = _app.Config.ShowThreatAlerts;
            mThreats.Click += delegate
            {
                _app.Config.ShowThreatAlerts = !_app.Config.ShowThreatAlerts;
                if (_app.Config.ShowThreatAlerts) _app.ResetDismissedThreat();
                _app.SaveConfig();
                if (_app.CurrentData != null)
                {
                    UpdateWeather(_app.CurrentData);
                    if (_app.Flyout != null && _app.Flyout.IsVisible)
                    {
                        _app.Flyout.UpdateData(_app.CurrentData);
                    }
                }
            };
            menu.Items.Add(mThreats);

            menu.Items.Add(new Separator());

            var mDisableNative = new MenuItem();
            mDisableNative.Header = "⚙️  Скрыть штатный виджет Windows (принудительно)";
            mDisableNative.Click += delegate
            {
                var res = MessageBox.Show(
                    "Отключить встроенный виджет Windows 11 через групповую политику и перезапустить Проводник?\r\n\r\n(Потребуется подтвердить права администратора в окне UAC)",
                    "Скрыть штатный виджет Windows",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (res == MessageBoxResult.Yes)
                {
                    Program.ForceDisableNativeWidgetsAndRestartExplorer();
                }
            };
            menu.Items.Add(mDisableNative);

            var mTaskbarSettings = new MenuItem();
            mTaskbarSettings.Header = "🛠️  Параметры панели задач (выключить вручную)";
            mTaskbarSettings.Click += delegate
            {
                try
                {
                    Process.Start(new ProcessStartInfo("ms-settings:taskbar") { UseShellExecute = true });
                }
                catch { }
            };
            menu.Items.Add(mTaskbarSettings);

            var mCheckUpdates = new MenuItem();
            if (_app.UpdateAvailable && !string.IsNullOrEmpty(_app.AvailableUpdateVersion))
            {
                var updHeader = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                updHeader.Children.Add(new System.Windows.Shapes.Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = new SolidColorBrush(Color.FromRgb(239, 68, 68)),
                    Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
                updHeader.Children.Add(new TextBlock
                {
                    Text = "Доступно обновление",
                    FontWeight = FontWeights.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0)
                });
                var pill = new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(0, 120, 215)),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(6, 1, 6, 1),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = "v" + _app.AvailableUpdateVersion,
                        Foreground = Brushes.White,
                        FontSize = 10.5,
                        FontWeight = FontWeights.Bold
                    }
                };
                updHeader.Children.Add(pill);
                mCheckUpdates.Header = updHeader;
            }
            else
            {
                mCheckUpdates.Header = "⬇️  Проверить обновления (v" + Program.AppVersion + ")...";
            }
            mCheckUpdates.Click += delegate
            {
                var dlg = new UpdateDialog(_app);
                dlg.ShowDialog();
            };
            menu.Items.Add(mCheckUpdates);

            menu.Items.Add(new Separator());

            var mExit = new MenuItem();
            mExit.Header = "❌  Закрыть виджет";
            mExit.Click += delegate { 
                RestoreTaskbar();
                Application.Current.Shutdown(); 
            };
            menu.Items.Add(mExit);

            StartMenuMouseHook();
            menu.IsOpen = true;
        }

        private void AddCityItem(ContextMenu menu, string name)
        {
            var item = new MenuItem();
            item.Header = "📍  " + name;
            item.IsCheckable = true;
            item.IsChecked = string.Equals(_app.Config.City, name, StringComparison.OrdinalIgnoreCase);
            item.Click += delegate
            {
                string disp, slug;
                double lat, lon;
                CityResolver.ResolveCity(name, out disp, out slug, out lat, out lon);
                _app.SetCity(disp, slug, lat, lon);
            };
            menu.Items.Add(item);
        }

        private WeatherAlert GetActiveTaskbarAlert(WeatherData data)
        {
            if (data == null) return null;
            bool w = _app.ShouldShowAlertOnTaskbar(data);
            bool t = _app.ShouldShowThreatOnTaskbar(data);
            if (w && t) return _showThreatTurn ? data.Threat : data.Alert;
            if (t) return data.Threat;
            if (w) return data.Alert;
            return null;
        }

        private WeatherAlert GetTaskbarIconAlert(WeatherData data)
        {
            if (data == null || _app == null || _app.Config == null) return null;
            WeatherAlert bannerAlert = GetActiveTaskbarAlert(data);
            if (bannerAlert != null) return bannerAlert;

            bool w = _app.Config.ShowWeatherAlerts && data.Alert != null;
            bool t = _app.Config.ShowThreatAlerts && data.Threat != null;
            if (w && t) return _showThreatTurn ? data.Threat : data.Alert;
            if (t) return data.Threat;
            if (w) return data.Alert;
            return null;
        }

        public void UpdateWeather(WeatherData data)
        {
            _lastWeatherData = data;
            WeatherAlert activeAlert = GetActiveTaskbarAlert(data);
            if (activeAlert != null)
            {
                _txtTemp.Text = activeAlert.Title;
                _txtCond.Text = activeAlert.Subtitle;
            }
            else if (data != null)
            {
                _txtTemp.Text = data.Temp;
                _txtCond.Text = data.Condition;
            }
            ApplyStyle();
        }

        public void ShowError(string msg)
        {
            _txtCond.Text = msg;
        }

        private void ApplyStyle()
        {
            if (_hoverBorder == null) return;
            bool isLight = ThemeManager.IsTaskbarLight();
            _currentIsLight = isLight;

            _hoverBorder.BorderThickness = new Thickness(0);
            _hoverBorder.BorderBrush = Brushes.Transparent;
            _hoverBorder.CornerRadius = new CornerRadius(5);
            _hoverBorder.Effect = null;

            UpdateHoverVisual();

            if (isLight)
            {
                _txtTemp.Foreground = new SolidColorBrush(Color.FromRgb(24, 24, 24));
                _txtCond.Foreground = new SolidColorBrush(Color.FromRgb(80, 80, 80));
            }
            else
            {
                _txtTemp.Foreground = Brushes.White;
                _txtCond.Foreground = new SolidColorBrush(Color.FromArgb(215, 255, 255, 255));
            }

            WeatherAlert iconAlert = GetTaskbarIconAlert(_lastWeatherData);
            if (_iconCanvas != null)
            {
                if (iconAlert != null)
                {
                    WeatherIcons.DrawAlertIcon(_iconCanvas, iconAlert.Category, iconAlert.Severity, 24);
                }
                else
                {
                    string icon = _lastWeatherData != null ? WeatherIcons.GetDisplayIconType(_lastWeatherData) : "partly_cloudy";
                    WeatherIcons.DrawIcon(_iconCanvas, icon, 24, isLight);
                }
            }

            if (iconAlert != null)
            {
                var tipBorder = new Border();
                tipBorder.Background = new SolidColorBrush(isLight ? Color.FromRgb(242, 242, 242) : Color.FromRgb(44, 44, 44));
                tipBorder.BorderBrush = new SolidColorBrush(isLight ? Color.FromRgb(210, 210, 210) : Color.FromRgb(75, 75, 75));
                tipBorder.BorderThickness = new Thickness(1);
                tipBorder.CornerRadius = new CornerRadius(6);
                tipBorder.Padding = new Thickness(10, 6, 10, 6);

                var tipStack = new StackPanel();
                var tipMain = new TextBlock();
                tipMain.Text = iconAlert.Title + "  " + iconAlert.Subtitle;
                tipMain.FontSize = 12;
                tipMain.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
                tipMain.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White;
                tipStack.Children.Add(tipMain);

                if (!string.IsNullOrEmpty(iconAlert.Description))
                {
                    var tipSub = new TextBlock();
                    tipSub.Text = iconAlert.Description + "  •  Сейчас: " + _lastWeatherData.Temp;
                    tipSub.FontSize = 10.5;
                    tipSub.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
                    tipSub.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(95, 95, 95)) : new SolidColorBrush(Color.FromRgb(185, 185, 185));
                    tipSub.Margin = new Thickness(0, 2, 0, 0);
                    tipStack.Children.Add(tipSub);
                }
                tipBorder.Child = tipStack;

                var tip = new ToolTip();
                tip.Content = tipBorder;
                tip.Background = Brushes.Transparent;
                tip.BorderThickness = new Thickness(0);
                tip.Padding = new Thickness(0);
                tip.HasDropShadow = true;
                tip.PlacementTarget = _hoverBorder;
                tip.Placement = System.Windows.Controls.Primitives.PlacementMode.Top;
                tip.VerticalOffset = -4;
                ToolTipService.SetInitialShowDelay(_hoverBorder, 200);
                ToolTipService.SetShowDuration(_hoverBorder, 10000);
                _hoverBorder.ToolTip = tip;
            }
            else
            {
                _hoverBorder.ToolTip = null;
            }
        }

        public void UpdatePosition()
        {
            bool isLight = ThemeManager.IsTaskbarLight();
            if (isLight != _currentIsLight)
            {
                _currentIsLight = isLight;
                ApplyStyle();
            }

            IntPtr hTray = FindWindow("Shell_TrayWnd", null);
            int trayTop = 0;
            int trayHeight = 48;
            if (hTray != IntPtr.Zero)
            {
                RECT r;
                GetWindowRect(hTray, out r);
                trayTop = r.Top;
                trayHeight = r.Bottom - r.Top;
            }
            else
            {
                trayTop = (int)SystemParameters.PrimaryScreenHeight - 48;
            }

            double dpiX = 1.0;
            double dpiY = 1.0;
            var source = PresentationSource.FromVisual(this);
            if (source != null && source.CompositionTarget != null)
            {
                dpiX = source.CompositionTarget.TransformToDevice.M11;
                dpiY = source.CompositionTarget.TransformToDevice.M22;
            }

            bool alignRight = false;
            string anchor = (_app != null && _app.Config != null && !string.IsNullOrEmpty(_app.Config.TaskbarAnchor))
                ? _app.Config.TaskbarAnchor : "Auto";
            if (string.Equals(anchor, "Right", StringComparison.OrdinalIgnoreCase))
                alignRight = true;
            else if (string.Equals(anchor, "Left", StringComparison.OrdinalIgnoreCase))
                alignRight = false;
            else
                alignRight = (GetTaskbarAlignment() == 0);

            int targetLeft = 12;
            if (alignRight)
            {
                bool placed = false;
                if (hTray != IntPtr.Zero)
                {
                    IntPtr hNotify = FindWindowEx(hTray, IntPtr.Zero, "TrayNotifyWnd", null);
                    if (hNotify != IntPtr.Zero)
                    {
                        RECT nr;
                        GetWindowRect(hNotify, out nr);
                        if (nr.Right > nr.Left)
                        {
                            targetLeft = (int)((nr.Left / dpiX) - Width - 12);
                            placed = true;
                        }
                    }
                }
                if (!placed)
                {
                    targetLeft = (int)(SystemParameters.PrimaryScreenWidth - Width - 12);
                }
            }

            int targetTop = trayTop + (trayHeight - (int)(Height * dpiY)) / 2;

            if (Double.IsNaN(Left) || Math.Abs(Left - targetLeft) > 1 || Double.IsNaN(Top) || Math.Abs(Top - (targetTop / dpiY)) > 1)
            {
                Left = targetLeft;
                Top = targetTop / dpiY;
            }

            var helper = new System.Windows.Interop.WindowInteropHelper(this);
            if (helper.Handle != IntPtr.Zero)
            {
                bool justRestoredFromFs = false;
                bool isFs = IsFullscreenActive(helper.Handle);
                if (isFs)
                {
                    if (!_isFullscreenHidden)
                    {
                        _isFullscreenHidden = true;
                        _app.CloseFlyout();
                        RestoreWin10TaskbarSpace(hTray);
                        SetWindowPos(helper.Handle, IntPtr.Zero, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_HIDEWINDOW);
                    }
                    return;
                }
                else
                {
                    if (_isFullscreenHidden)
                    {
                        _isFullscreenHidden = false;
                        justRestoredFromFs = true;
                    }
                }

                if (hTray != IntPtr.Zero && hTray != _lastOwnerTray)
                {
                    SetWindowLongPtr(helper.Handle, GWLP_HWNDPARENT, hTray);
                    _lastOwnerTray = hTray;
                    try
                    {
                        var tb = (ITaskbarList)new CTaskbarList();
                        tb.HrInit();
                        tb.DeleteTab(helper.Handle);
                    }
                    catch { }
                }

                RECT curR;
                GetWindowRect(helper.Handle, out curR);
                int targetX = (int)(targetLeft * dpiX);
                int targetY = targetTop;
                int targetW = (int)(Width * dpiX);
                int targetH = (int)(Height * dpiY);

                bool needsShow = justRestoredFromFs || !IsWindowVisible(helper.Handle) || WindowState != WindowState.Normal || !IsVisible || IsIconic(helper.Handle);
                if (needsShow)
                {
                    if (WindowState != WindowState.Normal) WindowState = WindowState.Normal;
                    if (!IsVisible) Show();
                }

                int curExStyle = GetWindowLong(helper.Handle, GWL_EXSTYLE);
                bool isTopmost = (curExStyle & WS_EX_TOPMOST) != 0;
                bool needsTopmostFix = !isTopmost;

                bool isBehindTray = IsBehindTray(helper.Handle, hTray);

                bool posChanged = curR.Left != targetX || curR.Top != targetY || (curR.Right - curR.Left) != targetW || (curR.Bottom - curR.Top) != targetH;

                if (_isHovered && !IsMouseOver)
                {
                    SetHover(false);
                }

                if (needsShow || needsTopmostFix || isBehindTray || posChanged)
                {
                    SetWindowPos(helper.Handle, HWND_TOPMOST, targetX, targetY, targetW, targetH, SWP_SHOWWINDOW | SWP_NOACTIVATE);
                }

                if (alignRight && IsWindows10())
                {
                    ReserveWin10TaskbarSpace(hTray, targetX);
                }
                else if (_win10RebarReserved)
                {
                    RestoreWin10TaskbarSpace(hTray);
                }
            }
        }

        private static int GetTaskbarAlignment()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced"))
                {
                    if (key != null)
                    {
                        var val = key.GetValue("TaskbarAl");
                        if (val is int) return (int)val;
                    }
                }
                using (var verKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (verKey != null)
                    {
                        var bStr = verKey.GetValue("CurrentBuildNumber") as string;
                        int build;
                        if (int.TryParse(bStr, out build) && build > 0 && build < 22000)
                        {
                            return 0; // Windows 10: Start is always on the left
                        }
                    }
                }
            }
            catch { }
            return 1;
        }

        public void RestoreTaskbar()
        {
            try
            {
                IntPtr hTray = FindWindow("Shell_TrayWnd", null);
                RestoreWin10TaskbarSpace(hTray);
                if (hTray != IntPtr.Zero)
                {
                    SetWindowRgn(hTray, IntPtr.Zero, true);
                }
            }
            catch { }
        }
    }
    public class FlyoutWindow : Window
    {
        private Program _app;
        private int _currentPage = 0; // 0 = Forecast, 1 = Radar
        private static double _realGeoLat = 0;
        private static double _realGeoLon = 0;
        private static double _realGeoAcc = 500;
        private static bool _geoFetchStarted = false;

        // Root & Container elements
        private Border _mainBorder;

        // Navigation elements
        private Button _tabForecast;
        private Button _tabRadar;
        private Grid _pageForecast;
        private Grid _pageRadar;

        private Button _btnSearch;
        private Button _btnInterval;
        private Button _btnRefresh;
        private Button _btnUpdate;
        private Button _btnClose;

        // Page 1 Forecast elements
        private TextBlock _txtCity;
        private TextBlock _txtDate;
        private Border _alertBanner;
        private Canvas _alertIcon;
        private TextBlock _txtAlertTitle;
        private TextBlock _txtAlertDesc;
        private Border _threatBanner;
        private Canvas _threatIcon;
        private TextBlock _txtThreatTitle;
        private TextBlock _txtThreatDesc;
        private Canvas _heroIcon;
        private TextBlock _txtHeroTemp;
        private TextBlock _txtHeroCond;
        private TextBlock _txtHeroFeels;
        private Border _tileHum;
        private Border _tilePress;
        private Border _tileSun;
        private Border _tileSet;
        private TextBlock _lblHumTitle;
        private TextBlock _lblPressTitle;
        private TextBlock _lblSunTitle;
        private TextBlock _lblSetTitle;
        private TextBlock _txtHumidity;
        private TextBlock _txtPressure;
        private TextBlock _txtSunrise;
        private TextBlock _txtSunset;
        private TextBlock _lblDailyTitle;
        private StackPanel _dailyPanel;

        // Page 2 Radar elements
        private static Microsoft.Web.WebView2.Core.CoreWebView2Environment _sharedWebViewEnv = null;
        private Border _headCard;
        private TextBlock _txtRadarCity;
        private TextBlock _txtRadarStatus;
        private Grid _mapGrid;
        private Microsoft.Web.WebView2.Wpf.WebView2 _webView;
        private TextBlock _lblMapLoading;
        private Border _radarContainer;
        private string _lastRadarUrl = "";
        private string _currentCity = "";
        private WeatherData _lastData = null;

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_SHOWWINDOW = 0x0040;

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWCP_ROUND = 2;

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        private LowLevelMouseProc _mouseProc;
        private IntPtr _mouseHook = IntPtr.Zero;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int x; public int y; }

        public const int WH_MOUSE_LL = 14;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_NCLBUTTONDOWN = 0x00A1;
        public const int WM_NCRBUTTONDOWN = 0x00A4;

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        public DateTime LastOpenTime = DateTime.MinValue;

        public void StartMouseHook()
        {
            if (_mouseHook == IntPtr.Zero)
            {
                try
                {
                    _mouseProc = MouseHookCallback;
                    using (var curProcess = Process.GetCurrentProcess())
                    using (var curModule = curProcess.MainModule)
                    {
                        _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, GetModuleHandle(curModule.ModuleName), 0);
                    }
                }
                catch { }
            }
        }

        public void StopMouseHook()
        {
            if (_mouseHook != IntPtr.Zero)
            {
                try
                {
                    UnhookWindowsHookEx(_mouseHook);
                    _mouseHook = IntPtr.Zero;
                }
                catch { }
            }
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (wParam == (IntPtr)WM_LBUTTONDOWN || wParam == (IntPtr)WM_RBUTTONDOWN || wParam == (IntPtr)WM_NCLBUTTONDOWN || wParam == (IntPtr)WM_NCRBUTTONDOWN))
            {
                try
                {
                    var hookStruct = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
                    int px = hookStruct.pt.x;
                    int py = hookStruct.pt.y;

                    RECT flyoutRect;
                    var flyoutHelper = new System.Windows.Interop.WindowInteropHelper(this);
                    bool insideFlyout = false;
                    if (flyoutHelper.Handle != IntPtr.Zero && GetWindowRect(flyoutHelper.Handle, out flyoutRect))
                    {
                        if (px >= flyoutRect.Left && px <= flyoutRect.Right && py >= flyoutRect.Top && py <= flyoutRect.Bottom)
                        {
                            insideFlyout = true;
                        }
                    }

                    bool insideWidget = false;
                    if (_app != null && _app.TaskbarWindow != null)
                    {
                        var tbHelper = new System.Windows.Interop.WindowInteropHelper(_app.TaskbarWindow);
                        RECT tbRect;
                        if (tbHelper.Handle != IntPtr.Zero && GetWindowRect(tbHelper.Handle, out tbRect))
                        {
                            if (px >= tbRect.Left && px <= tbRect.Right && py >= tbRect.Top && py <= tbRect.Bottom)
                            {
                                insideWidget = true;
                            }
                        }
                    }

                    bool insideMenu = _app != null && _app.IsContextMenuOpen;

                    if (!insideFlyout && !insideWidget && !insideMenu)
                    {
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            Hide();
                        }));
                    }
                }
                catch { }
            }
            return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property == Window.VisibilityProperty)
            {
                if (Visibility == Visibility.Visible)
                {
                    StartMouseHook();
                    if (_currentPage == 1)
                    {
                        LoadRadarMap();
                    }
                }
                else
                {
                    StopMouseHook();
                    if (_currentPage == 1)
                    {
                        CleanupRadar();
                    }
                }
            }
        }

        public FlyoutWindow(Program app)
        {
            _app = app;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = false;
            Background = new SolidColorBrush(Color.FromRgb(32, 32, 32));
            ShowInTaskbar = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            Width = 370;
            Height = 530;

            try
            {
                string icoPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
                if (File.Exists(icoPath))
                {
                    Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri(icoPath));
                }
            }
            catch { }

            BuildUI();
            EnsureRealLocationAsync();

            Deactivated += delegate
            {
                if ((DateTime.UtcNow - LastOpenTime).TotalMilliseconds > 350)
                {
                    var helper = new System.Windows.Interop.WindowInteropHelper(this);
                    if (helper.Handle != IntPtr.Zero)
                    {
                        POINT curPt;
                        if (GetCursorPos(out curPt))
                        {
                            RECT flyoutRect;
                            if (GetWindowRect(helper.Handle, out flyoutRect))
                            {
                                if (curPt.x >= flyoutRect.Left && curPt.x <= flyoutRect.Right &&
                                    curPt.y >= flyoutRect.Top && curPt.y <= flyoutRect.Bottom)
                                {
                                    return; // Cursor is inside flyout!
                                }
                            }
                        }
                    }

                    uint fgPid = 0;
                    IntPtr fg = IntPtr.Zero;
                    try
                    {
                        fg = GetForegroundWindow();
                        if (fg != IntPtr.Zero)
                        {
                            GetWindowThreadProcessId(fg, out fgPid);
                            uint myPid = (uint)Process.GetCurrentProcess().Id;
                            if (fgPid == myPid)
                            {
                                return; // Focus inside our app
                            }

                            using (var p = Process.GetProcessById((int)fgPid))
                            {
                                if (p.ProcessName.IndexOf("msedge", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    p.ProcessName.IndexOf("webview2", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    p.ProcessName.IndexOf("RuWeather", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    return; // WebView2 process
                                }
                            }
                        }
                    }
                    catch { }

                    Program.Log(string.Format("Flyout Deactivated: hiding. fg={0}, fgPid={1}", fg, fgPid));
                    Hide();
                }
            };

            Closed += delegate
            {
                StopMouseHook();
            };

            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    Hide();
                }
                else if (e.Key == Key.Left)
                {
                    SetPage(0);
                }
                else if (e.Key == Key.Right)
                {
                    SetPage(1);
                }
            };
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            try
            {
                var helper = new System.Windows.Interop.WindowInteropHelper(this);
                if (helper.Handle != IntPtr.Zero)
                {
                    int val = DWMWCP_ROUND;
                    DwmSetWindowAttribute(helper.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref val, sizeof(int));
                }
            }
            catch { }
        }

        private void BuildUI()
        {
            _mainBorder = new Border();
            _mainBorder.CornerRadius = new CornerRadius(8);
            _mainBorder.Background = new SolidColorBrush(Color.FromRgb(32, 32, 32));
            _mainBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255));
            _mainBorder.BorderThickness = new Thickness(1);
            _mainBorder.Padding = new Thickness(14);

            var rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // 0: Top Nav bar
            rootGrid.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(1, GridUnitType.Star) }); // 1: Content Pages

            // --- 0. Top Navigation Bar with Tabs & Action Buttons ---
            var navGrid = new Grid();
            navGrid.Margin = new Thickness(0, 0, 0, 10);
            navGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            navGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

            // Tab Switcher
            var tabStack = new StackPanel();
            tabStack.Orientation = Orientation.Horizontal;

            _tabForecast = CreateTabButton("☀️ Прогноз", true);
            _tabForecast.Click += delegate { SetPage(0); };
            tabStack.Children.Add(_tabForecast);

            _tabRadar = CreateTabButton("🌧️ Карта осадков", false);
            _tabRadar.Margin = new Thickness(6, 0, 0, 0);
            _tabRadar.Click += delegate { SetPage(1); };
            tabStack.Children.Add(_tabRadar);

            Grid.SetColumn(tabStack, 0);
            navGrid.Children.Add(tabStack);

            // Action Buttons
            var btnStack = new StackPanel();
            btnStack.Orientation = Orientation.Horizontal;

            _btnSearch = CreateIconButton("🔍", "Выбрать город");
            _btnSearch.Click += delegate
            {
                var dlg = new CitySearchDialog(_app);
                dlg.ShowDialog();
            };
            btnStack.Children.Add(_btnSearch);

            _btnInterval = CreateIconButton("⏱️", "Интервал обновления");
            _btnInterval.Click += delegate
            {
                var dlg = new IntervalDialog(_app);
                dlg.ShowDialog();
            };
            btnStack.Children.Add(_btnInterval);

            _btnRefresh = CreateIconButton("🔄", "Обновить погоду");
            _btnRefresh.Click += delegate { _app.FetchWeatherAsync(); };
            btnStack.Children.Add(_btnRefresh);

            _btnUpdate = CreateIconButton("", "Доступно обновление");
            var updBtnGrid = new Grid { Width = 22, Height = 22 };
            updBtnGrid.Children.Add(new TextBlock
            {
                Text = "⬇",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            updBtnGrid.Children.Add(new System.Windows.Shapes.Ellipse
            {
                Width = 7,
                Height = 7,
                Fill = new SolidColorBrush(Color.FromRgb(239, 68, 68)),
                Stroke = Brushes.White,
                StrokeThickness = 1,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 1, 1, 0)
            });
            _btnUpdate.Content = updBtnGrid;
            _btnUpdate.Visibility = Visibility.Collapsed;
            _btnUpdate.Click += delegate
            {
                var dlg = new UpdateDialog(_app);
                dlg.ShowDialog();
            };
            btnStack.Children.Add(_btnUpdate);

            _btnClose = CreateIconButton("✕", "Закрыть (Esc)");
            _btnClose.Click += delegate { Hide(); };
            btnStack.Children.Add(_btnClose);

            Grid.SetColumn(btnStack, 1);
            navGrid.Children.Add(btnStack);

            Grid.SetRow(navGrid, 0);
            rootGrid.Children.Add(navGrid);

            // --- 1. Pages Container ---
            var pagesGrid = new Grid();
            Grid.SetRow(pagesGrid, 1);

            // PAGE 1: Forecast
            BuildForecastPage();
            pagesGrid.Children.Add(_pageForecast);

            // PAGE 2: Radar
            BuildRadarPage();
            pagesGrid.Children.Add(_pageRadar);

            rootGrid.Children.Add(pagesGrid);

            _mainBorder.Child = rootGrid;
            Content = _mainBorder;

            ApplyTheme();
            UpdateUpdateBadge();
            SetPage(0);
        }

        private Button CreateTabButton(string text, bool isActive)
        {
            var btn = new Button();
            btn.Content = text;
            btn.FontSize = 11.5;
            btn.FontWeight = FontWeights.SemiBold;
            btn.Padding = new Thickness(10, 5, 10, 5);
            btn.BorderThickness = new Thickness(1);
            btn.Cursor = Cursors.Hand;
            UpdateTabStyle(btn, isActive);
            return btn;
        }

        private void UpdateTabStyle(Button btn, bool isActive)
        {
            if (btn == null) return;
            bool isLight = ThemeManager.IsAppLight();
            if (isActive)
            {
                if (isLight)
                {
                    btn.Background = new SolidColorBrush(Color.FromArgb(40, 0, 103, 192));
                    btn.Foreground = new SolidColorBrush(Color.FromRgb(0, 103, 192));
                    btn.BorderBrush = new SolidColorBrush(Color.FromArgb(90, 0, 103, 192));
                }
                else
                {
                    btn.Background = new SolidColorBrush(Color.FromArgb(50, 0, 120, 215));
                    btn.Foreground = new SolidColorBrush(Color.FromRgb(76, 194, 255));
                    btn.BorderBrush = new SolidColorBrush(Color.FromArgb(120, 0, 120, 215));
                }
            }
            else
            {
                if (isLight)
                {
                    btn.Background = new SolidColorBrush(Color.FromArgb(15, 0, 0, 0));
                    btn.Foreground = new SolidColorBrush(Color.FromRgb(80, 80, 80));
                    btn.BorderBrush = new SolidColorBrush(Color.FromArgb(25, 0, 0, 0));
                }
                else
                {
                    btn.Background = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255));
                    btn.Foreground = new SolidColorBrush(Color.FromRgb(180, 180, 180));
                    btn.BorderBrush = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255));
                }
            }
        }

        private Button CreateIconButton(string icon, string tooltip)
        {
            var btn = new Button();
            btn.Content = icon;
            btn.FontSize = 12;
            btn.Width = 26;
            btn.Height = 26;
            btn.Margin = new Thickness(4, 0, 0, 0);
            btn.BorderThickness = new Thickness(1);
            btn.Cursor = Cursors.Hand;
            btn.ToolTip = tooltip;
            ApplyIconButtonTheme(btn, ThemeManager.IsAppLight());
            return btn;
        }

        private void ApplyIconButtonTheme(Button btn, bool isLight)
        {
            if (btn == null) return;
            if (isLight)
            {
                btn.Background = new SolidColorBrush(Color.FromArgb(15, 0, 0, 0));
                btn.Foreground = new SolidColorBrush(Color.FromRgb(30, 30, 30));
                btn.BorderBrush = new SolidColorBrush(Color.FromArgb(30, 0, 0, 0));
            }
            else
            {
                btn.Background = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255));
                btn.Foreground = Brushes.White;
                btn.BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));
            }
        }

        public void SetPage(int page)
        {
            _currentPage = page;
            UpdateTabStyle(_tabForecast, page == 0);
            UpdateTabStyle(_tabRadar, page == 1);
            if (page == 0)
            {
                _pageForecast.Visibility = Visibility.Visible;
                _pageRadar.Visibility = Visibility.Collapsed;
                CleanupRadar();
            }
            else
            {
                _pageForecast.Visibility = Visibility.Collapsed;
                _pageRadar.Visibility = Visibility.Visible;
                if (IsVisible)
                {
                    LoadRadarMap();
                }
            }
        }

        private void CleanupRadar()
        {
            try
            {
                if (_webView != null)
                {
                    if (_mapGrid != null) _mapGrid.Children.Remove(_webView);
                    _webView.Dispose();
                    _webView = null;
                }
                _lastRadarUrl = "";
                if (_lblMapLoading != null)
                {
                    _lblMapLoading.Text = "⏳  Загрузка Яндекс.Радара...";
                    _lblMapLoading.Visibility = Visibility.Visible;
                }
            }
            catch { }
        }

        private void BuildForecastPage()
        {
            _pageForecast = new Grid();
            _pageForecast.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // Header info
            _pageForecast.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // Hero
            _pageForecast.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // Metrics
            _pageForecast.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // Daily Title
            _pageForecast.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(1, GridUnitType.Star) }); // Daily Cards

            // 1. City + Date
            var cityStack = new StackPanel();
            cityStack.Margin = new Thickness(0, 0, 0, 6);
            _txtCity = new TextBlock();
            _txtCity.Text = "Санкт-Петербург";
            _txtCity.FontSize = 16;
            _txtCity.FontWeight = FontWeights.Bold;
            _txtCity.Foreground = Brushes.White;
            _txtCity.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            _txtCity.Cursor = Cursors.Hand;
            _txtCity.ToolTip = "Нажмите для смены города";
            _txtCity.PreviewMouseLeftButtonDown += delegate
            {
                var dlg = new CitySearchDialog(_app);
                dlg.ShowDialog();
            };

            _txtDate = new TextBlock();
            _txtDate.Text = "Загрузка...";
            _txtDate.FontSize = 11;
            _txtDate.Foreground = new SolidColorBrush(Color.FromRgb(160, 160, 160));
            _txtDate.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            _txtDate.Margin = new Thickness(0, 2, 0, 0);

            cityStack.Children.Add(_txtCity);
            cityStack.Children.Add(_txtDate);

            _alertBanner = new Border();
            _alertBanner.CornerRadius = new CornerRadius(6);
            _alertBanner.Padding = new Thickness(9, 6, 9, 6);
            _alertBanner.Margin = new Thickness(0, 6, 0, 0);
            _alertBanner.BorderThickness = new Thickness(1);
            _alertBanner.Visibility = Visibility.Collapsed;

            var alertGrid = new Grid();
            alertGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            alertGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _alertIcon = new Canvas { Width = 20, Height = 20, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            Grid.SetColumn(_alertIcon, 0);
            alertGrid.Children.Add(_alertIcon);

            var alertTextStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _txtAlertTitle = new TextBlock
            {
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _txtAlertDesc = new TextBlock
            {
                FontSize = 10.5,
                FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 1, 0, 0)
            };
            alertTextStack.Children.Add(_txtAlertTitle);
            alertTextStack.Children.Add(_txtAlertDesc);
            Grid.SetColumn(alertTextStack, 1);
            alertGrid.Children.Add(alertTextStack);

            _alertBanner.Child = alertGrid;

            _threatBanner = new Border();
            _threatBanner.CornerRadius = new CornerRadius(6);
            _threatBanner.Padding = new Thickness(9, 6, 9, 6);
            _threatBanner.Margin = new Thickness(0, 6, 0, 0);
            _threatBanner.BorderThickness = new Thickness(1);
            _threatBanner.Visibility = Visibility.Collapsed;

            var threatGrid = new Grid();
            threatGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            threatGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _threatIcon = new Canvas { Width = 20, Height = 20, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            Grid.SetColumn(_threatIcon, 0);
            threatGrid.Children.Add(_threatIcon);

            var threatTextStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _txtThreatTitle = new TextBlock
            {
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _txtThreatDesc = new TextBlock
            {
                FontSize = 10.5,
                FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 1, 0, 0)
            };
            threatTextStack.Children.Add(_txtThreatTitle);
            threatTextStack.Children.Add(_txtThreatDesc);
            Grid.SetColumn(threatTextStack, 1);
            threatGrid.Children.Add(threatTextStack);

            _threatBanner.Child = threatGrid;
            cityStack.Children.Add(_threatBanner);
            cityStack.Children.Add(_alertBanner);

            Grid.SetRow(cityStack, 0);
            _pageForecast.Children.Add(cityStack);

            // 2. Hero Card
            var heroGrid = new Grid();
            heroGrid.Margin = new Thickness(0, 6, 0, 8);
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });

            _heroIcon = new Canvas();
            _heroIcon.Width = 52;
            _heroIcon.Height = 52;
            _heroIcon.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(_heroIcon, 0);
            heroGrid.Children.Add(_heroIcon);

            var heroTextStack = new StackPanel();
            heroTextStack.Margin = new Thickness(12, 0, 0, 0);
            heroTextStack.VerticalAlignment = VerticalAlignment.Center;

            var tempRow = new Grid();
            tempRow.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
            tempRow.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });

            _txtHeroTemp = new TextBlock();
            _txtHeroTemp.Text = "0°";
            _txtHeroTemp.FontSize = 32;
            _txtHeroTemp.FontWeight = FontWeights.Bold;
            _txtHeroTemp.Foreground = Brushes.White;
            _txtHeroTemp.FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI");

            _txtHeroCond = new TextBlock();
            _txtHeroCond.Text = "Переменная облачность";
            _txtHeroCond.FontSize = 13;
            _txtHeroCond.FontWeight = FontWeights.SemiBold;
            _txtHeroCond.Foreground = Brushes.White;
            _txtHeroCond.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            _txtHeroCond.Margin = new Thickness(10, 10, 0, 0);
            _txtHeroCond.VerticalAlignment = VerticalAlignment.Center;

            Grid.SetColumn(_txtHeroTemp, 0);
            tempRow.Children.Add(_txtHeroTemp);
            var heroCondWrap = HoverMarquee.Wrap(_txtHeroCond, true);
            Grid.SetColumn(heroCondWrap, 1);
            tempRow.Children.Add(heroCondWrap);

            _txtHeroFeels = new TextBlock();
            _txtHeroFeels.Text = "Ощущается как -3°";
            _txtHeroFeels.FontSize = 11;
            _txtHeroFeels.Foreground = new SolidColorBrush(Color.FromRgb(180, 180, 180));
            _txtHeroFeels.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");

            heroTextStack.Children.Add(tempRow);
            heroTextStack.Children.Add(_txtHeroFeels);
            Grid.SetColumn(heroTextStack, 1);
            heroGrid.Children.Add(heroTextStack);

            Grid.SetRow(heroGrid, 1);
            _pageForecast.Children.Add(heroGrid);

            // 3. Metrics (4 Cards in 2x2 grid: Humidity, Pressure, Sunrise, Sunset)
            var metricsGrid = new Grid();
            metricsGrid.Margin = new Thickness(0, 0, 0, 8);
            metricsGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            metricsGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            metricsGrid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            metricsGrid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });

            _txtHumidity = new TextBlock();
            _txtPressure = new TextBlock();
            _txtSunrise = new TextBlock();
            _txtSunset = new TextBlock();

            _tileHum = MakeMetricTile("💧 Влажность", _txtHumidity, out _lblHumTitle);
            _tilePress = MakeMetricTile("🌡️ Давление", _txtPressure, out _lblPressTitle);
            _tileSun = MakeMetricTile("🌅 Восход", _txtSunrise, out _lblSunTitle);
            _tileSet = MakeMetricTile("🌇 Закат", _txtSunset, out _lblSetTitle);

            Grid.SetRow(_tileHum, 0); Grid.SetColumn(_tileHum, 0);
            Grid.SetRow(_tilePress, 0); Grid.SetColumn(_tilePress, 1);
            Grid.SetRow(_tileSun, 1); Grid.SetColumn(_tileSun, 0);
            Grid.SetRow(_tileSet, 1); Grid.SetColumn(_tileSet, 1);

            metricsGrid.Children.Add(_tileHum);
            metricsGrid.Children.Add(_tilePress);
            metricsGrid.Children.Add(_tileSun);
            metricsGrid.Children.Add(_tileSet);

            Grid.SetRow(metricsGrid, 2);
            _pageForecast.Children.Add(metricsGrid);

            // 4. Daily Title
            _lblDailyTitle = new TextBlock();
            _lblDailyTitle.Text = "ПРОГНОЗ НА 5 ДНЕЙ";
            _lblDailyTitle.FontSize = 10;
            _lblDailyTitle.FontWeight = FontWeights.Bold;
            _lblDailyTitle.Foreground = new SolidColorBrush(Color.FromRgb(150, 150, 150));
            _lblDailyTitle.Margin = new Thickness(0, 0, 0, 6);
            Grid.SetRow(_lblDailyTitle, 3);
            _pageForecast.Children.Add(_lblDailyTitle);

            // 5. Daily Cards
            _dailyPanel = new StackPanel();
            _dailyPanel.Orientation = Orientation.Vertical;
            Grid.SetRow(_dailyPanel, 4);
            _pageForecast.Children.Add(_dailyPanel);
        }

        private void BuildRadarPage()
        {
            _pageRadar = new Grid();
            _pageRadar.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // 0: Header card
            _pageRadar.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(1, GridUnitType.Star) }); // 1: WebView2
            _pageRadar.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // 2: Open in browser button

            // 1. Radar Header Card
            _headCard = new Border();
            _headCard.Background = new SolidColorBrush(Color.FromRgb(40, 40, 40));
            _headCard.BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));
            _headCard.BorderThickness = new Thickness(1);
            _headCard.CornerRadius = new CornerRadius(6);
            _headCard.Padding = new Thickness(10, 7, 10, 7);
            _headCard.Margin = new Thickness(0, 0, 0, 8);

            var headStack = new StackPanel();
            _txtRadarCity = new TextBlock();
            _txtRadarCity.Text = "📍 " + _app.Config.City;
            _txtRadarCity.FontSize = 13;
            _txtRadarCity.FontWeight = FontWeights.Bold;
            _txtRadarCity.Foreground = Brushes.White;

            _txtRadarStatus = new TextBlock();
            _txtRadarStatus.Text = "🌧️ Перемещайте карту мышью • Колёсико — масштаб";
            _txtRadarStatus.FontSize = 11;
            _txtRadarStatus.Foreground = new SolidColorBrush(Color.FromRgb(76, 194, 255));
            _txtRadarStatus.Margin = new Thickness(0, 2, 0, 0);

            headStack.Children.Add(HoverMarquee.Wrap(_txtRadarCity, true));
            headStack.Children.Add(HoverMarquee.Wrap(_txtRadarStatus, true));
            _headCard.Child = headStack;
            Grid.SetRow(_headCard, 0);
            _pageRadar.Children.Add(_headCard);

            // 2. WebView2 Container
            _radarContainer = new Border();
            _radarContainer.Background = new SolidColorBrush(Color.FromRgb(24, 24, 24));
            _radarContainer.BorderBrush = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255));
            _radarContainer.BorderThickness = new Thickness(1);
            _radarContainer.CornerRadius = new CornerRadius(6);
            _radarContainer.ClipToBounds = true;
            _radarContainer.Margin = new Thickness(0, 0, 0, 8);

            _mapGrid = new Grid();

            _lblMapLoading = new TextBlock();
            _lblMapLoading.Text = "⏳  Загрузка Яндекс.Радара...";
            _lblMapLoading.FontSize = 12;
            _lblMapLoading.Foreground = new SolidColorBrush(Color.FromRgb(170, 170, 170));
            _lblMapLoading.HorizontalAlignment = HorizontalAlignment.Center;
            _lblMapLoading.VerticalAlignment = VerticalAlignment.Center;
            _lblMapLoading.IsHitTestVisible = false;
            _mapGrid.Children.Add(_lblMapLoading);

            _radarContainer.Child = _mapGrid;
            Grid.SetRow(_radarContainer, 1);
            _pageRadar.Children.Add(_radarContainer);

            // 3. Open in Browser Button (Fluent Design)
            var btnYandex = new Button();
            btnYandex.Content = "🌐  Открыть полную карту в Яндекс.Погоде ↗";
            btnYandex.FontSize = 12;
            btnYandex.FontWeight = FontWeights.SemiBold;
            btnYandex.Height = 36;
            btnYandex.Cursor = Cursors.Hand;
            btnYandex.Margin = new Thickness(0, 6, 0, 0);

            var btnTemplate = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            borderFactory.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(255, 204, 0)));
            borderFactory.SetValue(Border.PaddingProperty, new Thickness(10, 6, 10, 6));

            var contentFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            contentFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            contentFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            contentFactory.SetValue(TextBlock.ForegroundProperty, Brushes.Black);

            borderFactory.AppendChild(contentFactory);
            btnTemplate.VisualTree = borderFactory;

            var triggerHover = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
            triggerHover.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(255, 218, 50))));
            btnTemplate.Triggers.Add(triggerHover);

            btnYandex.Template = btnTemplate;
            btnYandex.Click += delegate
            {
                try
                {
                    bool useGeo = IsRadarGeolocationMode();
                    bool hasRealGeo = (_realGeoLat != 0 && _realGeoLon != 0);
                    double mapLat = (useGeo && hasRealGeo) ? _realGeoLat : _app.Config.Lat;
                    double mapLon = (useGeo && hasRealGeo) ? _realGeoLon : _app.Config.Lon;
                    string url = string.Format(CultureInfo.InvariantCulture, "https://yandex.ru/pogoda/ru/maps/nowcast?lat={0:F4}&lon={1:F4}", mapLat, mapLon);
                    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                }
                catch { }
            };
            Grid.SetRow(btnYandex, 2);
            _pageRadar.Children.Add(btnYandex);
        }

        private bool IsRadarGeolocationMode()
        {
            return _app != null && _app.Config != null &&
                   string.Equals(_app.Config.RadarLocationMode, "Geolocation", StringComparison.OrdinalIgnoreCase);
        }

        public void OnRadarLocationModeChanged()
        {
            _lastRadarUrl = "";
            if (IsRadarGeolocationMode())
            {
                EnsureRealLocationAsync();
            }
            if (IsVisible && _currentPage == 1)
            {
                LoadRadarMap();
            }
        }

        private void PushRealLocationToWebView()
        {
            Dispatcher.BeginInvoke(new Action(async () =>
            {
                try
                {
                    if (_webView != null && _webView.CoreWebView2 != null && _realGeoLat != 0 && _realGeoLon != 0)
                    {
                        string js = string.Format(CultureInfo.InvariantCulture,
                            "window.__realLat = {0:F6}; window.__realLon = {1:F6}; window.__realAcc = {2:F0};",
                            _realGeoLat, _realGeoLon, _realGeoAcc);
                        await _webView.CoreWebView2.ExecuteScriptAsync(js);
                    }
                    if (IsRadarGeolocationMode() && IsVisible && _currentPage == 1)
                    {
                        LoadRadarMap();
                    }
                }
                catch { }
            }));
        }

        private void EnsureRealLocationAsync()
        {
            if (_geoFetchStarted || (_realGeoLat != 0 && _realGeoLon != 0)) return;
            _geoFetchStarted = true;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                // 1. Try Windows Location Service (accurate to street/district via Wi-Fi / sensors)
                try
                {
                    using (var watcher = new System.Device.Location.GeoCoordinateWatcher(System.Device.Location.GeoPositionAccuracy.High))
                    {
                        watcher.Start();
                        for (int i = 0; i < 30; i++)
                        {
                            System.Threading.Thread.Sleep(200);
                            var loc = watcher.Position.Location;
                            if (loc != null && !loc.IsUnknown && loc.Latitude != 0 && loc.Longitude != 0)
                            {
                                _realGeoLat = loc.Latitude;
                                _realGeoLon = loc.Longitude;
                                _realGeoAcc = loc.HorizontalAccuracy > 0 ? loc.HorizontalAccuracy : 300;
                                Program.Log(string.Format(CultureInfo.InvariantCulture, "GeoCoordinateWatcher found: {0:F6}, {1:F6} (acc={2:F0}m)", _realGeoLat, _realGeoLon, _realGeoAcc));
                                watcher.Stop();
                                PushRealLocationToWebView();
                                return;
                            }
                        }
                        watcher.Stop();
                    }
                }
                catch (Exception ex)
                {
                    Program.Log("GeoCoordinateWatcher err: " + ex.Message);
                }

                // 2. Fallback to IP geolocation if Windows Location is disabled or unavailable
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                    string[] urls = new string[]
                    {
                        "https://ipwho.is/?fields=success,latitude,longitude",
                        "https://ipapi.co/json/"
                    };
                    foreach (string u in urls)
                    {
                        try
                        {
                            var req = (HttpWebRequest)WebRequest.Create(u);
                            req.Timeout = 4000;
                            req.UserAgent = "RuWeatherWidget/1.4";
                            using (var resp = (HttpWebResponse)req.GetResponse())
                            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                            {
                                string json = sr.ReadToEnd();
                                var mLat = System.Text.RegularExpressions.Regex.Match(json, "\"latitude\"\\s*:\\s*([0-9\\.\\-]+)");
                                var mLon = System.Text.RegularExpressions.Regex.Match(json, "\"longitude\"\\s*:\\s*([0-9\\.\\-]+)");
                                if (mLat.Success && mLon.Success)
                                {
                                    double lat, lon;
                                    if (double.TryParse(mLat.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out lat) &&
                                        double.TryParse(mLon.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out lon) &&
                                        lat != 0 && lon != 0)
                                    {
                                        _realGeoLat = lat;
                                        _realGeoLon = lon;
                                        _realGeoAcc = 2000;
                                        PushRealLocationToWebView();
                                        return;
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                }
                catch { }
                if (_realGeoLat == 0 && _realGeoLon == 0)
                {
                    _geoFetchStarted = false;
                }
            });
        }

        public void LoadRadarMap()
        {
            if (!IsVisible) return;
            EnsureRealLocationAsync();

            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(async () =>
            {
                try
                {
                    if (!IsVisible || _currentPage != 1) return;

                    bool useGeo = IsRadarGeolocationMode();
                    bool hasRealGeo = (_realGeoLat != 0 && _realGeoLon != 0);
                    double mapLat = (useGeo && hasRealGeo) ? _realGeoLat : _app.Config.Lat;
                    double mapLon = (useGeo && hasRealGeo) ? _realGeoLon : _app.Config.Lon;
                    int mapZoom = (useGeo && hasRealGeo) ? 10 : 9;

                    if (_txtRadarCity != null)
                    {
                        if (useGeo)
                        {
                            _txtRadarCity.Text = hasRealGeo
                                ? "📍 Текущее местоположение" + string.Format(CultureInfo.InvariantCulture, " ({0:F2}°, {1:F2}°)", mapLat, mapLon)
                                : "📍 " + _app.Config.City + " (определение геолокации...)";
                        }
                        else
                        {
                            _txtRadarCity.Text = "📍 " + _app.Config.City + string.Format(CultureInfo.InvariantCulture, " ({0:F2}°, {1:F2}°)", mapLat, mapLon);
                        }
                    }

                    string url = string.Format(CultureInfo.InvariantCulture,
                        "https://yandex.ru/pogoda/ru/maps/nowcast?lat={0:F4}&lon={1:F4}&ll={1:F4}_{0:F4}&z={2}",
                        mapLat, mapLon, mapZoom);

                    if (_lblMapLoading != null)
                    {
                        _lblMapLoading.Text = "⏳  Загрузка Яндекс.Радара...";
                        _lblMapLoading.Visibility = Visibility.Visible;
                    }

                    if (_sharedWebViewEnv == null)
                    {
                        string localData = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RuWeatherWidget", "WebView2Data");
                        if (!System.IO.Directory.Exists(localData)) System.IO.Directory.CreateDirectory(localData);
                        _sharedWebViewEnv = await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null, localData);
                    }

                    if (_webView == null && _mapGrid != null)
                    {
                        var wv = new Microsoft.Web.WebView2.Wpf.WebView2();
                        wv.HorizontalAlignment = HorizontalAlignment.Stretch;
                        wv.VerticalAlignment = VerticalAlignment.Stretch;
                        _webView = wv;
                        _mapGrid.Children.Insert(0, wv);
                        _mapGrid.UpdateLayout();
                        UpdateLayout();

                        if (!wv.IsLoaded)
                        {
                            var tcs = new System.Threading.Tasks.TaskCompletionSource<bool>();
                            RoutedEventHandler onLoaded = null;
                            onLoaded = (sLoaded, eLoaded) =>
                            {
                                wv.Loaded -= onLoaded;
                                tcs.TrySetResult(true);
                            };
                            wv.Loaded += onLoaded;
                            await tcs.Task;
                        }

                        var prop = typeof(System.Windows.Interop.HwndHost).GetProperty("Handle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                        IntPtr h = prop != null ? (IntPtr)prop.GetValue(wv, null) : IntPtr.Zero;
                        Program.Log("LoadRadarMap: wv.Handle=" + h + ", IsLoaded=" + wv.IsLoaded + ", ActualW=" + wv.ActualWidth + ", ActualH=" + wv.ActualHeight + ", mapGrid.ActualW=" + _mapGrid.ActualWidth + ", mapGrid.ActualH=" + _mapGrid.ActualHeight + ", IsVisible=" + IsVisible);

                        await wv.EnsureCoreWebView2Async(_sharedWebViewEnv);

                        wv.CoreWebView2.Settings.IsStatusBarEnabled = false;
                        wv.CoreWebView2.Settings.AreDevToolsEnabled = false;

                        wv.CoreWebView2.PermissionRequested += (sender, args) =>
                        {
                            if (args.PermissionKind == Microsoft.Web.WebView2.Core.CoreWebView2PermissionKind.Geolocation)
                            {
                                args.State = Microsoft.Web.WebView2.Core.CoreWebView2PermissionState.Allow;
                            }
                        };

                        wv.CoreWebView2.NavigationStarting += (sender, args) =>
                        {
                            try
                            {
                                string targetUri = args.Uri.ToLowerInvariant();
                                if (targetUri.StartsWith("about:blank") ||
                                    (targetUri.Contains("yandex.") && targetUri.Contains("/maps")))
                                {
                                    return;
                                }
                                args.Cancel = true;
                            }
                            catch { }
                        };

                        wv.CoreWebView2.NewWindowRequested += (sender, args) =>
                        {
                            args.Handled = true;
                        };

                        // Anti-ad CSS injection & hybrid geolocation polyfill
                        string adBlockScript = @"
(function() {
    window.__widgetLat = " + _app.Config.Lat.ToString("F4", CultureInfo.InvariantCulture) + @";
    window.__widgetLon = " + _app.Config.Lon.ToString("F4", CultureInfo.InvariantCulture) + @";
    window.__realLat = " + (_realGeoLat != 0 ? _realGeoLat.ToString("F6", CultureInfo.InvariantCulture) : "0") + @";
    window.__realLon = " + (_realGeoLon != 0 ? _realGeoLon.ToString("F6", CultureInfo.InvariantCulture) : "0") + @";
    window.__realAcc = " + (_realGeoAcc > 0 ? _realGeoAcc.ToString("F0", CultureInfo.InvariantCulture) : "500") + @";

    if (navigator.geolocation) {
        var origGet = navigator.geolocation.getCurrentPosition.bind(navigator.geolocation);
        function resolveGeo(success, error, options) {
            var done = false;
            function sendFallback() {
                if (done) return;
                done = true;
                var lat = (window.__realLat && window.__realLat !== 0) ? window.__realLat : window.__widgetLat;
                var lon = (window.__realLon && window.__realLon !== 0) ? window.__realLon : window.__widgetLon;
                var acc = (window.__realAcc && window.__realAcc > 0) ? window.__realAcc : 500;
                if (success) {
                    success({
                        coords: {
                            latitude: lat,
                            longitude: lon,
                            accuracy: acc,
                            altitude: null,
                            altitudeAccuracy: null,
                            heading: null,
                            speed: null
                        },
                        timestamp: Date.now()
                    });
                }
            }
            if (window.__realLat && window.__realLat !== 0) {
                setTimeout(sendFallback, 40);
                return;
            }
            var timer = setTimeout(sendFallback, 2500);
            try {
                origGet(
                    function(pos) {
                        if (done) return;
                        done = true;
                        clearTimeout(timer);
                        if (success) success(pos);
                    },
                    function() {
                        clearTimeout(timer);
                        sendFallback();
                    },
                    { enableHighAccuracy: false, timeout: 2400, maximumAge: 60000 }
                );
            } catch (e) {
                clearTimeout(timer);
                sendFallback();
            }
        }
        navigator.geolocation.getCurrentPosition = resolveGeo;
        navigator.geolocation.watchPosition = function(success, error, options) {
            resolveGeo(success, error, options);
            return Math.floor(Math.random() * 10000) + 1;
        };
    }

    var css = '[class*=""AppLogo""],[class*=""serviceLogo""],[class*=""rootLogo""],[class*=""service-logo""],[class*=""LayersSettings_""],[class*=""EntryButton_""],[class*=""AppMapsAdvert""],[class*=""AdvertTop""],[class*=""AppMapsAdvertTop""],[class*=""advert""],[class*=""Advert""],[class*=""Banner""],[class*=""banner""],[class*=""yandex_rtb""],[id*=""yandex_rtb""],[class*=""yap-R-""],[class*=""yap-layout""],iframe[src*=""an.yandex.ru""],iframe[src*=""yabs.yandex.ru""],[class*=""Poll""],[class*=""poll""],[class*=""Feedback""],[class*=""feedback""],[class*=""Rating""],[class*=""rating""],[class*=""Nps""],[class*=""nps""],[class*=""speechBubble""],[class*=""toast""],[class*=""Toast""] { display: none !important; height: 0 !important; min-height: 0 !important; max-height: 0 !important; padding: 0 !important; margin: 0 !important; opacity: 0 !important; pointer-events: none !important; visibility: hidden !important; }';
    
    function injectStyle() {
        var target = document.head || document.documentElement;
        if (!target) return;
        if (document.getElementById('ru-weather-custom-css')) return;
        var s = document.createElement('style');
        s.id = 'ru-weather-custom-css';
        s.type = 'text/css';
        s.appendChild(document.createTextNode(css));
        target.appendChild(s);
    }
    injectStyle();
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', injectStyle);
    }
    var obs = new MutationObserver(injectStyle);
    obs.observe(document.documentElement || document.body, { childList: true, subtree: true });
})();";
                        await wv.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(adBlockScript);

                        wv.NavigationCompleted += async (s, e) =>
                        {
                            if (_lblMapLoading != null) _lblMapLoading.Visibility = Visibility.Collapsed;
                            try
                            {
                                if (_realGeoLat != 0 && _realGeoLon != 0 && _webView != null && _webView.CoreWebView2 != null)
                                {
                                    string js = string.Format(CultureInfo.InvariantCulture,
                                        "window.__realLat = {0:F6}; window.__realLon = {1:F6};", _realGeoLat, _realGeoLon);
                                    await _webView.CoreWebView2.ExecuteScriptAsync(js);
                                }
                            }
                            catch { }
                        };
                    }

                    if (_webView != null && _lastRadarUrl != url)
                    {
                        _lastRadarUrl = url;
                        if (_lblMapLoading != null) _lblMapLoading.Visibility = Visibility.Visible;
                        _webView.Source = new Uri(url);
                    }
                }
                catch (Exception ex)
                {
                    Program.Log("LoadRadarMap error: " + ex);
                    if (_lblMapLoading != null) _lblMapLoading.Text = "Ошибка загрузки: " + ex.Message;
                }
            }));
        }

        private Border MakeMetricTile(string label, TextBlock valBlock, out TextBlock lblBlock)
        {
            var b = new Border();
            b.CornerRadius = new CornerRadius(6);
            b.Padding = new Thickness(10, 6, 10, 6);
            b.Margin = new Thickness(3);

            var sp = new StackPanel();
            lblBlock = new TextBlock();
            lblBlock.Text = label;
            lblBlock.FontSize = 10.5;
            lblBlock.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");

            valBlock.FontSize = 13;
            valBlock.FontWeight = FontWeights.SemiBold;
            valBlock.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
            valBlock.Margin = new Thickness(0, 1, 0, 0);

            sp.Children.Add(lblBlock);
            sp.Children.Add(valBlock);
            b.Child = sp;
            return b;
        }

        private void ApplyTileTheme(Border tile, TextBlock lbl, TextBlock val, bool isLight)
        {
            if (tile == null) return;
            if (isLight)
            {
                tile.Background = Brushes.White;
                tile.BorderBrush = new SolidColorBrush(Color.FromRgb(225, 225, 225));
                tile.BorderThickness = new Thickness(1);
                if (lbl != null) lbl.Foreground = new SolidColorBrush(Color.FromRgb(110, 110, 110));
                if (val != null) val.Foreground = new SolidColorBrush(Color.FromRgb(24, 24, 24));
            }
            else
            {
                tile.Background = new SolidColorBrush(Color.FromRgb(42, 42, 42));
                tile.BorderBrush = Brushes.Transparent;
                tile.BorderThickness = new Thickness(0);
                if (lbl != null) lbl.Foreground = new SolidColorBrush(Color.FromRgb(160, 160, 160));
                if (val != null) val.Foreground = Brushes.White;
            }
        }

        public void ApplyTheme()
        {
            bool isLight = ThemeManager.IsAppLight();
            if (isLight)
            {
                Background = new SolidColorBrush(Color.FromRgb(245, 245, 245));
                if (_mainBorder != null)
                {
                    _mainBorder.Background = new SolidColorBrush(Color.FromRgb(245, 245, 245));
                    _mainBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(215, 215, 215));
                }
                if (_txtCity != null) _txtCity.Foreground = new SolidColorBrush(Color.FromRgb(24, 24, 24));
                if (_txtDate != null) _txtDate.Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100));
                if (_txtHeroTemp != null) _txtHeroTemp.Foreground = new SolidColorBrush(Color.FromRgb(24, 24, 24));
                if (_txtHeroCond != null) _txtHeroCond.Foreground = new SolidColorBrush(Color.FromRgb(30, 30, 30));
                if (_txtHeroFeels != null) _txtHeroFeels.Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100));
                if (_lblDailyTitle != null) _lblDailyTitle.Foreground = new SolidColorBrush(Color.FromRgb(110, 110, 110));

                ApplyTileTheme(_tileHum, _lblHumTitle, _txtHumidity, true);
                ApplyTileTheme(_tilePress, _lblPressTitle, _txtPressure, true);
                ApplyTileTheme(_tileSun, _lblSunTitle, _txtSunrise, true);
                ApplyTileTheme(_tileSet, _lblSetTitle, _txtSunset, true);

                if (_headCard != null)
                {
                    _headCard.Background = Brushes.White;
                    _headCard.BorderBrush = new SolidColorBrush(Color.FromRgb(220, 220, 220));
                }
                if (_txtRadarCity != null) _txtRadarCity.Foreground = new SolidColorBrush(Color.FromRgb(24, 24, 24));
                if (_radarContainer != null) _radarContainer.BorderBrush = new SolidColorBrush(Color.FromRgb(215, 215, 215));

                ApplyIconButtonTheme(_btnSearch, true);
                ApplyIconButtonTheme(_btnInterval, true);
                ApplyIconButtonTheme(_btnRefresh, true);
                ApplyIconButtonTheme(_btnUpdate, true);
                ApplyIconButtonTheme(_btnClose, true);
            }
            else
            {
                Background = new SolidColorBrush(Color.FromRgb(32, 32, 32));
                if (_mainBorder != null)
                {
                    _mainBorder.Background = new SolidColorBrush(Color.FromRgb(32, 32, 32));
                    _mainBorder.BorderBrush = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255));
                }
                if (_txtCity != null) _txtCity.Foreground = Brushes.White;
                if (_txtDate != null) _txtDate.Foreground = new SolidColorBrush(Color.FromRgb(160, 160, 160));
                if (_txtHeroTemp != null) _txtHeroTemp.Foreground = Brushes.White;
                if (_txtHeroCond != null) _txtHeroCond.Foreground = Brushes.White;
                if (_txtHeroFeels != null) _txtHeroFeels.Foreground = new SolidColorBrush(Color.FromRgb(180, 180, 180));
                if (_lblDailyTitle != null) _lblDailyTitle.Foreground = new SolidColorBrush(Color.FromRgb(150, 150, 150));

                ApplyTileTheme(_tileHum, _lblHumTitle, _txtHumidity, false);
                ApplyTileTheme(_tilePress, _lblPressTitle, _txtPressure, false);
                ApplyTileTheme(_tileSun, _lblSunTitle, _txtSunrise, false);
                ApplyTileTheme(_tileSet, _lblSetTitle, _txtSunset, false);

                if (_headCard != null)
                {
                    _headCard.Background = new SolidColorBrush(Color.FromRgb(40, 40, 40));
                    _headCard.BorderBrush = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));
                }
                if (_txtRadarCity != null) _txtRadarCity.Foreground = Brushes.White;
                if (_radarContainer != null) _radarContainer.BorderBrush = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255));

                ApplyIconButtonTheme(_btnSearch, false);
                ApplyIconButtonTheme(_btnInterval, false);
                ApplyIconButtonTheme(_btnRefresh, false);
                ApplyIconButtonTheme(_btnUpdate, false);
                ApplyIconButtonTheme(_btnClose, false);
            }

            UpdateTabStyle(_tabForecast, _currentPage == 0);
            UpdateTabStyle(_tabRadar, _currentPage == 1);
        }

        public void UpdateUpdateBadge()
        {
            if (_btnUpdate == null) return;
            if (_app != null && _app.UpdateAvailable && !string.IsNullOrEmpty(_app.AvailableUpdateVersion))
            {
                _btnUpdate.ToolTip = "Доступно обновление v" + _app.AvailableUpdateVersion + " — нажмите для установки";
                _btnUpdate.Visibility = Visibility.Visible;
            }
            else
            {
                _btnUpdate.Visibility = Visibility.Collapsed;
            }
        }

        public void UpdateData(WeatherData d)
        {
            _lastData = d;
            if (_currentCity != d.City)
            {
                _currentCity = d.City;
                if (_currentPage == 1 && IsVisible) LoadRadarMap();
            }

            _txtCity.Text = "📍 " + d.City;
            _txtDate.Text = d.DateText + (string.IsNullOrEmpty(d.ProviderName) ? "" : "  •  " + d.ProviderName);
            _txtHeroTemp.Text = d.Temp.Replace("C", "");
            _txtHeroCond.Text = d.Condition;
            _txtHeroFeels.Text = "Ощущается как " + d.FeelsLike;

            _txtHumidity.Text = d.Humidity;
            _txtPressure.Text = d.Pressure;
            _txtSunrise.Text = string.IsNullOrEmpty(d.Sunrise) ? "--:--" : d.Sunrise;
            _txtSunset.Text = string.IsNullOrEmpty(d.Sunset) ? "--:--" : d.Sunset;

            _txtRadarCity.Text = "📍 " + d.City + " (" + d.Lat.ToString("F2", CultureInfo.InvariantCulture) + "°, " + d.Lon.ToString("F2", CultureInfo.InvariantCulture) + "°)";
            if (d.Condition.ToLower().Contains("дожд") || d.Condition.ToLower().Contains("снег") || d.Condition.ToLower().Contains("осадк") || d.Condition.ToLower().Contains("гроз"))
            {
                _txtRadarStatus.Text = "🌧️ В регионе наблюдаются осадки: " + d.Condition;
                _txtRadarStatus.Foreground = new SolidColorBrush(Color.FromRgb(255, 185, 0));
            }
            else
            {
                _txtRadarStatus.Text = "☀️ Осадков в данный момент не наблюдается";
                _txtRadarStatus.Foreground = new SolidColorBrush(Color.FromRgb(76, 194, 255));
            }

            bool isLight = ThemeManager.IsAppLight();
            WeatherIcons.DrawIcon(_heroIcon, WeatherIcons.GetDisplayIconType(d), 52, isLight);

            bool showWeatherAlert = _app.Config.ShowWeatherAlerts && d.Alert != null;
            bool showThreatAlert = _app.Config.ShowThreatAlerts && d.Threat != null;

            if (_threatBanner != null)
            {
                if (showThreatAlert)
                {
                    Color accent = Color.FromRgb(232, 17, 35);
                    _threatBanner.Background = new SolidColorBrush(Color.FromArgb((byte)(isLight ? 35 : 48), accent.R, accent.G, accent.B));
                    _threatBanner.BorderBrush = new SolidColorBrush(Color.FromArgb(160, accent.R, accent.G, accent.B));
                    WeatherIcons.DrawAlertIcon(_threatIcon, d.Threat.Category, d.Threat.Severity, 20);
                    _txtThreatTitle.Text = d.Threat.Title + (string.IsNullOrEmpty(d.Threat.Subtitle) ? "" : "  •  " + d.Threat.Subtitle);
                    _txtThreatTitle.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White;
                    _txtThreatDesc.Text = d.Threat.Description;
                    _txtThreatDesc.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(70, 70, 70)) : new SolidColorBrush(Color.FromRgb(225, 225, 225));
                    _txtThreatDesc.Visibility = string.IsNullOrEmpty(d.Threat.Description) ? Visibility.Collapsed : Visibility.Visible;
                    _threatBanner.Visibility = Visibility.Visible;
                }
                else
                {
                    _threatBanner.Visibility = Visibility.Collapsed;
                }
            }

            if (_alertBanner != null)
            {
                if (showWeatherAlert)
                {
                    Color accent = d.Alert.Severity >= 3 ? Color.FromRgb(232, 17, 35)
                                 : (d.Alert.Severity == 2 ? Color.FromRgb(255, 140, 0) : Color.FromRgb(255, 200, 0));
                    _alertBanner.Background = new SolidColorBrush(Color.FromArgb((byte)(isLight ? 35 : 42), accent.R, accent.G, accent.B));
                    _alertBanner.BorderBrush = new SolidColorBrush(Color.FromArgb(140, accent.R, accent.G, accent.B));
                    WeatherIcons.DrawAlertIcon(_alertIcon, d.Alert.Category, d.Alert.Severity, 20);
                    _txtAlertTitle.Text = d.Alert.Title + (string.IsNullOrEmpty(d.Alert.Subtitle) ? "" : "  •  " + d.Alert.Subtitle);
                    _txtAlertTitle.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White;
                    _txtAlertDesc.Text = d.Alert.Description;
                    _txtAlertDesc.Foreground = isLight ? new SolidColorBrush(Color.FromRgb(70, 70, 70)) : new SolidColorBrush(Color.FromRgb(220, 220, 220));
                    _txtAlertDesc.Visibility = string.IsNullOrEmpty(d.Alert.Description) ? Visibility.Collapsed : Visibility.Visible;
                    _alertBanner.Visibility = Visibility.Visible;
                }
                else
                {
                    _alertBanner.Visibility = Visibility.Collapsed;
                }
            }

            double targetH = (showWeatherAlert && showThreatAlert) ? 590 : 530;
            if (Math.Abs(Height - targetH) > 1)
            {
                Height = targetH;
            }

            _dailyPanel.Children.Clear();
            foreach (var dp in d.Daily)
            {
                var db = new Border();
                db.CornerRadius = new CornerRadius(6);
                if (isLight)
                {
                    db.Background = Brushes.White;
                    db.BorderBrush = new SolidColorBrush(Color.FromRgb(225, 225, 225));
                    db.BorderThickness = new Thickness(1);
                }
                else
                {
                    db.Background = new SolidColorBrush(Color.FromRgb(38, 38, 38));
                    db.BorderThickness = new Thickness(0);
                }
                db.Padding = new Thickness(10, 5, 10, 5);
                db.Margin = new Thickness(0, 0, 0, 4);

                var dg = new Grid();
                dg.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(78) });
                dg.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(28) });
                dg.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
                dg.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

                var dDay = new TextBlock() {
                    Text = dp.DayName,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var dIcon = new Canvas() { Width = 18, Height = 18, VerticalAlignment = VerticalAlignment.Center };
                WeatherIcons.DrawIcon(dIcon, dp.IconType, 18, isLight);

                var dCond = new TextBlock() {
                    Text = dp.Condition,
                    FontSize = 11,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(100, 100, 100)) : new SolidColorBrush(Color.FromRgb(180, 180, 180)),
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(6, 0, 8, 0)
                };
                var dTemp = new TextBlock() {
                    Text = dp.TempMinMax,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Right
                };

                var dDayWrap = HoverMarquee.Wrap(dDay, true);
                var dCondWrap = HoverMarquee.Wrap(dCond, true);

                Grid.SetColumn(dDayWrap, 0);
                Grid.SetColumn(dIcon, 1);
                Grid.SetColumn(dCondWrap, 2);
                Grid.SetColumn(dTemp, 3);

                dg.Children.Add(dDayWrap);
                dg.Children.Add(dIcon);
                dg.Children.Add(dCondWrap);
                dg.Children.Add(dTemp);

                db.Child = dg;
                _dailyPanel.Children.Add(db);
            }

            if (_currentPage == 1 && IsVisible)
            {
                LoadRadarMap();
            }
        }

        public void PositionAbove(TaskbarWidgetWindow taskbarWin)
        {
            ApplyTheme();
            if (_lastData != null)
            {
                UpdateData(_lastData);
            }

            double dpiX = 1.0;
            double dpiY = 1.0;
            var source = PresentationSource.FromVisual(this);
            if (source != null && source.CompositionTarget != null)
            {
                dpiX = source.CompositionTarget.TransformToDevice.M11;
                dpiY = source.CompositionTarget.TransformToDevice.M22;
            }

            double screenWidth = SystemParameters.PrimaryScreenWidth;
            double targetLeft = taskbarWin.Left;
            if (targetLeft + Width > screenWidth - 12)
            {
                targetLeft = taskbarWin.Left + taskbarWin.Width - Width;
            }
            if (targetLeft + Width > screenWidth - 12) targetLeft = screenWidth - Width - 12;
            if (targetLeft < 12) targetLeft = 12;
            Left = targetLeft;
            Top = taskbarWin.Top - Height - 8;
            if (Top < 10) Top = 10;
            var helper = new System.Windows.Interop.WindowInteropHelper(this);
            if (helper.Handle != IntPtr.Zero)
            {
                SetWindowPos(helper.Handle, HWND_TOPMOST, (int)(Left * dpiX), (int)(Top * dpiY), (int)(Width * dpiX), (int)(Height * dpiY), SWP_SHOWWINDOW);
            }
        }
    }
    public class CitySearchDialog : Window
    {
        private Program _app;
        private TextBox _txtCity;
        private ListBox _lstSuggestions;
        private TextBlock _lblStatus;
        private Button _btnApply;
        private Button _btnCancel;
        private DispatcherTimer _debounceTimer;
        private int _searchSeq = 0;
        private bool _suppressTextChanged = false;
        private List<CitySuggestion> _currentSuggestions = new List<CitySuggestion>();
        private CitySuggestion _selectedSuggestion = null;

        public CitySearchDialog(Program app)
        {
            _app = app;

            Title = "Выбор города";
            Width = 440;
            Height = 410;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");

            _debounceTimer = new DispatcherTimer();
            _debounceTimer.Interval = TimeSpan.FromMilliseconds(220);
            _debounceTimer.Tick += (s, e) =>
            {
                _debounceTimer.Stop();
                TriggerOnlineSearch(_txtCity.Text.Trim());
            };

            BuildUI();
        }

        private void BuildUI()
        {
            bool isLight = ThemeManager.IsAppLight();
            Background = isLight ? new SolidColorBrush(Color.FromRgb(245, 245, 245)) : new SolidColorBrush(Color.FromRgb(32, 32, 32));
            Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White;

            var root = new Grid();
            root.Margin = new Thickness(20);
            root.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // Header
            root.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // Input
            root.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(1, GridUnitType.Star) }); // Suggestions / Chips
            root.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // Status
            root.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // Buttons

            // Header
            var lblTitle = new TextBlock()
            {
                Text = "📍  Выбор города",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White,
                Margin = new Thickness(0, 0, 0, 10)
            };
            Grid.SetRow(lblTitle, 0);
            root.Children.Add(lblTitle);

            // Input
            var inputStack = new StackPanel() { Margin = new Thickness(0, 0, 0, 8) };
            var lblInput = new TextBlock()
            {
                Text = "Начните вводить название города — подсказки появятся автоматически:",
                FontSize = 11.5,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(100, 100, 100)) : new SolidColorBrush(Color.FromRgb(180, 180, 180)),
                Margin = new Thickness(0, 0, 0, 6)
            };
            inputStack.Children.Add(lblInput);

            _txtCity = new TextBox()
            {
                Text = _app.Config.City,
                FontSize = 13,
                Padding = new Thickness(8, 6, 8, 6),
                Background = isLight ? Brushes.White : new SolidColorBrush(Color.FromRgb(44, 44, 44)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White,
                BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(200, 200, 200)) : new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CaretBrush = isLight ? Brushes.Black : Brushes.White
            };
            _txtCity.TextChanged += OnCityTextChanged;
            _txtCity.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Down)
                {
                    if (_lstSuggestions.Visibility == Visibility.Visible && _lstSuggestions.Items.Count > 0)
                    {
                        int next = _lstSuggestions.SelectedIndex + 1;
                        if (next >= _lstSuggestions.Items.Count) next = 0;
                        _lstSuggestions.SelectedIndex = next;
                        _lstSuggestions.ScrollIntoView(_lstSuggestions.SelectedItem);
                        e.Handled = true;
                    }
                }
                else if (e.Key == Key.Up)
                {
                    if (_lstSuggestions.Visibility == Visibility.Visible && _lstSuggestions.Items.Count > 0)
                    {
                        int prev = _lstSuggestions.SelectedIndex - 1;
                        if (prev < 0) prev = _lstSuggestions.Items.Count - 1;
                        _lstSuggestions.SelectedIndex = prev;
                        _lstSuggestions.ScrollIntoView(_lstSuggestions.SelectedItem);
                        e.Handled = true;
                    }
                }
                else if (e.Key == Key.Tab)
                {
                    if (_lstSuggestions.Visibility == Visibility.Visible && _currentSuggestions.Count > 0)
                    {
                        int idx = _lstSuggestions.SelectedIndex >= 0 ? _lstSuggestions.SelectedIndex : 0;
                        if (idx < _currentSuggestions.Count)
                        {
                            var pick = _currentSuggestions[idx];
                            _selectedSuggestion = pick;
                            _suppressTextChanged = true;
                            _txtCity.Text = pick.Name;
                            _txtCity.CaretIndex = _txtCity.Text.Length;
                            _suppressTextChanged = false;
                            e.Handled = true;
                        }
                    }
                }
                else if (e.Key == Key.Enter)
                {
                    if (_lstSuggestions.Visibility == Visibility.Visible && _lstSuggestions.SelectedIndex >= 0 && _lstSuggestions.SelectedIndex < _currentSuggestions.Count)
                    {
                        ApplySuggestion(_currentSuggestions[_lstSuggestions.SelectedIndex]);
                    }
                    else
                    {
                        ApplyCity();
                    }
                    e.Handled = true;
                }
                else if (e.Key == Key.Escape)
                {
                    Close();
                    e.Handled = true;
                }
            };
            inputStack.Children.Add(_txtCity);

            Grid.SetRow(inputStack, 1);
            root.Children.Add(inputStack);

            // Middle area: Live Suggestions ListBox + Quick Chips below
            var midStack = new Grid();
            midStack.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(1, GridUnitType.Star) });
            midStack.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });

            _lstSuggestions = new ListBox()
            {
                Background = isLight ? Brushes.White : new SolidColorBrush(Color.FromRgb(40, 40, 44)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White,
                BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(205, 205, 205)) : new SolidColorBrush(Color.FromArgb(65, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 0, 8),
                Visibility = Visibility.Collapsed,
                Cursor = Cursors.Hand
            };
            ScrollViewer.SetHorizontalScrollBarVisibility(_lstSuggestions, ScrollBarVisibility.Disabled);
            _lstSuggestions.MouseLeftButtonUp += (s, e) =>
            {
                if (_lstSuggestions.SelectedIndex >= 0 && _lstSuggestions.SelectedIndex < _currentSuggestions.Count)
                {
                    ApplySuggestion(_currentSuggestions[_lstSuggestions.SelectedIndex]);
                }
            };
            Grid.SetRow(_lstSuggestions, 0);
            midStack.Children.Add(_lstSuggestions);

            // Fast chips
            var wrap = new WrapPanel() { Margin = new Thickness(0, 2, 0, 6) };
            string[] quick = new string[] { "Москва", "Санкт-Петербург", "Новосибирск", "Екатеринбург", "Казань", "Самара", "Сочи", "Владивосток" };
            foreach (var q in quick)
            {
                string c = q;
                var btnChip = new Button()
                {
                    Content = c,
                    FontSize = 11,
                    Padding = new Thickness(7, 3, 7, 3),
                    Margin = new Thickness(0, 0, 5, 5),
                    Background = isLight ? Brushes.White : new SolidColorBrush(Color.FromRgb(46, 46, 46)),
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(40, 40, 40)) : new SolidColorBrush(Color.FromRgb(220, 220, 220)),
                    BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(215, 215, 215)) : new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                    BorderThickness = new Thickness(1),
                    Cursor = Cursors.Hand
                };
                btnChip.Click += delegate
                {
                    _selectedSuggestion = null;
                    _suppressTextChanged = true;
                    _txtCity.Text = c;
                    _suppressTextChanged = false;
                    ApplyCity();
                };
                wrap.Children.Add(btnChip);
            }
            Grid.SetRow(wrap, 1);
            midStack.Children.Add(wrap);

            Grid.SetRow(midStack, 2);
            root.Children.Add(midStack);

            // Status
            _lblStatus = new TextBlock()
            {
                Text = "",
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(0, 120, 215)),
                Margin = new Thickness(0, 0, 0, 8),
                MinHeight = 16
            };
            Grid.SetRow(_lblStatus, 3);
            root.Children.Add(_lblStatus);

            // Buttons
            var btnGrid = new Grid();
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

            _btnCancel = new Button()
            {
                Content = "Отмена",
                Width = 90,
                Height = 30,
                Margin = new Thickness(0, 0, 8, 0),
                Background = isLight ? Brushes.White : new SolidColorBrush(Color.FromRgb(48, 48, 48)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White,
                BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(210, 210, 210)) : new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            _btnCancel.Click += delegate { Close(); };
            Grid.SetColumn(_btnCancel, 1);
            btnGrid.Children.Add(_btnCancel);

            _btnApply = new Button()
            {
                Content = "Применить",
                Width = 100,
                Height = 30,
                Background = new SolidColorBrush(Color.FromRgb(0, 120, 215)),
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            _btnApply.Click += delegate { ApplyCity(); };
            Grid.SetColumn(_btnApply, 2);
            btnGrid.Children.Add(_btnApply);

            Grid.SetRow(btnGrid, 4);
            root.Children.Add(btnGrid);

            Content = root;
            Loaded += delegate
            {
                _suppressTextChanged = true;
                _txtCity.Focus();
                _txtCity.SelectAll();
                _suppressTextChanged = false;
            };
        }

        private void OnCityTextChanged(object sender, TextChangedEventArgs e)
        {
            if (_suppressTextChanged) return;
            _selectedSuggestion = null;
            string q = (_txtCity.Text ?? "").Trim();
            _debounceTimer.Stop();

            if (q.Length == 0)
            {
                _currentSuggestions.Clear();
                _lstSuggestions.Items.Clear();
                _lstSuggestions.Visibility = Visibility.Collapsed;
                _lblStatus.Text = "";
                return;
            }

            var local = CityResolver.GetLocalSuggestions(q, 6);
            RenderSuggestions(local);

            if (q.Length >= 2)
            {
                _debounceTimer.Start();
            }
        }

        private void TriggerOnlineSearch(string query)
        {
            if (string.IsNullOrEmpty(query) || query.Length < 2) return;
            int mySeq = Interlocked.Increment(ref _searchSeq);
            ThreadPool.QueueUserWorkItem(delegate
            {
                var online = CityResolver.FetchOnlineSuggestions(query, 7);
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (mySeq != _searchSeq) return;
                    string curText = (_txtCity.Text ?? "").Trim();
                    if (!string.Equals(curText, query, StringComparison.OrdinalIgnoreCase)) return;

                    var merged = new List<CitySuggestion>();
                    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var loc in CityResolver.GetLocalSuggestions(query, 4))
                    {
                        string k = loc.Name.ToLowerInvariant().Replace('ё', 'е');
                        if (seen.Add(k)) merged.Add(loc);
                    }
                    foreach (var item in online)
                    {
                        string k = item.Name.ToLowerInvariant().Replace('ё', 'е') + "|" + (item.Subtitle ?? "").ToLowerInvariant();
                        string kSimple = item.Name.ToLowerInvariant().Replace('ё', 'е');
                        if (seen.Contains(kSimple) && string.Equals(item.Subtitle, "Россия", StringComparison.OrdinalIgnoreCase)) continue;
                        if (seen.Add(k)) merged.Add(item);
                        if (merged.Count >= 8) break;
                    }
                    RenderSuggestions(merged);
                }));
            });
        }

        private void RenderSuggestions(List<CitySuggestion> items)
        {
            bool isLight = ThemeManager.IsAppLight();
            _currentSuggestions = items ?? new List<CitySuggestion>();
            _lstSuggestions.Items.Clear();

            if (_currentSuggestions.Count == 0)
            {
                _lstSuggestions.Visibility = Visibility.Collapsed;
                return;
            }

            foreach (var it in _currentSuggestions)
            {
                var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(4, 3, 4, 3) };
                sp.Children.Add(new TextBlock
                {
                    Text = "📍 " + it.Name,
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White,
                    VerticalAlignment = VerticalAlignment.Center
                });
                if (!string.IsNullOrEmpty(it.Subtitle))
                {
                    sp.Children.Add(new TextBlock
                    {
                        Text = "  •  " + it.Subtitle,
                        FontSize = 11,
                        Foreground = isLight ? new SolidColorBrush(Color.FromRgb(110, 110, 110)) : new SolidColorBrush(Color.FromRgb(165, 170, 180)),
                        VerticalAlignment = VerticalAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });
                }
                _lstSuggestions.Items.Add(sp);
            }

            _lstSuggestions.Visibility = Visibility.Visible;
            _lstSuggestions.SelectedIndex = 0;
        }

        private void ApplySuggestion(CitySuggestion pick)
        {
            if (pick == null) return;
            _debounceTimer.Stop();
            _btnApply.IsEnabled = false;
            _suppressTextChanged = true;
            _txtCity.Text = pick.Name;
            _suppressTextChanged = false;
            _lstSuggestions.Visibility = Visibility.Collapsed;

            _app.SetCity(pick.Name, pick.Slug, pick.Lat, pick.Lon);
            _lblStatus.Text = "✅ Город установлен: " + pick.Name;
            _lblStatus.Foreground = new SolidColorBrush(Color.FromRgb(40, 180, 40));

            var timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(350);
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                Close();
            };
            timer.Start();
        }

        private void ApplyCity()
        {
            if (_selectedSuggestion != null)
            {
                ApplySuggestion(_selectedSuggestion);
                return;
            }
            string input = _txtCity.Text.Trim();
            if (string.IsNullOrEmpty(input)) return;

            _debounceTimer.Stop();
            _btnApply.IsEnabled = false;
            _lblStatus.Text = "Поиск и проверка города...";
            _lblStatus.Foreground = new SolidColorBrush(Color.FromRgb(0, 120, 215));

            ThreadPool.QueueUserWorkItem(delegate
            {
                string disp, slug;
                double lat, lon;
                CityResolver.ResolveCity(input, out disp, out slug, out lat, out lon);

                Dispatcher.Invoke(new Action(delegate
                {
                    _app.SetCity(disp, slug, lat, lon);
                    _lblStatus.Text = "✅ Город установлен!";
                    _lblStatus.Foreground = new SolidColorBrush(Color.FromRgb(40, 180, 40));

                    var timer = new DispatcherTimer();
                    timer.Interval = TimeSpan.FromMilliseconds(400);
                    timer.Tick += (s, e) =>
                    {
                        timer.Stop();
                        Close();
                    };
                    timer.Start();
                }));
            });
        }
    }

    public class IntervalDialog : Window
    {
        private Program _app;
        private TextBox _txtMinutes;
        private Button _btnSave;
        private Button _btnCancel;

        public IntervalDialog(Program app)
        {
            _app = app;

            Title = "Интервал обновления";
            Width = 380;
            Height = 270;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");

            BuildUI();
        }

        private void BuildUI()
        {
            bool isLight = ThemeManager.IsAppLight();
            Background = isLight ? new SolidColorBrush(Color.FromRgb(245, 245, 245)) : new SolidColorBrush(Color.FromRgb(32, 32, 32));
            Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White;

            var root = new Grid();
            root.Margin = new Thickness(20);
            root.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // Header
            root.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // Preset buttons
            root.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // Input box
            root.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(1, GridUnitType.Star) }); // Spacer
            root.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto }); // Buttons

            // Header
            var lblTitle = new TextBlock()
            {
                Text = "⏱️  Интервал обновления погоды",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White,
                Margin = new Thickness(0, 0, 0, 14)
            };
            Grid.SetRow(lblTitle, 0);
            root.Children.Add(lblTitle);

            // Preset chips
            var chipWrap = new WrapPanel() { Margin = new Thickness(0, 0, 0, 12) };
            int[] presets = new int[] { 5, 10, 15, 30, 60, 120 };
            foreach (int p in presets)
            {
                int val = p;
                string label = val < 60 ? (val + " мин") : (val / 60 + " ч");
                bool isSelected = (val == _app.Config.RefreshIntervalMinutes);

                Brush chipBg, chipFg, chipBorder;
                if (isSelected)
                {
                    chipBg = isLight ? new SolidColorBrush(Color.FromArgb(40, 0, 120, 215)) : new SolidColorBrush(Color.FromArgb(60, 0, 120, 215));
                    chipFg = isLight ? new SolidColorBrush(Color.FromRgb(0, 100, 200)) : new SolidColorBrush(Color.FromRgb(76, 194, 255));
                    chipBorder = new SolidColorBrush(Color.FromRgb(0, 120, 215));
                }
                else
                {
                    chipBg = isLight ? Brushes.White : new SolidColorBrush(Color.FromRgb(46, 46, 46));
                    chipFg = isLight ? new SolidColorBrush(Color.FromRgb(40, 40, 40)) : new SolidColorBrush(Color.FromRgb(220, 220, 220));
                    chipBorder = isLight ? new SolidColorBrush(Color.FromRgb(215, 215, 215)) : new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));
                }

                var btn = new Button()
                {
                    Content = label,
                    FontSize = 11,
                    Padding = new Thickness(9, 4, 9, 4),
                    Margin = new Thickness(0, 0, 6, 6),
                    Background = chipBg,
                    Foreground = chipFg,
                    BorderBrush = chipBorder,
                    BorderThickness = new Thickness(1),
                    Cursor = Cursors.Hand
                };
                btn.Click += delegate
                {
                    _txtMinutes.Text = val.ToString();
                };
                chipWrap.Children.Add(btn);
            }
            Grid.SetRow(chipWrap, 1);
            root.Children.Add(chipWrap);

            // Custom input
            var inputStack = new StackPanel() { Margin = new Thickness(0, 0, 0, 10) };
            var lblInput = new TextBlock()
            {
                Text = "Или укажите интервал в минутах (от 1 до 720):",
                FontSize = 11,
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(100, 100, 100)) : new SolidColorBrush(Color.FromRgb(180, 180, 180)),
                Margin = new Thickness(0, 0, 0, 5)
            };
            inputStack.Children.Add(lblInput);

            _txtMinutes = new TextBox()
            {
                Text = _app.Config.RefreshIntervalMinutes.ToString(),
                FontSize = 13,
                Padding = new Thickness(8, 5, 8, 5),
                Width = 100,
                HorizontalAlignment = HorizontalAlignment.Left,
                Background = isLight ? Brushes.White : new SolidColorBrush(Color.FromRgb(44, 44, 44)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White,
                BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(200, 200, 200)) : new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)),
                BorderThickness = new Thickness(1)
            };
            _txtMinutes.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) SaveInterval();
                else if (e.Key == Key.Escape) Close();
            };
            inputStack.Children.Add(_txtMinutes);
            Grid.SetRow(inputStack, 2);
            root.Children.Add(inputStack);

            // Buttons
            var btnGrid = new Grid();
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(1, GridUnitType.Star) });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });

            _btnCancel = new Button()
            {
                Content = "Отмена",
                Width = 90,
                Height = 30,
                Margin = new Thickness(0, 0, 8, 0),
                Background = isLight ? Brushes.White : new SolidColorBrush(Color.FromRgb(48, 48, 48)),
                Foreground = isLight ? new SolidColorBrush(Color.FromRgb(24, 24, 24)) : Brushes.White,
                BorderBrush = isLight ? new SolidColorBrush(Color.FromRgb(210, 210, 210)) : new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            _btnCancel.Click += delegate { Close(); };
            Grid.SetColumn(_btnCancel, 1);
            btnGrid.Children.Add(_btnCancel);

            _btnSave = new Button()
            {
                Content = "Сохранить",
                Width = 100,
                Height = 30,
                Background = new SolidColorBrush(Color.FromRgb(0, 120, 215)),
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            _btnSave.Click += delegate { SaveInterval(); };
            Grid.SetColumn(_btnSave, 2);
            btnGrid.Children.Add(_btnSave);

            Grid.SetRow(btnGrid, 4);
            root.Children.Add(btnGrid);

            Content = root;
            Loaded += delegate { _txtMinutes.Focus(); _txtMinutes.SelectAll(); };
        }

        private void SaveInterval()
        {
            int val;
            if (int.TryParse(_txtMinutes.Text.Trim(), out val))
            {
                if (val < 1) val = 1;
                if (val > 720) val = 720;
                _app.SetRefreshInterval(val);
                Close();
            }
            else
            {
                MessageBox.Show("Пожалуйста, укажите число минут (от 1 до 720).", "Неверное значение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    public static class WeatherIcons
    {
        private static readonly Dictionary<string, System.Windows.Media.Imaging.BitmapImage> _win11Icons =
            new Dictionary<string, System.Windows.Media.Imaging.BitmapImage>(StringComparer.OrdinalIgnoreCase);

        private static System.Windows.Media.Imaging.BitmapImage GetWin11Icon(string iconType)
        {
            if (string.IsNullOrEmpty(iconType)) iconType = "cloudy";
            System.Windows.Media.Imaging.BitmapImage cached;
            if (_win11Icons.TryGetValue(iconType, out cached)) return cached;

            try
            {
                var asm = typeof(WeatherIcons).Assembly;
                string resName = "win11_icon_" + iconType + ".png";
                using (var stream = asm.GetManifestResourceStream(resName))
                {
                    if (stream != null)
                    {
                        var ms = new MemoryStream();
                        stream.CopyTo(ms);
                        ms.Position = 0;
                        var bi = new System.Windows.Media.Imaging.BitmapImage();
                        bi.BeginInit();
                        bi.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                        bi.StreamSource = ms;
                        bi.EndInit();
                        bi.Freeze();
                        _win11Icons[iconType] = bi;
                        return bi;
                    }
                }
            }
            catch { }
            _win11Icons[iconType] = null;
            return null;
        }

        public static string DetermineIconType(string condition)
        {
            if (string.IsNullOrEmpty(condition)) return "cloudy";
            string c = condition.ToLower();
            if (c.Contains("гроз")) return "thunder";
            if (c.Contains("ледян") || c.Contains("гололед") || c.Contains("гололёд")) return "freezing_rain";
            if ((c.Contains("снег") && c.Contains("дожд")) || c.Contains("мокрый снег") || c.Contains("снегодожд")) return "sleet";
            if (c.Contains("метел") || c.Contains("сильный снег") || c.Contains("снегопад") || c.Contains("вьюг")) return "heavy_snow";
            if ((c.Contains("слаб") || c.Contains("небольш") || c.Contains("мелк")) && c.Contains("снег")) return "light_snow";
            if (c.Contains("снег")) return "snow";
            if (c.Contains("ливень") || c.Contains("сильный дожд")) return "heavy_rain";
            if (((c.Contains("слаб") || c.Contains("небольш")) && (c.Contains("дожд") || c.Contains("осадк"))) || c.Contains("морос")) return "light_rain";
            if (c.Contains("дожд") || c.Contains("осадк")) return "rain";
            if (c.Contains("туман") || c.Contains("дымк") || c.Contains("мгл")) return "fog";
            if (c.Contains("ветер") || c.Contains("ветрен") || c.Contains("шторм") || c.Contains("ураган")) return "wind";
            if (c.Contains("ясно") || c.Contains("солнечно")) return "sun";
            if (c.Contains("малооблач") || c.Contains("перемен") || c.Contains("прояснен")) return "partly_cloudy";
            if (c.Contains("облач") && !c.Contains("пасмурн")) return "mostly_cloudy";
            return "cloudy";
        }

        public static bool IsNightNow(WeatherData data)
        {
            TimeSpan nowTime = DateTime.Now.TimeOfDay;
            if (data != null)
            {
                TimeSpan sr, ss;
                if (TryParseClock(data.Sunrise, out sr) && TryParseClock(data.Sunset, out ss) && sr < ss)
                {
                    return nowTime < sr || nowTime >= ss;
                }
            }
            return nowTime.Hours >= 21 || nowTime.Hours < 6;
        }

        private static bool TryParseClock(string s, out TimeSpan ts)
        {
            ts = TimeSpan.Zero;
            if (string.IsNullOrEmpty(s)) return false;
            DateTime dt;
            if (DateTime.TryParseExact(s.Trim(), new[] { "H:mm", "HH:mm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
            {
                ts = dt.TimeOfDay;
                return true;
            }
            return false;
        }

        public static string GetDisplayIconType(WeatherData data)
        {
            if (data == null) return "cloudy";
            string icon = data.IconType ?? "cloudy";
            if (IsNightNow(data))
            {
                if (icon == "sun") return "moon";
                if (icon == "partly_cloudy") return "partly_cloudy_night";
                if (icon == "mostly_cloudy") return "mostly_cloudy_night";
                if (icon == "rain") return "rain_night";
            }
            else
            {
                if (icon == "moon") return "sun";
                if (icon == "partly_cloudy_night") return "partly_cloudy";
                if (icon == "mostly_cloudy_night") return "mostly_cloudy";
                if (icon == "rain_night") return "rain";
            }
            return icon;
        }

        public static void ApplyNightIcon(WeatherData data)
        {
            if (data == null) return;
            data.IconType = GetDisplayIconType(data);
        }

        public static void DrawIcon(Canvas canvas, string iconType, double size, bool isLight = false)
        {
            canvas.Children.Clear();
            canvas.Width = size;
            canvas.Height = size;

            var win11Bmp = GetWin11Icon(iconType);
            if (win11Bmp != null)
            {
                var img = new Image();
                img.Source = win11Bmp;
                img.Width = size;
                img.Height = size;
                img.Stretch = Stretch.Uniform;
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                Canvas.SetLeft(img, 0);
                Canvas.SetTop(img, 0);
                canvas.Children.Add(img);
                return;
            }

            if (iconType == "sun")
                DrawSun(canvas, size, isLight);
            else if (iconType == "moon")
                DrawMoon(canvas, size, isLight);
            else if (iconType == "partly_cloudy")
                DrawSunBehindCloud(canvas, size, isLight);
            else if (iconType == "partly_cloudy_night")
                DrawMoonBehindCloud(canvas, size, isLight);
            else if (iconType == "thunder")
                DrawThunder(canvas, size, isLight);
            else if (iconType == "snow" || iconType == "light_snow" || iconType == "heavy_snow" || iconType == "sleet")
                DrawSnow(canvas, size, isLight);
            else if (iconType == "rain" || iconType == "rain_night" || iconType == "light_rain" || iconType == "heavy_rain" || iconType == "freezing_rain")
                DrawRain(canvas, size, isLight);
            else if (iconType == "fog")
                DrawFog(canvas, size, isLight);
            else
                DrawCloud(canvas, size, isLight ? Color.FromRgb(105, 140, 175) : Color.FromRgb(165, 195, 225));
        }

        private static void DrawSun(Canvas c, double s, bool isLight)
        {
            var sun = new Ellipse();
            sun.Width = s * 0.72;
            sun.Height = s * 0.72;
            sun.Fill = new SolidColorBrush(isLight ? Color.FromRgb(235, 145, 0) : Color.FromRgb(255, 195, 0));
            Canvas.SetLeft(sun, s * 0.14);
            Canvas.SetTop(sun, s * 0.14);
            c.Children.Add(sun);
        }

        private static void DrawMoon(Canvas c, double s, bool isLight)
        {
            var outer = new EllipseGeometry(new Point(s * 0.50, s * 0.50), s * 0.36, s * 0.36);
            var inner = new EllipseGeometry(new Point(s * 0.66, s * 0.38), s * 0.31, s * 0.31);
            var crescent = new CombinedGeometry(GeometryCombineMode.Exclude, outer, inner);
            crescent.Freeze();

            var path = new System.Windows.Shapes.Path();
            path.Data = crescent;
            path.Fill = new SolidColorBrush(isLight ? Color.FromRgb(215, 130, 0) : Color.FromRgb(255, 205, 45));
            c.Children.Add(path);
        }

        private static void DrawMoonBehindCloud(Canvas c, double s, bool isLight)
        {
            var outer = new EllipseGeometry(new Point(s * 0.68, s * 0.28), s * 0.22, s * 0.22);
            var inner = new EllipseGeometry(new Point(s * 0.78, s * 0.21), s * 0.19, s * 0.19);
            var crescent = new CombinedGeometry(GeometryCombineMode.Exclude, outer, inner);
            crescent.Freeze();

            var path = new System.Windows.Shapes.Path();
            path.Data = crescent;
            path.Fill = new SolidColorBrush(isLight ? Color.FromRgb(215, 130, 0) : Color.FromRgb(255, 205, 45));
            c.Children.Add(path);

            DrawCloud(c, s * 0.9, isLight ? Color.FromRgb(120, 155, 185) : Color.FromRgb(190, 215, 240));
        }

        private static void DrawSunBehindCloud(Canvas c, double s, bool isLight)
        {
            var sun = new Ellipse();
            sun.Width = s * 0.45;
            sun.Height = s * 0.45;
            sun.Fill = new SolidColorBrush(isLight ? Color.FromRgb(235, 145, 0) : Color.FromRgb(255, 195, 0));
            Canvas.SetLeft(sun, s * 0.45);
            Canvas.SetTop(sun, s * 0.08);
            c.Children.Add(sun);

            DrawCloud(c, s * 0.9, isLight ? Color.FromRgb(120, 155, 185) : Color.FromRgb(190, 215, 240));
        }

        private static void DrawCloud(Canvas c, double s, Color cloudColor)
        {
            var path = new System.Windows.Shapes.Path();
            var geom = new StreamGeometry();
            using (var ctx = geom.Open())
            {
                double scale = s / 40.0;
                ctx.BeginFigure(new Point(8 * scale, 28 * scale), true, true);
                ctx.ArcTo(new Point(8 * scale, 18 * scale), new Size(6 * scale, 6 * scale), 0, false, SweepDirection.Clockwise, true, true);
                ctx.ArcTo(new Point(18 * scale, 10 * scale), new Size(8 * scale, 8 * scale), 0, false, SweepDirection.Clockwise, true, true);
                ctx.ArcTo(new Point(30 * scale, 16 * scale), new Size(8 * scale, 8 * scale), 0, false, SweepDirection.Clockwise, true, true);
                ctx.ArcTo(new Point(34 * scale, 28 * scale), new Size(6 * scale, 6 * scale), 0, false, SweepDirection.Clockwise, true, true);
                ctx.LineTo(new Point(8 * scale, 28 * scale), true, true);
            }
            geom.Freeze();
            path.Data = geom;
            path.Fill = new SolidColorBrush(cloudColor);
            c.Children.Add(path);
        }

        private static void DrawRain(Canvas c, double s, bool isLight)
        {
            DrawCloud(c, s * 0.85, isLight ? Color.FromRgb(100, 135, 165) : Color.FromRgb(150, 180, 210));
            double scale = s / 40.0;

            for (int i = 0; i < 3; i++)
            {
                var drop = new System.Windows.Shapes.Line();
                drop.X1 = (13 + i * 7) * scale;
                drop.Y1 = 28 * scale;
                drop.X2 = (11 + i * 7) * scale;
                drop.Y2 = 34 * scale;
                drop.Stroke = new SolidColorBrush(isLight ? Color.FromRgb(20, 110, 210) : Color.FromRgb(70, 160, 240));
                drop.StrokeThickness = 2 * scale;
                drop.StrokeStartLineCap = PenLineCap.Round;
                drop.StrokeEndLineCap = PenLineCap.Round;
                c.Children.Add(drop);
            }
        }

        private static void DrawSnow(Canvas c, double s, bool isLight)
        {
            DrawCloud(c, s * 0.85, isLight ? Color.FromRgb(115, 150, 180) : Color.FromRgb(170, 195, 220));
            double scale = s / 40.0;

            for (int i = 0; i < 3; i++)
            {
                var flake = new Ellipse();
                flake.Width = 3.5 * scale;
                flake.Height = 3.5 * scale;
                flake.Fill = isLight ? new SolidColorBrush(Color.FromRgb(60, 105, 150)) : Brushes.White;
                Canvas.SetLeft(flake, (11 + i * 8) * scale);
                Canvas.SetTop(flake, 29 * scale);
                c.Children.Add(flake);
            }
        }

        private static void DrawThunder(Canvas c, double s, bool isLight)
        {
            DrawCloud(c, s * 0.85, isLight ? Color.FromRgb(90, 115, 145) : Color.FromRgb(120, 140, 170));
            double scale = s / 40.0;

            var bolt = new System.Windows.Shapes.Polygon();
            bolt.Points = new PointCollection()
            {
                new Point(20 * scale, 24 * scale),
                new Point(15 * scale, 31 * scale),
                new Point(19 * scale, 31 * scale),
                new Point(16 * scale, 38 * scale),
                new Point(24 * scale, 29 * scale),
                new Point(20 * scale, 29 * scale)
            };
            bolt.Fill = new SolidColorBrush(isLight ? Color.FromRgb(230, 165, 0) : Color.FromRgb(255, 215, 0));
            c.Children.Add(bolt);
        }

        private static void DrawFog(Canvas c, double s, bool isLight)
        {
            DrawCloud(c, s * 0.75, isLight ? Color.FromRgb(120, 140, 165) : Color.FromRgb(170, 185, 205));
            double scale = s / 40.0;

            for (int i = 0; i < 2; i++)
            {
                var line = new System.Windows.Shapes.Line();
                line.X1 = 10 * scale;
                line.Y1 = (28 + i * 5) * scale;
                line.X2 = 30 * scale;
                line.Y2 = (28 + i * 5) * scale;
                line.Stroke = new SolidColorBrush(isLight ? Color.FromRgb(85, 115, 145) : Color.FromRgb(200, 215, 230));
                line.StrokeThickness = 2 * scale;
                line.StrokeStartLineCap = PenLineCap.Round;
                line.StrokeEndLineCap = PenLineCap.Round;
                c.Children.Add(line);
            }
        }

        public static void DrawAlertIcon(Canvas canvas, string category, int severity, double size)
        {
            canvas.Children.Clear();
            canvas.Width = size;
            canvas.Height = size;

            string catKey = string.IsNullOrEmpty(category) ? "fog" : category.Trim().ToLowerInvariant();
            var fluentBmp = GetWin11Icon("alert_" + catKey);
            if (fluentBmp != null)
            {
                var img = new Image();
                img.Source = fluentBmp;
                img.Width = size;
                img.Height = size;
                img.Stretch = Stretch.Uniform;
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                Canvas.SetLeft(img, 0);
                Canvas.SetTop(img, 0);
                canvas.Children.Add(img);
                return;
            }

            double s = size / 24.0;
            Color triColor = severity >= 3
                ? Color.FromRgb(232, 17, 35)
                : (severity == 2 ? Color.FromRgb(255, 140, 0) : Color.FromRgb(255, 212, 0));
            var triBrush = new SolidColorBrush(triColor);

            // Rounded warning triangle
            var tri = new System.Windows.Shapes.Polygon();
            tri.Points = new PointCollection()
            {
                new Point(12.0 * s, 3.3 * s),
                new Point(21.2 * s, 19.6 * s),
                new Point(2.8 * s, 19.6 * s)
            };
            tri.Fill = triBrush;
            tri.Stroke = triBrush;
            tri.StrokeThickness = 3.2 * s;
            tri.StrokeLineJoin = PenLineJoin.Round;
            canvas.Children.Add(tri);

            var fg = new SolidColorBrush(severity >= 3 ? Colors.White : Color.FromRgb(40, 32, 10));

            if (category == "fog")
            {
                // Cloud puff + fog lines inside triangle (matches Windows 11 fog warning icon)
                var cloud = new System.Windows.Shapes.Path();
                var geom = new PathGeometry();
                var fig = new PathFigure { StartPoint = new Point(8.5 * s, 14.3 * s), IsClosed = true };
                fig.Segments.Add(new ArcSegment(new Point(10.1 * s, 11.4 * s), new Size(2.2 * s, 2.2 * s), 0, false, SweepDirection.Clockwise, true));
                fig.Segments.Add(new ArcSegment(new Point(14.5 * s, 12.1 * s), new Size(2.4 * s, 2.4 * s), 0, false, SweepDirection.Clockwise, true));
                fig.Segments.Add(new ArcSegment(new Point(15.6 * s, 14.3 * s), new Size(1.6 * s, 1.6 * s), 0, false, SweepDirection.Clockwise, true));
                geom.Figures.Add(fig);
                cloud.Data = geom;
                cloud.Fill = fg;
                canvas.Children.Add(cloud);

                for (int i = 0; i < 2; i++)
                {
                    var line = new System.Windows.Shapes.Line();
                    line.X1 = 7.4 * s;
                    line.X2 = 16.6 * s;
                    line.Y1 = (16.1 + i * 2.1) * s;
                    line.Y2 = (16.1 + i * 2.1) * s;
                    line.Stroke = fg;
                    line.StrokeThickness = 1.45 * s;
                    line.StrokeStartLineCap = PenLineCap.Round;
                    line.StrokeEndLineCap = PenLineCap.Round;
                    canvas.Children.Add(line);
                }
            }
            else if (category == "wind")
            {
                // Curved wind gusts with curled tips
                var g1 = new PathGeometry();
                var f1 = new PathFigure { StartPoint = new Point(7.6 * s, 13.0 * s), IsClosed = false };
                f1.Segments.Add(new LineSegment(new Point(13.8 * s, 13.0 * s), true));
                f1.Segments.Add(new ArcSegment(new Point(13.8 * s, 10.6 * s), new Size(1.3 * s, 1.3 * s), 0, false, SweepDirection.Counterclockwise, true));
                g1.Figures.Add(f1);
                var f2 = new PathFigure { StartPoint = new Point(7.0 * s, 15.5 * s), IsClosed = false };
                f2.Segments.Add(new LineSegment(new Point(16.2 * s, 15.5 * s), true));
                f2.Segments.Add(new ArcSegment(new Point(16.2 * s, 13.5 * s), new Size(1.1 * s, 1.1 * s), 0, false, SweepDirection.Counterclockwise, true));
                g1.Figures.Add(f2);
                var f3 = new PathFigure { StartPoint = new Point(8.4 * s, 17.8 * s), IsClosed = false };
                f3.Segments.Add(new LineSegment(new Point(13.4 * s, 17.8 * s), true));
                f3.Segments.Add(new ArcSegment(new Point(13.4 * s, 19.4 * s), new Size(0.9 * s, 0.9 * s), 0, false, SweepDirection.Clockwise, true));
                g1.Figures.Add(f3);
                var wp = new System.Windows.Shapes.Path { Data = g1, Stroke = fg, StrokeThickness = 1.35 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                canvas.Children.Add(wp);
            }
            else if (category == "thunder")
            {
                var bolt = new System.Windows.Shapes.Polygon();
                bolt.Points = new PointCollection()
                {
                    new Point(12.8 * s, 9.5 * s),
                    new Point(9.5 * s, 14.5 * s),
                    new Point(12.0 * s, 14.5 * s),
                    new Point(11.0 * s, 19.0 * s),
                    new Point(15.0 * s, 13.5 * s),
                    new Point(12.3 * s, 13.5 * s)
                };
                bolt.Fill = fg;
                canvas.Children.Add(bolt);
            }
            else if (category == "hail")
            {
                // Lightning bolt + hailstones
                var bolt = new System.Windows.Shapes.Polygon();
                bolt.Points = new PointCollection()
                {
                    new Point(12.6 * s, 9.2 * s),
                    new Point(9.8 * s, 13.6 * s),
                    new Point(11.9 * s, 13.6 * s),
                    new Point(11.1 * s, 17.2 * s),
                    new Point(14.6 * s, 12.6 * s),
                    new Point(12.2 * s, 12.6 * s)
                };
                bolt.Fill = fg;
                canvas.Children.Add(bolt);
                double[,] stones = new double[,] { { 8.3, 17.3 }, { 12.0, 18.0 }, { 15.5, 17.3 } };
                for (int i = 0; i < 3; i++)
                {
                    var st = new Ellipse { Width = 2.0 * s, Height = 2.0 * s, Fill = fg };
                    Canvas.SetLeft(st, stones[i, 0] * s - 1.0 * s);
                    Canvas.SetTop(st, stones[i, 1] * s - 1.0 * s);
                    canvas.Children.Add(st);
                }
            }
            else if (category == "snow")
            {
                double cx = 12.0 * s, cy = 14.5 * s, rad = 3.9 * s;
                for (int a = 0; a < 3; a++)
                {
                    double ang = a * Math.PI / 3.0;
                    var ln = new System.Windows.Shapes.Line();
                    ln.X1 = cx - Math.Cos(ang) * rad;
                    ln.Y1 = cy - Math.Sin(ang) * rad;
                    ln.X2 = cx + Math.Cos(ang) * rad;
                    ln.Y2 = cy + Math.Sin(ang) * rad;
                    ln.Stroke = fg;
                    ln.StrokeThickness = 1.45 * s;
                    ln.StrokeStartLineCap = PenLineCap.Round;
                    ln.StrokeEndLineCap = PenLineCap.Round;
                    canvas.Children.Add(ln);
                }
            }
            else if (category == "ice")
            {
                // Sharp ice diamond + icicle shards (distinct from snowflake)
                var diamond = new System.Windows.Shapes.Polygon();
                diamond.Points = new PointCollection()
                {
                    new Point(12.0 * s, 9.6 * s),
                    new Point(15.2 * s, 14.2 * s),
                    new Point(12.0 * s, 18.8 * s),
                    new Point(8.8 * s, 14.2 * s)
                };
                diamond.Stroke = fg;
                diamond.StrokeThickness = 1.4 * s;
                diamond.StrokeLineJoin = PenLineJoin.Miter;
                canvas.Children.Add(diamond);

                var core = new System.Windows.Shapes.Line { X1 = 12.0 * s, Y1 = 11.8 * s, X2 = 12.0 * s, Y2 = 16.6 * s, Stroke = fg, StrokeThickness = 1.3 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                canvas.Children.Add(core);
                var cross = new System.Windows.Shapes.Line { X1 = 10.4 * s, Y1 = 14.2 * s, X2 = 13.6 * s, Y2 = 14.2 * s, Stroke = fg, StrokeThickness = 1.2 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                canvas.Children.Add(cross);
            }
            else if (category == "heat")
            {
                // Thermometer + hot sun rays
                var stem = new System.Windows.Shapes.Line { X1 = 10.5 * s, Y1 = 10.2 * s, X2 = 10.5 * s, Y2 = 16.2 * s, Stroke = fg, StrokeThickness = 2.0 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                canvas.Children.Add(stem);
                var bulb = new Ellipse { Width = 3.8 * s, Height = 3.8 * s, Fill = fg };
                Canvas.SetLeft(bulb, 8.6 * s);
                Canvas.SetTop(bulb, 15.0 * s);
                canvas.Children.Add(bulb);
                var sunDot = new Ellipse { Width = 2.8 * s, Height = 2.8 * s, Fill = fg };
                Canvas.SetLeft(sunDot, 13.2 * s);
                Canvas.SetTop(sunDot, 11.4 * s);
                canvas.Children.Add(sunDot);
                var r1 = new System.Windows.Shapes.Line { X1 = 14.6 * s, Y1 = 10.0 * s, X2 = 14.6 * s, Y2 = 10.8 * s, Stroke = fg, StrokeThickness = 1.1 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                var r2 = new System.Windows.Shapes.Line { X1 = 14.6 * s, Y1 = 14.8 * s, X2 = 14.6 * s, Y2 = 15.6 * s, Stroke = fg, StrokeThickness = 1.1 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                var r3 = new System.Windows.Shapes.Line { X1 = 16.6 * s, Y1 = 12.8 * s, X2 = 17.4 * s, Y2 = 12.8 * s, Stroke = fg, StrokeThickness = 1.1 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                canvas.Children.Add(r1);
                canvas.Children.Add(r2);
                canvas.Children.Add(r3);
            }
            else if (category == "cold")
            {
                // Thermometer (low) + frost star
                var stem = new System.Windows.Shapes.Line { X1 = 10.2 * s, Y1 = 10.4 * s, X2 = 10.2 * s, Y2 = 16.2 * s, Stroke = fg, StrokeThickness = 1.6 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                canvas.Children.Add(stem);
                var bulb = new Ellipse { Width = 3.6 * s, Height = 3.6 * s, Fill = fg };
                Canvas.SetLeft(bulb, 8.4 * s);
                Canvas.SetTop(bulb, 15.1 * s);
                canvas.Children.Add(bulb);
                double fcx = 14.8 * s, fcy = 14.5 * s, fr = 2.3 * s;
                for (int a = 0; a < 3; a++)
                {
                    double ang = a * Math.PI / 3.0;
                    var ln = new System.Windows.Shapes.Line { X1 = fcx - Math.Cos(ang) * fr, Y1 = fcy - Math.Sin(ang) * fr, X2 = fcx + Math.Cos(ang) * fr, Y2 = fcy + Math.Sin(ang) * fr, Stroke = fg, StrokeThickness = 1.15 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                    canvas.Children.Add(ln);
                }
            }
            else if (category == "uav")
            {
                // Quadcopter / UAV silhouette inside triangle
                double cx = 12.0 * s, cy = 14.6 * s;
                var arm1 = new System.Windows.Shapes.Line { X1 = 8.4 * s, Y1 = 11.4 * s, X2 = 15.6 * s, Y2 = 17.8 * s, Stroke = fg, StrokeThickness = 1.5 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                var arm2 = new System.Windows.Shapes.Line { X1 = 15.6 * s, Y1 = 11.4 * s, X2 = 8.4 * s, Y2 = 17.8 * s, Stroke = fg, StrokeThickness = 1.5 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                canvas.Children.Add(arm1);
                canvas.Children.Add(arm2);

                var body = new Ellipse { Width = 4.2 * s, Height = 4.2 * s, Fill = fg };
                Canvas.SetLeft(body, cx - 2.1 * s);
                Canvas.SetTop(body, cy - 2.1 * s);
                canvas.Children.Add(body);

                double[,] rotors = new double[,] { { 8.4, 11.4 }, { 15.6, 11.4 }, { 8.4, 17.8 }, { 15.6, 17.8 } };
                for (int r = 0; r < 4; r++)
                {
                    var rotor = new Ellipse { Width = 3.0 * s, Height = 3.0 * s, Stroke = fg, StrokeThickness = 1.15 * s };
                    Canvas.SetLeft(rotor, rotors[r, 0] * s - 1.5 * s);
                    Canvas.SetTop(rotor, rotors[r, 1] * s - 1.5 * s);
                    canvas.Children.Add(rotor);
                }
            }
            else if (category == "pvo")
            {
                // Air defense radar crosshair inside triangle
                double cx = 12.0 * s, cy = 14.8 * s;
                var ring = new Ellipse { Width = 7.4 * s, Height = 7.4 * s, Stroke = fg, StrokeThickness = 1.35 * s };
                Canvas.SetLeft(ring, cx - 3.7 * s);
                Canvas.SetTop(ring, cy - 3.7 * s);
                canvas.Children.Add(ring);
                var dot = new Ellipse { Width = 2.4 * s, Height = 2.4 * s, Fill = fg };
                Canvas.SetLeft(dot, cx - 1.2 * s);
                Canvas.SetTop(dot, cy - 1.2 * s);
                canvas.Children.Add(dot);
                canvas.Children.Add(new System.Windows.Shapes.Line { X1 = cx, Y1 = cy - 4.6 * s, X2 = cx, Y2 = cy - 2.4 * s, Stroke = fg, StrokeThickness = 1.2 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
                canvas.Children.Add(new System.Windows.Shapes.Line { X1 = cx, Y1 = cy + 2.4 * s, X2 = cx, Y2 = cy + 4.6 * s, Stroke = fg, StrokeThickness = 1.2 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
                canvas.Children.Add(new System.Windows.Shapes.Line { X1 = cx - 4.6 * s, Y1 = cy, X2 = cx - 2.4 * s, Y2 = cy, Stroke = fg, StrokeThickness = 1.2 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
                canvas.Children.Add(new System.Windows.Shapes.Line { X1 = cx + 2.4 * s, Y1 = cy, X2 = cx + 4.6 * s, Y2 = cy, Stroke = fg, StrokeThickness = 1.2 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
            }
            else if (category == "shelling")
            {
                // 8-point burst star for artillery / shelling alert
                var burst = new System.Windows.Shapes.Polygon();
                var pts = new PointCollection();
                double cx = 12.0 * s, cy = 14.8 * s;
                for (int i = 0; i < 12; i++)
                {
                    double ang = i * Math.PI / 6.0 - Math.PI / 2.0;
                    double r = (i % 2 == 0) ? 4.4 * s : 2.0 * s;
                    pts.Add(new Point(cx + Math.Cos(ang) * r, cy + Math.Sin(ang) * r));
                }
                burst.Points = pts;
                burst.Fill = fg;
                canvas.Children.Add(burst);
            }
            else if (category == "missile")
            {
                // Ballistic / Rocket silhouette angled down-left/up-right
                var rocket = new System.Windows.Shapes.Polygon();
                rocket.Points = new PointCollection()
                {
                    new Point(15.8 * s, 10.6 * s), // nose tip
                    new Point(15.2 * s, 13.6 * s),
                    new Point(12.2 * s, 16.6 * s),
                    new Point(12.5 * s, 18.4 * s), // bottom fin
                    new Point(10.8 * s, 17.4 * s),
                    new Point(9.4 * s, 18.0 * s),  // tail exhaust
                    new Point(10.0 * s, 16.6 * s),
                    new Point(9.0 * s, 14.9 * s),  // top fin
                    new Point(10.8 * s, 15.2 * s),
                    new Point(13.8 * s, 12.2 * s)
                };
                rocket.Fill = fg;
                canvas.Children.Add(rocket);
            }
            else if (category == "rain")
            {
                var drop = new System.Windows.Shapes.Polygon();
                drop.Points = new PointCollection()
                {
                    new Point(12.0 * s, 9.8 * s),
                    new Point(14.8 * s, 15.0 * s),
                    new Point(12.0 * s, 18.2 * s),
                    new Point(9.2 * s, 15.0 * s)
                };
                drop.Fill = fg;
                canvas.Children.Add(drop);
                var d1 = new System.Windows.Shapes.Line { X1 = 8.4 * s, Y1 = 15.6 * s, X2 = 7.6 * s, Y2 = 17.6 * s, Stroke = fg, StrokeThickness = 1.2 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                var d2 = new System.Windows.Shapes.Line { X1 = 16.2 * s, Y1 = 15.6 * s, X2 = 15.4 * s, Y2 = 17.6 * s, Stroke = fg, StrokeThickness = 1.2 * s, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                canvas.Children.Add(d1);
                canvas.Children.Add(d2);
            }
            else
            {
                // Exclamation mark
                var bar = new System.Windows.Shapes.Line();
                bar.X1 = 12.0 * s; bar.Y1 = 9.5 * s;
                bar.X2 = 12.0 * s; bar.Y2 = 14.8 * s;
                bar.Stroke = fg;
                bar.StrokeThickness = 2.1 * s;
                bar.StrokeStartLineCap = PenLineCap.Round;
                bar.StrokeEndLineCap = PenLineCap.Round;
                canvas.Children.Add(bar);

                var dot = new Ellipse { Width = 2.2 * s, Height = 2.2 * s, Fill = fg };
                Canvas.SetLeft(dot, 10.9 * s);
                Canvas.SetTop(dot, 16.4 * s);
                canvas.Children.Add(dot);
            }
        }
    }

    public static class HoverMarquee
    {
        private class MarqueeState
        {
            public Border Container;
            public TranslateTransform Transform;
            public double FixedWidth;
            public bool IsRunning;
        }

        public static Border Wrap(TextBlock tb, bool attachOwnHover = true, double fixedWidth = double.NaN)
        {
            tb.TextWrapping = TextWrapping.NoWrap;
            tb.TextTrimming = TextTrimming.CharacterEllipsis;

            var tt = new TranslateTransform(0, 0);
            tb.RenderTransform = tt;

            var host = new StackPanel();
            host.Orientation = Orientation.Horizontal;
            host.VerticalAlignment = VerticalAlignment.Center;

            var container = new Border();
            container.ClipToBounds = true;
            container.Background = Brushes.Transparent;
            container.Margin = tb.Margin;
            container.VerticalAlignment = tb.VerticalAlignment;
            container.HorizontalAlignment = HorizontalAlignment.Stretch;
            if (!double.IsNaN(fixedWidth))
            {
                container.Width = fixedWidth;
                container.HorizontalAlignment = HorizontalAlignment.Left;
                tb.MaxWidth = fixedWidth;
            }
            tb.Margin = new Thickness(0);
            host.Children.Add(tb);
            container.Child = host;

            var state = new MarqueeState
            {
                Container = container,
                Transform = tt,
                FixedWidth = fixedWidth,
                IsRunning = false
            };
            tb.Tag = state;

            container.SizeChanged += (s, e) =>
            {
                if (!state.IsRunning && container.ActualWidth > 1)
                {
                    tb.MaxWidth = container.ActualWidth;
                }
            };

            if (attachOwnHover)
            {
                container.MouseEnter += (s, e) => SetHovered(tb, true);
                container.MouseLeave += (s, e) => SetHovered(tb, false);
            }
            tb.Unloaded += (s, e) => SetHovered(tb, false);

            return container;
        }

        public static double MeasureNaturalWidth(TextBlock tb)
        {
            if (tb == null || string.IsNullOrEmpty(tb.Text)) return 0;
            var ft = new FormattedText(
                tb.Text,
                CultureInfo.CurrentUICulture,
                tb.FlowDirection,
                new Typeface(tb.FontFamily, tb.FontStyle, tb.FontWeight, tb.FontStretch),
                tb.FontSize,
                Brushes.Black);
            return ft.WidthIncludingTrailingWhitespace;
        }

        public static void SetHovered(TextBlock tb, bool hovered)
        {
            if (tb == null) return;
            var state = tb.Tag as MarqueeState;
            if (state == null) return;

            if (!hovered)
            {
                if (state.IsRunning || state.Transform.X != 0)
                {
                    state.Transform.BeginAnimation(TranslateTransform.XProperty, null);
                    state.Transform.X = 0;
                    tb.TextTrimming = TextTrimming.CharacterEllipsis;
                    double restW = !double.IsNaN(state.FixedWidth)
                        ? state.FixedWidth
                        : (state.Container.ActualWidth > 1 ? state.Container.ActualWidth : double.PositiveInfinity);
                    tb.MaxWidth = restW;
                    state.IsRunning = false;
                }
                return;
            }

            double avail = state.Container.ActualWidth;
            if (avail <= 1 && !double.IsNaN(state.FixedWidth)) avail = state.FixedWidth;
            if (avail <= 1) return;

            double natural = MeasureNaturalWidth(tb);
            if (natural <= avail + 1.5) return;

            double overflow = (natural - avail) + 14.0;
            double scrollSec = Math.Max(1.6, overflow / 40.0);

            tb.TextTrimming = TextTrimming.None;
            tb.MaxWidth = double.PositiveInfinity;
            state.IsRunning = true;

            var anim = new System.Windows.Media.Animation.DoubleAnimationUsingKeyFrames();
            anim.RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever;
            anim.KeyFrames.Add(new System.Windows.Media.Animation.LinearDoubleKeyFrame(0, System.Windows.Media.Animation.KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.0))));
            anim.KeyFrames.Add(new System.Windows.Media.Animation.LinearDoubleKeyFrame(0, System.Windows.Media.Animation.KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.35))));
            anim.KeyFrames.Add(new System.Windows.Media.Animation.LinearDoubleKeyFrame(-overflow, System.Windows.Media.Animation.KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.35 + scrollSec))));
            anim.KeyFrames.Add(new System.Windows.Media.Animation.LinearDoubleKeyFrame(-overflow, System.Windows.Media.Animation.KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.35 + scrollSec + 0.9))));
            anim.KeyFrames.Add(new System.Windows.Media.Animation.LinearDoubleKeyFrame(0, System.Windows.Media.Animation.KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.35 + scrollSec + 1.45))));
            anim.KeyFrames.Add(new System.Windows.Media.Animation.LinearDoubleKeyFrame(0, System.Windows.Media.Animation.KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.35 + scrollSec + 1.85))));

            state.Transform.BeginAnimation(TranslateTransform.XProperty, anim);
        }
    }

    public class UpdateDialog : Window
    {
        private Program _app;
        private TextBlock _txtStatus;
        private TextBox _txtNotes;
        private ProgressBar _progress;
        private Button _btnAction;
        private Button _btnClose;
        private string _downloadUrl = "";
        private string _latestVer = "";

        public UpdateDialog(Program app = null)
        {
            _app = app;
            Title = "Проверка обновлений";
            Width = 420;
            Height = 320;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;

            bool isLight = ThemeManager.IsAppLight();
            Background = new SolidColorBrush(isLight ? Color.FromRgb(243, 243, 243) : Color.FromRgb(32, 32, 32));
            Foreground = new SolidColorBrush(isLight ? Color.FromRgb(24, 24, 24) : Colors.White);

            var root = new Grid { Margin = new Thickness(18) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Title
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Status
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Notes
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Progress
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Buttons

            var lblTitle = new TextBlock
            {
                Text = "🔄  Обновление RuWeatherWidget",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 6)
            };
            Grid.SetRow(lblTitle, 0);
            root.Children.Add(lblTitle);

            _txtStatus = new TextBlock
            {
                Text = "Текущая версия: v" + Program.AppVersion + " — поиск обновлений на GitHub...",
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Foreground = new SolidColorBrush(isLight ? Color.FromRgb(80, 80, 80) : Color.FromRgb(190, 190, 190)),
                Margin = new Thickness(0, 0, 0, 10)
            };
            Grid.SetRow(_txtStatus, 1);
            root.Children.Add(_txtStatus);

            _txtNotes = new TextBox
            {
                IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                FontSize = 11.5,
                Padding = new Thickness(8),
                Margin = new Thickness(0, 0, 0, 10),
                Background = new SolidColorBrush(isLight ? Colors.White : Color.FromRgb(43, 43, 43)),
                Foreground = new SolidColorBrush(isLight ? Color.FromRgb(24, 24, 24) : Color.FromRgb(230, 230, 230)),
                BorderBrush = new SolidColorBrush(isLight ? Color.FromRgb(210, 210, 210) : Color.FromRgb(65, 65, 65)),
                Visibility = Visibility.Collapsed
            };
            Grid.SetRow(_txtNotes, 2);
            root.Children.Add(_txtNotes);

            _progress = new ProgressBar
            {
                Height = 8,
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Margin = new Thickness(0, 0, 0, 12),
                Visibility = Visibility.Collapsed
            };
            Grid.SetRow(_progress, 3);
            root.Children.Add(_progress);

            var btnPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            _btnAction = new Button
            {
                Content = "Скачать и установить",
                Padding = new Thickness(14, 7, 14, 7),
                Margin = new Thickness(0, 0, 8, 0),
                FontWeight = FontWeights.SemiBold,
                Background = new SolidColorBrush(Color.FromRgb(0, 120, 215)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Visibility = Visibility.Collapsed
            };
            _btnAction.Click += delegate { StartDownloadAndInstall(); };
            btnPanel.Children.Add(_btnAction);

            _btnClose = new Button
            {
                Content = "Закрыть",
                Padding = new Thickness(14, 7, 14, 7),
                Cursor = Cursors.Hand
            };
            _btnClose.Click += delegate { Close(); };
            btnPanel.Children.Add(_btnClose);

            Grid.SetRow(btnPanel, 4);
            root.Children.Add(btnPanel);

            Content = root;
            Loaded += delegate { CheckAsync(); };
        }

        private void CheckAsync()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                    var req = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/Sh1lka/RuWeatherWidget/releases/latest");
                    req.UserAgent = "RuWeatherWidget/" + Program.AppVersion;
                    req.Accept = "application/vnd.github.v3+json";
                    req.Timeout = 8000;

                    string json;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        json = sr.ReadToEnd();
                    }

                    var mTag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                    var mUrl = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]*RuWeatherWidget_Setup\\.exe)\"");
                    var mBody = Regex.Match(json, "\"body\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");

                    string tag = mTag.Success ? mTag.Groups[1].Value.TrimStart('v', 'V') : "";
                    string dlUrl = mUrl.Success ? mUrl.Groups[1].Value : "";
                    string body = mBody.Success ? Regex.Unescape(mBody.Groups[1].Value) : "";

                    Version curV, remV;
                    bool hasUpdate = !string.IsNullOrEmpty(tag) &&
                                     !string.IsNullOrEmpty(dlUrl) &&
                                     Version.TryParse(Program.AppVersion, out curV) &&
                                     Version.TryParse(tag, out remV) &&
                                     remV > curV;

                    Dispatcher.Invoke(new Action(() =>
                    {
                        if (_app != null) _app.SetUpdateAvailability(hasUpdate, hasUpdate ? tag : "");
                        if (hasUpdate)
                        {
                            _latestVer = tag;
                            _downloadUrl = dlUrl;
                            _txtStatus.Text = "Доступна новая версия: v" + tag + " (установлена: v" + Program.AppVersion + ")";
                            _txtStatus.Foreground = new SolidColorBrush(Color.FromRgb(76, 194, 255));
                            _txtNotes.Text = string.IsNullOrWhiteSpace(body) ? "Улучшения стабильности и исправления." : body.Trim();
                            _txtNotes.Visibility = Visibility.Visible;
                            _btnAction.Visibility = Visibility.Visible;
                        }
                        else
                        {
                            _txtStatus.Text = "✅ У вас установлена последняя версия (v" + Program.AppVersion + ").";
                        }
                    }));
                }
                catch (Exception ex)
                {
                    Dispatcher.Invoke(new Action(() =>
                    {
                        _txtStatus.Text = "Ошибка проверки обновлений: " + ex.Message;
                    }));
                }
            });
        }

        private void StartDownloadAndInstall()
        {
            if (string.IsNullOrEmpty(_downloadUrl)) return;
            _btnAction.IsEnabled = false;
            _btnClose.IsEnabled = false;
            _progress.Value = 0;
            _progress.Visibility = Visibility.Visible;
            _txtStatus.Text = "Скачивание установщика v" + _latestVer + "...";

            string tempExe = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "RuWeatherWidget_Setup_Update.exe");
            try { if (File.Exists(tempExe)) File.Delete(tempExe); } catch { }

            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                var wc = new WebClient();
                wc.Headers.Add("User-Agent", "RuWeatherWidget/" + Program.AppVersion);
                wc.DownloadProgressChanged += (s, e) =>
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _progress.Value = e.ProgressPercentage;
                        _txtStatus.Text = string.Format("Скачивание v{0}: {1}% ({2} КБ / {3} КБ)",
                            _latestVer, e.ProgressPercentage, e.BytesReceived / 1024, e.TotalBytesToReceive / 1024);
                    }));
                };
                wc.DownloadFileCompleted += (s, e) =>
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (e.Error != null)
                        {
                            _txtStatus.Text = "Ошибка скачивания: " + e.Error.Message;
                            _btnAction.IsEnabled = true;
                            _btnClose.IsEnabled = true;
                            return;
                        }
                        try
                        {
                            if (!File.Exists(tempExe) || new FileInfo(tempExe).Length < 100000)
                            {
                                _txtStatus.Text = "Ошибка: скачанный файл повреждён.";
                                _btnAction.IsEnabled = true;
                                _btnClose.IsEnabled = true;
                                return;
                            }
                            _txtStatus.Text = "Запуск установщика...";
                            Process.Start(new ProcessStartInfo(tempExe) { UseShellExecute = true });
                            Close();
                        }
                        catch (Exception ex)
                        {
                            _txtStatus.Text = "Ошибка запуска установщика: " + ex.Message;
                            _btnAction.IsEnabled = true;
                            _btnClose.IsEnabled = true;
                        }
                    }));
                };
                wc.DownloadFileAsync(new Uri(_downloadUrl), tempExe);
            }
            catch (Exception ex)
            {
                _txtStatus.Text = "Ошибка: " + ex.Message;
                _btnAction.IsEnabled = true;
                _btnClose.IsEnabled = true;
            }
        }
    }
}