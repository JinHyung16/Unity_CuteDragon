using System;
using System.Collections.Generic;

namespace Game.Utility
{
    public static class Log
    {
        public static int ErrorCount;
        public static bool Verbose;
        private static readonly HashSet<string> _seen = new HashSet<string>();

        public static void LogInfo(string message)
        {
            if (Verbose) Console.Error.WriteLine("[info] " + message);
        }

        public static void Warning(string message)
        {
            if (Verbose && _seen.Add(message)) Console.Error.WriteLine("[warn] " + message);
        }

        public static void Error(string message)
        {
            ErrorCount++;
            if (_seen.Add(message)) Console.Error.WriteLine("[error] " + message);
        }

        public static void Assert(bool condition, string message,
            [global::System.Runtime.CompilerServices.CallerFilePath] string file = "",
            [global::System.Runtime.CompilerServices.CallerLineNumber] int line = 0,
            [global::System.Runtime.CompilerServices.CallerMemberName] string member = "")
        {
            if (condition) return;
            ErrorCount++;
            var key = message + member + line;
            if (_seen.Add(key)) Console.Error.WriteLine("[assert] " + message + " at " + member + " (" + global::System.IO.Path.GetFileName(file) + ":" + line + ")");
        }
    }
}
