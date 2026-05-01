using Vector2 = System.Numerics.Vector2;

namespace HockeyGame {
    public class Puck {

        public Vector2 Position;
        public Vector2 Velocity;
        public float Radius = 20f;
        public float Mass = 0.05f; // 50g

        public Puck(Vector2 initialPosition) {
            this.Position = initialPosition;
            this.Velocity = Vector2.Zero;
        }

        public void Update(float deltaTime) {
            // 1. まず物理計算（加速度 a = F / m）を行う
            Vector2 acceleration = CalculateAcceleration();

            // 2. 速度の更新
            Velocity += acceleration * deltaTime;

            // 3. 速度の大きさを取得
            float currentSpeed = Velocity.Length();

            // 4. 速度のクランプ（上限・下限の強制適用）
            float maxSpeed = 20.0f;
            float minSpeed = PhysicsConstants.MinActiveSpeed;

            if (currentSpeed > maxSpeed) {
                // 上限超え
                Velocity = Vector2.Normalize(Velocity) * maxSpeed;
            } else if (currentSpeed < minSpeed) {
                // 下限未満（停止させないための処理）
                if (currentSpeed < 0.001f) {
                    // 完全に止まっている、または計算誤差レベルなら、
                    // 適当な方向（例：右方向）に最低速度で押し出す
                    Velocity = new Vector2(minSpeed, 0);
                } else {
                    // 動いているなら、その方向を維持したまま速度を最低値まで引き上げる
                    Velocity = Vector2.Normalize(Velocity) * minSpeed;
                }
            }

            // 5. 座標の更新
            Position += Velocity * deltaTime * PhysicsConstants.MeterToPixel;
        }

        private Vector2 CalculateAcceleration() {
            // 空気抵抗: Fa = -k * |v| * v
            Vector2 airResistance = -PhysicsConstants.DragCoefficient * Velocity.Length() * Velocity;

            // 動摩擦: Ff = -μ * m * g * (v / |v|)
            Vector2 friction = -PhysicsConstants.FrictionCoefficient * Mass * PhysicsConstants.Gravity * Vector2.Normalize(Velocity);

            return (airResistance + friction) / Mass;
        }
    }
}