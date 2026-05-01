using System;
using System.Numerics;

namespace HockeyGame {
    public class CPUMallet : Mallet {
        public float MaxSpeed = 8.0f;        // CPUの最大移動速度 (m/s)
        public Vector2 HomePosition;         // 待機場所（ゴール前など）
        private float _reactionTerritoryY;   // 反応するY座標の境界

        public CPUMallet(Vector2 initialPosition, float boundaryY) : base(initialPosition) {
            this.HomePosition = initialPosition;
            this._reactionTerritoryY = boundaryY;
        }

        /// <summary>
        /// CPUの思考ロジック
        /// </summary>
        public void Think(Puck puck, float deltaTime) {
            Vector2 targetPosition;

            // 1. ターゲットの決定
            if (IsPuckInMyTerritory(puck)) {
                // パックが自分の背後（上側）に回り込んでいるか判定
                if (puck.Position.Y < this.Position.Y) {
                    // 【緊急事態】パックが自分とゴールの間にある場合
                    // 予測ではなく、パックの現在位置を直接ターゲットにする
                    targetPosition = puck.Position;
                } else {
                    // 通常時：予測ロジックを用いて先回りする
                    targetPosition = PredictPuckIntercept(puck);
                }
            } else {
                // 自陣にない：ホームポジションに戻る
                targetPosition = HomePosition;
            }

            // 2. 移動ベクトルの算出
            // 現在地からターゲットへのベクトル
            Vector2 diff = targetPosition - this.Position;
            float distance = diff.Length();

            if (distance > 1.0f) // ある程度の距離がある場合のみ移動
            {
                // ターゲットへの方向を正規化
                Vector2 direction = Vector2.Normalize(diff);

                // 速度の決定（距離に応じて加速、ただしMaxSpeedでクランプ）
                // 物理的な「重さ」を感じさせるため、deltaTimeを用いて座標を更新
                Vector2 desiredVelocity = direction * MaxSpeed;

                // 座標の更新 (P = P + V * dt * pixelScale)
                // プレイヤーのように直接座標を上書きせず、速度感を持たせる
                this.Velocity = desiredVelocity;
                this.Position += this.Velocity * deltaTime * PhysicsConstants.MeterToPixel;
            } else {
                this.Velocity = Vector2.Zero;
            }

            // 3. 移動範囲の制限（CPUがセンターラインを越えないようにする）
            // 移動処理（前回のMaxSpeed制限付き移動を適用）
            MoveTo(targetPosition, deltaTime);
            ClampToTerritory();
        }


        //public void Think(Puck puck, float deltaTime) {
        //    Vector2 targetPosition;

        //    // パックが自分の方に向かってきているか判定
        //    bool isPuckComing = puck.Velocity.Y < 0;

        //    if (isPuckComing && puck.Position.Y > this.Position.Y) {
        //        // --- 予測ロジックの開始 ---
        //        targetPosition = PredictPuckIntercept(puck);
        //    } else {
        //        // パックが遠ざかっている、または自陣より後ろにある場合はホームへ戻る
        //        targetPosition = HomePosition;
        //    }

        //    // 移動処理（前回のMaxSpeed制限付き移動を適用）
        //    MoveTo(targetPosition, deltaTime);
        //    ClampToTerritory();
        //}


        private Vector2 PredictPuckIntercept(Puck puck) {
            // パックの仮想コピーを作成して未来をシミュレート
            Vector2 virtualPos = puck.Position;
            Vector2 virtualVel = puck.Velocity;

            float timeStep = 0.016f; // 約60FPS相当の刻み
            int maxSteps = 60;       // 最大約1秒先まで予測

            for (int i = 0; i < maxSteps; i++) {
                // 1. 物理減衰の適用（摩擦・空気抵抗を簡略化して計算）
                float speed = virtualVel.Length();
                if (speed > 0.1f) {
                    // PhysicsConstantsに基づいた減速（a = F/m）
                    Vector2 drag = -PhysicsConstants.DragCoefficient * speed * virtualVel;
                    Vector2 friction = -PhysicsConstants.FrictionCoefficient * 0.05f * 9.81f * Vector2.Normalize(virtualVel);
                    virtualVel += ((drag + friction) / 0.05f) * timeStep;
                }

                // 2. 移動更新
                virtualPos += virtualVel * timeStep * PhysicsConstants.MeterToPixel;

                // 3. 仮想的な壁反射（シミュレーション内での跳ね返り）
                if (virtualPos.X - puck.Radius < 0 || virtualPos.X + puck.Radius > 800) { // 800はWidth
                    virtualVel.X *= -0.8f;
                }

                // 4. 迎撃ラインに到達したか？
                // CPUが守備を固めたいY座標（例：ゴール前50px）に達したらそこを目標とする
                if (virtualPos.Y <= this.Position.Y + 20) {
                    return new Vector2(virtualPos.X, this.Position.Y);
                }
            }

            // 予測しきれなかった場合は現在のパックのX座標を目指す
            return new Vector2(puck.Position.X, this.Position.Y);
        }



        private bool IsPuckInMyTerritory(Puck puck) {
            // 上半分をCPU陣地とする場合
            return puck.Position.Y < _reactionTerritoryY;
        }

        private void ClampToTerritory() {
            // Y座標がセンターライン（_reactionTerritoryY）を超えないように制限
            if (this.Position.Y > _reactionTerritoryY - this.Radius) {
                this.Position.Y = _reactionTerritoryY - this.Radius;
                this.Velocity.Y = 0;
            }
            // 画面上端の制限
            if (this.Position.Y < this.Radius) {
                this.Position.Y = this.Radius;
                this.Velocity.Y = 0;
            }
        }

        /// <summary>
        /// 指定されたターゲット座標に向かって、最大速度の範囲内で移動する
        /// </summary>
        /// <param name="targetPosition">移動目標地点</param>
        /// <param name="deltaTime">フレーム経過時間</param>
        private void MoveTo(Vector2 targetPosition, float deltaTime) {
            // 1. 現在地からターゲットへのベクトルを算出
            Vector2 diff = targetPosition - this.Position;
            float distance = diff.Length();

            // 2. 目標地点に十分近い場合は停止（微振動/Jitterの防止）
            // このしきい値がないと、目標地点を行き過ぎて戻るを繰り返し、震えて見えます
            if (distance < 2.0f) {
                this.Velocity = Vector2.Zero;
                this.Position = targetPosition; // 位置を完全に一致させる
                return;
            }

            // 3. 移動方向の決定
            Vector2 direction = Vector2.Normalize(diff);

            // 4. 速度の算出
            // 目標が遠い時は MaxSpeed、近い時は距離に比例して減速（スムーズな停止）
            float arrivalDistance = 50.0f; // 減速を開始する距離(pixel)
            float speedFactor = Math.Min(1.0f, distance / arrivalDistance);
            this.Velocity = direction * this.MaxSpeed * speedFactor;

            // 5. 座標の更新
            // 物理定数のピクセル倍率を考慮して移動量を加算
            this.Position += this.Velocity * deltaTime * PhysicsConstants.MeterToPixel;
        }


    }
}