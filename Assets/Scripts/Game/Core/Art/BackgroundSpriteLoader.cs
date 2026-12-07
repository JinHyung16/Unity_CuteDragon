namespace Game.Core
{
    public sealed class BackgroundSpriteLoader : SpriteLoader
    {
        public override ArtCategoryType Category => ArtCategoryType.Background;

        public override string[] PathKeyArray => new string[] { "bg", "terrain" };
    }
}
