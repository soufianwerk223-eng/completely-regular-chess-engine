using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace ChessGame
{
    // The computer opponent.
    //
    // How it works (the "minimax" idea):
    //   1. Try every move.
    //   2. For each move, imagine the opponent's best answer, then our best answer to that, and so on
    //      a few moves deep ("depth").
    //   3. At the end, score the position (material + where the pieces stand).
    //   4. Play the move that gives the best score, assuming the opponent also plays their best.
    //
    // Alpha-beta is a trick that skips moves we already know are worse, so we can look deeper.
    // Easier levels look less deep and add some randomness so they make human-like mistakes.
    public class ChessOpponent
    {
        public class Level
        {
            public string Name;
            public string Description;
            public int Depth;               // how many moves ahead it looks
            public int ThinkTimeMs;         // stop looking deeper after this many milliseconds
            public int Randomness;          // random points added to each move's score (makes it worse)
            public float RandomMoveChance;  // chance to play a completely random move
        }

        public static Level[] Levels =
        {
            new Level { Name = "Pawn",   Description = "Just learned the rules. Makes lots of mistakes.", Depth = 1, ThinkTimeMs = 400,  Randomness = 250, RandomMoveChance = 0.35f },
            new Level { Name = "Knight", Description = "Knows the basics, still blunders pieces.",       Depth = 2, ThinkTimeMs = 600,  Randomness = 120, RandomMoveChance = 0.12f },
            new Level { Name = "Bishop", Description = "A casual player who sees simple tactics.",       Depth = 2, ThinkTimeMs = 800,  Randomness = 45,  RandomMoveChance = 0.04f },
            new Level { Name = "Rook",   Description = "A solid club player. Punishes mistakes.",       Depth = 3, ThinkTimeMs = 1500, Randomness = 15,  RandomMoveChance = 0f },
            new Level { Name = "Queen",  Description = "Strong and tactical. Hard to beat.",            Depth = 4, ThinkTimeMs = 2000, Randomness = 0,   RandomMoveChance = 0f },
            new Level { Name = "King",   Description = "The strongest level. Good luck!",               Depth = 7, ThinkTimeMs = 3500, Randomness = 0,   RandomMoveChance = 0f },
        };

        const int Infinity = 1000000;
        const int MateScore = 100000;

        // Piece values in "centipawns" (100 = one pawn). Index = piece type.
        static int[] pieceValues = { 0, 100, 320, 330, 500, 900, 0 };

        Level level;
        Random random;
        CancellationToken cancel;            // lets the game stop the bot (for example when you leave)
        HashSet<string> earlierPositions;    // to see if a move repeats a position (a draw)
        Stopwatch timer = new Stopwatch();
        bool canStopEarly = false;
        bool stopped = false;

        public ChessOpponent(int levelIndex, int seed, CancellationToken cancel, List<string> positionKeys)
        {
            level = Levels[levelIndex];
            random = new Random(seed);
            this.cancel = cancel;
            earlierPositions = new HashSet<string>(positionKeys);
        }

        // Picks a move for whoever's turn it is.
        public Move ChooseMove(BoardPosition position)
        {
            timer.Start();
            List<Move> moves = position.GetLegalMoves();
            if (moves.Count == 1) return moves[0];

            // Easy levels sometimes just play anything.
            if (random.NextDouble() < level.RandomMoveChance)
            {
                return moves[random.Next(moves.Count)];
            }

            if (level.Randomness > 0) return ChooseWithRandomness(position, moves);
            return ChooseBest(position, moves);
        }

        // Easier levels: score every move, add a random number, and take the highest.
        Move ChooseWithRandomness(BoardPosition position, List<Move> moves)
        {
            Move bestMove = moves[0];
            int bestScore = -Infinity;
            foreach (Move move in moves)
            {
                int score = -Search(position.MakeMove(move), level.Depth - 1, -Infinity, Infinity, 1);
                score += random.Next(-level.Randomness, level.Randomness + 1);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestMove = move;
                }
            }
            return bestMove;
        }

        // Harder levels: search 1 move deep, then 2, then 3... until the depth or the time limit.
        // If time runs out halfway, we keep the best move from the last search that finished.
        Move ChooseBest(BoardPosition position, List<Move> moves)
        {
            SortMoves(moves);
            Move bestMove = moves[0];

            for (int depth = 1; depth <= level.Depth; depth++)
            {
                // Look at last round's best move first; that makes alpha-beta skip more.
                moves.Remove(bestMove);
                moves.Insert(0, bestMove);

                Move bestThisRound = bestMove;
                int bestScore = -Infinity;
                foreach (Move move in moves)
                {
                    int score = -Search(position.MakeMove(move), depth - 1, -Infinity, -bestScore, 1);
                    if (stopped) break;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestThisRound = move;
                    }
                }
                if (stopped) break; // this round didn't finish, don't trust it

                bestMove = bestThisRound;
                canStopEarly = true; // we have a good move now, so we may stop if time runs out

                if (bestScore > MateScore - 100) break;                      // found a checkmate
                if (timer.ElapsedMilliseconds > level.ThinkTimeMs / 2) break; // the next round would take too long
            }
            return bestMove;
        }

        bool ShouldStop()
        {
            if (cancel.IsCancellationRequested) return true;
            return canStopEarly && timer.ElapsedMilliseconds > level.ThinkTimeMs;
        }

        // Returns how good the position is for the player whose turn it is.
        // alpha = the score we are already sure to get, beta = the score the opponent will allow.
        int Search(BoardPosition position, int depth, int alpha, int beta, int movesFromStart)
        {
            if (ShouldStop()) stopped = true;
            if (stopped) return 0;

            // Draws.
            if (position.HalfmoveClock >= 100) return 0;
            if (movesFromStart == 1 && earlierPositions.Contains(position.GetKey())) return 0;

            // When in check, look one move deeper so we don't miss mates.
            bool inCheck = position.IsInCheck(position.WhiteToMove);
            if (inCheck && movesFromStart < 30) depth++;

            if (depth <= 0) return SearchCaptures(position, alpha, beta, 0);

            List<Move> moves = position.GetAllMoves();
            SortMoves(moves);

            int legalMoves = 0;
            int bestScore = -Infinity;
            foreach (Move move in moves)
            {
                BoardPosition after = position.MakeMove(move);
                if (after.IsInCheck(position.WhiteToMove)) continue; // not allowed
                legalMoves++;

                // The opponent's best score is our worst, so we flip the sign.
                int score = -Search(after, depth - 1, -beta, -alpha, movesFromStart + 1);
                if (stopped) return 0;

                if (score > bestScore) bestScore = score;
                if (score > alpha) alpha = score;
                if (alpha >= beta) break; // the opponent would never allow this, stop looking
            }

            if (legalMoves == 0)
            {
                // Checkmate (a faster mate scores higher) or stalemate.
                if (inCheck) return -MateScore + movesFromStart;
                return 0;
            }
            return bestScore;
        }

        // At the end of the search we still look at captures, so the bot doesn't stop
        // right in the middle of a trade (thinking it won a piece when it gets taken back).
        int SearchCaptures(BoardPosition position, int alpha, int beta, int extraDepth)
        {
            if (ShouldStop()) stopped = true;
            if (stopped) return 0;

            int scoreNow = Evaluate(position);
            if (scoreNow >= beta || extraDepth >= 8) return scoreNow;
            if (scoreNow > alpha) alpha = scoreNow;

            List<Move> moves = position.GetAllMoves();
            SortMoves(moves);
            foreach (Move move in moves)
            {
                if (!move.IsCapture && !move.IsPromotion) continue;
                BoardPosition after = position.MakeMove(move);
                if (after.IsInCheck(position.WhiteToMove)) continue;

                int score = -SearchCaptures(after, -beta, -alpha, extraDepth + 1);
                if (stopped) return 0;
                if (score >= beta) return score;
                if (score > alpha) alpha = score;
            }
            return alpha;
        }

        // Good moves first: taking a big piece with a small piece is usually best.
        static void SortMoves(List<Move> moves)
        {
            moves.Sort((a, b) => MoveGuess(b) - MoveGuess(a));
        }

        static int MoveGuess(Move move)
        {
            int guess = 0;
            if (move.IsCapture)
            {
                guess += 10000 + pieceValues[Piece.Type(move.Captured)] * 10 - pieceValues[Piece.Type(move.MovedPiece)];
            }
            if (move.IsPromotion) guess += 8000 + pieceValues[move.Promotion];
            if (move.IsCastle) guess += 50;
            return guess;
        }

        // ---------- Scoring a position ----------

        // Score from the point of view of the player whose turn it is (positive = good for them).
        public static int Evaluate(BoardPosition position)
        {
            // First find the kings and see if we are in the endgame (few pieces left).
            int whiteKing = -1;
            int blackKing = -1;
            int bigPieceMaterial = 0;
            for (int square = 0; square < 64; square++)
            {
                int piece = position.Squares[square];
                int type = Piece.Type(piece);
                if (piece == Piece.King) whiteKing = square;
                else if (piece == -Piece.King) blackKing = square;
                else if (type != Piece.Empty && type != Piece.Pawn) bigPieceMaterial += pieceValues[type];
            }
            bool endgame = bigPieceMaterial <= 1700;

            // Count material, plus a bonus/penalty for where each piece stands.
            int score = 0;
            int material = 0;
            for (int square = 0; square < 64; square++)
            {
                int piece = position.Squares[square];
                if (piece == Piece.Empty) continue;
                int type = Piece.Type(piece);
                bool white = Piece.IsWhite(piece);

                // The tables below are drawn from white's side with rank 8 at the top,
                // so for white we flip the rank. For black we read them as they are.
                int file = BoardPosition.File(square);
                int rank = BoardPosition.Rank(square);
                int index = white ? (7 - rank) * 8 + file : rank * 8 + file;

                int value = pieceValues[type] + GetTable(type, endgame)[index];
                if (white) score += value;
                else score -= value;

                if (white) material += pieceValues[type];
                else material -= pieceValues[type];
            }

            // Endgame help: the side that is ahead pushes the other king to the edge and
            // walks its own king closer. Without this the bot can't finish off a won game.
            if (endgame && Math.Abs(material) >= 300 && whiteKing >= 0 && blackKing >= 0)
            {
                bool whiteIsWinning = material > 0;
                int losingKing = whiteIsWinning ? blackKing : whiteKing;
                int winningKing = whiteIsWinning ? whiteKing : blackKing;

                int file = BoardPosition.File(losingKing);
                int rank = BoardPosition.Rank(losingKing);
                int distanceFromCenter = Math.Max(3 - file, file - 4) + Math.Max(3 - rank, rank - 4);
                int distanceBetweenKings = Math.Abs(file - BoardPosition.File(winningKing)) + Math.Abs(rank - BoardPosition.Rank(winningKing));

                int bonus = distanceFromCenter * 10 + (14 - distanceBetweenKings) * 4;
                if (whiteIsWinning) score += bonus;
                else score -= bonus;
            }

            if (position.WhiteToMove) return score;
            return -score;
        }

        static int[] GetTable(int type, bool endgame)
        {
            if (type == Piece.Pawn) return pawnTable;
            if (type == Piece.Knight) return knightTable;
            if (type == Piece.Bishop) return bishopTable;
            if (type == Piece.Rook) return rookTable;
            if (type == Piece.Queen) return queenTable;
            if (endgame) return kingEndgameTable;
            return kingTable;
        }

        // "Piece-square tables": bonus points for good squares (from white's view, rank 8 on top).
        // For example knights like the center and hate the edges.

        static int[] pawnTable =
        {
             0,  0,  0,  0,  0,  0,  0,  0,
            50, 50, 50, 50, 50, 50, 50, 50,
            10, 10, 20, 30, 30, 20, 10, 10,
             5,  5, 10, 25, 25, 10,  5,  5,
             0,  0,  0, 20, 20,  0,  0,  0,
             5, -5,-10,  0,  0,-10, -5,  5,
             5, 10, 10,-20,-20, 10, 10,  5,
             0,  0,  0,  0,  0,  0,  0,  0
        };

        static int[] knightTable =
        {
            -50,-40,-30,-30,-30,-30,-40,-50,
            -40,-20,  0,  0,  0,  0,-20,-40,
            -30,  0, 10, 15, 15, 10,  0,-30,
            -30,  5, 15, 20, 20, 15,  5,-30,
            -30,  0, 15, 20, 20, 15,  0,-30,
            -30,  5, 10, 15, 15, 10,  5,-30,
            -40,-20,  0,  5,  5,  0,-20,-40,
            -50,-40,-30,-30,-30,-30,-40,-50
        };

        static int[] bishopTable =
        {
            -20,-10,-10,-10,-10,-10,-10,-20,
            -10,  0,  0,  0,  0,  0,  0,-10,
            -10,  0,  5, 10, 10,  5,  0,-10,
            -10,  5,  5, 10, 10,  5,  5,-10,
            -10,  0, 10, 10, 10, 10,  0,-10,
            -10, 10, 10, 10, 10, 10, 10,-10,
            -10,  5,  0,  0,  0,  0,  5,-10,
            -20,-10,-10,-10,-10,-10,-10,-20
        };

        static int[] rookTable =
        {
              0,  0,  0,  0,  0,  0,  0,  0,
              5, 10, 10, 10, 10, 10, 10,  5,
             -5,  0,  0,  0,  0,  0,  0, -5,
             -5,  0,  0,  0,  0,  0,  0, -5,
             -5,  0,  0,  0,  0,  0,  0, -5,
             -5,  0,  0,  0,  0,  0,  0, -5,
             -5,  0,  0,  0,  0,  0,  0, -5,
              0,  0,  0,  5,  5,  0,  0,  0
        };

        static int[] queenTable =
        {
            -20,-10,-10, -5, -5,-10,-10,-20,
            -10,  0,  0,  0,  0,  0,  0,-10,
            -10,  0,  5,  5,  5,  5,  0,-10,
             -5,  0,  5,  5,  5,  5,  0, -5,
              0,  0,  5,  5,  5,  5,  0, -5,
            -10,  5,  5,  5,  5,  5,  0,-10,
            -10,  0,  5,  0,  0,  0,  0,-10,
            -20,-10,-10, -5, -5,-10,-10,-20
        };

        // In the middle of the game the king should hide behind its pawns...
        static int[] kingTable =
        {
            -30,-40,-40,-50,-50,-40,-40,-30,
            -30,-40,-40,-50,-50,-40,-40,-30,
            -30,-40,-40,-50,-50,-40,-40,-30,
            -30,-40,-40,-50,-50,-40,-40,-30,
            -20,-30,-30,-40,-40,-30,-30,-20,
            -10,-20,-20,-20,-20,-20,-20,-10,
             20, 20,  0,  0,  0,  0, 20, 20,
             20, 30, 10,  0,  0, 10, 30, 20
        };

        // ...but in the endgame it should come to the center and help.
        static int[] kingEndgameTable =
        {
            -50,-40,-30,-20,-20,-30,-40,-50,
            -30,-20,-10,  0,  0,-10,-20,-30,
            -30,-10, 20, 30, 30, 20,-10,-30,
            -30,-10, 30, 40, 40, 30,-10,-30,
            -30,-10, 30, 40, 40, 30,-10,-30,
            -30,-10, 20, 30, 30, 20,-10,-30,
            -30,-30,  0,  0,  0,  0,-30,-30,
            -50,-30,-30,-30,-30,-30,-30,-50
        };
    }
}
