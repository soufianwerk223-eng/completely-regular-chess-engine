using System.Collections.Generic;

namespace ChessGame
{
    // Every piece is stored as a number.
    // White pieces are positive, black pieces are negative, and 0 means the square is empty.
    // Example: 1 = white pawn, -1 = black pawn, 6 = white king, -6 = black king.
    public static class Piece
    {
        public const int Empty = 0;
        public const int Pawn = 1;
        public const int Knight = 2;
        public const int Bishop = 3;
        public const int Rook = 4;
        public const int Queen = 5;
        public const int King = 6;

        // The kind of piece, without the color (so -5 and 5 both give 5 = queen).
        public static int Type(int piece)
        {
            if (piece < 0) return -piece;
            return piece;
        }

        public static bool IsWhite(int piece)
        {
            return piece > 0;
        }

        // How many points a piece is worth (used for the "+3" score next to the player names).
        public static int Value(int type)
        {
            if (type == Pawn) return 1;
            if (type == Knight) return 3;
            if (type == Bishop) return 3;
            if (type == Rook) return 5;
            if (type == Queen) return 9;
            return 0;
        }

        // The letter used in chess notation, like the N in "Nf3".
        public static string Letter(int type)
        {
            if (type == Knight) return "N";
            if (type == Bishop) return "B";
            if (type == Rook) return "R";
            if (type == Queen) return "Q";
            if (type == King) return "K";
            return "";
        }
    }

    // One move on the board.
    public struct Move
    {
        public int From;          // square the piece starts on (0 to 63)
        public int To;            // square the piece lands on
        public int MovedPiece;    // the piece that moves
        public int Captured;      // the piece that gets taken (0 if nothing)
        public int Promotion;     // the piece a pawn turns into (0 if no promotion)
        public bool IsCapture;
        public bool IsEnPassant;
        public bool IsCastle;
        public bool IsDoublePawnPush;

        public bool IsPromotion
        {
            get { return Promotion != 0; }
        }

        // With en passant the taken pawn is NOT on the square we move to, but next to it.
        public int CaptureSquare
        {
            get
            {
                if (!IsEnPassant) return To;
                if (MovedPiece > 0) return To - 8;
                return To + 8;
            }
        }

        public bool SameAs(Move other)
        {
            return From == other.From && To == other.To && Promotion == other.Promotion;
        }

        // Prints the move like "e2e4" (handy for Debug.Log).
        public override string ToString()
        {
            string text = BoardPosition.SquareName(From) + BoardPosition.SquareName(To);
            if (IsPromotion) text += Piece.Letter(Promotion).ToLower();
            return text;
        }
    }

    // A chess position: where all the pieces are and whose turn it is.
    //
    // The board is an array of 64 squares:
    //   index 0 = a1, index 1 = b1 ... index 7 = h1,
    //   index 8 = a2 ... index 63 = h8.
    // So square = rank * 8 + file (file 0 = a, rank 0 = the first row).
    public class BoardPosition
    {
        public int[] Squares = new int[64];
        public bool WhiteToMove = true;

        // Castling is allowed until the king or that rook has moved.
        public bool WhiteCanCastleKingSide = true;
        public bool WhiteCanCastleQueenSide = true;
        public bool BlackCanCastleKingSide = true;
        public bool BlackCanCastleQueenSide = true;

        // The square a pawn jumped over last move (for en passant), or -1.
        public int EnPassantSquare = -1;

        // Moves since the last capture or pawn move (for the 50-move rule).
        public int HalfmoveClock = 0;
        public int FullmoveNumber = 1;

        // How each piece moves, as (file change, rank change).
        static int[,] knightSteps = { { 1, 2 }, { 2, 1 }, { 2, -1 }, { 1, -2 }, { -1, -2 }, { -2, -1 }, { -2, 1 }, { -1, 2 } };
        static int[,] kingSteps = { { 1, 0 }, { 1, 1 }, { 0, 1 }, { -1, 1 }, { -1, 0 }, { -1, -1 }, { 0, -1 }, { 1, -1 } };
        static int[,] bishopDirections = { { 1, 1 }, { 1, -1 }, { -1, 1 }, { -1, -1 } };
        static int[,] rookDirections = { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } };

        // ---------- Square helpers ----------

        public static int File(int square)
        {
            return square % 8;
        }

        public static int Rank(int square)
        {
            return square / 8;
        }

