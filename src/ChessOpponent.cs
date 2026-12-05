using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace ChessGame
{
    // De computertegenstander
    //
    // Zo werkt minimax
    // Probeer alle zetten
    // Zoek voor elke zet het beste antwoord van de tegenstander en daarna ons beste antwoord
    // Herhaal dit enkele zetten vooruit
    // Geef elke eindstelling een score op basis van materiaal en de plek van de stukken
    // Kies de beste zet als je ervan uitgaat dat de tegenstander ook zijn beste zet speelt
    //
    // Met alfa en beta slaan we zetten over die niets meer kunnen veranderen, zo zoeken we dieper
    // Op lagere niveaus kijkt de computer minder ver vooruit en speelt hij vaker een willekeurige zet
    public class ChessOpponent
    {
        public class Level
        {
            public string Name;
            public string Description;
            public int Depth;               // Hoeveel zetten de computer vooruit kijkt
            public int ThinkTimeMs;         // Tijd in milliseconden voordat de computer stopt met dieper zoeken
            public int Randomness;          // Willekeurige punten die bij de score van elke zet komen
            public float RandomMoveChance;  // Kans op een volledig willekeurige zet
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

        // Waarde per soort stuk, 100 punten is een pion
        static int[] pieceValues = { 0, 100, 320, 330, 500, 900, 0 };

        Level level;
        Random random;
        CancellationToken cancel;            // Hiermee kan het spel de computer laten stoppen als je de partij verlaat
        HashSet<string> earlierPositions;    // Eerdere stellingen om remise door herhaling te herkennen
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

        // Kiest een zet voor de speler die aan de beurt is
        public Move ChooseMove(BoardPosition position)
        {
            timer.Start();
            List<Move> moves = position.GetLegalMoves();
            if (moves.Count == 1) return moves[0];

            // Op lagere niveaus kiest de computer soms een willekeurige zet
            if (random.NextDouble() < level.RandomMoveChance)
            {
                return moves[random.Next(moves.Count)];
            }

            if (level.Randomness > 0) return ChooseWithRandomness(position, moves);
            return ChooseBest(position, moves);
        }

        // Op lagere niveaus krijgt iedere zet een score met wat toeval, de hoogste wint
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

        // Op hogere niveaus zoekt de computer steeds een zet verder totdat de grens is bereikt
        // Als de tijd op is gebruiken we de beste zet uit de laatste afgeronde ronde
        Move ChooseBest(BoardPosition position, List<Move> moves)
        {
            SortMoves(moves);
            Move bestMove = moves[0];

            for (int depth = 1; depth <= level.Depth; depth++)
            {
                // Begin met de beste zet uit de vorige ronde, dan slaan we meer zetten over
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
                if (stopped) break; // Deze ronde is niet afgemaakt, dus gebruik de uitkomst niet

                bestMove = bestThisRound;
                canStopEarly = true; // Er is nu een goede zet, dus we mogen stoppen als de tijd op is

                if (bestScore > MateScore - 100) break;                      // Er is schaakmat gevonden
                if (timer.ElapsedMilliseconds > level.ThinkTimeMs / 2) break; // Een extra zoekronde zou te lang duren
            }
            return bestMove;
        }

        bool ShouldStop()
        {
            if (cancel.IsCancellationRequested) return true;
            return canStopEarly && timer.ElapsedMilliseconds > level.ThinkTimeMs;
        }

        // Geeft de score voor de speler die aan de beurt is
        // Alfa is de score die we minstens kunnen halen, beta geeft de grens van de tegenstander aan
        int Search(BoardPosition position, int depth, int alpha, int beta, int movesFromStart)
        {
            if (ShouldStop()) stopped = true;
            if (stopped) return 0;

            // Remise controleren
            if (position.HalfmoveClock >= 100) return 0;
            if (movesFromStart == 1 && earlierPositions.Contains(position.GetKey())) return 0;

            // Bij schaak kijken we een zet verder om mat niet te missen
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
                if (after.IsInCheck(position.WhiteToMove)) continue; // Deze zet is niet toegestaan
                legalMoves++;

                // De beste score van de tegenstander is onze slechtste score, dus keren we het teken om
                int score = -Search(after, depth - 1, -beta, -alpha, movesFromStart + 1);
                if (stopped) return 0;

                if (score > bestScore) bestScore = score;
                if (score > alpha) alpha = score;
                if (alpha >= beta) break; // De tegenstander zal dit niet toelaten, dus we stoppen hier
            }

            if (legalMoves == 0)
            {
                // Schaakmat of pat, sneller mat krijgt meer punten
                if (inCheck) return -MateScore + movesFromStart;
                return 0;
            }
            return bestScore;
        }

        // Aan het einde van het zoeken bekijken we nog mogelijke slagzetten
        // Zo denken we niet dat we een stuk winnen als het direct daarna wordt teruggeslagen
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

        // Probeer eerst goede slagzetten, bijvoorbeeld een duur stuk slaan met een goedkoop stuk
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

        // Een stelling beoordelen

        // De score is positief als de stelling goed is voor de speler die aan de beurt is
        public static int Evaluate(BoardPosition position)
        {
            // Zoek de koningen en kijk of er weinig stukken over zijn voor het eindspel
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

            // Tel de waarde van de stukken en kijk of ze goed staan
            int score = 0;
            int material = 0;
            for (int square = 0; square < 64; square++)
            {
                int piece = position.Squares[square];
                if (piece == Piece.Empty) continue;
                int type = Piece.Type(piece);
                bool white = Piece.IsWhite(piece);

                // De tabellen zijn opgesteld vanuit wit, met rij acht bovenaan
                // Voor wit draaien we de rij om, voor zwart laten we die staan
                int file = BoardPosition.File(square);
                int rank = BoardPosition.Rank(square);
                int index = white ? (7 - rank) * 8 + file : rank * 8 + file;

                int value = pieceValues[type] + GetTable(type, endgame)[index];
                if (white) score += value;
                else score -= value;

                if (white) material += pieceValues[type];
                else material -= pieceValues[type];
            }

            // In het eindspel duwt de sterkere kant de andere koning naar de rand
            // De eigen koning komt dichterbij om te helpen bij het matzetten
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

        // Deze tabellen geven bonuspunten voor goede velden, vanuit wit gezien
        // Paarden staan bijvoorbeeld liever in het midden dan aan de rand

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

        // In het middenspel blijft de koning liever achter de eigen pionnen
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

        // In het eindspel gaat de koning juist naar het midden om mee te helpen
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
