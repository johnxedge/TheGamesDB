using Newtonsoft.Json.Linq;
using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace TgdbMetadata
{
    public class TgdbSettings : ObservableObject
    {
        private string apiKey = "";
        public string ApiKey { get => apiKey; set => SetValue(ref apiKey, value); }
    }

    public class TgdbSettingsViewModel : ObservableObject, ISettings
    {
        private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

        private readonly TgdbPlugin plugin;
        private TgdbSettings editingClone;

        private TgdbSettings settings;
        public TgdbSettings Settings { get => settings; set => SetValue(ref settings, value); }

        private string testResult = "";
        public string TestResult { get => testResult; set => SetValue(ref testResult, value); }

        private bool isTesting;
        public bool IsTesting { get => isTesting; set => SetValue(ref isTesting, value); }

        public RelayCommand TestCommand { get; }

        public TgdbSettingsViewModel(TgdbPlugin plugin)
        {
            this.plugin = plugin;
            Settings = plugin.LoadPluginSettings<TgdbSettings>() ?? new TgdbSettings();
            TestCommand = new RelayCommand(async () => await TestKeyAsync());
        }

        public void BeginEdit() { editingClone = Serialization.GetClone(Settings); }
        public void CancelEdit() { Settings = editingClone; }
        public void EndEdit() { plugin.SavePluginSettings(Settings); }

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Settings.ApiKey))
                errors.Add("Debes introducir tu API key de TheGamesDB.");
            return errors.Count == 0;
        }

        private async Task TestKeyAsync()
        {
            if (IsTesting) return;

            var key = Settings.ApiKey?.Trim();
            if (string.IsNullOrEmpty(key))
            {
                TestResult = "Introduce primero tu API key.";
                return;
            }

            IsTesting = true;
            TestResult = "Probando conexión...";

            try
            {
                var url = "https://api.thegamesdb.net/v1/Genres?apikey=" + Uri.EscapeDataString(key);
                var resp = await http.GetAsync(url);
                var body = await resp.Content.ReadAsStringAsync();
                var code = (int)resp.StatusCode;

                if (resp.IsSuccessStatusCode)
                {
                    string restante = null;
                    try { restante = (string)JObject.Parse(body)["remaining_monthly_allowance"]; } catch { }
                    TestResult = "✔ Conexión correcta, la clave es válida."
                        + (restante != null ? $" Peticiones restantes este mes: {restante}." : "");
                }
                else if (code == 401 || code == 403)
                    TestResult = "✖ La API key no es válida o no tiene permiso.";
                else if (code == 429)
                    TestResult = "⚠ Has superado el límite de peticiones de la clave.";
                else
                    TestResult = $"✖ Error del servidor (HTTP {code}).";
            }
            catch (TaskCanceledException)
            {
                TestResult = "✖ Tiempo de espera agotado. Revisa tu conexión.";
            }
            catch (HttpRequestException)
            {
                TestResult = "✖ No se pudo conectar. Revisa tu conexión a internet.";
            }
            catch (Exception ex)
            {
                TestResult = "✖ Error inesperado: " + ex.Message;
            }
            finally
            {
                IsTesting = false;
            }
        }
    }
}
