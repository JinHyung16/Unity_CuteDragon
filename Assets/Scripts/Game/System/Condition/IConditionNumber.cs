namespace Game.Condition
{
    public interface IConditionNumber
    {
        string Name { get; }

        double Value(string[] args);
    }
}
