# Completely Regular Chess Engine

I wrote the chess rules and computer opponent in C# for my Unity game. I put them in a separate repository so you can read the code and run the tests without installing Unity.

The game's interface and a playable build aren't included.

## Run the checks

Install the **.NET 9 SDK** and run these commands.

```sh
git clone https://github.com/soufianwerk223-eng/completely-regular-chess-engine.git
cd completely-regular-chess-engine
dotnet run --project tests/Rules/Rules.csproj --configuration Release
```

The runner reports 17 checks. You don't need any extra test packages.

Some checks count the legal move sequences from the starting position and from Kiwipete, a position used to test chess engines. Others test en passant for both White and Black.

There's also a check for Fool's Mate. It makes sure you can keep playing after undoing the move that ended the game.

## Where to start in the code

| Part | What it does |
| --- | --- |
| `BoardPosition` | Finds legal moves, checks whether the king is safe and detects repeated positions. |
| `ChessMatch` | Keeps track of the game and its notation. Handles draws and undo. |
| `ChessOpponent` | Picks the computer's next move. |

You can browse the [engine source](src/) or read the [test runner](tests/Rules/Program.cs).

## Why the pawn on e5 can't take en passant

White's king is on e1. A white pawn on e5 blocks a black rook on e8 from giving check.

Black has just played …d5.

If White captures en passant, the pawn moves from e5 to d6 and leaves the rook with a clear line to the king on e1. That makes the capture illegal.

This also affects how the engine counts repeated positions. Since White can't legally capture en passant, the engine has to treat the position as identical to one with the same pieces and no en passant square, all other conditions being equal.

The [tests](tests/Rules/Program.cs) compare this with a position where the pawn is free to move. In that case, en passant is legal and the position key changes.
