using System.Collections.Generic;
using System.IO;

namespace Game.ActionScript
{
    public static class TagVocabularyWriter
    {
        public static IEnumerable<ActionTagList> Catalogs()
        {
            for(int i = 0; i < TagRegistry.CategoryOrderArray.Length; ++i)
            {
                yield return TagRegistry.Build(TagRegistry.CategoryOrderArray[i]);
            }
        }

        public static List<string> WriteAll(string vocabularyDir)
        {
            Directory.CreateDirectory(vocabularyDir);
            var written = new List<string>();

            foreach (var list in Catalogs())
            {
                var name = list.Category + ".tags.json";
                var path = Path.Combine(vocabularyDir, name);
                var text = ActionTagJson.Write(list);
                if (File.Exists(path) && File.ReadAllText(path) == text)
                {
                    continue;
                }
                File.WriteAllText(path, text);
                written.Add(name + " (태그 " + list.TagList.Count + "개 · 조건 비교 " + list.ComparisonList.Count + "가지)");
            }
            return written;
        }

        public static int TagCount()
        {
            int total = 0;
            foreach (var list in Catalogs())
            {
                total += list.TagList.Count;
            }
            return total;
        }
    }
}
