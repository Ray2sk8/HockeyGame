using System.Numerics;

namespace HockeyGame {
    public class Mallet {
        public Vector2 Position;
        public Vector2 Velocity; // マウス移動速度から計算
        public float Radius = 30f; // パックより大きく設定
        public float Mass = 0.5f;  // パックより重く設定

        public Mallet(Vector2 initialPosition) {
            Position = initialPosition;
            Velocity = Vector2.Zero;
        }

        // 前フレームの座標から速度を推定する
        public void UpdateVelocity(Vector2 newPosition, float deltaTime) {
            if (deltaTime > 0) {
                Velocity = (newPosition - Position) / deltaTime;
                Position = newPosition;
            }
        }
    }
}
