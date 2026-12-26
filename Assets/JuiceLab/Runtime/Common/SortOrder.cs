namespace JuiceLab
{
    /// <summary>What is drawn in front of what, in one list. A higher number is drawn later, so it is in front.</summary>
    public static class SortOrder
    {
        public const int Scenery = -100;
        public const int BoardFrame = 0;
        public const int Cell = 1;
        public const int Item = 5;
        public const int DraggedItem = 9;
        public const int Dim = 20;
        public const int Rays = 22;
        public const int ChestShadow = 24;
        public const int ChestBase = 25;
        public const int ChestLid = 26;
        public const int Prize = 28;
        public const int Particles = 30;
        public const int Flash = 35;
        public const int Hud = 50;
        public const int FlyingCoin = 60;
    }
}
