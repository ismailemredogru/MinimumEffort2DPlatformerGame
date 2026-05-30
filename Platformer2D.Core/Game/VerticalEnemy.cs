#region File Description
//-----------------------------------------------------------------------------
// VerticalEnemy.cs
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
    /// Facing direction along the Y axis.
    /// </summary>
    enum VerticalDirection
    {
        Up = -1,
        Down = 1,
    }

    /// <summary>
    /// A monster who moves vertically (up and down).
    /// </summary>
    class VerticalEnemy : BaseEnemy
    {
        #region Fields
        /// <summary>
        /// The direction this enemy is facing and moving along the Y axis.
        /// </summary>
        private VerticalDirection direction = VerticalDirection.Up;
        #endregion

        #region Initialization
        public VerticalEnemy(Level level, Vector2 position, string spriteSet) : base(level, position, spriteSet)
        {
        }
        #endregion

        #region Pacing AI
        public override void Update(GameTime gameTime)
        {
            float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

            // Check tile collisions in front of us depending on vertical direction.
            int tileX = (int)Math.Floor(Position.X / Tile.Width);
            int tileY;

            if (direction == VerticalDirection.Up)
            {
                // Check tile just above head
                tileY = (int)Math.Floor((Position.Y - localBounds.Height) / Tile.Height) - 1;
            }
            else
            {
                // Check tile just below feet
                tileY = (int)Math.Floor(Position.Y / Tile.Height);
            }

            if (waitTime > 0)
            {
                // Wait for some amount of time.
                waitTime = Math.Max(0.0f, waitTime - elapsed);
                if (waitTime <= 0.0f)
                {
                    // Then turn around.
                    direction = (VerticalDirection)(-(int)direction);
                }
            }
            else
            {
                // If hitting a ceiling going up, or ground/platform going down, stop and wait.
                if (Level.GetCollision(tileX, tileY) == TileCollision.Impassable ||
                   (direction == VerticalDirection.Down && Level.GetCollision(tileX, tileY) == TileCollision.Platform))
                {
                    waitTime = MaxWaitTime;
                }
                else
                {
                    // Move in the current direction along the Y axis.
                    Vector2 velocity = new Vector2(0.0f, (int)direction * MoveSpeed * elapsed);
                    Position = Position + velocity;
                }
            }
        }
        #endregion
    }
}
