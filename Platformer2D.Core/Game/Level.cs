#region File Description
//-----------------------------------------------------------------------------
// Level.cs
//
// Microsoft XNA Community Game Platform
// Copyright (C) Microsoft Corporation. All rights reserved.
//-----------------------------------------------------------------------------
#endregion

using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Audio;
using System.IO;
using Microsoft.Xna.Framework.Input;

namespace Platformer2D
{
    /// <summary>
    /// A uniform grid of tiles with collections of gems and enemies.
    /// The level owns the player and controls the game's win and lose
    /// conditions as well as scoring.
    /// </summary>
    class Level : IDisposable
    {
        // Physical structure of the level.
        private Tile[,] tiles;
        private Texture2D[] layers;
        // The layer which entities are drawn on top of.
        private const int EntityLayer = 2;

        // Entities in the level.
        public Player Player
        {
            get { return player; }
        }
        Player player;

        #region Multiplayer & Custom Game Entities
        public Player Player2
        {
            get { return player2; }
        }
        Player player2;

        private List<Gem> gems = new List<Gem>();
        private List<BaseEnemy> enemies = new List<BaseEnemy>();
        private List<Trap> traps = new List<Trap>(); 

        public List<CarryBlock> CarryBlocks { get { return carryBlocks; } }
        private List<CarryBlock> carryBlocks = new List<CarryBlock>();
        #endregion

        // Key locations in the level.        
        private Vector2 start;
        private Vector2 start2;
        private Point exit = InvalidPosition;
        private static readonly Point InvalidPosition = new Point(-1, -1);

        // Level game state.
        private Random random = new Random(354668); // Arbitrary, but constant seed

        public int Score
        {
            get { return score; }
        }
        int score;

        public bool ReachedExit
        {
            get { return reachedExit; }
        }
        bool reachedExit;

        public TimeSpan TimeRemaining
        {
            get { return timeRemaining; }
        }
        TimeSpan timeRemaining;

        private const int PointsPerSecond = 5;

        // Level content.        
        public ContentManager Content
        {
            get { return content; }
        }
        ContentManager content;

        private SoundEffect exitReachedSound;

        #region Loading

        /// <summary>
        /// Constructs a new level.
        /// </summary>
        /// <param name="serviceProvider">
        /// The service provider that will be used to construct a ContentManager.
        /// </param>
        /// <param name="fileStream">
        /// A stream containing the tile data.
        /// </param>
        public Level(IServiceProvider serviceProvider, Stream fileStream, int levelIndex)
        {
            // Create a new content manager to load content used just by this level.
            content = new ContentManager(serviceProvider, "Content");

            timeRemaining = TimeSpan.FromMinutes(2.0);

            LoadTiles(fileStream);

            // Load background layer textures. For now, all levels must
            // use the same backgrounds and only use the left-most part of them.
            layers = new Texture2D[3];
            for (int i = 0; i < layers.Length; ++i)
            {
                try
                {
                    layers[i] = Content.Load<Texture2D>("Backgrounds/Layer" + i + "_" + levelIndex);
                }
                catch (Exception)
                {
                    // Fallback to the first background if a custom one doesn't exist for this level
                    layers[i] = Content.Load<Texture2D>("Backgrounds/Layer" + i + "_0");
                }
            }

            // Load sounds.
            exitReachedSound = Content.Load<SoundEffect>("Sounds/ExitReached");
        }

