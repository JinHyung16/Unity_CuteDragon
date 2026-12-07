namespace Game.ActionScript.Move
{
    public sealed class MoveVocabulary : TagCategoryHead
    {
        public override string Name => "move";

        public override string Note => "이동식 항. 계통 중립이다 — 무기 탄도 적 편대도 같은 수학을 쓴다. 공식은 항마다 자기 클래스가 갖고(TagCategory/Move) 평가기는 순서대로 부르기만 한다.";

        public override TagRules Rules => new TagRules
        {
            ExclusiveArray = new[] { "linear", "spiral", "orbit" },
            ExclusiveMessage = "전진을 정하는 항은 하나만 쓴다",
            RequiresLinearArray = new[] { "turn", "waypoint", "homing" },
            RequiresLinearMessage = "linear 를 굽히는 항이라 spiral · orbit 과 같이 못 쓴다",
            NoDuplicate = true,
        };
    }
}
