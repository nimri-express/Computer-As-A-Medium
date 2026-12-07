# Fighter Planes - Final Assignment

**Name:** Saed Samuel Nimri  
**Team:** Individual project  
**Course:** DIG 3480 - Computer as a Medium  
**Unity version:** 2022.3.52f1

## Game Overview

Fighter Planes is a 2D shooter where the player defeats enemy planes, collects coins and power-ups, and tries to survive long enough to fight the final boss. After defeating 15 enemies, the player enters the boss battle and must destroy all three of its weapons to win.

## Major Modification - Boss Battle

I added a final boss made up of a television, a bubble gun, a camera cannon, and a retractable TV remote. The boss appears after the player defeats 15 enemies. A warning appears on the screen, the background changes from blue to red, and the boss slides into view.

The boss has three different attacks:

- The bubble gun fires a spread of small laser projectiles.
- The camera cannon fires large yellow energy balls that bounce around the screen.
- The TV remote extends and shows a transparent warning before firing three lasers.

Each weapon has its own health and can be destroyed separately. The boss cycles between its available attacks with a three-second break between them. When a weapon is destroyed, it stops attacking, shows a cracking effect, and drops a heart. The TV changes its facial expression when a weapon breaks. Once all three weapons are destroyed, the boss explodes and the player wins.

## Minor Modifications

- Added an enemy countdown below the score that tracks how many enemies remain before the boss appears.
- Replaced the numerical lives counter with three heart icons. Hearts turn gray when a life is lost and red again when health is restored.
- Added animated heart pickups that have a chance to drop from defeated enemies when the player is missing health.
- Added a Rapid Fire power-up that automatically fires a spread of bullets for a short period of time.
- Added a high score system that saves the player's best score even after closing the game.
- Adjusted coin spawning so coins appear in reachable locations.

## Other Changes

- Added a main menu with a Start Game button and the existing moving cloud background.
- Added a short animation of the player's plane entering the screen when the game starts.
- Added victory and game-over screens that display the final score and high score, with options to retry or return to the main menu.
- Added menu music and sound effects for starting the game, shooting, and explosions using existing project audio assets.
- Added a hold-to-quit feature that displays a quitting indicator and exits the game when Escape is held for two seconds. Releasing Escape early cancels it.

## Biggest Challenge

The biggest challenge was getting the boss's three attacks and separate weapons to work together. I had to make sure each weapon could take damage on its own and that the boss would skip attacks from weapons that had already been destroyed. I also had to balance the difficulty so the game would be enjoyable and possible to finish.

## Future Plans

Yes, I would like to continue working on the game in the future. I would like to improve the visuals, add more sound effects and music, introduce more enemy types and bosses, and make the gameplay more polished. For this assignment, I focused on making a complete and playable prototype.

## Controls

- WASD or arrow keys: Move
- Space: Shoot
- Mouse: Select menu buttons
- Hold Escape for two seconds: Quit the game

## Asset and Development Credits

- Original course project assets and sound effects were provided by the instructor and reused in this game.
- Boss concept and facial expressions: Saed Nimri.
- ChatGPT assisted with custom sprite preparation, scripting and troubleshooting.

## Submission Links

- Windows build (Google Drive): https://drive.google.com/file/d/1XtteA1ZuMrV_ebBQw_gUEo1kHgjwYJam/view?usp=sharing
- Gameplay video (YouTube): https://youtu.be/DmxPNXQB-PA
