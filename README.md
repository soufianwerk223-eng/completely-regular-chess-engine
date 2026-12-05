# Completely Regular Chess: rules engine

The C# rules and computer opponent from the Unity game Completely Regular Chess.
This repository contains the engine and rule checks, not the Unity assets or a playable game build.

- BoardPosition: legal moves, king safety, and position identity for repetition.
- ChessMatch: move notation, game state, draw detection, and undo.
- ChessOpponent: computer move selection.

## Run the checks

Requires the .NET 9 SDK. No external test packages are needed.

    dotnet run --project tests/Rules/Rules.csproj --configuration Release

Checks cover standard legal move counts, checkmate, undo, and en passant for both sides.
In particular, an en passant square must not make a position different for repetition
if every possible capture would leave the moving side's king in check.
