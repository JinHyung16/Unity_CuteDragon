using System.Collections.Generic;

namespace Game.System
{
    public class ChartNode
    {
        public int Id;

        public int Floor;

        public ChartNodeType Type;
    }

    public class ChartMap
    {
        public List<ChartNode> NodeList = new List<ChartNode>(16);
    }
}