        /// <summary>
        /// Iterates over every tile in the structure file and loads its
        /// appearance and behavior. This method also validates that the
        /// file is well-formed with a player start point, exit, etc.
        /// </summary>
        /// <param name="fileStream">
        /// A stream containing the tile data.
        /// </param>
        private void LoadTiles(Stream fileStream)
        {
            // Load the level and ensure all of the lines are the same length.
            int width = 0;
            List<string[]> lines = new List<string[]>();
            using (StreamReader reader = new StreamReader(fileStream))
            {
                string line = reader.ReadLine();
                while (line != null)
                {
                    // Parse each line by splitting on whitespace
                    string[] parsedLine = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

                    if (parsedLine.Length == 0)
                    {
                        line = reader.ReadLine();
                        continue;
                    }

                    if (lines.Count == 0) width = parsedLine.Length;

                    if (parsedLine.Length != width)
                        throw new Exception(String.Format("The length of line {0} is different from all preceeding lines.", lines.Count));
                    
                    lines.Add(parsedLine);
                    line = reader.ReadLine();
                }
            }

            // Allocate the tile grid.
            tiles = new Tile[width, lines.Count];

            // Loop over every tile position,
            for (int y = 0; y < Height; ++y)
            {
                for (int x = 0; x < Width; ++x)
                {
                    // to load each tile.
                    string tileType = lines[y][x];
                    tiles[x, y] = LoadTile(tileType, x, y);
                }
            }

            // Verify that the level has a beginning and an end.
            if (Player == null)
                throw new NotSupportedException("A level must have a starting point.");
            if (exit == InvalidPosition)
                throw new NotSupportedException("A level must have an exit.");

            // If Player 2 start wasn't explicitly defined, spawn them at Player 1's start
            if (Player2 == null)
            {
                start2 = start;
                player2 = new Player(this, start2, PlayerIndex.Two);
            }

        }

