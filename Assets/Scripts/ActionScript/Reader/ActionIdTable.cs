using System.Collections.Generic;
using Game.DataLoader;

namespace Game.ActionScript
{
    public class ActionIdRecord
    {
        public string Table;
        public int Id;
        public string Code;
        public string Where;
        public bool WrittenAsId;
    }

    public static class ActionIdTable
    {
        private static List<ActionIdRecord> _resolvedList = new List<ActionIdRecord>();

        public static bool TryResolve(string tableName, object written, string where, out int id, out string error)
        {
            id = 0;
            error = null;
            if (string.IsNullOrEmpty(tableName))
            {
                error = "여기는 엑셀 표를 가리키는 자리가 아니다";
                return false;
            }

            var manager = DataManager.Instance;
            var container = manager != null ? manager.GetContainerByName(tableName) : null;
            if (container == null)
            {
                error = tableName + " 을 못 찾았다 — 데이터가 로드되지 않았다";
                return false;
            }

            if (written is double number)
            {
                if (number != (int)number)
                {
                    error = tableName + " 의 Id 는 정수다 — " + number + " 는 아니다";
                    return false;
                }
                var asId = (int)number;
                if (container.HasId(asId) == false)
                {
                    error = tableName + " 에 Id " + asId + " 인 행이 없다 — 있는 것 : " + container.CodeListing();
                    return false;
                }
                id = asId;
                _resolvedList.Add(new ActionIdRecord
                {
                    Table = tableName, Id = asId, Where = where, WrittenAsId = true,
                });
                return true;
            }

            var code = written == null ? null : written.ToString();
            if (code == null || container.TryGetIdByCode(code, out id) == false)
            {
                error = tableName + " 에 Code '" + code + "' 인 행이 없다 — 있는 것 : " + container.CodeListing();
                return false;
            }
            _resolvedList.Add(new ActionIdRecord
            {
                Table = tableName, Id = id, Code = code, Where = where, WrittenAsId = false,
            });
            return true;
        }
    }
}
