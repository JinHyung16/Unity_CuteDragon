using System.Collections.Generic;

namespace Game.ActionScript.Common
{
    public sealed class CommonVocabulary : TagCategoryHead
    {
        public override string Name => "common";
        public override string Note => "자동 생성 파일이다. 직접 고치지 않는다 — 진실 소스는 C# 의 태그 카탈로그고, Tools/ActionScript/Generate Tags 가 이 파일을 쓴다.";
        public override string Comment => "#";
        public override int Indent => 4;

        public override KeyValuePair<string, string>[] UnitArray => new[]
        {
            new KeyValuePair<string, string>("ms", "밀리초 정수"),
            new KeyValuePair<string, string>("deg", "도. 한 바퀴 360"),
            new KeyValuePair<string, string>("deg/s", "초당 도"),
            new KeyValuePair<string, string>("px", "화면 픽셀. 전투 화면은 1208 x 2160"),
            new KeyValuePair<string, string>("px/s", "초당 픽셀"),
            new KeyValuePair<string, string>("px/s2", "초당 픽셀의 초당 증가"),
            new KeyValuePair<string, string>("ratio", "0~1 정규화 비율. 픽셀이 아니다"),
            new KeyValuePair<string, string>("percent", "퍼센트. 100 이면 두 배"),
            new KeyValuePair<string, string>("int", "정수"),
            new KeyValuePair<string, string>("float", "실수"),
            new KeyValuePair<string, string>("name", "이름"),
            new KeyValuePair<string, string>("code", "DB 의 Code 값"),
        };

        public override KeyValuePair<string, string[]>[] ScopeAliaseArray => new[]
        {
            new KeyValuePair<string, string[]>("@body", new[] { "behavior", "action", "if", "else if", "else", "repeat", "on attack" }),
        };

        public override TagSubject[] SubjectArray => new[]
        {
            new TagSubject("player") { Summary = "내 함선" },
            new TagSubject("enemy") { Summary = "전장에 살아 있는 적" },
            new TagSubject("weapon") { Summary = "이 무기" },
        };

        public override TagProperty[] PropertyArray => new[]
        {
            new TagProperty("hp") { Unit = "percent", Summary = "남은 내구 비율" },
            new TagProperty("count") { Unit = "int", Summary = "마릿수" },
            new TagProperty("level") { Unit = "int", Summary = "강화 단계" },
        };

        public override TagComparator[] ComparatorArray => new[]
        {
            new TagComparator("more") { Op = ">", Summary = "그 값보다 크다" },
            new TagComparator("less") { Op = "<", Summary = "그 값보다 작다" },
            new TagComparator("equal") { Op = "==", Summary = "그 값과 같다" },
            new TagComparator("more equal") { Op = ">=", Summary = "그 값 이상이다" },
            new TagComparator("less equal") { Op = "<=", Summary = "그 값 이하다" },
            new TagComparator("not equal") { Op = "!=", Summary = "그 값과 다르다" },
        };

        public override TagProperty[] SubjectModifierArray => new[]
        {
            new TagProperty("within") { Unit = "px", Summary = "그 반경 안으로 좁힌다" },
        };
    }
}
