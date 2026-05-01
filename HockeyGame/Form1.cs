using System;
using System.Diagnostics;
using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HockeyGame {
    public partial class Form1 : Form {
        [StructLayout(LayoutKind.Sequential)]
        public struct NativeMessage { public IntPtr Handle; public uint Message; public IntPtr WParam; public IntPtr LParam; public uint Time; public Point p; }
        [DllImport("user32.dll")]
        public static extern bool PeekMessage(out NativeMessage lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);

        private Puck _puck;
        private Mallet _playerMallet;
        private Stopwatch _stopwatch = new Stopwatch();
        private double _lastTime = 0;
        private CPUMallet _cpuMallet;
        // score
        private int _playerScore = 0;
        private int _cpuScore = 0;

        public Form1() {
            this.DoubleBuffered = true;
            this.ClientSize = new Size(800, 600);
            this.Text = "Strict Physics Hockey";

            // 1. 各オブジェクトの初期化
            _puck = new Puck(new Vector2(400, 300));
            _playerMallet = new Mallet(new Vector2(400, 500));
            _cpuMallet = new CPUMallet(new Vector2(400, 100), this.ClientSize.Height / 2);

            // テスト用初期速度
            _puck.Velocity = new Vector2(10.0f, -5.0f);

            // 2. タイマー開始
            _stopwatch.Start();
            Application.Idle += OnApplicationIdle;
        }

        private void OnApplicationIdle(object sender, EventArgs e) {
            while (!PeekMessage(out _, IntPtr.Zero, 0, 0, 0)) {
                double currentTime = _stopwatch.Elapsed.TotalSeconds;
                float deltaTime = (float)(currentTime - _lastTime);

                // 微小すぎる時間は物理演算の破綻を招くためスキップ
                if (deltaTime < 0.001f) continue;
                _lastTime = currentTime;

                // 3. 入力更新（ループ内で最新を取得）
                Point clientMousePos = this.PointToClient(Cursor.Position);
                Vector2 targetPos = new Vector2(clientMousePos.X, clientMousePos.Y);
                _playerMallet.UpdateVelocity(targetPos, deltaTime);


                // 4. 物理演算の更新
                float simDeltaTime = Math.Min(deltaTime, 0.02f); // フレームジャンプ防止
                _cpuMallet.Think(_puck, simDeltaTime);
                _puck.Update(simDeltaTime);

                // 5. 衝突判定の実行
                ResolvePuckMalletCollision(_puck, _playerMallet);
                // 衝突判定の追加
                ResolvePuckMalletCollision(_puck, _playerMallet);
                ResolvePuckMalletCollision(_puck, _cpuMallet); // CPUとの衝突も同様の関数で処理可能
                CheckBoundaryCollision();

                this.Invalidate();
            }
        }

        private void ResolvePuckMalletCollision(Puck p, Mallet m) {
            Vector2 relativePos = p.Position - m.Position;
            float distance = relativePos.Length();
            float minDistance = p.Radius + m.Radius;

            if (distance < minDistance) {
                Vector2 normal = Vector2.Normalize(relativePos);

                // めり込みの解消
                p.Position = m.Position + normal * minDistance;

                Vector2 relativeVelocity = p.Velocity - m.Velocity;
                float velocityNormal = Vector2.Dot(relativeVelocity, normal);

                // 互いに近づいている場合のみ反発処理
                if (velocityNormal < 0) {
                    float e = 0.5f; // 反発係数
                    float j = -(1 + e) * velocityNormal;
                    j /= (1 / p.Mass) + (1 / m.Mass);
                    p.Velocity += (j / p.Mass) * normal;
                }
            }
        }

        private void ResetGame(bool startFromPlayerSide) {
            float centerX = this.ClientSize.Width / 2f;

            if (startFromPlayerSide) {
                // プレイヤー側の中央に配置
                _puck.Position = new Vector2(centerX, this.ClientSize.Height * 0.75f);
                _puck.Velocity = new Vector2(0, -PhysicsConstants.MinActiveSpeed); // 相手方向へ
            } else {
                // CPU側の中央に配置
                _puck.Position = new Vector2(centerX, this.ClientSize.Height * 0.25f);
                _puck.Velocity = new Vector2(0, PhysicsConstants.MinActiveSpeed); // 相手方向へ
            }

            // マレットも初期位置に戻す（任意）
            _cpuScore = Math.Max(0, _cpuScore); // スコア維持
                                                // 必要に応じてマレットの座標をHomePositionへ強制リセット
        }

        private void CheckBoundaryCollision() {
            float restitution = 0.5f;
            float halfWidth = this.ClientSize.Width / 2f;
            float goalLeft = halfWidth - (PhysicsConstants.GoalWidth / 2f);
            float goalRight = halfWidth + (PhysicsConstants.GoalWidth / 2f);

            // --- 左右の壁（常に反射） ---
            if (_puck.Position.X - _puck.Radius < 0) {
                _puck.Position.X = _puck.Radius;
                if (_puck.Velocity.X < 0) _puck.Velocity.X *= -restitution;
            } else if (_puck.Position.X + _puck.Radius > this.ClientSize.Width) {
                _puck.Position.X = this.ClientSize.Width - _puck.Radius;
                if (_puck.Velocity.X > 0) _puck.Velocity.X *= -restitution;
            }

            // --- 上下の壁とゴール判定 ---

            // 上側（CPU陣地側）
            if (_puck.Position.Y - _puck.Radius < 0) {
                if (_puck.Position.X > goalLeft && _puck.Position.X < goalRight) {
                    // ゴールイン：プレイヤーの得点
                    _playerScore++;
                    ResetGame(false); // CPU側からリスタート
                    return;
                } else {
                    // 壁に当たった：反射
                    _puck.Position.Y = _puck.Radius;
                    if (_puck.Velocity.Y < 0) _puck.Velocity.Y *= -restitution;
                }
            }

            // 下側（プレイヤー陣地側）
            if (_puck.Position.Y + _puck.Radius > this.ClientSize.Height) {
                if (_puck.Position.X > goalLeft && _puck.Position.X < goalRight) {
                    // ゴールイン：CPUの得点
                    _cpuScore++;
                    ResetGame(true); // プレイヤー側からリスタート
                    return;
                } else {
                    // 壁に当たった：反射
                    _puck.Position.Y = this.ClientSize.Height - _puck.Radius;
                    if (_puck.Velocity.Y > 0) _puck.Velocity.Y *= -restitution;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e) {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            float halfWidth = this.ClientSize.Width / 2f;
            float goalWidth = PhysicsConstants.GoalWidth;
            float goalLeft = halfWidth - goalWidth / 2f;
            float goalRight = halfWidth + goalWidth / 2f;

            // 1. ゴールエリアの背景（奥行きの表現）
            // 上ゴール奥
            g.FillRectangle(Brushes.DimGray, goalLeft, -20, goalWidth, 20);
            // 下ゴール奥
            g.FillRectangle(Brushes.DimGray, goalLeft, this.ClientSize.Height, goalWidth, 20);

            // 2. ゴールライン（太い黒線）の描画
            using (Pen thickBlackPen = new Pen(Color.Black, 8f)) {
                // 上ゴールライン
                g.DrawLine(thickBlackPen, goalLeft, 0, goalRight, 0);
                // 下ゴールライン
                g.DrawLine(thickBlackPen, goalLeft, this.ClientSize.Height, goalRight, this.ClientSize.Height);
            }

            // 3. サイドポスト（ゴールの柱）の強調
            using (Pen postPen = new Pen(Color.DarkRed, 10f)) {
                // 上ゴールの角
                g.DrawLine(postPen, goalLeft, -5, goalLeft, 10);
                g.DrawLine(postPen, goalRight, -5, goalRight, 10);
                // 下ゴールの角
                g.DrawLine(postPen, goalLeft, this.ClientSize.Height + 5, goalLeft, this.ClientSize.Height - 10);
                g.DrawLine(postPen, goalRight, this.ClientSize.Height + 5, goalRight, this.ClientSize.Height - 10);
            }

            // 4. フィールド全体の装飾（センターラインなど）
            g.DrawLine(Pens.LightGray, 0, this.ClientSize.Height / 2f, this.ClientSize.Width, this.ClientSize.Height / 2f);
            g.DrawEllipse(Pens.LightGray, halfWidth - 50, this.ClientSize.Height / 2f - 50, 100, 100);
            // スコアの表示
            Font scoreFont = new Font("Consolas", 24, FontStyle.Bold);
            g.DrawString($"CPU: {_cpuScore}", scoreFont, Brushes.Orange, 10, 10);
            g.DrawString($"YOU: {_playerScore}", scoreFont, Brushes.RoyalBlue, 10, this.ClientSize.Height - 40);

            // パックの描画（赤）
            g.FillEllipse(Brushes.Crimson,
                _puck.Position.X - _puck.Radius,
                _puck.Position.Y - _puck.Radius,
                _puck.Radius * 2, _puck.Radius * 2);

            // マレットの描画（青）
            g.FillEllipse(Brushes.RoyalBlue,
                _playerMallet.Position.X - _playerMallet.Radius,
                _playerMallet.Position.Y - _playerMallet.Radius,
                _playerMallet.Radius * 2, _playerMallet.Radius * 2);

            // CPUマレットの描画（例えばオレンジ色）
            g.FillEllipse(Brushes.Orange,
                _cpuMallet.Position.X - _cpuMallet.Radius,
                _cpuMallet.Position.Y - _cpuMallet.Radius,
                _cpuMallet.Radius * 2, _cpuMallet.Radius * 2);
        }
    }
}