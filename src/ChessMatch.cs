using System.Collections.Generic;

namespace ChessGame
{
    public enum GameResult { Playing, WhiteWins, BlackWins, Draw }

    public enum EndReason { None, Checkmate, Stalemate, InsufficientMaterial, FiftyMoveRule, Repetition, Resignation, DrawAgreed, Disconnected }

    // Houdt de hele partij bij, met alle stellingen, zetten en de uitslag
    public class ChessMatch
    {
        // Het eerste item is de beginstelling en het laatste item is de huidige stelling
        List<BoardPosition> positions = new List<BoardPosition>();

        public List<Move> Moves = new List<Move>();
        public List<string> Notation = new List<string>();   // Zetten in schaaknotatie, bijvoorbeeld e4 of Nf3
        public List<Move> LegalMoves = new List<Move>();     // Zetten die nu zijn toegestaan

        public GameResult Result = GameResult.Playing;
        public EndReason Reason = EndReason.None;

        public ChessMatch()
        {
            positions.Add(BoardPosition.StartPosition());
            UpdateState();
        }

        public BoardPosition Current
        {
            get { return positions[positions.Count - 1]; }
        }

        public bool IsOver
        {
            get { return Result != GameResult.Playing; }
        }

        public bool HasMoves
        {
            get { return Moves.Count > 0; }
        }

        public Move LastMove
        {
            get { return Moves[Moves.Count - 1]; }
        }

        // Zetten zoeken

        public List<Move> GetMovesFrom(int square)
        {
            List<Move> result = new List<Move>();
            foreach (Move move in LegalMoves)
            {
                if (move.From == square) result.Add(move);
            }
            return result;
        }

        public bool IsPromotion(int from, int to)
        {
            foreach (Move move in LegalMoves)
            {
                if (move.From == from && move.To == to && move.IsPromotion) return true;
            }
            return false;
        }

        // Zoekt een legale zet van het ene veld naar het andere
        // Bij promotie geef je het gewenste stuk op, 0 kiest een dame
        public bool FindMove(int from, int to, int promotion, out Move found)
        {
            if (promotion == 0) promotion = Piece.Queen;
            foreach (Move move in LegalMoves)
            {
                if (move.From != from || move.To != to) continue;
                if (move.IsPromotion && move.Promotion != promotion) continue;
                found = move;
                return true;
            }
            found = new Move();
            return false;
        }

        // Een partij spelen

        public void PlayMove(Move move)
        {
            if (IsOver) return;

            string text = WriteMove(move);    // Schrijf de notatie op voordat de zet wordt uitgevoerd
            positions.Add(Current.MakeMove(move));
            Moves.Add(move);
            UpdateState();

            if (Reason == EndReason.Checkmate) text += "#";
            else if (Current.IsInCheck(Current.WhiteToMove)) text += "+";
            Notation.Add(text);
        }

        internal ChessMatch Review(int ply)
        {
            var view = new ChessMatch();
            view.positions = positions.GetRange(0, ply + 1);
            view.Moves = Moves.GetRange(0, ply);
            view.Notation = Notation.GetRange(0, ply);
            view.UpdateState();
            return view;
        }

        public bool Undo()
        {
            if (Moves.Count == 0) return false;
            positions.RemoveAt(positions.Count - 1);
            Moves.RemoveAt(Moves.Count - 1);
            Notation.RemoveAt(Notation.Count - 1);
            UpdateState();
            return true;
        }

        public void Resign(bool whiteResigns)
        {
            if (IsOver) return;
            Result = whiteResigns ? GameResult.BlackWins : GameResult.WhiteWins;
            Reason = EndReason.Resignation;
        }

        // De andere speler heeft de online partij verlaten
        public void OpponentLeft(bool opponentIsWhite)
        {
            if (IsOver) return;
            Result = opponentIsWhite ? GameResult.BlackWins : GameResult.WhiteWins;
            Reason = EndReason.Disconnected;
        }

        public void AgreeDraw()
        {
            if (IsOver) return;
            Result = GameResult.Draw;
            Reason = EndReason.DrawAgreed;
        }

