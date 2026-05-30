#region File Description
//-----------------------------------------------------------------------------
// PlatformerGame.cs
//
// Microsoft XNA Community Game Platform
// Copyright (C) Microsoft Corporation. All rights reserved.
//-----------------------------------------------------------------------------
#endregion

using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using Microsoft.Xna.Framework.Media;

namespace Platformer2D
{
    /// <summary>
    /// This is the main type for your game
    /// </summary>
    public class PlatformerGame : Microsoft.Xna.Framework.Game
    {
        // Resources for drawing.
        private GraphicsDeviceManager graphics;
        private SpriteBatch spriteBatch;
        Vector2 baseScreenSize = new Vector2(800, 400);
        private Matrix globalTransformation;
        private Matrix hudTransformation;
        int backbufferWidth, backbufferHeight;
        Rectangle fullscreenBgRect;

        // Global content.
        private SpriteFont hudFont;

        private Texture2D winOverlay;
        private Texture2D loseOverlay;
        private Texture2D diedOverlay;

        // Meta-level game state.
        private int levelIndex = -1;
        private Level level;
        private bool wasContinuePressed;
        private bool wasReplayPressed;

        #region Game State Management
        public enum GameState { MainMenu, Playing, GameOver, Victory }
        private GameState currentState = GameState.MainMenu;
        #endregion

        // When the time remaining is less than the warning time, it blinks on the hud
        private static readonly TimeSpan WarningTime = TimeSpan.FromSeconds(30);

        // We store our input states so that we only poll once per frame, 
        // then we use the same input state wherever needed
        private GamePadState gamePadState;
        private KeyboardState keyboardState;
        private AccelerometerState accelerometerState;



        public PlatformerGame()
        {
            graphics = new GraphicsDeviceManager(this);

#if WINDOWS_PHONE
            TargetElapsedTime = TimeSpan.FromTicks(333333);
#endif
            // Get the native monitor resolution
            graphics.PreferredBackBufferWidth = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width;
            graphics.PreferredBackBufferHeight = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height;
            
            // Set true for exclusive fullscreen, or borderless. 
            graphics.IsFullScreen = true;
            graphics.HardwareModeSwitch = false; // Borderless fullscreen (fixes scaling issues)

            // Allow window resizing if the user ever turns off fullscreen
            Window.AllowUserResizing = true;

            graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;

            Accelerometer.Initialize();
        }

        /// <summary>
        /// LoadContent will be called once per game and is the place to load
        /// all of your content.
        /// </summary>
        protected override void LoadContent()
        {
            this.Content.RootDirectory = "Content";

            // Create a new SpriteBatch, which can be used to draw textures.
            spriteBatch = new SpriteBatch(GraphicsDevice);

            // Load fonts
            hudFont = Content.Load<SpriteFont>("Fonts/Hud");

            // Load overlay textures
            winOverlay = Content.Load<Texture2D>("Overlays/you_win");
            loseOverlay = Content.Load<Texture2D>("Overlays/you_lose");
            diedOverlay = Content.Load<Texture2D>("Overlays/you_died");


            ScalePresentationArea();

            if (!OperatingSystem.IsIOS())
            {
                //Known issue that you get exceptions if you use Media PLayer while connected to your PC
                //See http://social.msdn.microsoft.com/Forums/en/windowsphone7series/thread/c8a243d2-d360-46b1-96bd-62b1ef268c66
                //Which means its impossible to test this from VS.
                //So we have to catch the exception and throw it away
                try
                {
                    MediaPlayer.IsRepeating = true;
                    MediaPlayer.Play(Content.Load<Song>("Sounds/Music"));
                }
                catch { }
            }

            LoadNextLevel();
        }

