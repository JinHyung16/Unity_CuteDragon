namespace Game.Core
{
    public sealed class ElpisSpriteLoader : SpriteLoader
    {
        public override ArtCategoryType Category => ArtCategoryType.Elpis;

        public override string[] PathKeyArray => new string[] { "adjutants" };
    }
}