        /// <summary>
        /// Loads an individual tile's appearance and behavior.
        /// </summary>
        /// <param name="tileType">
        /// The character loaded from the structure file which
        /// indicates what should be loaded.
        /// </param>
        /// <param name="x">
        /// The X location of this tile in tile space.
        /// </param>
        /// <param name="y">
        /// The Y location of this tile in tile space.
        /// </param>
        /// <returns>The loaded tile.</returns>
        private Tile LoadTile(string tileType, int x, int y)
        {
            switch (tileType)
            {
                // Blank space
                case ".":
                    return new Tile(null, TileCollision.Passable);

                // Blank space
                case "..":
                    return new Tile(null, TileCollision.Passable);

                // Exit
                case "XX":
                    return LoadExitTile(x, y);

                // Gem
                case "G1":
                    return LoadGemTile(x, y);






#region dirt
                //  
                case "D1":
                    return LoadTile("dirt/dirt1_9", TileCollision.Impassable); 
                //
                case "D2":
                    return LoadTile("dirt/dirt2_9", TileCollision.Impassable);
                // 
                case "D3":
                    return LoadTile("dirt/dirt3_9", TileCollision.Impassable);
                      
                // 
                case "D4":
                    return LoadTile("dirt/dirt4_9", TileCollision.Impassable);
                // 
                case "D5":
                    return LoadTile("dirt/dirt5_9", TileCollision.Impassable);
                // 
                case "D6":
                    return LoadTile("dirt/dirt6_9", TileCollision.Impassable);
                // 
                case "D7":
                    return LoadTile("dirt/dirt7_9", TileCollision.Impassable);
                // 
                case "D8":
                    return LoadTile("dirt/dirt8_9", TileCollision.Impassable);
                // 
                case "D9":
                    return LoadTile("dirt/dirt9_9", TileCollision.Impassable);

#endregion dirt

#region dirtyellow
                //  
                case "Y1":
                    return LoadTile("dirtyellow/dirtyellow1_9", TileCollision.Impassable); 
                //
                case "Y2":
                    return LoadTile("dirtyellow/dirtyellow2_9", TileCollision.Impassable);
                // 
                case "Y3":
                    return LoadTile("dirtyellow/dirtyellow3_9", TileCollision.Impassable);
                      
                // 
                case "Y4":
                    return LoadTile("dirtyellow/dirtyellow4_9", TileCollision.Impassable);
                // 
                case "Y5":
                    return LoadTile("dirtyellow/dirtyellow5_9", TileCollision.Impassable);
                // 
                case "Y6":
                    return LoadTile("dirtyellow/dirtyellow6_9", TileCollision.Impassable);
                // 
                case "Y7":
                    return LoadTile("dirtyellow/dirtyellow7_9", TileCollision.Impassable);
                // 
                case "Y8":
                    return LoadTile("dirtyellow/dirtyellow8_9", TileCollision.Impassable);
                // 
                case "Y9":
                    return LoadTile("dirtyellow/dirtyellow9_9", TileCollision.Impassable);

#endregion dirtyellow

#region stoneyellow
                //  
                case "K1":
                    return LoadTile("stoneyellow/stoneyellow1_9", TileCollision.Impassable); 
                //
                case "K2":
                    return LoadTile("stoneyellow/stoneyellow2_9", TileCollision.Impassable);
                // 
                case "K3":
                    return LoadTile("stoneyellow/stoneyellow3_9", TileCollision.Impassable);
                      
                // 
                case "K4":
                    return LoadTile("stoneyellow/stoneyellow4_9", TileCollision.Impassable);
                // 
                case "K5":
                    return LoadTile("stoneyellow/stoneyellow5_9", TileCollision.Impassable);
                // 
                case "K6":
                    return LoadTile("stoneyellow/stoneyellow6_9", TileCollision.Impassable);
                // 
                case "K7":
                    return LoadTile("stoneyellow/stoneyellow7_9", TileCollision.Impassable);
                // 
                case "K8":
                    return LoadTile("stoneyellow/stoneyellow8_9", TileCollision.Impassable);
                // 
                case "K9":
                    return LoadTile("stoneyellow/stoneyellow9_9", TileCollision.Impassable);

#endregion stoneyellow

#region stone
                //  
                case "S1":
                    return LoadTile("stone/stone1_9", TileCollision.Impassable); 
                //
                case "S2":
                    return LoadTile("stone/stone2_9", TileCollision.Impassable);
                // 
                case "S3":
                    return LoadTile("stone/stone3_9", TileCollision.Impassable);
                      
                // 
                case "S4":
                    return LoadTile("stone/stone4_9", TileCollision.Impassable);
                // 
                case "S5":
                    return LoadTile("stone/stone5_9", TileCollision.Impassable);
                // 
                case "S6":
                    return LoadTile("stone/stone6_9", TileCollision.Impassable);
                // 
                case "S7":
                    return LoadTile("stone/stone7_9", TileCollision.Impassable);
                // 
                case "S8":
                    return LoadTile("stone/stone8_9", TileCollision.Impassable);
                // 
                case "S9":
                    return LoadTile("stone/stone9_9", TileCollision.Impassable);

#endregion stone





                // Floating platform
                case ",,":
                    return LoadTile("stoneframe/stoneframe_singleblock", TileCollision.Impassable);
                    
                case "R1":
                    return LoadTile("stoneredframe/stoneredframe_1", TileCollision.Impassable);
                    
                case "R2":
                    return LoadTile("stoneredframe/stoneredframe_2", TileCollision.Impassable);
                    
                case "R3":
                    return LoadTile("stoneredframe/stoneredframe_3", TileCollision.Impassable);      

                case "R4":
                    return LoadTile("stoneredframe/stoneredframevertical_1", TileCollision.Impassable);      

                case "R5":
                    return LoadTile("stoneredframe/stoneredframevertical_2", TileCollision.Impassable);
                                           
                case "R6":
                    return LoadTile("stoneredframe/stoneredframevertical_3", TileCollision.Impassable);
                    

                // Various enemies
                case "AA":
                    return LoadEnemyTile(x, y, "MonsterA");

                // Vertical (Up-Down) Enemy
                case "VV":
                    return LoadVerticalEnemyTile(x, y, "MonsterB");

                // Spike trap
                case "^^":
                    return LoadTrapTile(x, y, "trap/spike");
                    
                // Spike trap
                case "01":
                    return LoadTrapTile(x, y, "trap/sawblade");

                // Spike trap
                case "02":
                    return LoadTrapTile(x, y, "trap/sawblade2");

                // Carryable box
                case "BB":
                    return LoadCarryBlockTile(x, y, "stoneredframe/stoneredframe_singleblock");


                // Player 1 start point
                case "11":
                    return LoadStartTile(x, y);

                // Player 2 start point
                case "22":
                    return LoadStartTile2(x, y);


                // Unknown tile type character
                default:
                    throw new NotSupportedException(String.Format("Unsupported tile type character '{0}' at position {1}, {2}.", tileType, x, y));
            }
        }

        /// <summary>
        /// Creates a new tile. The other tile loading methods typically chain to this
        /// method after performing their special logic.
        /// </summary>
        /// <param name="name">
        /// Path to a tile texture relative to the Content/Tiles directory.
        /// </param>
        /// <param name="collision">
        /// The tile collision type for the new tile. 
        /// </param>
        /// <returns>The new tile.</returns>
        private Tile LoadTile(string name, TileCollision collision)
        {
            return new Tile(Content.Load<Texture2D>("Tiles/" + name), collision);
        }


