# Tower Defense 3D - Assignment 2

CSCI 381, Video Game Design and Development, Fall 2026
Kazi Anwar

Made with Unity 6 (Universal 3D / URP). Open `Assets/Scenes/SampleScene` and press Play.

## About the game
Enemies walk along a zig-zag road from the green circle to the red circle. You spend gold to build towers next to the road. Towers shoot cannon balls that fly in a real gravity arc, and they aim at where the enemy is going to be, not where it is now. If even ONE enemy reaches the red circle, you lose. Survive all 10 waves to win.

Every wave brings something new: very fast Runners, armored Tanks, Healers that keep other enemies alive, Splitters that break into 3 Scouts when they die, and Bosses. You have to mix tower types to beat them. Rapid towers can't hurt armor much, Frost doesn't work well on Bosses, and a Mortar's splash is the best answer to Splitters.

I started from scratch instead of the class project, like the assignment suggested. The whole game is built from code: the `GameManager` script makes the ground, road, trees, towers, enemies, and on-screen text when you press Play. The scene only needs one empty GameObject, and all the game settings are in one place in the Inspector.

## How to play
- Press **1** to **5** to pick a tower type
- Move the mouse over the grass. The preview tower turns **green** if you can build there and **red** if you can't. The white circle shows how far it can shoot. The text box says why a spot is blocked (too close to the road, too close to another tower, not enough gold, or tower limit reached).
- **Left-click** to build. It costs gold.
- **Click a tower you built** to select it. **U** = upgrade, **X** = sell (half the gold back), **Esc** or right-click = close
- Press **SPACE** to send wave 1. After that, the next wave starts by itself after 12 seconds. Press SPACE early to call it sooner and get bonus gold.
- **F** = 2x speed
- **P** = switch aim mode between PREDICTIVE and DIRECT
- **Q / E** = turn the camera
- **Mouse scroll** or **+ / -** = zoom in and out
- **H** = hide or show the full help (the short "how to place" line always stays on screen)
- **R** = restart

Killing enemies and clearing waves gives you gold.

## C grade requirements
- **Player can place towers.** A ray goes from the camera through the mouse to the ground, and the tower is built at that spot if it passes the placement rules. (`GameManager.UpdateMouse`, `GameManager.CheckSpot`)
- **Towers fire continuously at a set rate.** Each tower has a cooldown timer. It shoots, waits, and shoots again as long as an enemy is in range. (`Tower.Update`)
- **Towers aim directly at an enemy.** Press P to switch to DIRECT mode. The tower aims at the enemy's current position, and its head turns to point the same way the ball will fly. (`Tower.AimAt`)
- **Enemies follow a set path.** The path is a list of waypoints. Each enemy moves toward the next point, and when it gets there it turns to the next one. (`Enemy.FixedUpdate`)
- **Game ends when an enemy finishes the path.** The enemy tells the GameManager, the game freezes, and a GAME OVER screen shows up. (`Enemy.FixedUpdate`, `GameManager.EndGame`)

## B grade requirements
- **5 tower types with different stats** (rate of fire, projectile speed, and tower height):

  | Key | Tower | Cost | Shoots every | Ball speed | Height | Damage | Range | Special |
  |---|---|---|---|---|---|---|---|---|
  | 1 | Cannon | 50 | 1.0 s | 16 | 2.5 | 3 | 13 | all-rounder |
  | 2 | Rapid | 40 | 0.25 s | 13 | 1.5 | 1 | 9 | fast, weak vs armor |
  | 3 | Sniper | 90 | 2.2 s | 32 | 6 | 8 | 24 | huge range, beats armor |
  | 4 | Frost | 60 | 0.8 s | 15 | 2 | 1 | 11 | slows enemies 50% for 2.5 s |
  | 5 | Mortar | 110 | 3.0 s | 18 | 3 | 5 | 20 | high lob, splash damage |

- **Text overlay explains how to place towers.** The help box in the top left shows the steps, every tower's cost and stats, and why a spot is blocked. (`GameManager.BuildHelpText`)
- **Limited number of towers.** You can have at most 10 towers, and each one costs gold, so you have to choose where to build. Selling a tower frees up a slot. (`maxTowers`, `cost`)
- **Path is not a straight line.** The road has 8 points and 6 turns. (`GameManager.pathPoints`)

## A grade requirements
- **7 enemy types with different speed and HP:**

  | Letter | Enemy | Speed | HP | Armor | Special |
  |---|---|---|---|---|---|
  | S | Scout | 5 | 4 | 0 | fast |
  | M | Soldier | 3.5 | 8 | 0 | normal |
  | R | Runner | 8 | 3 | 0 | very fast |
  | T | Tank | 2.2 | 24 | 2 | slow, armored |
  | H | Healer | 3 | 12 | 0 | heals enemies inside its green circle |
  | X | Splitter | 3 | 14 | 0 | splits into 3 Scouts when it dies |
  | B | BOSS | 1.6 | 160 | 3 | resists Frost |

  Enemies get 10% more HP every wave. Each wave is a string of letters, so it's easy to change. (`GameManager.waveList`)
