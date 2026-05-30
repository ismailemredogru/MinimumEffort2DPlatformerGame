#region File Description
//-----------------------------------------------------------------------------
// CarryBlock.cs
//
// Microsoft XNA Community Game Platform
// Copyright (C) Microsoft Corporation. All rights reserved.
//-----------------------------------------------------------------------------
#endregion

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer2D
{
    /// <summary>
    /// A physics-enabled block that can be grabbed, thrown, and stood upon.
    /// Based heavily on Player.cs physics.
    /// </summary>
    class CarryBlock
    {
        #region Fields and Properties
        public Level Level
        {
            get { return level; }
        }
        Level level;

        public Player GrabbedBy { get; set; }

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

        // Constants for controlling vertical movement
        private const float GravityAcceleration = 3400.0f;
        private const float MaxFallSpeed = 550.0f;

        // Horizontal drag
        private const float GroundDragFactor = 0.60f;
        private const float AirDragFactor = 0.98f;
        private const float MaxMoveSpeed = 3000.0f;

        public bool IsOnGround
        {
            get { return isOnGround; }
        }
        bool isOnGround;

        private Texture2D texture;
        private Rectangle localBounds;

        public Rectangle BoundingRectangle
        {
            get
            {
                int left = (int)Math.Round(Position.X - (Tile.Width / 2f)) + localBounds.X;
                int top = (int)Math.Round(Position.Y - Tile.Height) + localBounds.Y;

                return new Rectangle(left, top, localBounds.Width, localBounds.Height);
            }
        }
        #endregion

        #region Initialization
        public CarryBlock(Level level, Vector2 position, string textureName)
        {
            this.level = level;
            this.position = position;

            LoadContent(textureName);
        }

        public void LoadContent(string textureName)
        {
            texture = Level.Content.Load<Texture2D>("Tiles/" + textureName);
            localBounds = new Rectangle(0, 0, Tile.Width, Tile.Height);
        }
        #endregion

        #region Physics and Collisions
        public void ApplyPhysics(GameTime gameTime)
        {
            if (GrabbedBy != null)
            {
                velocity = Vector2.Zero;
                return;
            }

            float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Vector2 previousPosition = Position;

            // Apply gravity but don't clamp upward throws
            velocity.Y += GravityAcceleration * elapsed;
            if (velocity.Y > MaxFallSpeed)
                velocity.Y = MaxFallSpeed;

            // Apply pseudo-drag horizontally.
            if (IsOnGround)
                velocity.X *= GroundDragFactor;
            else
                velocity.X *= AirDragFactor;

            if (Math.Abs(velocity.X) < MaxMoveSpeed)
            {
                velocity.X = MathHelper.Clamp(velocity.X, -MaxMoveSpeed, MaxMoveSpeed);
            }

            Position += velocity * elapsed;
            Position = new Vector2((float)Math.Round(Position.X), (float)Math.Round(Position.Y));

            HandleCollisions();

            if (Position.X == previousPosition.X)
                velocity.X = 0;

            if (Position.Y == previousPosition.Y)
                velocity.Y = 0;
        }

        private void HandleCollisions()
        {
            Rectangle bounds = BoundingRectangle;
            int leftTile = (int)Math.Floor((float)bounds.Left / Tile.Width);
            int rightTile = (int)Math.Ceiling(((float)bounds.Right / Tile.Width)) - 1;
            int topTile = (int)Math.Floor((float)bounds.Top / Tile.Height);
            int bottomTile = (int)Math.Ceiling(((float)bounds.Bottom / Tile.Height)) - 1;

            isOnGround = false;

            for (int y = topTile; y <= bottomTile; ++y)
            {
                for (int x = leftTile; x <= rightTile; ++x)
                {
                    TileCollision collision = Level.GetCollision(x, y);
                    if (collision != TileCollision.Passable)
                    {
                        Rectangle tileBounds = Level.GetBounds(x, y);
                        Vector2 depth = RectangleExtensions.GetIntersectionDepth(bounds, tileBounds);
                        if (depth != Vector2.Zero)
                        {
                            float absDepthX = Math.Abs(depth.X);
                            float absDepthY = Math.Abs(depth.Y);

                            if (absDepthY < absDepthX || collision == TileCollision.Platform)
                            {
                                if (previousBottom <= tileBounds.Top)
                                    isOnGround = true;

                                if (collision == TileCollision.Impassable || IsOnGround)
                                {
                                    Position = new Vector2(Position.X, Position.Y + depth.Y);
                                    bounds = BoundingRectangle;
                                }
                            }
                            else if (collision == TileCollision.Impassable)
                            {
                                Position = new Vector2(Position.X + depth.X, Position.Y);
                                bounds = BoundingRectangle;
                            }
                        }
                    }
                }
            }

            // Block-to-block collision check.
            foreach (var otherBlock in Level.CarryBlocks)
            {
                if (otherBlock == this) continue; // Skip self
                if (otherBlock.GrabbedBy != null) continue; // Ignore blocks currently grabbed by players

                Rectangle otherBounds = otherBlock.BoundingRectangle;
                Vector2 blockDepth = RectangleExtensions.GetIntersectionDepth(bounds, otherBounds);
                if (blockDepth != Vector2.Zero)
                {
                    float absDepthX = Math.Abs(blockDepth.X);
                    float absDepthY = Math.Abs(blockDepth.Y);

                    // Landing on top of another block.
                    if (absDepthY < absDepthX)
                    {
                        if (previousBottom <= otherBounds.Top)
                        {
                            isOnGround = true;
                            Position = new Vector2(Position.X, Position.Y + blockDepth.Y);
                            bounds = BoundingRectangle;
                        }
                    }
                    // Sideways block collision.
                    else
                    {
                        Position = new Vector2(Position.X + blockDepth.X, Position.Y);
                        bounds = BoundingRectangle;
                    }
                }
            }

            previousBottom = bounds.Bottom;
        }
        #endregion

        #region Drawing
        public void Draw(SpriteBatch spriteBatch)
        {
            Vector2 drawPosition = new Vector2(Position.X - Tile.Width / 2f, Position.Y - Tile.Height);
            Rectangle destRect = new Rectangle((int)drawPosition.X, (int)drawPosition.Y, Tile.Width, Tile.Height);
            spriteBatch.Draw(texture, destRect, Color.White);
        }
        #endregion
    }
}
