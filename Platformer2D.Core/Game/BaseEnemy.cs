#region File Description
//-----------------------------------------------------------------------------
// BaseEnemy.cs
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
    /// Base class for all enemies (parent class).
    /// Enforces DRY (Don't Repeat Yourself) principle and OOP Inheritance.
    /// </summary>
    abstract class BaseEnemy
    {
        #region Fields and Properties
        public Level Level { get; protected set; }
        
        /// <summary>
        /// Position in world space of the bottom center of this enemy.
        /// </summary>
        public Vector2 Position { get; protected set; }
        
        protected Rectangle localBounds;

        /// <summary>
        /// Gets a rectangle which bounds this enemy in world space.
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

        // Animations
        protected Animation runAnimation;
        protected Animation idleAnimation;
        protected AnimationPlayer sprite;

        protected float waitTime;
        protected const float MaxWaitTime = 0.5f;
        protected const float MoveSpeed = 64.0f;
        protected SpriteEffects flip = SpriteEffects.None;
        #endregion

        #region Initialization
        public BaseEnemy(Level level, Vector2 position, string spriteSet)
        {
            this.Level = level;
            this.Position = position;
            LoadContent(spriteSet);
        }

        public virtual void LoadContent(string spriteSet)
        {
            // Load animations.
            spriteSet = "Sprites/" + spriteSet + "/";
            runAnimation = new Animation(Level.Content.Load<Texture2D>(spriteSet + "Run"), 0.1f, true);
            idleAnimation = new Animation(Level.Content.Load<Texture2D>(spriteSet + "Idle"), 0.15f, true);
            sprite.PlayAnimation(idleAnimation);

            // Calculate bounds within texture size.
            int width = (int)(idleAnimation.FrameWidth * 0.35);
            int left = (idleAnimation.FrameWidth - width) / 2;
            int height = (int)(idleAnimation.FrameHeight * 0.7);
            int top = idleAnimation.FrameHeight - height;
            localBounds = new Rectangle(left, top, width, height);
        }
        #endregion

        #region Update and Draw
        /// <summary>
        /// Every specific enemy must implement its own movement behavior.
        /// </summary>
        public abstract void Update(GameTime gameTime);

        /// <summary>
        /// Draws the animated enemy.
        /// </summary>
        public virtual void Draw(GameTime gameTime, SpriteBatch spriteBatch)
        {
            // Stop running when the game is paused or before turning around.
            if (!Level.Player.IsAlive ||
                (Level.Player2 != null && !Level.Player2.IsAlive) ||
                Level.ReachedExit ||
                Level.TimeRemaining == TimeSpan.Zero ||
                waitTime > 0)
            {
                sprite.PlayAnimation(idleAnimation);
            }
            else
            {
                sprite.PlayAnimation(runAnimation);
            }

            // Draw facing the specified direction.
            sprite.Draw(gameTime, spriteBatch, Position, flip);
        }
        #endregion
    }
}
