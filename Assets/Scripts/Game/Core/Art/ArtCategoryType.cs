namespace Game.Core
{
    public enum ArtCategoryType
    {
        None = 0,
        Background,
        Ui,
        Elpis,
        Video,
        Audio,
    }

    public static class ArtAddress
    {
        public const string AddressPrefix = "art_";
        public const string LabelPrefix = "game_art_";

        public const string AtlasLabel = LabelPrefix + "atlas";

        public static string AtlasAddress(string atlasName)
        {
            return string.IsNullOrEmpty(atlasName) ? null : AddressPrefix + "atlas_" + SnakeCase(atlasName);
        }

        public static string SnakeCase(string pascalName)
        {
            var builder = new global::System.Text.StringBuilder(pascalName.Length + 8);
            for(int i = 0; i < pascalName.Length; ++i)
            {
                var c = pascalName[i];
                if (i > 0 && char.IsUpper(c))
                {
                    var previous = pascalName[i - 1];
                    var nextIsLower = i + 1 < pascalName.Length && char.IsLower(pascalName[i + 1]);
                    if (char.IsUpper(previous) == false || nextIsLower)
                    {
                        builder.Append('_');
                    }
                }
                builder.Append(char.ToLowerInvariant(c));
            }
            return builder.ToString();
        }

        public static string ToAddress(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
            {
                return null;
            }
            return AddressPrefix + Flatten(relativePath);
        }

        public static string Flatten(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
            {
                return null;
            }
            return relativePath.Replace('/', '_').Replace('\\', '_').ToLowerInvariant();
        }

        public static string ToLabel(ArtCategoryType category)
        {
            switch (category)
            {
                case ArtCategoryType.Background: return LabelPrefix + "background";
                case ArtCategoryType.Ui: return LabelPrefix + "ui";
                case ArtCategoryType.Elpis: return LabelPrefix + "adjutant";
                case ArtCategoryType.Audio: return LabelPrefix + "audio";
                case ArtCategoryType.Video: return LabelPrefix + "video";
                default: return null;
            }
        }

        public static ArtCategoryType ToCategory(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
            {
                return ArtCategoryType.None;
            }

            var p = Flatten(relativePath);

            if (p.StartsWith("bg_") || p.StartsWith("terrain_")) return ArtCategoryType.Background;
            if (p.StartsWith("ui_")) return ArtCategoryType.Ui;
            if (p.StartsWith("adjutants_")) return ArtCategoryType.Elpis;
            if (p.StartsWith("audio_")) return ArtCategoryType.Audio;
            if (p.StartsWith("video_")) return ArtCategoryType.Video;
            return ArtCategoryType.None;
        }
    }
}
