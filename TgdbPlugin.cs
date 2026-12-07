using Playnite.SDK;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.Windows.Controls;

namespace TgdbMetadata
{
    public class TgdbPlugin : MetadataPlugin
    {
        public TgdbSettingsViewModel SettingsVM { get; }

        public override Guid Id { get; } = Guid.Parse("1f4de1c1-21d0-4867-b23d-d1be2d509db9");
        public override string Name => "TheGamesDB";

        public override List<MetadataField> SupportedFields { get; } = new List<MetadataField>
        {
            MetadataField.Description,
            MetadataField.CoverImage,
            MetadataField.ReleaseDate,
            MetadataField.Genres,
            MetadataField.Developers,
            MetadataField.Publishers
        };

        public TgdbPlugin(IPlayniteAPI api) : base(api)
        {
            SettingsVM = new TgdbSettingsViewModel(this);
            Properties = new MetadataPluginProperties { HasSettings = true };
        }

        public override ISettings GetSettings(bool firstRunSettings) => SettingsVM;

        public override UserControl GetSettingsView(bool firstRunSettings) => new TgdbSettingsView();

        public override OnDemandMetadataProvider GetMetadataProvider(MetadataRequestOptions options)
            => new TgdbProvider(options, this);
    }
}