        #region Map Scaling & Aspect Ratio Preservation
        public void ScalePresentationArea()
        {
            // Dynamic scaling with aspect-ratio preservation and bottom alignment.
            backbufferWidth = GraphicsDevice.PresentationParameters.BackBufferWidth;
            backbufferHeight = GraphicsDevice.PresentationParameters.BackBufferHeight;
            
            float targetWidth = baseScreenSize.X;
            float targetHeight = baseScreenSize.Y;

            // 1. If a level is loaded, set target dimensions to level pixel size
            if (level != null)
            {
                float levelPixelWidth = level.Width * Tile.Width;
                float levelPixelHeight = level.Height * Tile.Height;
                targetWidth = Math.Max(baseScreenSize.X, levelPixelWidth);
                targetHeight = Math.Max(baseScreenSize.Y, levelPixelHeight);
            }

            // 2. Calculate horizontal and vertical scaling ratios
            float horScaling = backbufferWidth / targetWidth;
            float verScaling = backbufferHeight / targetHeight;

            // 3. Use the smaller ratio to fit everything on screen
            float uniformScale = Math.Min(horScaling, verScaling);
            
            // 4. Calculate the scaled map area on screen
            float scaledMapWidth = targetWidth * uniformScale;
            float scaledMapHeight = targetHeight * uniformScale;

            // 5. Calculate remaining empty space (letterbox)
            float emptyX = backbufferWidth - scaledMapWidth;
            float emptyY = backbufferHeight - scaledMapHeight;

            // 6. Center horizontally, align to bottom vertically
            Matrix scale = Matrix.CreateScale(new Vector3(uniformScale, uniformScale, 1));
            Matrix translation = Matrix.CreateTranslation(new Vector3(emptyX / 2f, emptyY, 0));
            
            if (uniformScale > 0)
            {
                // 7. Compute inverse-transform rectangle for fullscreen backgrounds
                fullscreenBgRect = new Rectangle(
                    (int)(-emptyX / 2f / uniformScale),
                    (int)(-emptyY / uniformScale),
                    (int)(backbufferWidth / uniformScale),
                    (int)(backbufferHeight / uniformScale)
                );
            }

            // Combine transformations: scale first, then translate
            globalTransformation = scale * translation;

            // HUD Scaling (Virtual 800x480 resolution)
            float uiScaleX = backbufferWidth / 800f;
            float uiScaleY = backbufferHeight / 480f;
            float uiScale = Math.Min(uiScaleX, uiScaleY);
            
            float uiEmptyX = backbufferWidth - (800f * uiScale);
            float uiEmptyY = backbufferHeight - (480f * uiScale);
            
            hudTransformation = Matrix.CreateScale(uiScale, uiScale, 1) * 
                                Matrix.CreateTranslation(uiEmptyX / 2f, uiEmptyY / 2f, 0);

            System.Diagnostics.Debug.WriteLine("Screen Size - Width[" + GraphicsDevice.PresentationParameters.BackBufferWidth + "] Height [" + GraphicsDevice.PresentationParameters.BackBufferHeight + "]");
        }
        #endregion

        
        protected override void Update(GameTime gameTime)
        {
            //Confirm the screen has not been resized by the user
            if (backbufferHeight != GraphicsDevice.PresentationParameters.BackBufferHeight ||
                backbufferWidth != GraphicsDevice.PresentationParameters.BackBufferWidth)
            {
                ScalePresentationArea();
            }

            // get all of our input states
            keyboardState = Keyboard.GetState();
            gamePadState = GamePad.GetState(PlayerIndex.One);
            accelerometerState = Accelerometer.GetState();

            if (!OperatingSystem.IsIOS())
            {
                // Exit the game when back is pressed.
                if (gamePadState.Buttons.Back == ButtonState.Pressed)
                    Exit();
            }

            bool continuePressed = keyboardState.IsKeyDown(Keys.Space) || keyboardState.IsKeyDown(Keys.Enter) || gamePadState.IsButtonDown(Buttons.A) || gamePadState.IsButtonDown(Buttons.Start);
            bool replayPressed = keyboardState.IsKeyDown(Keys.R) || gamePadState.IsButtonDown(Buttons.Y);

            if (currentState == GameState.MainMenu)
            {
                if (!wasContinuePressed && continuePressed)
                {
                    currentState = GameState.Playing;
                }
            }
            else if (currentState == GameState.Playing)
            {
                // check for instant level replay
                if (!wasReplayPressed && replayPressed)
                {
                    ReloadCurrentLevel();
                }
                else
                {
                    // update our level
                    level.Update(gameTime, keyboardState, gamePadState, accelerometerState, Window.CurrentOrientation);

                    if (!level.Player.IsAlive || !level.Player2.IsAlive)
                    {
                        // The player died, switch to game over
                        currentState = GameState.GameOver;
                    }
                    else if (level.TimeRemaining == TimeSpan.Zero)
                    {
                        if (level.ReachedExit)
                            currentState = GameState.Victory;
                        else
                            currentState = GameState.GameOver;
                    }
                    else if (level.ReachedExit)
                    {
                        currentState = GameState.Victory;
                    }
                }
            }
            else if (currentState == GameState.GameOver || currentState == GameState.Victory)
            {
                if (!wasContinuePressed && continuePressed)
                {
                    if (currentState == GameState.Victory)
                        LoadNextLevel();
                    else
                        ReloadCurrentLevel();

                    currentState = GameState.Playing;
                }
            }

            wasContinuePressed = continuePressed;
            wasReplayPressed = replayPressed;

            base.Update(gameTime);
        }