        /// <summary>
        /// Loads a tile with a random appearance.
        /// </summary>
        /// <param name="baseName">
        /// The content name prefix for this group of tile variations. Tile groups are
        /// name LikeThis0.png and LikeThis1.png and LikeThis2.png.
        /// </param>
        /// <param name="variationCount">
        /// The number of variations in this group.
        /// </param>
        private Tile LoadVarietyTile(string baseName, int variationCount, TileCollision collision)
        {
            int index = random.Next(variationCount);
            return LoadTile(baseName + index, collision);
        }


        /// <summary>
        /// Instantiates a player, puts him in the level, and remembers where to put him when he is resurrected.
        /// </summary>
        private Tile LoadStartTile(int x, int y)
        {
            if (Player != null)
                throw new NotSupportedException("A level may only have one starting point.");

            start = RectangleExtensions.GetBottomCenter(GetBounds(x, y));
            player = new Player(this, start, PlayerIndex.One);

            return new Tile(null, TileCollision.Passable);
        }

        private Tile LoadStartTile2(int x, int y)
        {
            if (Player2 != null)
                throw new NotSupportedException("A level may only have one Player 2 starting point.");

            start2 = RectangleExtensions.GetBottomCenter(GetBounds(x, y));
            player2 = new Player(this, start2, PlayerIndex.Two);

            return new Tile(null, TileCollision.Passable);
        }        

        /// <summary>
        /// Remembers the location of the level's exit.
        /// </summary>
        private Tile LoadExitTile(int x, int y)
        {
            if (exit != InvalidPosition)
                throw new NotSupportedException("A level may only have one exit.");

            exit = GetBounds(x, y).Center;

            return LoadTile("Exit", TileCollision.Passable);
        }

        /// <summary>
        /// Instantiates an enemy and puts him in the level.
        /// </summary>
        private Tile LoadEnemyTile(int x, int y, string spriteSet)
        {
            Vector2 position = RectangleExtensions.GetBottomCenter(GetBounds(x, y));
            enemies.Add(new Enemy(this, position, spriteSet));

            return new Tile(null, TileCollision.Passable);
        }

        /// <summary>
        /// Instantiates a vertical enemy and puts him in the level.
        /// </summary>
        private Tile LoadVerticalEnemyTile(int x, int y, string spriteSet)
        {
            Vector2 position = RectangleExtensions.GetBottomCenter(GetBounds(x, y));
            enemies.Add(new VerticalEnemy(this, position, spriteSet));

            return new Tile(null, TileCollision.Passable);
        }

        /// <summary>
        /// Instantiates a trap and puts it in the level.
        /// </summary>
        private Tile LoadTrapTile(int x, int y, string textureName)
        {
            Vector2 position = RectangleExtensions.GetBottomCenter(GetBounds(x, y));
            traps.Add(new Trap(this, position, textureName));

            return new Tile(null, TileCollision.Passable);
        }

        /// <summary>
        /// Instantiates a carry block and puts it in the level.
        /// </summary>
        private Tile LoadCarryBlockTile(int x, int y, string textureName)
        {
            Vector2 position = RectangleExtensions.GetBottomCenter(GetBounds(x, y));
            carryBlocks.Add(new CarryBlock(this, position, textureName));

            return new Tile(null, TileCollision.Passable);
        }

        /// <summary>
        /// Instantiates a gem and puts it in the level.
        /// </summary>
        private Tile LoadGemTile(int x, int y)
        {
            Point position = GetBounds(x, y).Center;
            gems.Add(new Gem(this, new Vector2(position.X, position.Y)));

            return new Tile(null, TileCollision.Passable);
        }

        /// <summary>
        /// Unloads the level content.
        /// </summary>
        public void Dispose()
        {
            Content.Unload();
        }

        #endregion

        #region Bounds and collision

        /// <summary>
        /// Gets the collision mode of the tile at a particular location.
        /// This method handles tiles outside of the levels boundries by making it
        /// impossible to escape past the left or right edges, but allowing things
        /// to jump beyond the top of the level and fall off the bottom.
        /// </summary>
        public TileCollision GetCollision(int x, int y)
        {
            // Prevent escaping past the level ends.
            if (x < 0 || x >= Width)
                return TileCollision.Impassable;
            // Allow jumping past the level top and falling through the bottom.
            if (y < 0 || y >= Height)
                return TileCollision.Passable;

            return tiles[x, y].Collision;
        }

