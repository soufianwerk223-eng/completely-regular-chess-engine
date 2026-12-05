using System.Collections.Generic;

namespace ChessGame
{
    // Elk schaakstuk wordt opgeslagen als een getal
    // Witte stukken hebben een positief getal, zwarte stukken een negatief getal
    // Getal 1 is een witte pion en 0 is een leeg veld
    public static class Piece
    {
        public const int Empty = 0;
        public const int Pawn = 1;
        public const int Knight = 2;
        public const int Bishop = 3;
        public const int Rook = 4;
        public const int Queen = 5;
        public const int King = 6;

        // Geeft het soort stuk terug zonder de kleur
        public static int Type(int piece)
        {
            if (piece < 0) return -piece;
            return piece;
        }

        public static bool IsWhite(int piece)
        {
            return piece > 0;
        }

        // Geeft de waarde van het stuk voor de score naast de spelersnamen
        public static int Value(int type)
        {
            if (type == Pawn) return 1;
            if (type == Knight) return 3;
            if (type == Bishop) return 3;
            if (type == Rook) return 5;
            if (type == Queen) return 9;
            return 0;
        }

        // Geeft de letter voor de schaaknotatie, zoals de N in Nf3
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

    // Een zet op het schaakbord
    public struct Move
    {
        public int From;          // Veld waar het stuk vertrekt
        public int To;            // Veld waar het stuk aankomt
        public int MovedPiece;    // Het stuk dat verplaatst wordt
        public int Captured;      // Het geslagen stuk of 0 als niets geslagen wordt
        public int Promotion;     // Het nieuwe stuk na promotie of 0 zonder promotie
        public bool IsCapture;
        public bool IsEnPassant;
        public bool IsCastle;
        public bool IsDoublePawnPush;

        public bool IsPromotion
        {
            get { return Promotion != 0; }
        }

        // Bij en passant staat de geslagen pion naast het veld waar onze pion aankomt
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

        // Schrijft de zet als e2e4 voor het logboek
        public override string ToString()
        {
            string text = BoardPosition.SquareName(From) + BoardPosition.SquareName(To);
            if (IsPromotion) text += Piece.Letter(Promotion).ToLower();
            return text;
        }
    }

    // Een stelling bevat de stukken op het bord en wie aan de beurt is
    //
    // Het bord bestaat uit 64 velden
    // Veld 0 is a1, veld 1 is b1 en veld 7 is h1
    // Veld 8 is a2 en veld 63 is h8
    // Ieder veldnummer is de rij maal acht plus de kolom
    public class BoardPosition
    {
        public int[] Squares = new int[64];
        public bool WhiteToMove = true;

        // Rokade blijft mogelijk zolang de koning en de betrokken toren niet hebben gezet
        public bool WhiteCanCastleKingSide = true;
        public bool WhiteCanCastleQueenSide = true;
        public bool BlackCanCastleKingSide = true;
        public bool BlackCanCastleQueenSide = true;

        // Het veld dat de pion oversloeg of een negatief getal als er geen veld is
        public int EnPassantSquare = -1;

        // Telt de zetten sinds de laatste slagzet of pionzet voor de vijftigzettenregel
        public int HalfmoveClock = 0;
        public int FullmoveNumber = 1;

        // De verplaatsing per stuk in kolommen en rijen
        static int[,] knightSteps = { { 1, 2 }, { 2, 1 }, { 2, -1 }, { 1, -2 }, { -1, -2 }, { -2, -1 }, { -2, 1 }, { -1, 2 } };
        static int[,] kingSteps = { { 1, 0 }, { 1, 1 }, { 0, 1 }, { -1, 1 }, { -1, 0 }, { -1, -1 }, { 0, -1 }, { 1, -1 } };
        static int[,] bishopDirections = { { 1, 1 }, { 1, -1 }, { -1, 1 }, { -1, -1 } };
        static int[,] rookDirections = { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } };

        // Hulpfuncties voor velden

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

        // Veld 0 wordt a1 en veld 63 wordt h8
        public static string SquareName(int square)
        {
            string files = "abcdefgh";
            return files[File(square)].ToString() + (Rank(square) + 1);
        }

        public static bool IsLightSquare(int square)
        {
            return (File(square) + Rank(square)) % 2 == 1;
        }

        // De beginstelling opbouwen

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

        // Schaak controleren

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

