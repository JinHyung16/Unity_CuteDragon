using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

// Unity 관리 어셈블리에서 "네임스페이스 직속 공개 타입 이름"을 뽑는다.
// 결과는 게이트가 읽는 unity_type_names.txt 로 떨어진다.
class Program
{
    static readonly string[] Guarded =
    {
        "UnityEngine",
        "UnityEngine.UI",
        "UnityEngine.EventSystems",
        "UnityEditor",
        "System",
        "System.Collections.Generic",
        "TMPro",
    };

    static int Main(string[] args)
    {
        var unityRoot = args.Length > 0
            ? args[0]
            : @"C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Data\Managed";
        if (Directory.Exists(unityRoot) == false)
        {
            Console.Error.WriteLine("Unity Managed 폴더가 없다: " + unityRoot);
            return 1;
        }

        var dlls = new List<string>();
        dlls.AddRange(Directory.GetFiles(unityRoot, "*.dll", SearchOption.AllDirectories));

        // UnityEngine.UI 와 TMPro 는 Unity 설치 폴더가 아니라 프로젝트가 구운 어셈블리에 있다.
        var scriptAssemblies = args.Length > 1
            ? args[1]
            : Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "..", "Library", "ScriptAssemblies"));
        if (Directory.Exists(scriptAssemblies))
        {
            dlls.AddRange(Directory.GetFiles(scriptAssemblies, "*.dll"));
        }
        else
        {
            Console.Error.WriteLine("ScriptAssemblies 폴더가 없다: " + scriptAssemblies);
        }
        dlls.AddRange(Directory.GetFiles(AppContext.BaseDirectory, "*.dll"));

        // 코어 어셈블리(System.Private.CoreLib)가 있어야 MetadataLoadContext 가 산다.
        var coreDir = Path.GetDirectoryName(typeof(object).Assembly.Location);
        if (string.IsNullOrEmpty(coreDir) == false)
        {
            dlls.AddRange(Directory.GetFiles(coreDir, "*.dll"));
        }

        var resolver = new PathAssemblyResolver(dlls.Distinct());
        var names = new SortedSet<string>(StringComparer.Ordinal);
        var guarded = new HashSet<string>(Guarded, StringComparer.Ordinal);

        using (var mlc = new MetadataLoadContext(resolver))
        {
            foreach (var dll in dlls.Distinct())
            {
                Assembly asm;
                try { asm = mlc.LoadFromAssemblyPath(dll); }
                catch { continue; }

                IEnumerable<Type> types;
                try { types = asm.GetExportedTypes(); }
                catch { continue; }

                foreach (var t in types)
                {
                    if (t.IsNested) continue;
                    if (t.Namespace == null) continue;
                    if (guarded.Contains(t.Namespace) == false) continue;
                    var n = t.Name;
                    var tick = n.IndexOf('`');
                    if (tick >= 0) n = n.Substring(0, tick);
                    names.Add(n);
                }
            }
        }

        var outPath = Path.Combine(Directory.GetCurrentDirectory(), "..", "unity_type_names.txt");
        outPath = Path.GetFullPath(outPath);
        using (var w = new StreamWriter(outPath, false, new System.Text.UTF8Encoding(false)))
        {
            w.NewLine = "\n";
            w.WriteLine("# 게이트가 읽는 예약 타입 이름 목록 — 손으로 고치지 않는다.");
            w.WriteLine("# 다시 만들기: 이 폴더에서  dotnet run --project unity타입목록");
            w.WriteLine("# 원본: " + unityRoot);
            w.WriteLine("# 대상 네임스페이스: " + string.Join(" ", Guarded));
            w.WriteLine("# 타입 " + names.Count + "개");
            foreach (var n in names) w.WriteLine(n);
        }
        Console.WriteLine("타입 " + names.Count + "개 -> " + outPath);
        return 0;
    }
}