        public static int Square(int file, int rank)
        {
            return rank * 8 + file;
        }

        public static bool IsOnBoard(int file, int rank)
        {
            return file >= 0 && file < 8 && rank >= 0 && rank < 8;
        }

        // 0 -> "a1", 63 -> "h8"
        public static string SquareName(int square)
        {
            string files = "abcdefgh";
            return files[File(square)].ToString() + (Rank(square) + 1);
        }

        public static bool IsLightSquare(int square)
        {
            return (File(square) + Rank(square)) % 2 == 1;
        }

        // ---------- Setting up ----------

        public static BoardPosition StartPosition()
        {
            BoardPosition p = new BoardPosition();
            int[] backRow = { Piece.Rook, Piece.Knight, Piece.Bishop, Piece.Queen, Piece.King, Piece.Bishop, Piece.Knight, Piece.Rook };
            for (int file = 0; file < 8; file++)
            {
                p.Squares[Square(file, 0)] = backRow[file];
                p.Squares[Square(file, 1)] = Piece.Pawn;
                p.Squares[Square(file, 6)] = -Piece.Pawn;
                p.Squares[Square(file, 7)] = -backRow[file];
            }
            return p;
        }

        public BoardPosition Copy()
        {
            BoardPosition p = new BoardPosition();
            for (int i = 0; i < 64; i++) p.Squares[i] = Squares[i];
            p.WhiteToMove = WhiteToMove;
            p.WhiteCanCastleKingSide = WhiteCanCastleKingSide;
            p.WhiteCanCastleQueenSide = WhiteCanCastleQueenSide;
            p.BlackCanCastleKingSide = BlackCanCastleKingSide;
            p.BlackCanCastleQueenSide = BlackCanCastleQueenSide;
            p.EnPassantSquare = EnPassantSquare;
            p.HalfmoveClock = HalfmoveClock;
            p.FullmoveNumber = FullmoveNumber;
            return p;
        }

        // ---------- Check detection ----------

        public int FindKing(bool white)
        {
            int king = white ? Piece.King : -Piece.King;
            for (int i = 0; i < 64; i++)
            {
                if (Squares[i] == king) return i;
            }
            return -1;
        }

        public bool IsInCheck(bool white)
        {
            int king = FindKing(white);
            if (king == -1) return false;
            return IsAttacked(king, !white);
        }

        // Can any piece of the given color capture on this square?
        // We look outward from the square: e.g. if a knight-jump away there is an enemy knight, it is attacked.
        public bool IsAttacked(int square, bool byWhite)
        {
            int file = File(square);
            int rank = Rank(square);
            int sign = byWhite ? 1 : -1; // multiply a piece type by this to get the attacker's piece code

            // Pawns. A white pawn attacks diagonally upward, so it stands one rank BELOW the square.
            int pawnRank = byWhite ? rank - 1 : rank + 1;
            if (pawnRank >= 0 && pawnRank < 8)
            {
                if (file > 0 && Squares[Square(file - 1, pawnRank)] == sign * Piece.Pawn) return true;
                if (file < 7 && Squares[Square(file + 1, pawnRank)] == sign * Piece.Pawn) return true;
            }

            // Knights and kings: one jump away.
            if (FindPieceOneStepAway(file, rank, knightSteps, sign * Piece.Knight)) return true;
            if (FindPieceOneStepAway(file, rank, kingSteps, sign * Piece.King)) return true;

            // Bishops / rooks / queens: slide in a line until something is in the way.
            if (FindSlidingPiece(file, rank, bishopDirections, sign * Piece.Bishop, sign * Piece.Queen)) return true;
            if (FindSlidingPiece(file, rank, rookDirections, sign * Piece.Rook, sign * Piece.Queen)) return true;

            return false;
        }

        bool FindPieceOneStepAway(int file, int rank, int[,] steps, int piece)
        {
            for (int i = 0; i < steps.GetLength(0); i++)
            {
                int f = file + steps[i, 0];
                int r = rank + steps[i, 1];
                if (IsOnBoard(f, r) && Squares[Square(f, r)] == piece) return true;
            }
            return false;
        }

