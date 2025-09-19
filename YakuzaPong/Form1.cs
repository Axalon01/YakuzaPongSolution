using System;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;
using NAudio.Wave;
using System.IO;
using System.Runtime.InteropServices;
using System.Media;
using System.Drawing.Drawing2D;

namespace YakuzaPong
{
    public partial class Form1 : Form
    {
        // Constants for initial settings and boundaries
        private const int InitialBallSpeed = 6;
        private const int BallResetPosition = 300;
        private const int LeftBoundaryOffset = -2;
        private const int RightBoundaryOffset = 2;
        private const int ComputerSpeedChangeInterval = 50;
        private const int PlayerPaddleOffset = 5;
        private const int ComputerPaddleOffset = 5;
        private const float ReducedVolume = 0.1f; //10% volume
        private const int ScoreThreshold = 30;

        // Game variables
        int ballXSpeed = InitialBallSpeed;
        int ballYSpeed = InitialBallSpeed;
        int speed = 2;
        Random rand = new Random();
        bool goDown, goUp;
        int computerSpeedChange = ComputerSpeedChangeInterval;
        int playerScore = 0;
        int computerScore = 0;
        int playerSpeed = 10;
        int[] speedOptions = { 6, 7, 9, 11, 12, 13 };
        int[] randomValues = { 10, 9, 14, 11, 12 };
        private bool isPaused = false;
        private float originalVolume = 0.7f; // Default volume is 70%
        private bool showPauseOverlay = false;

        private WaveOutEvent waveOutEvent;
        private Mp3FileReader mp3FileReader;

        // Ball position and size
        private int ballX = 300;
        private int ballY = 200;
        private int ballSize = 20; // Adjusted ball size

        // Paddle sizes
        private int playerPaddleWidth = 30;
        private int playerPaddleHeight = 120;
        private int computerPaddleWidth = 30;
        private int computerPaddleHeight = 120;
        private int paddleWidth = 30;
        private int paddleHeight = 120;

        // Paddle positions
        private int playerPaddleX = 12;
        private int playerPaddleY = 156;
        private int computerPaddleX = 758;
        private int computerPaddleY = 156;

        // Voice clips
        private SoundPlayer playerScoreSound;
        private SoundPlayer computerScoreSound;

        // Logging
        //private StreamWriter logWriter;

        public Form1()
        {
            InitializeComponent();
            InitializeCustomComponents();
            SetInitialWindowSizeAndPosition();
            PlayBackgroundMusic();

            playerScoreSound = new SoundPlayer(Properties.Resources._46b7__27_);
            computerScoreSound = new SoundPlayer(Properties.Resources._46a2__47_);

            // Initialize logWriter
            //logWriter = new StreamWriter("log.txt", true);

            // Set the fixed size of the form
            this.ClientSize = new Size(816, 489);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
        }

        private void InitializeCustomComponents()
        {
            this.KeyDown += new KeyEventHandler(OnKeyDown);
            this.KeyUp += new KeyEventHandler(KeyIsUp);
            this.KeyPreview = true; // Ensures the form receives key events
        }

        private void PlayBackgroundMusic()
        {
            // Load and play the background music in a loop using NAudio
            Stream mp3Stream = new MemoryStream(Properties.Resources.kuzetheme);
            mp3FileReader = new Mp3FileReader(mp3Stream);
            LoopStream loop = new LoopStream(mp3FileReader); // Use the custom looping stream
            waveOutEvent = new WaveOutEvent();
            waveOutEvent.Init(loop);
            waveOutEvent.Volume = originalVolume;
            waveOutEvent.Play();
        }

        private void SetInitialWindowSizeAndPosition()
        {
            // Get the screen resolution
            Rectangle screen = Screen.PrimaryScreen.Bounds;

            // Calculate half the screen size
            int width = screen.Width / 2;
            int height = screen.Height / 2;

            // Set the window size
            this.Size = new Size(width, height);

            // Center the window
            this.StartPosition = FormStartPosition.CenterScreen;
        }

