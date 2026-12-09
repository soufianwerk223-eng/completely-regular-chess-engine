# Completely Regular Chess Engine

The C# rules engine and computer opponent from my Unity chess game. The engine is published separately so you can read the rules and run the checks without installing Unity. This repository does not include the game's interface or a playable build.

## Run the checks

Install the **.NET 9 SDK**, then run:

```sh
git clone https://github.com/soufianwerk223-eng/completely-regular-chess-engine.git
cd completely-regular-chess-engine
dotnet run --project tests/Rules/Rules.csproj --configuration Release
```

The runner reports 17 checks. It counts legal move sequences from the starting position and the Kiwipete test position, tests en passant in both colors, and checks that undo restores play after Fool's Mate. No extra test packages are required.

## Where to start in the code

| Part | Responsibility |
| --- | --- |
| `BoardPosition` | Finds legal moves, checks king safety and identifies repeated positions. |
| `ChessMatch` | Tracks the game, notation, draws and undo. |
| `ChessOpponent` | Chooses moves for the computer. |

See the [engine source](src/) and the [test runner](tests/Rules/Program.cs).

## The rule worth a closer look

Imagine a white pawn on e5 shielding its king on e1 from a black rook on e8. Black has just played …d5. Capturing en passant would move the white pawn to d6 and expose the king, so the move is illegal. Because the capture isn't available, the en passant square must not make this position count as a different one for repetition.

The [tests](tests/Rules/Program.cs) compare that case with an unpinned pawn, where the capture is legal and does affect the position key.
