namespace Game.ActionScript.Weapon
{
    public sealed class FireTag : StatementTag
    {
        public override string Name => "fire";
        public override int Order => 10;
        public override TagKind Kind => TagKind.Block;
        public override string[] InArray => new[] { "@body" };
        public override string Emit => "Fire";
        public override string[] RequiresOneOfArray => new[] { "visual", "weapon" };
        public override string RequiresOneOfMessage => "visual 이나 weapon 중 하나는 줘야 한다";
        public override string Summary => "쏜다. 발사 파라미터가 전부 여기 있다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("visual") { Type = "name", Hint = "Weapon/Visual 의 시트 이름. [visual] 로 따로 적어도 된다" },
        };

        public override TagEmitField[] EmitFieldArray => new[]
        {
            new TagEmitField { Child = "visual", Field = "Visual", Arg = 0 },
            new TagEmitField { Child = "weapon", Field = "Weapon" },
            new TagEmitField { Child = "count", Field = "ShotCount" },
            new TagEmitField { Child = "spread", Field = "SpreadAngle" },
            new TagEmitField { Child = "spread grow", Field = "SpreadGrowPerShot" },
            new TagEmitField { Child = "angle offset", Field = "AimOffsetAngle" },
            new TagEmitField { Child = "angle step", Field = "AngleStepPerShot" },
            new TagEmitField { Child = "sweep angle", Field = "SweepAngle" },
            new TagEmitField { Child = "sweep speed", Field = "SweepSpeed" },
            new TagEmitField { Child = "barrel pairs", Field = "BarrelPairs" },
            new TagEmitField { Child = "barrel gap", Field = "BarrelGap" },
            new TagEmitField { Child = "barrel step", Field = "BarrelStep" },
            new TagEmitField { Child = "barrel phase", Field = "BarrelPhaseStep" },
            new TagEmitField { Child = "origin", Field = "OriginMode" },
            new TagEmitField { Child = "origin spread", Field = "OriginSpread" },
            new TagEmitField { Child = "origin inset", Field = "OriginInset" },
            new TagEmitField { Child = "converge", Field = "OriginConvergeDistance" },
            new TagEmitField { Child = "target", Field = "AimMode" },
            new TagEmitField { Child = "aim lead", Field = "AimLeadSeconds" },
            new TagEmitField { Child = "aim range", Field = "AimRange" },
            new TagEmitField { Child = "aim line", Field = "AimLineLength" },
            new TagEmitField { Child = "emit", Field = "EmitKind" },
            new TagEmitField { Child = "emit width", Field = "EmitWidth" },
            new TagEmitField { Child = "emit angle", Field = "EmitAngle" },
            new TagEmitField { Child = "emit length", Field = "EmitLength" },
            new TagEmitField { Child = "emit duration", Field = "EmitDuration" },
            new TagEmitField { Child = "emit grow speed", Field = "EmitGrowSpeed" },
            new TagEmitField { Child = "emit noise amplitude", Field = "EmitNoiseAmplitude" },
            new TagEmitField { Child = "emit noise frequency", Field = "EmitNoiseFrequency" },
            new TagEmitField { Child = "life", Field = "LifeSeconds" },
            new TagEmitField { Child = "on death", Field = "OnDeathWeaponCode" },
            new TagEmitField { Child = "carry", Field = "CarryWeaponCode" },
            new TagEmitField { Child = "carry interval", Field = "CarryInterval" },
            new TagEmitField { Child = "handler", Field = "Handler" },
        };
    }
}
