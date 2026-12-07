using System.Collections.Generic;

namespace Game.UI
{
    public interface ICurrencyBarOwner
    {
        IReadOnlyList<CurrencyType> CurrencyTypeList { get; }
    }
}
