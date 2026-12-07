namespace Game.DataLoader
{
    public class ElpisConfigDataContainer : ElpisConfigDataSingleContainer
    {
        public float CameraOffsetY => (Data.ElpisScreenPositionY - 0.5f) * Game.Combat.CombatContext.ViewH;
    }
}
