using System.Collections.Generic;

namespace ChessGame
{
    public enum GameResult { Playing, WhiteWins, BlackWins, Draw }

    public enum EndReason { None, Checkmate, Stalemate, InsufficientMaterial, FiftyMoveRule, Repetition, Resignation, DrawAgreed, Disconnected }

    // A whole game: every position so far, the moves, and whether the game is over.
    public class ChessMatch
    {
        // positions[0] is the start, the last one is the current position.
        List<BoardPosition> positions = new List<BoardPosition>();

        public List<Move> Moves = new List<Move>();
        public List<string> Notation = new List<string>();   // the moves written like "e4", "Nf3", "O-O"
        public List<Move> LegalMoves = new List<Move>();     // moves allowed right now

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

        // ---------- Finding moves ----------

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

        // Looks up the legal move from one square to another.
        // For a promotion you also say which piece you want (0 = queen).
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

        // ---------- Playing ----------

        public void PlayMove(Move move)
        {
            if (IsOver) return;

            string text = WriteMove(move);    // must happen BEFORE the move is played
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

        // The other player left an online game.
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

        // Keys of every position so far. The bot uses them to see repetitions.
        public List<string> GetPositionKeys()
        {
            List<string> keys = new List<string>();
            foreach (BoardPosition p in positions) keys.Add(p.GetKey());
            return keys;
        }

        // ---------- Game over? ----------

        void UpdateState()
        {
            BoardPosition position = Current;
            LegalMoves = position.GetLegalMoves();
            Result = GameResult.Playing;
            Reason = EndReason.None;

            // No moves left: checkmate if in check, otherwise stalemate.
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

            // 50 moves each (= 100 half moves) without a capture or pawn move.
            if (position.HalfmoveClock >= 100)
            {
                Result = GameResult.Draw;
                Reason = EndReason.FiftyMoveRule;
                return;
            }

            // The same position for the third time.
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

        // ---------- Chess notation ----------

        // Writes a move the way chess players do, like "e4", "Nxf7" or "O-O".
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
                // Pawn captures start with the file the pawn came from: "exd5".
                if (move.IsCapture) text += BoardPosition.SquareName(move.From)[0] + "x";
                text += BoardPosition.SquareName(move.To);
                if (move.IsPromotion) text += "=" + Piece.Letter(move.Promotion);
                return text;
            }

            text += Piece.Letter(type);

            // If two of the same pieces can go to the same square, add where ours came from ("Nbd2").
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
                if (!sameFile) text += from[0];          // the file letter
                else if (!sameRank) text += from[1];     // the rank number
                else text += from;                       // both
            }

            if (move.IsCapture) text += "x";
            text += BoardPosition.SquareName(move.To);
            return text;
        }

        // ---------- Score display ----------

        // The pieces taken by one side, best pieces first.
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

        // Positive = white is ahead in material, negative = black is ahead.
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