        private Font LoadCustomFont(float fontSize)
        {
            PrivateFontCollection pfc = new PrivateFontCollection();
            int fontLength = Properties.Resources.edosz.Length;
            byte[] fontdata = Properties.Resources.edosz;

            IntPtr data = Marshal.AllocCoTaskMem(fontLength);
            Marshal.Copy(fontdata, 0, data, fontLength);

            pfc.AddMemoryFont(data, fontLength);
            Marshal.FreeCoTaskMem(data);

            return new Font(pfc.Families[0], fontSize);
        }

        private void PauseBackgroundMusic()
        {
            waveOutEvent.Pause();
        }

        private void ResumeBackgroundMusic()
        {
            waveOutEvent.Play();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            // Enable anti-aliasing for smoother graphics
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            // Draw the background image
            if (Properties.Resources.battle3 != null)
            {
                e.Graphics.DrawImage(Properties.Resources.battle3, this.ClientRectangle);
            }

            // Draw the ball with glow
            using (SolidBrush glowBrush = new SolidBrush(Color.FromArgb(100, Color.DarkRed)))
            {
                e.Graphics.FillEllipse(glowBrush, ballX - 3, ballY - 3, ballSize + 6, ballSize + 6);
            }

            e.Graphics.FillEllipse(Brushes.DarkRed, ballX, ballY, ballSize, ballSize);
            e.Graphics.DrawEllipse(Pens.Black, ballX, ballY, ballSize, ballSize);

            // Draw the paddles with rounded corners
            DrawRoundedRectangle(e.Graphics, Brushes.LightGray, playerPaddleX, playerPaddleY, paddleWidth, paddleHeight, 10);
            DrawRoundedRectangle(e.Graphics, Brushes.LightBlue, computerPaddleX, computerPaddleY, paddleWidth, paddleHeight, 10);

            // Draw semi-transparent overlay when paused
            if (showPauseOverlay)
            {
                using (SolidBrush overlayBrush = new SolidBrush(Color.FromArgb(100, Color.Black)))
                {
                    e.Graphics.FillRectangle(overlayBrush, this.ClientRectangle);
                }

                // Draw the "Paused" text
                Font pausedFont = LoadCustomFont(48);
                string pausedText = "Paused";
                SizeF textSize = e.Graphics.MeasureString(pausedText, pausedFont);
                PointF textPosition = new PointF((this.ClientSize.Width - textSize.Width) / 2, (this.ClientSize.Height - textSize.Height) / 2);
                e.Graphics.DrawString(pausedText, pausedFont, Brushes.White, textPosition);
            }
        }

        private void DrawRoundedRectangle(Graphics g, Brush brush, int x, int y, int width, int height, int radius)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(x, y, radius, radius, 180, 90);
                path.AddArc(x + width - radius, y, radius, radius, 270, 90);
                path.AddArc(x + width - radius, y + height - radius, radius, radius, 0, 90);
                path.AddArc(x, y + height - radius, radius, radius, 90, 90);
                path.CloseFigure();

                // Fill the rounded rectangle
                g.FillPath(brush, path);

