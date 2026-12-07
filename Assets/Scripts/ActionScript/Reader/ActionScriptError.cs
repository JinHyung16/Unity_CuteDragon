using System.Collections.Generic;
using System.Text;

namespace Game.ActionScript
{
    public struct ActionScriptError
    {
        public string File;
        public int Line;
        public int Column;
        public string Message;

        public override string ToString()
        {
            return File + ":" + Line + ":" + Column + " — " + Message;
        }
    }

    public class ActionScriptErrors
    {
        private List<ActionScriptError> _errorList = new List<ActionScriptError>();

        public int Count => _errorList.Count;

        public IReadOnlyList<ActionScriptError> AllList => _errorList;

        public void Add(string file, int line, int column, string message)
        {
            _errorList.Add(new ActionScriptError { File = file, Line = line, Column = column, Message = message });
        }

        public string Format()
        {
            var text = new StringBuilder();
            for(int i = 0; i < _errorList.Count; ++i)
            {
                text.Append("  ").Append(_errorList[i].ToString()).Append('\n');
            }
            return text.ToString();
        }
    }
}