- **Non-basic assets.** 3D models from the Kenney Tower Defense Kit (see Credits), in `Assets/Resources/Kenney`. The code loads each model by file name, so all the models are set in one place in the Inspector:
  - **Towers** are built from stacked pieces (bottom, middle, top). The code measures each piece, stacks them, and stretches the stack to the tower's exact height, so each tower type still has its own height.
  - **Weapons** on top of the towers turn to aim: cannon (Cannon), turret (Rapid), ballista (Sniper), crystal (Frost), and catapult (Mortar).
  - **Ammo** uses the kit's cannonballs, bullets, arrows, and boulders. Arrows and bullets point the way they fly.
  - **Enemies** are 4 kinds of UFOs, tinted with each enemy type's color so you can tell them apart.
  - **The map** has Kenney trees, rocks, crystals, and a spawn pad at the start.

  If a model is missing, the game uses simple shapes instead, so it never breaks. (`GameManager.PlaceModel`, `GameManager.BuildModelStack`)
- **Predictive aiming.** The tower uses the enemy's current position and velocity to guess where it will be when the ball arrives (`Tower.AimAt`):
  1. Work out how long the ball takes to reach the enemy's current spot.
  2. Move the aim point forward: `position + velocity * flightTime`.
  3. Work out the flight time to the new point and repeat. After 4 rounds the guess stops changing.

  Slowed enemies report their slower velocity, so prediction still works on them. You can see the difference by pressing P during a Runner wave. In DIRECT mode, shots land behind them. In PREDICTIVE mode, they hit.

## How the physics works
- **Projectiles** have a sphere collider, a Rigidbody, and real gravity. The tower only gives them a starting velocity, and the physics engine does the rest. A trail shows the arc.
- **Launch math** (`Ballistics.Solve`). To hit a target at a set launch speed, the tower solves a quadratic for the flight time, then builds the launch velocity from it. This is based on the class example's `GetLaunchVector3D`, but I changed it to also return the flight time, because predictive aiming needs it. Most towers use the low, fast arc. The Mortar uses the high arc, so its shells go up and come down on the enemies.
- **Hits** use trigger colliders. A normal ball hurts the enemy it touches. A Mortar shell hurts every enemy within its splash radius, even if it hits the ground. A Frost ball also slows the enemy.
- **Enemies** use a kinematic Rigidbody moved with `MovePosition`, so they stay exactly on the path but still work with the physics system. Each enemy keeps track of its own velocity so towers can read it.

## Strategy features
- **Gold:** you earn gold for each kill and for each wave you clear
- **Upgrades:** every tower can go up to level 3. Each level gives +50% damage, 15% faster shooting, and 10% more range. The tower's head gets bigger.
- **Selling:** get half your gold back and free up a tower slot
- **Armor:** every hit loses damage equal to the armor, so weak fast towers do almost nothing to Tanks and Bosses
- **Smart Frost:** Frost towers try to hit enemies that aren't slowed yet, so the slow gets spread out
- **Targeting:** towers shoot the enemy that is furthest along the road (the most dangerous one)
- **Wave timer:** after the first wave, the next one comes by itself. Calling it early gives bonus gold, which is risky but helps.

## Other things I added
- 10 named waves with a banner at the start of each one, and a warning when a Boss comes
- Range circles for the preview tower and the selected tower
- Health bars over every enemy (green to red, light blue when slowed), with name and armor shown for armored enemies and Bosses
- Green heal circles around Healers, and UFOs tinted by enemy type
- Projectile trails, hit effects, and a bigger explosion for Mortar splash
- 2x speed, camera turning and zooming, restart without reloading the scene
- Sky background and grass around the map, so it doesn't float in empty space
- The preview tower and its range circle hide when the mouse leaves the map
- UI scales to fit any screen size, the help box can be shrunk with H, and clicks on the text boxes don't build towers by accident

## Scripts (`Assets/Scripts`)
- `GameManager.cs` builds the map, handles input, gold, waves, placement, upgrades, win / lose, and the on-screen text
- `Tower.cs` picks a target, aims (direct or predictive, low or high arc), shoots, upgrades
- `Ballistics.cs` launch velocity and flight time math
- `Enemy.cs` follows the path, tracks HP, armor, slow, healing, and velocity
- `Projectile.cs` the physics cannon ball, splash damage, slow
- `HitEffect.cs` small pop animation

All the numbers (tower stats, enemy stats, models, waves, path, gold, tower limit) can be changed in the Inspector on the GameManager object.

## Credits
- 3D models: [Tower Defense Kit](https://kenney.nl/assets/tower-defense-kit) by Kenney (kenney.nl), CC0 license
- Ballistics formula based on Professor Steinberg's class example (Tower-Projectiles)
EOF