        bool FindSlidingPiece(int file, int rank, int[,] directions, int piece1, int piece2)
        {
            for (int i = 0; i < directions.GetLength(0); i++)
            {
                int f = file + directions[i, 0];
                int r = rank + directions[i, 1];
                while (IsOnBoard(f, r))
                {
                    int found = Squares[Square(f, r)];
                    if (found != Piece.Empty)
                    {
                        if (found == piece1 || found == piece2) return true;
                        break; // something blocks this line
                    }
                    f += directions[i, 0];
                    r += directions[i, 1];
                }
            }
            return false;
        }

        // ---------- Move generation ----------

        // All moves that are really allowed (you can't leave your own king in check).
        public List<Move> GetLegalMoves()
        {
            List<Move> moves = GetAllMoves();
            List<Move> legal = new List<Move>();
            foreach (Move move in moves)
            {
                BoardPosition after = MakeMove(move);
                if (!after.IsInCheck(WhiteToMove)) legal.Add(move);
            }
            return legal;
        }

        // All moves the pieces can make, WITHOUT checking if the king ends up in check.
        // (The bot uses this because it is faster, and checks for itself.)
        public List<Move> GetAllMoves()
        {
            List<Move> moves = new List<Move>();
            for (int square = 0; square < 64; square++)
            {
                int piece = Squares[square];
                if (piece == Piece.Empty) continue;
                if (Piece.IsWhite(piece) != WhiteToMove) continue; // not our piece

                int type = Piece.Type(piece);
                if (type == Piece.Pawn) AddPawnMoves(moves, square);
                if (type == Piece.Knight) AddStepMoves(moves, square, knightSteps);
                if (type == Piece.Bishop) AddSlidingMoves(moves, square, bishopDirections);
                if (type == Piece.Rook) AddSlidingMoves(moves, square, rookDirections);
                if (type == Piece.Queen)
                {
                    AddSlidingMoves(moves, square, bishopDirections);
                    AddSlidingMoves(moves, square, rookDirections);
                }
                if (type == Piece.King)
                {
                    AddStepMoves(moves, square, kingSteps);
                    AddCastlingMoves(moves, square);
                }
            }
            return moves;
        }

        bool IsEnemy(int piece)
        {
            return piece != Piece.Empty && Piece.IsWhite(piece) != WhiteToMove;
        }

        void AddPawnMoves(List<Move> moves, int square)
        {
            int piece = Squares[square];
            int file = File(square);
            int rank = Rank(square);
            int forward = WhiteToMove ? 1 : -1;     // white pawns go up, black pawns go down
            int startRank = WhiteToMove ? 1 : 6;
            int lastRank = WhiteToMove ? 7 : 0;
            int nextRank = rank + forward;
            if (nextRank < 0 || nextRank > 7) return;

            // One step forward (only if the square is empty).
            int oneStep = Square(file, nextRank);
            if (Squares[oneStep] == Piece.Empty)
            {
                AddPawnMove(moves, square, oneStep, piece, 0, nextRank == lastRank);

                // Two steps forward from the starting row.
                int twoSteps = Square(file, rank + forward * 2);
                if (rank == startRank && Squares[twoSteps] == Piece.Empty)
                {
                    Move move = new Move();
                    move.From = square;
                    move.To = twoSteps;
                    move.MovedPiece = piece;
                    move.IsDoublePawnPush = true;
                    moves.Add(move);
                }
            }

            // Captures diagonally (left and right).
            for (int side = -1; side <= 1; side += 2)
            {
                int targetFile = file + side;
                if (targetFile < 0 || targetFile > 7) continue;
                int target = Square(targetFile, nextRank);

                if (IsEnemy(Squares[target]))
                {
                    AddPawnMove(moves, square, target, piece, Squares[target], nextRank == lastRank);
                }
                else if (target == EnPassantSquare)
                {
                    Move move = new Move();
                    move.From = square;
                    move.To = target;
                    move.MovedPiece = piece;
                    move.Captured = -piece; // the enemy pawn
                    move.IsCapture = true;
                    move.IsEnPassant = true;
                    moves.Add(move);
                }
            }
        }

        // A pawn reaching the last row becomes a queen, rook, bishop or knight (4 different moves).
        void AddPawnMove(List<Move> moves, int from, int to, int piece, int captured, bool promotes)
        {
            Move move = new Move();
            move.From = from;
            move.To = to;
            move.MovedPiece = piece;
            move.Captured = captured;
            move.IsCapture = captured != Piece.Empty;

            if (!promotes)
            {
                moves.Add(move);
                return;
            }

            int[] choices = { Piece.Queen, Piece.Rook, Piece.Bishop, Piece.Knight };
            foreach (int choice in choices)
            {
                move.Promotion = choice;
                moves.Add(move);
            }
        }

