using Newtonsoft.Json.Linq;
using Playnite.SDK;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;

namespace TgdbMetadata
{
    public class TgdbProvider : OnDemandMetadataProvider
    {
        private static readonly ILogger logger = LogManager.GetLogger();
        private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        private const string Base = "https://api.thegamesdb.net/v1";
        private static readonly Dictionary<string, JToken> cache = new Dictionary<string, JToken>();

        private readonly MetadataRequestOptions options;
        private readonly TgdbPlugin plugin;

        private JObject game;
        private string boxartBase;
        private JToken boxartList;
        private bool searched;

        public TgdbProvider(MetadataRequestOptions options, TgdbPlugin plugin)
        {
            this.options = options;
            this.plugin = plugin;
        }

        public override List<MetadataField> AvailableFields => plugin.SupportedFields;

        private string ApiKey => plugin.SettingsVM.Settings.ApiKey?.Trim();

        private JToken Get(string url)
        {
            var json = http.GetStringAsync(url).GetAwaiter().GetResult();
            return JToken.Parse(json);
        }

        private void Search()
        {
            if (searched) return;
            searched = true;

            if (string.IsNullOrWhiteSpace(ApiKey))
            {
                if (!options.IsBackgroundDownload)
                {
                    plugin.PlayniteApi.Dialogs.ShowErrorMessage(
                        "Configura tu API key de TheGamesDB en los ajustes del plugin.", "TheGamesDB");
                }
                return;
            }

            try
            {
                var name = Uri.EscapeDataString(options.GameData.Name);
                var url = $"{Base}/Games/ByGameName?apikey={Uri.EscapeDataString(ApiKey)}&name={name}" +
                          "&fields=overview,genres,publishers,developers&include=boxart";
                var root = Get(url);

                var games = root["data"]?["games"] as JArray;
                if (games == null || games.Count == 0) return;

                JToken chosen = games[0];
                if (!options.IsBackgroundDownload && games.Count > 1)
                {
                    var map = new Dictionary<GenericItemOption, JToken>();
                    foreach (var g in games)
                    {
                        var opt = new GenericItemOption(
                            (string)g["game_name"],
                            $"{(string)g["release_date"]}  (ID {(string)g["id"]})");
                        map[opt] = g;
                    }
                    var all = map.Keys.ToList();
                    var sel = plugin.PlayniteApi.Dialogs.ChooseItemWithSearch(
                        all,
                        q => all.Where(i => i.Name.IndexOf(q ?? "", StringComparison.OrdinalIgnoreCase) >= 0).ToList(),
                        options.GameData.Name,
                        "TheGamesDB");
                    if (sel == null) return;
                    chosen = map[sel];
                }

                game = (JObject)chosen;
                boxartBase = (string)root["include"]?["boxart"]?["base_url"]?["original"];
                boxartList = root["include"]?["boxart"]?["data"]?[(string)game["id"]];
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Error consultando TheGamesDB");
            }
        }

        public override string GetDescription(GetMetadataFieldArgs args)
        {
            Search();
            return (string)game?["overview"];
        }

        public override MetadataFile? GetCoverImage(GetMetadataFieldArgs args)
        {
            Search();
            if (boxartList == null || boxartBase == null) return null;
            var front = boxartList.FirstOrDefault(b =>
                (string)b["type"] == "boxart" && (string)b["side"] == "front");
            if (front == null) return null;
            return new MetadataFile(boxartBase + (string)front["filename"]);
        }

        public override ReleaseDate? GetReleaseDate(GetMetadataFieldArgs args)
        {
            Search();
            var s = (string)game?["release_date"];
            return DateTime.TryParse(s, out var d) ? new ReleaseDate(d) : (ReleaseDate?)null;
        }

        public override IEnumerable<MetadataProperty> GetGenres(GetMetadataFieldArgs args)
        {
            Search();
            return Resolve("Genres", "genres", game?["genres"]);
        }

        public override IEnumerable<MetadataProperty> GetDevelopers(GetMetadataFieldArgs args)
        {
            Search();
            return Resolve("Developers", "developers", game?["developers"]);
        }

        public override IEnumerable<MetadataProperty> GetPublishers(GetMetadataFieldArgs args)
        {
            Search();
            return Resolve("Publishers", "publishers", game?["publishers"]);
        }

        private IEnumerable<MetadataProperty> Resolve(string endpoint, string key, JToken ids)
        {
            if (ids == null || !ids.HasValues || string.IsNullOrWhiteSpace(ApiKey)) return null;
            try
            {
                JToken list;
                lock (cache)
                {
                    if (!cache.TryGetValue(endpoint, out list))
                    {
                        list = Get($"{Base}/{endpoint}?apikey={Uri.EscapeDataString(ApiKey)}")["data"]?[key];
                        cache[endpoint] = list;
                    }
                }
                return ids.Select(id => (string)list?[(string)id]?["name"])
                          .Where(n => !string.IsNullOrEmpty(n))
                          .Select(n => (MetadataProperty)new MetadataNameProperty(n))
                          .ToList();
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Error resolviendo " + endpoint);
                return null;
            }
        }
    }
}
