# Sunset Runner

A one-finger endless runner for Android, made with Unity 6 (6000.3.6f1), URP 2D and UI Toolkit.

[Play it in the browser](https://fukumoto94.github.io/runner/)

Tap to jump, hold to jump higher. On a computer, use the mouse or the space bar.

*[Leia em português](#em-português)*

## What to look at

| Topic | Where |
| --- | --- |
| Game rules in plain C#, with no reference to the engine | [`Scripts/Core`](Assets/Runner/Scripts/Core) |
| Jump with coyote time, input buffer and variable height | [`RunnerMotor.cs`](Assets/Runner/Scripts/Core/RunnerMotor.cs) |
| Test that proves every pair of chunks can be beaten | [`ChunkValidationTests.cs`](Assets/Runner/Tests/EditMode/ChunkValidationTests.cs) |
| Object pooling | [`TrackView.cs`](Assets/Runner/Scripts/Game/TrackView.cs) |
| Scene and prefabs built from code | [`ProjectSetup.cs`](Assets/Runner/Scripts/Editor/ProjectSetup.cs) |

## Decisions

**Rules apart from the engine.** `Runner.Core` is compiled with `noEngineReferences`. It holds movement, collision, score and chunk selection. `Runner.Game` reads that state and draws it.

**Own collision instead of Physics2D.** The game only needs boxes on a straight track. With its own fixed-step motor, the same input always gives the same run, and the tests use exactly the code the player uses.

**Levels checked by a solver.** Chunks are data in `GameConfig`. A test joins every pair, at three speeds, and searches for a way through with the real motor. The solver may act only every 100 ms, so a jump that needs perfect timing fails the test.

**Jump set by height and time.** The designer edits "2.5 units in 0.36 s". Gravity and launch speed are derived from that.

## Running it

1. Open the folder with Unity 6000.3.6f1 and load `Assets/Runner/Scenes/Game.unity`.
2. Set the Game view to a landscape phone and press Play.
3. Tests: `Window > General > Test Runner`.
4. Android: `Runner > Build Android APK`.

To change the jump, speed or chunks, edit `Assets/Runner/Data/GameConfig.asset`, then run the EditMode tests.

---

## Em português

Runner infinito para Android controlado com um dedo, feito em Unity 6 com URP 2D e UI Toolkit. Toque para pular e segure para pular mais alto.

- **Regras separadas da engine:** `Runner.Core` é C# puro, com movimento, colisão, pontuação e escolha dos trechos.
- **Colisão própria:** o jogo só precisa de caixas em uma pista reta. Com passo fixo, a mesma entrada sempre gera a mesma corrida.
- **Fases verificadas por teste:** cada par de trechos é resolvido automaticamente com o motor real do jogo, em três velocidades.
- **Pulo definido por altura e tempo:** a gravidade é calculada a partir desses valores.