        // Knights and kings: jump one step in each direction.
        void AddStepMoves(List<Move> moves, int square, int[,] steps)
        {
            int file = File(square);
            int rank = Rank(square);
            for (int i = 0; i < steps.GetLength(0); i++)
            {
                int f = file + steps[i, 0];
                int r = rank + steps[i, 1];
                if (!IsOnBoard(f, r)) continue;

                int target = Square(f, r);
                if (Squares[target] == Piece.Empty || IsEnemy(Squares[target]))
                {
                    moves.Add(NormalMove(square, target));
                }
            }
        }

        // Bishops, rooks and queens: keep sliding until we hit a piece or the edge.
        void AddSlidingMoves(List<Move> moves, int square, int[,] directions)
        {
            int file = File(square);
            int rank = Rank(square);
            for (int i = 0; i < directions.GetLength(0); i++)
            {
                int f = file + directions[i, 0];
                int r = rank + directions[i, 1];
                while (IsOnBoard(f, r))
                {
                    int target = Square(f, r);
                    if (Squares[target] == Piece.Empty)
                    {
                        moves.Add(NormalMove(square, target));
                    }
                    else
                    {
                        if (IsEnemy(Squares[target])) moves.Add(NormalMove(square, target));
                        break; // we can't jump over pieces
                    }
                    f += directions[i, 0];
                    r += directions[i, 1];
                }
            }
        }

        Move NormalMove(int from, int to)
        {
            Move move = new Move();
            move.From = from;
            move.To = to;
            move.MovedPiece = Squares[from];
            move.Captured = Squares[to];
            move.IsCapture = Squares[to] != Piece.Empty;
            return move;
        }

        void AddCastlingMoves(List<Move> moves, int square)
        {
            bool white = WhiteToMove;
            int kingStart = white ? 4 : 60; // e1 or e8
            if (square != kingStart) return;

            bool kingSide = white ? WhiteCanCastleKingSide : BlackCanCastleKingSide;
            bool queenSide = white ? WhiteCanCastleQueenSide : BlackCanCastleQueenSide;
            if (!kingSide && !queenSide) return;

            // You can't castle out of check.
            if (IsAttacked(kingStart, !white)) return;

            int rook = white ? Piece.Rook : -Piece.Rook;

            // King side: the squares between king and rook must be empty and not attacked.
            if (kingSide && Squares[kingStart + 3] == rook
                && Squares[kingStart + 1] == Piece.Empty && Squares[kingStart + 2] == Piece.Empty
                && !IsAttacked(kingStart + 1, !white) && !IsAttacked(kingStart + 2, !white))
            {
                Move move = NormalMove(kingStart, kingStart + 2);
                move.IsCastle = true;
                moves.Add(move);
            }

            // Queen side: three empty squares, and the king passes two of them.
            if (queenSide && Squares[kingStart - 4] == rook
                && Squares[kingStart - 1] == Piece.Empty && Squares[kingStart - 2] == Piece.Empty && Squares[kingStart - 3] == Piece.Empty
                && !IsAttacked(kingStart - 1, !white) && !IsAttacked(kingStart - 2, !white))
            {
                Move move = NormalMove(kingStart, kingStart - 2);
                move.IsCastle = true;
                moves.Add(move);
            }
        }

        // When castling, the rook jumps over the king. This tells where it comes from and goes to.
        public static void GetCastlingRookSquares(Move move, out int rookFrom, out int rookTo)
        {
            bool kingSide = move.To > move.From;
            if (kingSide)
            {
                rookFrom = move.From + 3;
                rookTo = move.From + 1;
            }
            else
            {
                rookFrom = move.From - 4;
                rookTo = move.From - 1;
            }
        }

        // ---------- Making a move ----------