        /// <summary>
        /// Gets the bounding rectangle of a tile in world space.
        /// </summary>        
        public Rectangle GetBounds(int x, int y)
        {
            return new Rectangle(x * Tile.Width, y * Tile.Height, Tile.Width, Tile.Height);
        }

        /// <summary>
        /// Width of level measured in tiles.
        /// </summary>
        public int Width
        {
            get { return tiles.GetLength(0); }
        }

        /// <summary>
        /// Height of the level measured in tiles.
        /// </summary>
        public int Height
        {
            get { return tiles.GetLength(1); }
        }

        #endregion

        #region Update

        /// <summary>
        /// Updates all objects in the world, performs collision between them,
        /// and handles the time limit with scoring.
        /// </summary>
        public void Update(
            GameTime gameTime, 
            KeyboardState keyboardState, 
            GamePadState gamePadState, 
            AccelerometerState accelState,
            DisplayOrientation orientation)
        {
            // Pause while the player is dead or time is expired.
            if (!Player.IsAlive || !Player2.IsAlive || TimeRemaining == TimeSpan.Zero)
            {
                // Still want to perform physics on the player.
                Player.ApplyPhysics(gameTime);
                Player2.ApplyPhysics(gameTime);
            }
            else if (ReachedExit)
            {
                // Animate the time being converted into points.
                int seconds = (int)Math.Round(gameTime.ElapsedGameTime.TotalSeconds * 100.0f);
                seconds = Math.Min(seconds, (int)Math.Ceiling(TimeRemaining.TotalSeconds));
                timeRemaining -= TimeSpan.FromSeconds(seconds);
                score += seconds * PointsPerSecond;
            }
            else
            {
                timeRemaining -= gameTime.ElapsedGameTime;
                Player.Update(gameTime, keyboardState, gamePadState, accelState, orientation);
                Player2.Update(gameTime, keyboardState, gamePadState, accelState, orientation);

                UpdateGems(gameTime);

                // Falling off the bottom of the level kills the player.
                if (Player.BoundingRectangle.Top >= Height * Tile.Height)
                    OnPlayerKilled(null, Player);
                if (Player2.BoundingRectangle.Top >= Height * Tile.Height)
                    OnPlayerKilled(null, Player2);

                UpdateEnemies(gameTime);
                UpdateTraps();

                foreach (CarryBlock block in carryBlocks)
                {
                    block.ApplyPhysics(gameTime);
                }

                // The player has reached the exit if they are standing on the ground and
                // his bounding rectangle contains the center of the exit tile. They can only
                // exit when they have collected all of the gems.
                if (Player.IsAlive && Player.IsOnGround && Player.BoundingRectangle.Contains(exit))
                {
                    OnExitReached(Player);
                }
                else if (Player2.IsAlive && Player2.IsOnGround && Player2.BoundingRectangle.Contains(exit))
                {
                    OnExitReached(Player2);
                }
            }

            // Clamp the time remaining at zero.
            if (timeRemaining < TimeSpan.Zero)
                timeRemaining = TimeSpan.Zero;
        }


        /// <summary>
        /// Animates each gem and checks to allows the player to collect them.
        /// </summary>
        private void UpdateGems(GameTime gameTime)
        {
            for (int i = 0; i < gems.Count; ++i)
            {
                Gem gem = gems[i];

                gem.Update(gameTime);

                if (gem.BoundingCircle.Intersects(Player.BoundingRectangle))
                {
                    gems.RemoveAt(i--);
                    OnGemCollected(gem, Player);
                }
                else if (gem.BoundingCircle.Intersects(Player2.BoundingRectangle))
                {
                    gems.RemoveAt(i--);
                    OnGemCollected(gem, Player2);
                }
            }
        }

