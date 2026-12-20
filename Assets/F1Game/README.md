# F1 Racer: how it works

Press **Play**. The game builds itself from code, so the scene can stay empty.

## Controls
| Key | Action |
|---|---|
| W | Gas |
| S | Brake (hold it when stopped to reverse) |
| A / D | Steer left / right |
| R | Put your car back on the track |
| C | Switch camera (close / far / on-board) |
| Enter | Restart the race |
| F9 | Jump straight to the podium celebration |

## Pit stops
Your tyres wear out as you race (faster in corners and on the grass). Worn tyres mean less grip and less speed.
When the tyre bar turns red, the HUD shows **BOX BOX!**
1. On the start/finish straight, keep **left** and take the pit lane (before the blue/white pit wall starts).
2. A speed limiter holds you at 80 km/h in the pit lane.
3. Slow down and stop on your **red glowing box**. The crew runs out and changes your tyres (about 2.5 s).
4. Drive out. Fresh tyres! The AI drivers pit too, once each.

## Teams
| Driver | Team | Livery |
|---|---|---|
| HAMILTON (you) | Ferrari | red with white |
| VERSTAPPEN | Red Bull | dark navy, red, yellow nose |
| NORRIS | McLaren | papaya orange with black |
| ANTONELLI | Mercedes | silver/black with teal |

Change names, teams and colours in the `Drivers` list in RaceManager.cs.

## The scripts (read them in this order)
Every script starts with a box explaining what it does, and most lines have a comment beside them.

**Start here**
1. **F1AutoStart.cs**: runs when you press Play and creates the RaceManager.
2. **RaceManager.cs**: the boss. It builds everything, runs the start lights, sorts positions, handles car bumps and starts the podium. **The driver/team list is here.**
3. **RaceHUD.cs**: everything drawn on the screen (speed, map, leaderboard, messages, results).

**Driving**
4. **Car.cs**: moves one car: speed, steering, walls, tyres, pit stops, laps.
5. **CarBrain.cs**: what a "brain" (driver) is. **PlayerBrain.cs** is you (WASD) and **AIBrain.cs** is the computer drivers.
6. **GameInput.cs**: the only script that reads the keyboard.
7. **ChaseCamera.cs**: the camera that follows you.

**The world**
8. **Track.cs**: the circuit's shape. Move the points in `Corners` to make a new track.
9. **WorldBuilder.cs**: sky, road, kerbs, walls, pit lane, start gantry, grandstands, trees, hills.
10. **CityBuilder.cs**: the skyscrapers, control tower, team buildings and bridge.
11. **CarFactory.cs**: builds the F1 car shape and team colours.
12. **MeshKit.cs**: makes the smooth curved 3D shapes.
13. **Art.cs**: all the colours, materials and textures.

**Extras**
14. **PitCrew.cs**: a team's pit box and mechanics.
15. **CarEffects.cs**: sparks, tyre smoke, dirt and light trails.
16. **Podium.cs**: the end-of-race celebration.
17. **FanCrowd.cs**: animated fans. **CrowdSound.cs**: the crowd roar. **EngineSound.cs**: the engine noise.
18. **PostFX.cs**: the camera filters (glow, colours, speed blur).

## Easy things to change
- **Laps**: `totalLaps` in RaceManager.cs (5 by default)
- **Tyre wear**: `tyreWearPerLap` in Car.cs
- **When the AI pits**: `pitAt` for each driver in RaceManager.cs
- **Your top speed and acceleration**: `maxSpeed`, `acceleration`, `brakePower` in Car.cs
- **How hard the AI is**: `skill` for each driver in RaceManager.cs (`Drivers` list). 1.0 is the hardest.
- **Car colors and names**: the same `Drivers` list
- **Time of day**: the sun angle and color in `WorldBuilder.BuildEnvironment`