        private void LoadNextLevel()
        {
            // move to the next level
            int nextLevelIndex = levelIndex + 1;
            string levelPath = string.Format("Content/Levels/{0}.txt", nextLevelIndex);
            
            try
            {
                using (Stream stream = TitleContainer.OpenStream(levelPath))
                {
                    // Stream opened successfully, meaning the level exists
                }
            }
            catch (Exception)
            {
                // Level does not exist (we reached the end), loop back to 0
                nextLevelIndex = 0;
                levelPath = string.Format("Content/Levels/{0}.txt", nextLevelIndex);
            }

            levelIndex = nextLevelIndex;

            // Unloads the content for the current level before loading the next one.
            if (level != null)
                level.Dispose();

            // Load the level.
            using (Stream fileStream = TitleContainer.OpenStream(levelPath))
                level = new Level(Services, fileStream, levelIndex);

            #region Apply scale to newly loaded Level
            ScalePresentationArea();
            #endregion
        }

        private void ReloadCurrentLevel()
        {
            --levelIndex;
            LoadNextLevel();
        }

        protected override void Draw(GameTime gameTime)
        {
            graphics.GraphicsDevice.Clear(Color.CornflowerBlue);

            if (currentState == GameState.MainMenu)
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, hudTransformation);
                Vector2 center = new Vector2(800 / 2f, 480 / 2f);
                string title = "PLATFORMER 2D";
                string prompt = "Press SPACE or ENTER to Start";
                Vector2 titleSize = hudFont.MeasureString(title);
                Vector2 promptSize = hudFont.MeasureString(prompt);
                
                DrawShadowedString(hudFont, title, center - new Vector2(titleSize.X / 2, titleSize.Y), Color.Yellow);
                DrawShadowedString(hudFont, prompt, center - new Vector2(promptSize.X / 2, -10), Color.White);
                spriteBatch.End();
            }
            else
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null,null, globalTransformation);

                level.Draw(gameTime, spriteBatch, fullscreenBgRect);

                spriteBatch.End();

                // Draw HUD overlay with hudTransformation to scale it properly
                spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, hudTransformation);
                DrawHud();
                spriteBatch.End();
            }

            base.Draw(gameTime);
        }

        private void DrawHud()
        {
            // Use virtual 800x480 coordinates for HUD
            Vector2 hudLocation = new Vector2(20, 20); // Title safe area margin

            // Center the status overlay and score on the virtual screen
            Vector2 center = new Vector2(800 / 2f, 480 / 2f);

            // Draw time remaining. Uses modulo division to cause blinking when the
            // player is running out of time.
            string timeString = "TIME: " + level.TimeRemaining.Minutes.ToString("00") + ":" + level.TimeRemaining.Seconds.ToString("00");
            Color timeColor;
            if (level.TimeRemaining > WarningTime ||
                level.ReachedExit ||
                (int)level.TimeRemaining.TotalSeconds % 2 == 0)
            {
                timeColor = Color.Yellow;
            }
            else
            {
                timeColor = Color.Red;
            }
            DrawShadowedString(hudFont, timeString, hudLocation, timeColor);

            // Draw score
            float timeHeight = hudFont.MeasureString(timeString).Y;
            DrawShadowedString(hudFont, "SCORE: " + level.Score.ToString(), hudLocation + new Vector2(0.0f, timeHeight * 1.2f), Color.Yellow);

            // Draw Replay indicator on the top right of the HUD
            string replayPrompt = "[R] REPLAY";
            Vector2 replayPromptSize = hudFont.MeasureString(replayPrompt);
            Vector2 replayPromptLocation = new Vector2(800 - replayPromptSize.X - 20, 20);
            DrawShadowedString(hudFont, replayPrompt, replayPromptLocation, Color.Yellow);
           
            // Determine the status overlay message to show.
            Texture2D status = null;
            if (currentState == GameState.Victory)
            {
                status = winOverlay;
            }
            else if (currentState == GameState.GameOver)
            {
                status = loseOverlay;
            }

            if (status != null)
            {
                // Draw status message.
                Vector2 statusSize = new Vector2(status.Width, status.Height);
                spriteBatch.Draw(status, center - statusSize / 2, Color.White);
                
                string prompt = "Press SPACE or ENTER to Continue";
                Vector2 promptSize = hudFont.MeasureString(prompt);
                DrawShadowedString(hudFont, prompt, center + new Vector2(-promptSize.X / 2, statusSize.Y / 2 + 10), Color.White);
            }
        }

        private void DrawShadowedString(SpriteFont font, string value, Vector2 position, Color color)
        {
            spriteBatch.DrawString(font, value, position + new Vector2(1.0f, 1.0f), Color.Black);
            spriteBatch.DrawString(font, value, position, color);
        }
    }
}