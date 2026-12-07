namespace Game.Combat
{
    public class MeteorAim
    {
        public FieldRock Rock;

        public float X;

        public float Y;

        public float Speed;

        public float T;

        public bool Shown;

        public float TrackSeconds;

        public float LockSeconds;

        public float FollowSpeed;

        public bool Locked => T >= TrackSeconds;
    }
}