        // Returns a NEW position with the move played. The old position stays the same,
        // which makes undo easy: just go back to the previous position.
        public BoardPosition MakeMove(Move move)
        {
            BoardPosition p = Copy();
            int piece = Squares[move.From];
            bool white = Piece.IsWhite(piece);

            p.Squares[move.From] = Piece.Empty;
            if (move.IsEnPassant) p.Squares[move.CaptureSquare] = Piece.Empty;

            if (move.IsCastle)
            {
                int rookFrom, rookTo;
                GetCastlingRookSquares(move, out rookFrom, out rookTo);
                p.Squares[rookTo] = p.Squares[rookFrom];
                p.Squares[rookFrom] = Piece.Empty;
            }

            if (move.IsPromotion)
            {
                p.Squares[move.To] = white ? move.Promotion : -move.Promotion;
            }
            else
            {
                p.Squares[move.To] = piece;
            }

            // Moving the king loses both castling rights.
            if (Piece.Type(piece) == Piece.King)
            {
                if (white)
                {
                    p.WhiteCanCastleKingSide = false;
                    p.WhiteCanCastleQueenSide = false;
                }
                else
                {
                    p.BlackCanCastleKingSide = false;
                    p.BlackCanCastleQueenSide = false;
                }
            }

            // If anything moves from or to a corner, that rook can't castle anymore.
            if (move.From == 0 || move.To == 0) p.WhiteCanCastleQueenSide = false;   // a1
            if (move.From == 7 || move.To == 7) p.WhiteCanCastleKingSide = false;    // h1
            if (move.From == 56 || move.To == 56) p.BlackCanCastleQueenSide = false; // a8
            if (move.From == 63 || move.To == 63) p.BlackCanCastleKingSide = false;  // h8

            // After a double pawn push, the square behind the pawn can be taken en passant.
            if (move.IsDoublePawnPush) p.EnPassantSquare = (move.From + move.To) / 2;
            else p.EnPassantSquare = -1;

            if (Piece.Type(piece) == Piece.Pawn || move.IsCapture) p.HalfmoveClock = 0;
            else p.HalfmoveClock = HalfmoveClock + 1;

            if (!white) p.FullmoveNumber++;
            p.WhiteToMove = !WhiteToMove;
            return p;
        }

        // ---------- Draw rules ----------

        // A text that is the same for two positions that count as "the same position"
        // for the threefold repetition rule.
        public string GetKey()
        {
            string key = "";
            for (int i = 0; i < 64; i++) key += Squares[i] + ",";
            key += WhiteToMove ? "w" : "b";
            key += WhiteCanCastleKingSide ? "K" : "-";
            key += WhiteCanCastleQueenSide ? "Q" : "-";
            key += BlackCanCastleKingSide ? "k" : "-";
            key += BlackCanCastleQueenSide ? "q" : "-";
            if (CanCaptureEnPassant()) key += EnPassantSquare;
            return key;
        }

        // The en passant square only matters if a pawn can actually take there.
        bool CanCaptureEnPassant()
        {
            if (EnPassantSquare == -1) return false;
            int pawn = WhiteToMove ? Piece.Pawn : -Piece.Pawn;
            int rank = WhiteToMove ? Rank(EnPassantSquare) - 1 : Rank(EnPassantSquare) + 1;
            int file = File(EnPassantSquare);
            // An adjacent pawn does not count if the capture leaves our king in check.
            for (int side = -1; side <= 1; side += 2)
            {
                int fromFile = file + side;
                if (!IsOnBoard(fromFile, rank)) continue;
                int from = Square(fromFile, rank);
                if (Squares[from] != pawn) continue;

                var moves = new List<Move>();
                AddPawnMoves(moves, from);
                foreach (Move move in moves)
                {
                    if (move.IsEnPassant && !MakeMove(move).IsInCheck(WhiteToMove))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        // Not enough pieces left for anyone to checkmate, for example king + knight against king.
        public bool IsInsufficientMaterial()
        {
            int minorPieces = 0;
            bool hasKnight = false;
            bool bishopOnLight = false;
            bool bishopOnDark = false;

            for (int square = 0; square < 64; square++)
            {
                int type = Piece.Type(Squares[square]);
                if (type == Piece.Empty || type == Piece.King) continue;
                if (type == Piece.Pawn || type == Piece.Rook || type == Piece.Queen) return false;

                minorPieces++;
                if (type == Piece.Knight) hasKnight = true;
                if (type == Piece.Bishop)
                {
                    if (IsLightSquare(square)) bishopOnLight = true;
                    else bishopOnDark = true;
                }
            }

            if (minorPieces <= 1) return true;
            // Only bishops, all on the same color squares: they can never give mate.
            return !hasKnight && !(bishopOnLight && bishopOnDark);
        }
    }
}
