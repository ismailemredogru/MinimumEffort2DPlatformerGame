#region File Description
//-----------------------------------------------------------------------------
// Trap.cs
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
    /// A stationary hazard that acts like an Enemy. 
    /// Created by copying the core logic of Enemy.cs.
    /// </summary>
    class Trap
    {
        public Level Level
        {
            get { return level; }
        }
        Level level;

        /// <summary>
        /// Position in world space of the bottom center of this trap.
        /// </summary>
        public Vector2 Position
        {
            get { return position; }
        }
        Vector2 position;

        private Rectangle localBounds;
        
        /// <summary>
        /// Gets a rectangle which bounds this trap in world space.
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

        private Animation animation;
        private AnimationPlayer sprite;

        /// <summary>
        /// Constructs a new Trap.
        /// </summary>
        public Trap(Level level, Vector2 position, string textureName)
        {
            this.level = level;
            this.position = position;

            LoadContent(textureName);
        }

        /// <summary>
        /// Loads the trap texture as an animation.
        /// </summary>
        public void LoadContent(string textureName)
        {
            Texture2D texture = Level.Content.Load<Texture2D>("Tiles/" + textureName);
            
            // If the texture is wider than its height, it contains multiple frames (spritesheet).
            // We assume square frames as per Animation class.
            float frameTime = (texture.Width > texture.Height) ? 0.05f : 1.0f;
            animation = new Animation(texture, frameTime, true);
            sprite.PlayAnimation(animation);

            // Bounding box: slightly smaller than a single frame for fair collision detection
            int width = (int)(animation.FrameWidth * 0.8f);
            int height = (int)(animation.FrameHeight * 0.8f);
            int left = (animation.FrameWidth - width) / 2;
            int top = animation.FrameHeight - height; // bottom-aligned

            localBounds = new Rectangle(left, top, width, height);
        }

        /// <summary>
        /// Draws the trap.
        /// </summary>
        public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
        {
            sprite.Draw(gameTime, spriteBatch, Position, SpriteEffects.None);
        }
    }
}
