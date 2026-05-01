namespace HockeyGame {
    public static class PhysicsConstants {
        public const float DragCoefficient = 0.005f;   // 空気抵抗係数 (k)
        public const float FrictionCoefficient = 0.15f;  // 動摩擦係数 (μ)
        public const float Gravity = 9.81f;            // 重力加速度 (g)
        public const float MeterToPixel = 100f;        // 1mあたりのピクセル数
        public const float TimeStep = 0.001f;          // 物理計算の最小単位(1ms)
        public const float StopThreshold = 0.15f;    // これ以下なら停止 (m/s)
        public const float MinActiveSpeed = 0.5f;   // 最低限維持したい速度 (m/s)
        public const float GoalWidth = 200f; // ゴールの横幅（ピクセル）
    }
}