        /// <summary>
        /// Animates each enemy and allow them to kill the player.
        /// </summary>
        private void UpdateEnemies(GameTime gameTime)
        {
            foreach (BaseEnemy enemy in enemies)
            {
                enemy.Update(gameTime);

                // Touching an enemy instantly kills the player
                if (enemy.BoundingRectangle.Intersects(Player.BoundingRectangle))
                {
                    OnPlayerKilled(enemy, Player);
                }
                
                if (Player2 != null && enemy.BoundingRectangle.Intersects(Player2.BoundingRectangle))
                {
                    OnPlayerKilled(enemy, Player2);
                }
            }
        }

        /// <summary>
        /// Checks each trap to allow them to kill the player.
        /// </summary>
        private void UpdateTraps()
        {
            foreach (Trap trap in traps)
            {
                // Touching a trap instantly kills the player
                if (trap.BoundingRectangle.Intersects(Player.BoundingRectangle))
                {
                    OnPlayerKilled(null, Player);
                }
                else if (trap.BoundingRectangle.Intersects(Player2.BoundingRectangle))
                {
                    OnPlayerKilled(null, Player2);
                }
            }
        }

        /// <summary>
        /// Called when a gem is collected.
        /// </summary>
        /// <param name="gem">The gem that was collected.</param>
        /// <param name="collectedBy">The player who collected this gem.</param>
        private void OnGemCollected(Gem gem, Player collectedBy)
        {
            score += gem.PointValue;

            gem.OnCollected(collectedBy);
        }

        /// <summary>
        /// Called when the player is killed.
        /// </summary>
        /// <param name="killedBy">
        /// The enemy who killed the player. This is null if the player was not killed by an
        /// enemy, such as when a player falls into a hole.
        /// </param>
        private void OnPlayerKilled(BaseEnemy killedBy, Player killedPlayer)
        {
            if (killedPlayer.GrabbedPlayer != null)
            {
                killedPlayer.GrabbedPlayer.GrabbedBy = null;
                killedPlayer.GrabbedPlayer = null;
            }
            if (killedPlayer.GrabbedBy != null)
            {
                killedPlayer.GrabbedBy.GrabbedPlayer = null;
                killedPlayer.GrabbedBy = null;
            }

            killedPlayer.OnKilled(killedBy);
        }

        /// <summary>
        /// Called when the player reaches the level's exit.
        /// </summary>
        private void OnExitReached(Player playerReachingExit)
        {
            playerReachingExit.OnReachedExit();
            exitReachedSound.Play();
            reachedExit = true;
        }

        /// <summary>
        /// Restores the player to the starting point to try the level again.
        /// </summary>
        public void StartNewLife()
        {
            Player.Reset(start);
            Player2.Reset(start2);
        }

        #endregion

        #region Draw

        /// <summary>
        /// Draw everything in the level from background to foreground.
        /// </summary>
        public void Draw(GameTime gameTime, SpriteBatch spriteBatch, Rectangle backgroundRect)
        {
            for (int i = 0; i <= EntityLayer; ++i)
                spriteBatch.Draw(layers[i], backgroundRect, Color.White);

            DrawTiles(spriteBatch);

            foreach (Gem gem in gems)
                gem.Draw(gameTime, spriteBatch);

            Player.Draw(gameTime, spriteBatch);
            Player2.Draw(gameTime, spriteBatch);

            foreach (BaseEnemy enemy in enemies)
                enemy.Draw(gameTime, spriteBatch);

            foreach (Trap trap in traps)
                trap.Draw(gameTime, spriteBatch);

            foreach (CarryBlock block in carryBlocks)
                block.Draw(spriteBatch);

            for (int i = EntityLayer + 1; i < layers.Length; ++i)
                spriteBatch.Draw(layers[i], backgroundRect, Color.White);
        }

        /// <summary>
        /// Draws each tile in the level.
        /// </summary>
        private void DrawTiles(SpriteBatch spriteBatch)
        {
            // For each tile position
            for (int y = 0; y < Height; ++y)
            {
                for (int x = 0; x < Width; ++x)
                {
                    // If there is a visible tile in that position
                    Texture2D texture = tiles[x, y].Texture;
                    if (texture != null)
                    {
                        // Draw it in screen space, forced to match Tile physical dimensions
                        Rectangle destRectangle = new Rectangle(x * Tile.Width, y * Tile.Height, Tile.Width, Tile.Height);
                        spriteBatch.Draw(texture, destRectangle, Color.White);
                    }
                }
            }
        }

        #endregion
    }
}