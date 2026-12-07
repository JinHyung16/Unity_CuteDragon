using System.Collections.Generic;
using Game.Core;

namespace Game.DataLoader
{
    public partial class OpeningStyleData
    {
        public IReadOnlyList<OpeningStyleCutData> CutList => GameRoot.Instance.OpeningStyleCutDataContainer.CutList;
    }
}