                // Draw the outline of the rounded rectangle
                using (Pen pen = new Pen(Color.Black, 2))
                {
                    g.DrawPath(pen, path);
                }
            }
        }

        private void GameTimerEvent(object sender, EventArgs e)
        {
            if (isPaused)
                return;

            UpdateBallPosition();
            UpdateScoreText();
            CheckBallCollisions();
            AdjustComputerPaddle();
            AdjustPlayerPaddle();
            CheckGameOver();

            this.Invalidate(); // Triggers OnPaint to redraw everything
        }

        private void UpdateBallPosition()
        {
            ballX -= ballXSpeed;
            ballY -= ballYSpeed;
        }

        private void UpdateScoreText()
        {
            this.Text = $"Kiryu's Score: {playerScore} -- Kuze's Score: {computerScore}";
        }

        private void CheckBallCollisions()
        {
            // Check collision with top and bottom boundaries
            if (ballY < 0 || ballY + ballSize > this.ClientSize.Height)
            {
                ballYSpeed = -ballYSpeed;
            }

            // Check collision with left boundary (computer scores)
            if (ballX < -ScoreThreshold)
            {
                ResetBallPosition(false);
                computerScore++;
            }

            // Check collision with right boundary (player scores)
            if (ballX + ballSize > this.ClientSize.Width + ScoreThreshold)
            {
                ResetBallPosition(true);
                playerScore++;
            }

            // Check collision with paddles
            CheckCollision(ballX, ballY, ballSize, playerPaddleX, playerPaddleY, playerPaddleWidth, playerPaddleHeight, PlayerPaddleOffset);
            CheckCollision(ballX, ballY, ballSize, computerPaddleX, computerPaddleY, computerPaddleWidth, computerPaddleHeight, ComputerPaddleOffset);
        }

        private void AdjustComputerPaddle()
        {
            // Prevent computer paddle from moving out of bounds
            computerPaddleY = Math.Max(0, Math.Min(computerPaddleY, this.ClientSize.Height - computerPaddleHeight));

            // Buffer zone size to avoid rapid directional changes
            int bufferZone = 10; //Smooths movement

            // Move computer paddle towards the ball with buffer zone
            if (ballY < computerPaddleY + (computerPaddleHeight / 2) - bufferZone)
            {
                computerPaddleY -= speed;
            }
            else if (ballY > computerPaddleY + (computerPaddleHeight / 2) + bufferZone)
            {
                computerPaddleY += speed;
            }

            // Change computer paddle speed at intervals
            computerSpeedChange -= 1;

            if (computerSpeedChange < 0)
            {
                speed = speedOptions[rand.Next(speedOptions.Length)];
                computerSpeedChange = ComputerSpeedChangeInterval;
            }
        }

        private void AdjustPlayerPaddle()
        {
            playerPaddleY = Math.Max(0, Math.Min(playerPaddleY, this.ClientSize.Height - playerPaddleHeight));

            if (goDown && playerPaddleY + playerPaddleHeight < this.ClientSize.Height)
            {
                playerPaddleY += playerSpeed;
            }

            if (goUp && playerPaddleY > 0)
            {
                playerPaddleY -= playerSpeed;
            }
        }

        private void CheckGameOver()
        {
            if (computerScore > 4)
            {
                GameOver("A half-ass like you's the one thing I can't stand.");
            }
            else if (playerScore > 4)
            {
                GameOver("The punk kid's finally turned. Turned into a real Yakuza.");
            }
        }

        // Key down event to control player paddle
        private void KeyIsDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down)
            {
                goDown = true;
            }
            else if (e.KeyCode == Keys.Up)
            {
                goUp = true;
            }
        }

        // Key up event to stop player paddle
        private void KeyIsUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down)
            {
                goDown = false;
            }
            else if (e.KeyCode == Keys.Up)
            {
                goUp = false;
            }
        }

        // Check and handle collision between ball and paddle
        private void CheckCollision(int ballX, int ballY, int ballSize, int paddleX, int paddleY, int paddleWidth, int paddleHeight, int offset)
        {
            Rectangle ballRect = new Rectangle(ballX, ballY, ballSize, ballSize);
            Rectangle paddleRect = new Rectangle(paddleX, paddleY, paddleWidth, paddleHeight);

            if (ballRect.IntersectsWith(paddleRect))
            {
                // Calculate the center of the ball
                int ballCenterX = ballX + (ballSize / 2);
                int ballCenterY = ballY + (ballSize / 2);

                // Determine the point of collision and adjust ball position accordingly
                if (ballCenterX < paddleX && ballXSpeed > 0)
                {
                    // Ball hit the left side of the paddle
                    ballX = paddleX - ballSize - offset;
                    ballXSpeed = -Math.Abs(ballXSpeed);
                }
                else if (ballCenterX > paddleX + paddleWidth && ballXSpeed < 0)
                {
                    // Ball hit the right side of the paddle
                    ballX = paddleX + paddleWidth + offset;
                    ballXSpeed = Math.Abs(ballXSpeed);
                }
                else if (ballCenterY < paddleY && ballYSpeed > 0)
                {
                    // Ball hit the top side of the paddle
                    ballY = paddleY - ballSize - offset;
                    ballYSpeed = -Math.Abs(ballYSpeed);
                }
                else if (ballCenterY > paddleY + paddleHeight && ballYSpeed < 0)
                {
                    // Ball hit the bottom side of the paddle
                    ballY = paddleY + paddleHeight + offset;
                    ballYSpeed = Math.Abs(ballYSpeed);
                }
                else
                {
                    // Ball hit the paddle's face
                    if (ballX < this.ClientSize.Width / 2)
                    {
                        // Ball on the left side (Player paddle)
                        ballX = paddleRect.Right + PlayerPaddleOffset;
                        ballXSpeed = Math.Abs(ballXSpeed);
                    }
                    else
                    {
                        // Ball on the right side (computer paddle)
                        ballX = paddleRect.Left - ballSize - ComputerPaddleOffset;
                        ballXSpeed = -Math.Abs(ballXSpeed);
                    }
                }

                // Apply a random speed change to the ball
                SetBallSpeed();
            }
        }

        // Set random speed for ball after collision
        private void SetBallSpeed()
        {
            int x = randomValues[rand.Next(randomValues.Length)];
            int y = randomValues[rand.Next(randomValues.Length)];

            ballXSpeed = ballXSpeed < 0 ? x : -x;
            ballYSpeed = ballYSpeed < 0 ? -y : y;
        }

        private void ResetBallPosition(bool playerScored)
        {
            // Center the ball horizontally and vertically
            ballX = (this.ClientSize.Width / 2) - (ballSize / 2);
            ballY = (this.ClientSize.Height / 2) - (ballSize / 2);

            // Reverse the direction of the ball's horizontal speed and set a new speed
            ballXSpeed = ballXSpeed < 0 ? InitialBallSpeed : -InitialBallSpeed;

            // Reverse the direction of the ball's vertical speed and set a new speed
            ballYSpeed = ballYSpeed < 0 ? InitialBallSpeed : -InitialBallSpeed;

            // Play the respective sound clip
            if (playerScored)
            {
                playerScoreSound.Play();
            }
            else
            {
                computerScoreSound.Play();
            }
        }

        private void GameOver(string message)
        {
            GameTimer.Stop();
            MessageBox.Show(message);
            ResetGameState();
            GameTimer.Start();
            Application.Exit();
        }

        private void ResetGameState()
        {
            computerScore = 0;
            playerScore = 0;
            ballXSpeed = ballXSpeed = InitialBallSpeed;
            computerSpeedChange = ComputerSpeedChangeInterval;
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Space)
            {
                TogglePause();
            }
            else if (e.KeyCode == Keys.Down)
            {
                goDown = true;
            }
            else if (e.KeyCode == Keys.Up)
            {
                goUp = true;
            }
        }

        private void TogglePause()
        {
            isPaused = !isPaused;
            showPauseOverlay = isPaused; //Set the overlay flag

            if (isPaused)
            {
                GameTimer.Stop();
                /*PauseBackgroundMusic()*/
                ;
                waveOutEvent.Volume = ReducedVolume; // Reduces volume to 10%
            }
            else
            {
                GameTimer.Start();
                //ResumeBackgroundMusic();
                waveOutEvent.Volume = originalVolume; // Restores original volume level
            }

            this.Invalidate(); // Force the form to repaint
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            // Add the logging-related disposal logic here
            base.Dispose(disposing);

            // Close the log file if it was opened
            //if (logWriter != null)
            //{
            //    logWriter.Close();
            //    logWriter.Dispose();
            //}
        }
    }
}