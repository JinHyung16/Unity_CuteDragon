namespace Game.Condition
{
    public interface IConditionFunction
    {
        string Name { get; }

        bool Execute(string[] args);
    }
}