        // Sleutels van eerdere stellingen die de computer gebruikt om herhaling te herkennen
        public List<string> GetPositionKeys()
        {
            List<string> keys = new List<string>();
            foreach (BoardPosition p in positions) keys.Add(p.GetKey());
            return keys;
        }

        // Einde van de partij

        void UpdateState()
        {
            BoardPosition position = Current;
            LegalMoves = position.GetLegalMoves();
            Result = GameResult.Playing;
            Reason = EndReason.None;

            // Zonder legale zetten is het mat als de koning schaak staat, anders is het pat
            if (LegalMoves.Count == 0)
            {
                if (position.IsInCheck(position.WhiteToMove))
                {
                    Result = position.WhiteToMove ? GameResult.BlackWins : GameResult.WhiteWins;
                    Reason = EndReason.Checkmate;
                }
                else
                {
                    Result = GameResult.Draw;
                    Reason = EndReason.Stalemate;
                }
                return;
            }

            if (position.IsInsufficientMaterial())
            {
                Result = GameResult.Draw;
                Reason = EndReason.InsufficientMaterial;
                return;
            }

            // Vijftig zetten per speler zonder slagzet of pionzet
            if (position.HalfmoveClock >= 100)
            {
                Result = GameResult.Draw;
                Reason = EndReason.FiftyMoveRule;
                return;
            }

            // Dezelfde stelling komt voor de derde keer voor
            string key = position.GetKey();
            int count = 0;
            foreach (BoardPosition p in positions)
            {
                if (p.GetKey() == key) count++;
            }
            if (count >= 3)
            {
                Result = GameResult.Draw;
                Reason = EndReason.Repetition;
            }
        }

        // Schaaknotatie

        // Schrijft de zet in schaaknotatie, bijvoorbeeld e4 of Nxf7
        string WriteMove(Move move)
        {
            if (move.IsCastle)
            {
                if (move.To > move.From) return "O-O";
                return "O-O-O";
            }

            int type = Piece.Type(move.MovedPiece);
            string text = "";

            if (type == Piece.Pawn)
            {
                // Bij een slagzet met een pion begint de notatie met de kolom van het vertrekveld
                if (move.IsCapture) text += BoardPosition.SquareName(move.From)[0] + "x";
                text += BoardPosition.SquareName(move.To);
                if (move.IsPromotion) text += "=" + Piece.Letter(move.Promotion);
                return text;
            }

            text += Piece.Letter(type);

            // Als twee gelijke stukken hetzelfde veld kunnen bereiken voegen we het vertrekveld toe
            bool otherPieceCanGoThere = false;
            bool sameFile = false;
            bool sameRank = false;
            foreach (Move other in LegalMoves)
            {
                if (other.To != move.To || other.From == move.From || other.MovedPiece != move.MovedPiece) continue;
                otherPieceCanGoThere = true;
                if (BoardPosition.File(other.From) == BoardPosition.File(move.From)) sameFile = true;
                if (BoardPosition.Rank(other.From) == BoardPosition.Rank(move.From)) sameRank = true;
            }
            if (otherPieceCanGoThere)
            {
                string from = BoardPosition.SquareName(move.From);
                if (!sameFile) text += from[0];          // De letter van de kolom
                else if (!sameRank) text += from[1];     // Het nummer van de rij
                else text += from;                       // De letter en het nummer
            }

            if (move.IsCapture) text += "x";
            text += BoardPosition.SquareName(move.To);
            return text;
        }

        // Score tonen

        // De stukken die een kant heeft geslagen, met de waardevolste eerst
        public List<int> GetCapturedBy(bool white)
        {
            List<int> captured = new List<int>();
            foreach (Move move in Moves)
            {
                if (move.IsCapture && Piece.IsWhite(move.MovedPiece) == white) captured.Add(move.Captured);
            }
            captured.Sort((a, b) => Piece.Value(Piece.Type(b)) - Piece.Value(Piece.Type(a)));
            return captured;
        }

        // Een positief verschil is voordeel voor wit, een negatief verschil is voordeel voor zwart
        public int GetMaterialDifference()
        {
            int total = 0;
            foreach (int piece in Current.Squares)
            {
                if (piece > 0) total += Piece.Value(Piece.Type(piece));
                if (piece < 0) total -= Piece.Value(Piece.Type(piece));
            }
            return total;
        }
    }
}
