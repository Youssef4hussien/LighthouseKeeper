# Lighthouse Keeper – Last Signal

A 2D OpenGL game written in **C# / .NET 10 / OpenTK 4.9.4** (OpenGL 3.3 core, GLSL 330).
You are the keeper of a lighthouse on a small island in a stormy night sea. Sweep the beam over the
ships to guide them past the rocks and into the harbour before time or lives run out.

Everything is drawn procedurally with OpenGL primitives (points, lines, triangles, triangle fans).
There are **no textures, fonts, sounds or other asset files** and the only NuGet package is `OpenTK`.

## Run

Requirements: .NET 10 SDK and a GPU/driver with OpenGL 3.3+.

```bash
cd LighthouseKeeper
dotnet restore
dotnet run -c Release
```

Visual Studio 2026 / Rider / VS Code: open `LighthouseKeeper.csproj` and press F5.

## Controls

| Key | Action |
|---|---|
| Enter / Space (menu) | Start game |
| A / Left Arrow (hold) | Rotate beam counter-clockwise (overrides the auto sweep while held) |
| D / Right Arrow (hold) | Rotate beam clockwise |
| Up / W (hold) | Increase automatic sweep speed |
| Down / S (hold) | Decrease automatic sweep speed |
| Q | Reverse automatic sweep direction |
| Shift (hold) | Focus beam: longer range, narrower cone |
| Space | Pause / Resume |
| R | Restart |
| Esc | Back to menu (from the menu: quit) |

## How to play

* Unlit ships drift slowly toward a dangerous rock. While the beam is on a ship it fills a **guidance
  ring**; a guided ship sails the safe route (avoiding rocks) to the harbour at full speed. Guidance
  fades when the light leaves, so keep re-lighting ships.
* Dock a ship in the green dock zone to score. Faster delivery = bonus. Every 5 ships: +250.
* You have **3 lives**. A ship that hits a rock/island/land, or runs out of time (bar above the ship),
  costs one life. 0 lives = Game Over.
* **Weather** changes every ~16–26 s: Clear, Cloudy, Rain, Storm. Bad weather shortens and narrows the
  beam, dims ships, increases wind drift and makes guidance fade faster. Lightning briefly reveals ships.
* Every 25 s the level rises: more ships, faster ships, heavier ship types, stormier weather.

## Project structure

```
Program.cs                    entry point, OpenGL 3.3 core context settings
Core/LighthouseWindow.cs      OpenTK GameWindow: main loop, delta time, viewport
Core/GameManager.cs           game states, rules, spawning, detection, collisions, score, lives
Core/InputManager.cs          keyboard -> game actions
Core/Camera.cs                orthographic projection + letterboxed viewport (1280x720 virtual world)
Core/MathUtil.cs              angle helpers, smoothing
Graphics/Shader.cs            GLSL program (embedded source)
Graphics/Renderer2D.cs        batched primitives renderer + transform stack + shape helpers
Graphics/Transform2D.cs       translation / rotation / scale / reflection matrices
Graphics/Col.cs               colour helpers and palette
Entities/Lighthouse.cs        tower drawing + beam control
Entities/LightBeam.cs         light cone (triangle fans), rotation, in-beam detection
Entities/Ship.cs              ship model, steering, guidance, reflection, lit effects
Entities/Rock.cs  Island.cs  Ocean.cs  Cloud.cs  Harbor.cs
Systems/WeatherSystem.cs      weather state machine, rain, lightning, fog
Systems/CollisionManager.cs   circle/circle, circle/AABB, point-in-polygon
Systems/ShipSpawner.cs        spawn rate / types by level
Systems/ParticleSystem.cs     sparks, rings, score pop-ups
UI/UIManager.cs  VectorFont.cs  MenuScene.cs
docs/PRESENTATION_AR.md       presentation notes and 24 instructor Q&A (Arabic, English CG terms)
```

## Computer Graphics concepts and where they live

| Concept | Where |
|---|---|
| Points | `Renderer2D.Point` – stars, foam, sparks, lights, rail posts (round soft points in `Shader.cs`) |
| Lines | `Renderer2D.Line`, `EllipseOutline` – rain streaks, rigging, outlines, quay joints |
| Triangles | `Renderer2D.Triangle/Quad/QuadPoints` – waves, hulls, tower bands, rock facets |
| Triangle fan | `Renderer2D.BeginFan/Ellipse/Circle/PolygonFan` – light cone, clouds, hulls, island, glows |
| Circles / ellipses | `Renderer2D.Circle`, `Ellipse` |
| Custom polygons | `Renderer2D.FillPolygon` (ear clipping), `PolygonFan`, rocks/island/hull outlines |
| Vertex colours | every vertex has RGBA; gradients in ocean, beam, clouds, rocks, hulls, UI |
| Translation | ships, clouds, buoys, rain, particles, screen shake – always `position += velocity * dt` |
| Rotation | beam (`LightBeam.Draw`), lens, ship heading (`Ship.Update` turn rate) |
| Scaling | beam range/width (weather, Shift focus, lit flare), lit-ship pulse, wave amplitude, foam rings |
| Reflection | `Transform2D.ReflectX/ReflectY/ReflectAboutHorizontalLine`; ships mirrored when sailing left (`Ship.Draw`), south harbour land (`Harbor.Draw`), lighthouse water reflection and beam flip (`MenuScene`) |
| DeltaTime | `LighthouseWindow.OnUpdateFrame` (clamped), used by every `Update(dt)`; exponential smoothing `1-exp(-k*dt)` |