        // Controleert of een stuk van de opgegeven kleur dit veld aanvalt
        // We zoeken vanuit het veld naar stukken die het kunnen aanvallen
        public bool IsAttacked(int square, bool byWhite)
        {
            int file = File(square);
            int rank = Rank(square);
            int sign = byWhite ? 1 : -1; // Geeft aan welke kleur we zoeken

            // Witte pionnen vallen schuin omhoog aan, dus zoek een rij lager
            int pawnRank = byWhite ? rank - 1 : rank + 1;
            if (pawnRank >= 0 && pawnRank < 8)
            {
                if (file > 0 && Squares[Square(file - 1, pawnRank)] == sign * Piece.Pawn) return true;
                if (file < 7 && Squares[Square(file + 1, pawnRank)] == sign * Piece.Pawn) return true;
            }

            // Paarden en koningen vallen volgens hun eigen sprong of stap aan
            if (FindPieceOneStepAway(file, rank, knightSteps, sign * Piece.Knight)) return true;
            if (FindPieceOneStepAway(file, rank, kingSteps, sign * Piece.King)) return true;

            // Lopers, torens en dames vallen aan langs een lijn tot die geblokkeerd wordt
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
                        break; // De lijn is geblokkeerd
                    }
                    f += directions[i, 0];
                    r += directions[i, 1];
                }
            }
            return false;
        }

        // Mogelijke zetten maken

        // Geeft alleen zetten die de eigen koning niet schaak laten staan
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

        // Geeft mogelijke zetten zonder te controleren of de eigen koning schaak komt te staan
        // De computer gebruikt dit om sneller te zoeken en controleert later zelf op schaak
        public List<Move> GetAllMoves()
        {
            List<Move> moves = new List<Move>();
            for (int square = 0; square < 64; square++)
            {
                int piece = Squares[square];
                if (piece == Piece.Empty) continue;
                if (Piece.IsWhite(piece) != WhiteToMove) continue; // Dit stuk is niet van de speler die aan de beurt is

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
            int forward = WhiteToMove ? 1 : -1;     // Witte pionnen gaan omhoog en zwarte pionnen omlaag
            int startRank = WhiteToMove ? 1 : 6;
            int lastRank = WhiteToMove ? 7 : 0;
            int nextRank = rank + forward;
            if (nextRank < 0 || nextRank > 7) return;

            // Een veld vooruit als het veld leeg is
            int oneStep = Square(file, nextRank);
            if (Squares[oneStep] == Piece.Empty)
            {
                AddPawnMove(moves, square, oneStep, piece, 0, nextRank == lastRank);

                // Twee velden vooruit vanaf de beginrij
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

            // Schuin naar links of rechts slaan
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
                    move.Captured = -piece; // De pion van de tegenstander
                    move.IsCapture = true;
                    move.IsEnPassant = true;
                    moves.Add(move);
                }
            }
        }

        // Op de laatste rij promoveert een pion tot dame, toren, loper of paard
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

        // Het paard springt en de koning gaat een veld per richting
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

        // Lopers, torens en dames gaan verder tot ze een stuk of de rand tegenkomen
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
                        break; // Dit stuk kan niet over andere stukken heen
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
            int kingStart = white ? 4 : 60; // Beginveld van de koning op e1 of e8
            if (square != kingStart) return;

            bool kingSide = white ? WhiteCanCastleKingSide : BlackCanCastleKingSide;
            bool queenSide = white ? WhiteCanCastleQueenSide : BlackCanCastleQueenSide;
            if (!kingSide && !queenSide) return;

            // Rokeren mag niet als de koning schaak staat
            if (IsAttacked(kingStart, !white)) return;

            int rook = white ? Piece.Rook : -Piece.Rook;

            // Bij korte rokade moeten de velden tussen koning en toren vrij en veilig zijn
            if (kingSide && Squares[kingStart + 3] == rook
                && Squares[kingStart + 1] == Piece.Empty && Squares[kingStart + 2] == Piece.Empty
                && !IsAttacked(kingStart + 1, !white) && !IsAttacked(kingStart + 2, !white))
            {
                Move move = NormalMove(kingStart, kingStart + 2);
                move.IsCastle = true;
                moves.Add(move);
            }

            // Bij lange rokade moeten drie velden vrij zijn, de koning gebruikt er twee
            if (queenSide && Squares[kingStart - 4] == rook
                && Squares[kingStart - 1] == Piece.Empty && Squares[kingStart - 2] == Piece.Empty && Squares[kingStart - 3] == Piece.Empty
                && !IsAttacked(kingStart - 1, !white) && !IsAttacked(kingStart - 2, !white))
            {
                Move move = NormalMove(kingStart, kingStart - 2);
                move.IsCastle = true;
                moves.Add(move);
            }
        }

        // Bij rokade gaat de toren over de koning heen, hier bepalen we welke velden hij gebruikt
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

        // Een zet uitvoeren

        // Geeft een nieuwe stelling na de zet, de oude stelling blijft bestaan
        // Om een zet terug te nemen halen we de vorige stelling terug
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

            // Na een zet met de koning zijn beide rokades niet meer toegestaan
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

            // Een zet vanaf of naar een hoek haalt het rokaderecht voor die hoek weg
            if (move.From == 0 || move.To == 0) p.WhiteCanCastleQueenSide = false;   // Veld a1
            if (move.From == 7 || move.To == 7) p.WhiteCanCastleKingSide = false;    // Veld h1
            if (move.From == 56 || move.To == 56) p.BlackCanCastleQueenSide = false; // Veld a8
            if (move.From == 63 || move.To == 63) p.BlackCanCastleKingSide = false;  // Veld h8

            // Na een dubbele pionzet kan de tegenstander op het overgeslagen veld en passant slaan
            if (move.IsDoublePawnPush) p.EnPassantSquare = (move.From + move.To) / 2;
            else p.EnPassantSquare = -1;

            if (Piece.Type(piece) == Piece.Pawn || move.IsCapture) p.HalfmoveClock = 0;
            else p.HalfmoveClock = HalfmoveClock + 1;

            if (!white) p.FullmoveNumber++;
            p.WhiteToMove = !WhiteToMove;
            return p;
        }

        // Remiseregels

        // Maakt een sleutel voor stellingen die hetzelfde tellen
        // Die sleutel gebruiken we om te zien of een stelling drie keer voorkomt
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

        // Het veld voor en passant telt alleen mee als een pion daar legaal kan slaan
        bool CanCaptureEnPassant()
        {
            if (EnPassantSquare == -1) return false;
            int pawn = WhiteToMove ? Piece.Pawn : -Piece.Pawn;
            int rank = WhiteToMove ? Rank(EnPassantSquare) - 1 : Rank(EnPassantSquare) + 1;
            int file = File(EnPassantSquare);
            // Een pion naast het veld telt niet mee als de slagzet de eigen koning schaak laat staan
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

        // Te weinig stukken om mat te zetten, bijvoorbeeld koning en paard tegen koning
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
            // Met alleen lopers op velden van dezelfde kleur is mat niet mogelijk
            return !hasKnight && !(bishopOnLight && bishopOnDark);
        }
    }
}
