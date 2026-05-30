#region File Description
//-----------------------------------------------------------------------------
// Player.cs
//
// Microsoft XNA Community Game Platform
// Copyright (C) Microsoft Corporation. All rights reserved.
//-----------------------------------------------------------------------------
#endregion

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Platformer2D
{
    /// <summary>
    /// Our fearless adventurer!
    /// </summary>
    class Player
    {
        // Animations
        private Animation idleAnimation;
        private Animation runAnimation;
        private Animation jumpAnimation;
        private Animation celebrateAnimation;
        private Animation dieAnimation;
        private SpriteEffects flip = SpriteEffects.None;
        private AnimationPlayer sprite;

        // Sounds
        private SoundEffect killedSound;
        private SoundEffect jumpSound;
        private SoundEffect fallSound;

        public Level Level
        {
            get { return level; }
        }
        Level level;

        public bool IsAlive
        {
            get { return isAlive; }
        }
        bool isAlive;

        // Physics state
        public Vector2 Position
        {
            get { return position; }
            set { position = value; }
        }
        Vector2 position;

        private float previousBottom;

        public Vector2 Velocity
        {
            get { return velocity; }
            set { velocity = value; }
        }
        Vector2 velocity;

        // Constants for controlling horizontal movement
        private const float MoveAcceleration = 13000.0f;
        private const float MaxMoveSpeed = 1750.0f;
        private const float GroundDragFactor = 0.48f;
        private const float AirDragFactor = 0.58f;

        // Constants for controlling vertical movement
        private const float MaxJumpTime = 0.35f;
        private const float JumpLaunchVelocity = -3500.0f;
        private const float GravityAcceleration = 3400.0f;
        private const float MaxFallSpeed = 550.0f;
        private const float JumpControlPower = 0.14f; 

        // Input configuration
        private const float MoveStickScale = 1.0f;
        private const float AccelerometerScale = 1.5f;
        private const Buttons JumpButton = Buttons.A;

        /// <summary>
        /// Gets whether or not the player's feet are on the ground.
        /// </summary>
        public bool IsOnGround
        {
            get { return isOnGround; }
        }
        bool isOnGround;

        /// <summary>
        /// Current user movement input.
        /// </summary>
        private float movement;

        // Jumping state
        private bool isJumping;
        private bool wasJumping;
        private float jumpTime;

        private Rectangle localBounds;
        /// <summary>
        /// Gets a rectangle which bounds this player in world space.
        /// </summary>
        public Rectangle BoundingRectangle
        {
            get
            {
                int left = (int)Math.Round(Position.X - sprite.Origin.X) + localBounds.X;
                int top = (int)Math.Round(Position.Y - sprite.Origin.Y) + localBounds.Y;

                return new Rectangle(left, top, localBounds.Width, localBounds.Height);
            }
        }

        public PlayerIndex PlayerIndex { get; private set; }

        #region Grab and Throw Properties
        public Player GrabbedPlayer { get; set; }
        public Player GrabbedBy { get; set; }
        public bool IsHoldingGrab { get; private set; }
        public CarryBlock GrabbedBlock { get; set; }
        public float IgnoreDragTimer { get; set; }

        /// <summary>
        /// Gets the horizontal direction the player is facing (1 for right, -1 for left).
        /// </summary>
        public float FacingDirection
        {
            get { return flip == SpriteEffects.FlipHorizontally ? 1.0f : -1.0f; }
        }
        #endregion

        /// <summary>
        /// Constructors a new player.
        /// </summary>
        public Player(Level level, Vector2 position, PlayerIndex playerIndex = PlayerIndex.One)
        {
            this.level = level;
            this.PlayerIndex = playerIndex;

            LoadContent();

            Reset(position);
        }

        /// <summary>
        /// Loads the player sprite sheet and sounds.
        /// </summary>
        public void LoadContent()
        {
            // Determine sprite folder based on player index.
            string folder = (PlayerIndex == PlayerIndex.One) ? "Player" : "Player2";

            // Load animated textures.
            idleAnimation = new Animation(Level.Content.Load<Texture2D>("Sprites/" + folder + "/Idle"), 0.1f, true);
            runAnimation = new Animation(Level.Content.Load<Texture2D>("Sprites/" + folder + "/Run"), 0.1f, true);
            jumpAnimation = new Animation(Level.Content.Load<Texture2D>("Sprites/" + folder + "/Jump"), 0.1f, false);
            celebrateAnimation = new Animation(Level.Content.Load<Texture2D>("Sprites/" + folder + "/Celebrate"), 0.1f, false);
            dieAnimation = new Animation(Level.Content.Load<Texture2D>("Sprites/" + folder + "/Die"), 0.1f, false);

            // Calculate bounds within texture size.            
            int width = (int)(idleAnimation.FrameWidth * 0.4);
            int left = (idleAnimation.FrameWidth - width) / 2;
            int height = (int)(idleAnimation.FrameHeight * 0.8);
            int top = idleAnimation.FrameHeight - height;
            localBounds = new Rectangle(left, top, width, height);

            // Load sounds.            
            killedSound = Level.Content.Load<SoundEffect>("Sounds/PlayerKilled");
            jumpSound = Level.Content.Load<SoundEffect>("Sounds/PlayerJump");
            fallSound = Level.Content.Load<SoundEffect>("Sounds/PlayerFall");
        }

        /// <summary>
        /// Resets the player to life.
        /// </summary>
        /// <param name="position">The position to come to life at.</param>
        public void Reset(Vector2 position)
        {
            Position = position;
            Velocity = Vector2.Zero;
            isAlive = true;
            GrabbedBy = null;
            GrabbedPlayer = null;
            sprite.PlayAnimation(idleAnimation);
        }

        /// <summary>
        /// Handles input, performs physics, and animates the player sprite.
        /// </summary>
        /// <remarks>
        /// We pass in all of the input states so that our game is only polling the hardware
        /// once per frame. We also pass the game's orientation because when using the accelerometer,
        /// we need to reverse our motion when the orientation is in the LandscapeRight orientation.
        /// </remarks>
        public void Update(
            GameTime gameTime, 
            KeyboardState keyboardState, 
            GamePadState gamePadState, 
            AccelerometerState accelState,
            DisplayOrientation orientation)
        {
            GetInput(keyboardState, gamePadState, accelState, orientation);

            ApplyPhysics(gameTime);

            if (IsAlive && GrabbedBy != null)
            {
                // Freeze animation on a specific frame when grabbed.
                sprite.PlayAnimation(jumpAnimation, 1, 1);
            }
            else if (IsAlive && IsOnGround)
            {
                if (Math.Abs(Velocity.X) - 0.02f > 0)
                {
                    sprite.PlayAnimation(runAnimation);
                }
                else
                {
                    sprite.PlayAnimation(idleAnimation);
                }
            }

            HandleGrabs();

            // Clear input.
            movement = 0.0f;
            isJumping = false;
        }

        #region Grab and Throw Logic
        /// <summary>
        /// Updates grab states for both player and carry blocks.
        /// </summary>
        private void HandleGrabs()
        {
            // Update grab state with other player if exists.
            Player targetPlayer = (PlayerIndex == PlayerIndex.One) ? Level.Player2 : Level.Player;
            
            // If the opponent player doesn't exist (or we are the target) don't proceed
            if (targetPlayer != null && targetPlayer != this)
            {
                UpdatePlayerGrab(targetPlayer);
            }

            // Update grab state with carryable blocks.
            UpdateBlockGrab();
        }

        private void UpdatePlayerGrab(Player target)
        {
            if (IsHoldingGrab)
            {
                // If not holding anything, target isn't held by anyone, and target is alive, grab it
                if (GrabbedPlayer == null && GrabbedBlock == null && target.GrabbedBy == null && target.GrabbedPlayer != this && target.IsAlive)
                {
                    if (BoundingRectangle.Intersects(target.BoundingRectangle))
                    {
                        GrabbedPlayer = target;
                        target.GrabbedBy = this;
                    }
                }
            }
            else
            {
                // If release button is pressed and we are holding someone, throw them
                if (GrabbedPlayer != null)
                {
                    Player thrownPlayer = GrabbedPlayer;
                    thrownPlayer.GrabbedBy = null;
                    GrabbedPlayer = null;

                    float throwForceX = 700.0f; 
                    float throwForceY = -700.0f; // negative is upwards

                    thrownPlayer.Velocity = new Vector2(
                        (throwForceX * FacingDirection) + (Velocity.X), 
                        throwForceY
                    );

                    // Ignore drag temporarily to maintain throw momentum.
                    thrownPlayer.IgnoreDragTimer = 0.3f;
                }
            }

            // Lock position above our head when grabbed.
            if (GrabbedPlayer == target)
            {
                float offsetX = 15f * FacingDirection; 
                float offsetY = -BoundingRectangle.Height + 15f; 

                target.Position = new Vector2(Position.X + offsetX, Position.Y + offsetY);
                target.Velocity = Vector2.Zero;
            }
        }

        private void UpdateBlockGrab()
        {
            if (IsHoldingGrab)
            {
                if (GrabbedPlayer == null && GrabbedBlock == null)
                {
                    foreach (CarryBlock block in Level.CarryBlocks)
                    {
                        if (block.GrabbedBy == null && BoundingRectangle.Intersects(block.BoundingRectangle))
                        {
                            GrabbedBlock = block;
                            block.GrabbedBy = this;
                            break; // Only grab one
                        }
                    }
                }
            }
            else
            {
                if (GrabbedBlock != null)
                {
                    CarryBlock thrownBlock = GrabbedBlock;
                    thrownBlock.GrabbedBy = null;
                    GrabbedBlock = null;

                    float throwForceX = 400.0f;
                    float throwForceY = -400.0f; 

                    thrownBlock.Velocity = new Vector2(
                        (throwForceX * FacingDirection) + (Velocity.X), 
                        throwForceY
                    );
                }
            }

            // Lock block position above our head.
            if (GrabbedBlock != null)
            {
                CarryBlock target = GrabbedBlock;
                float offsetX = 15f * FacingDirection; 
                float offsetY = -BoundingRectangle.Height + 15f; 

                target.Position = new Vector2(Position.X + offsetX, Position.Y + offsetY);
                target.Velocity = Vector2.Zero;
            }
        }
        #endregion

        /// <summary>
        /// Gets player horizontal movement and jump commands from input.
        /// </summary>
        private void GetInput(
            KeyboardState keyboardState, 
            GamePadState gamePadState,
            AccelerometerState accelState, 
            DisplayOrientation orientation)
        {
            // Get analog horizontal movement.
            movement = gamePadState.ThumbSticks.Left.X * MoveStickScale;

            // Ignore small movements to prevent running in place.
            if (Math.Abs(movement) < 0.5f)
                movement = 0.0f;

            // Move the player with accelerometer
            if (Math.Abs(accelState.Acceleration.Y) > 0.10f)
            {
                // set our movement speed
                movement = MathHelper.Clamp(-accelState.Acceleration.Y * AccelerometerScale, -1f, 1f);

                // if we're in the LandscapeLeft orientation, we must reverse our movement
                if (orientation == DisplayOrientation.LandscapeRight)
                    movement = -movement;
            }

            // Determine input based on player index
            bool left = false;
            bool right = false;
            bool jump = false;

            if (PlayerIndex == PlayerIndex.One)
            {
                left = gamePadState.IsButtonDown(Buttons.DPadLeft) || keyboardState.IsKeyDown(Keys.A);
                right = gamePadState.IsButtonDown(Buttons.DPadRight) || keyboardState.IsKeyDown(Keys.D);
                jump = gamePadState.IsButtonDown(JumpButton) || keyboardState.IsKeyDown(Keys.W);
                IsHoldingGrab = keyboardState.IsKeyDown(Keys.LeftShift);
            }
            else
            {
                left = keyboardState.IsKeyDown(Keys.Left);
                right = keyboardState.IsKeyDown(Keys.Right);
                jump = keyboardState.IsKeyDown(Keys.Up);
                IsHoldingGrab = keyboardState.IsKeyDown(Keys.RightShift);
            }

            if (left)
                movement = -1.0f;
            else if (right)
                movement = 1.0f;

            if (PlayerIndex == PlayerIndex.One)
                isJumping = jump || keyboardState.IsKeyDown(Keys.Space);
            else
                isJumping = jump;
        }

        /// <summary>
        /// Updates the player's velocity and position based on input, gravity, etc.
        /// </summary>
        public void ApplyPhysics(GameTime gameTime)
        {
            if (GrabbedBy != null)
            {
                velocity = Vector2.Zero;
                return;
            }

            float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

            Vector2 previousPosition = Position;

            // Base velocity is a combination of horizontal movement control and
            // acceleration downward due to gravity.
            velocity.X += movement * MoveAcceleration * elapsed;
            
            // Clamp fall speed but don't clamp upward launch velocity
            velocity.Y += GravityAcceleration * elapsed;
            if (velocity.Y > MaxFallSpeed)
                velocity.Y = MaxFallSpeed;

            velocity.Y = DoJump(velocity.Y, gameTime);

            if (IgnoreDragTimer > 0)
            {
                IgnoreDragTimer -= elapsed;
                // Apply minimal drag during throw to preserve momentum
                velocity.X *= 0.99f;
            }
            else
            {
                // Apply pseudo-drag horizontally.
                if (IsOnGround)
                    velocity.X *= GroundDragFactor;
                else
                    velocity.X *= AirDragFactor;
            }

            // Only clamp horizontal speed during normal movement, not during throws
            if (IgnoreDragTimer <= 0 && (Math.Abs(velocity.X) < MaxMoveSpeed || Math.Sign(velocity.X) != Math.Sign(movement)))
            {
                velocity.X = MathHelper.Clamp(velocity.X, -MaxMoveSpeed, MaxMoveSpeed);
            }

            // Apply velocity.
            Position += velocity * elapsed;
            Position = new Vector2((float)Math.Round(Position.X), (float)Math.Round(Position.Y));

            // If the player is now colliding with the level, separate them.
            HandleCollisions();

            // If the collision stopped us from moving, reset the velocity to zero.
            if (Position.X == previousPosition.X)
                velocity.X = 0;

            if (Position.Y == previousPosition.Y)
                velocity.Y = 0;
        }

        /// <summary>
        /// Calculates the Y velocity accounting for jumping and
        /// animates accordingly.
        /// </summary>
        /// <remarks>
        /// During the accent of a jump, the Y velocity is completely
        /// overridden by a power curve. During the decent, gravity takes
        /// over. The jump velocity is controlled by the jumpTime field
        /// which measures time into the accent of the current jump.
        /// </remarks>
        /// <param name="velocityY">
        /// The player's current velocity along the Y axis.
        /// </param>
        /// <returns>
        /// A new Y velocity if beginning or continuing a jump.
        /// Otherwise, the existing Y velocity.
        /// </returns>
        private float DoJump(float velocityY, GameTime gameTime)
        {
            // If the player wants to jump
            if (isJumping)
            {
                // Begin or continue a jump
                if ((!wasJumping && IsOnGround) || jumpTime > 0.0f)
                {
                    if (jumpTime == 0.0f)
                        jumpSound.Play();

                    jumpTime += (float)gameTime.ElapsedGameTime.TotalSeconds;
                    sprite.PlayAnimation(jumpAnimation);
                }

                // If we are in the ascent of the jump
                if (0.0f < jumpTime && jumpTime <= MaxJumpTime)
                {
                    // Fully override the vertical velocity with a power curve that gives players more control over the top of the jump
                    velocityY = JumpLaunchVelocity * (1.0f - (float)Math.Pow(jumpTime / MaxJumpTime, JumpControlPower));
                }
                else
                {
                    // Reached the apex of the jump
                    jumpTime = 0.0f;
                }
            }
            else
            {
                // Continues not jumping or cancels a jump in progress
                jumpTime = 0.0f;
            }
            wasJumping = isJumping;

            return velocityY;
        }

        /// <summary>
        /// Detects and resolves all collisions between the player and his neighboring
        /// tiles. When a collision is detected, the player is pushed away along one
        /// axis to prevent overlapping. There is some special logic for the Y axis to
        /// handle platforms which behave differently depending on direction of movement.
        /// </summary>
        private void HandleCollisions()
        {
            // Get the player's bounding rectangle and find neighboring tiles.
            Rectangle bounds = BoundingRectangle;
            int leftTile = (int)Math.Floor((float)bounds.Left / Tile.Width);
            int rightTile = (int)Math.Ceiling(((float)bounds.Right / Tile.Width)) - 1;
            int topTile = (int)Math.Floor((float)bounds.Top / Tile.Height);
            int bottomTile = (int)Math.Ceiling(((float)bounds.Bottom / Tile.Height)) - 1;

            // Reset flag to search for ground collision.
            isOnGround = false;

            // For each potentially colliding tile,
            for (int y = topTile; y <= bottomTile; ++y)
            {
                for (int x = leftTile; x <= rightTile; ++x)
                {
                    // If this tile is collidable,
                    TileCollision collision = Level.GetCollision(x, y);
                    if (collision != TileCollision.Passable)
                    {
                        // Determine collision depth (with direction) and magnitude.
                        Rectangle tileBounds = Level.GetBounds(x, y);
                        Vector2 depth = RectangleExtensions.GetIntersectionDepth(bounds, tileBounds);
                        if (depth != Vector2.Zero)
                        {
                            float absDepthX = Math.Abs(depth.X);
                            float absDepthY = Math.Abs(depth.Y);

                            // Resolve the collision along the shallow axis.
                            if (absDepthY < absDepthX || collision == TileCollision.Platform)
                            {
                                // If we crossed the top of a tile, we are on the ground.
                                if (previousBottom <= tileBounds.Top)
                                    isOnGround = true;

                                // Ignore platforms, unless we are on the ground.
                                if (collision == TileCollision.Impassable || IsOnGround)
                                {
                                    // Resolve the collision along the Y axis.
                                    Position = new Vector2(Position.X, Position.Y + depth.Y);

                                    // Perform further collisions with the new bounds.
                                    bounds = BoundingRectangle;
                                }
                            }
                            else if (collision == TileCollision.Impassable) // Ignore platforms.
                            {
                                // Resolve the collision along the X axis.
                                Position = new Vector2(Position.X + depth.X, Position.Y);

                                // Perform further collisions with the new bounds.
                                bounds = BoundingRectangle;
                            }
                        }
                    }
                }
            }

            // CarryBlock collisions: behave like Platform tiles
            foreach (var block in Level.CarryBlocks)
            {
                if (block == GrabbedBlock) continue; // Skip the block we're holding
                if (this == block.GrabbedBy) continue; 

                Rectangle blockBounds = block.BoundingRectangle;
                Vector2 depth = RectangleExtensions.GetIntersectionDepth(bounds, blockBounds);
                if (depth != Vector2.Zero)
                {
                    float absDepthX = Math.Abs(depth.X);
                    float absDepthY = Math.Abs(depth.Y);

                    // Only stand on top, like a platform
                    if (absDepthY < absDepthX)
                    {
                        if (previousBottom <= blockBounds.Top)
                        {
                            isOnGround = true;
                            Position = new Vector2(Position.X, Position.Y + depth.Y);
                            bounds = BoundingRectangle;
                        }
                    }
                }
            }

            // Save the new bounds bottom.
            previousBottom = bounds.Bottom;
        }

        /// <summary>
        /// Called when the player has been killed.
        /// </summary>
        /// <param name="killedBy">
        /// The enemy who killed the player. This parameter is null if the player was
        /// not killed by an enemy (fell into a hole).
        /// </param>
        public void OnKilled(BaseEnemy killedBy)
        {
            isAlive = false;

            if (killedBy != null)
                killedSound.Play();
            else
                fallSound.Play();

            sprite.PlayAnimation(dieAnimation);
        }

        /// <summary>
        /// Called when this player reaches the level's exit.
        /// </summary>
        public void OnReachedExit()
        {
            sprite.PlayAnimation(celebrateAnimation);
        }

        /// <summary>
        /// Draws the animated player.
        /// </summary>
        public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
        {
            if (GrabbedBy != null)
            {
                // When grabbed, face the same direction as the holder
                flip = GrabbedBy.FacingDirection > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            }
            else
            {
                // Flip the sprite to face the way we are moving.
                if (Velocity.X > 0)
                    flip = SpriteEffects.FlipHorizontally;
                else if (Velocity.X < 0)
                    flip = SpriteEffects.None;
            }

            // Draw that sprite.
            sprite.Draw(gameTime, spriteBatch, Position, flip);
        }
    }
}