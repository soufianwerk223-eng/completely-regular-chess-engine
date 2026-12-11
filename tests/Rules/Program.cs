using System;
using System.Linq;
using ChessGame;

static int Vak(string naam)
{
    int kolom = naam[0] - 'a';
    int rij = naam[1] - '1';
    return BoardPosition.Square(kolom, rij);
}

static void Check(string name, bool pass)
{
    Console.WriteLine($"{(pass ? "PASS" : "FAIL")} {name}");
    if (!pass)
    {
        Environment.ExitCode = 1;
    }
}

// Tel alle zettenreeksen tot de gekozen diepte
static long TelZettenreeksen(BoardPosition positie, int diepte)
{
    if (diepte == 0)
    {
        return 1;
    }

    long totaal = 0;
    foreach (Move zet in positie.GetLegalMoves())
    {
        BoardPosition volgende = positie.MakeMove(zet);
        totaal += TelZettenreeksen(volgende, diepte - 1);
    }

    return totaal;
}

static void Perft(string name, BoardPosition position, params long[] expected)
{
    for (int i = 0; i < expected.Length; i++)
    {
        long count = TelZettenreeksen(position, i + 1);
        Check($"{name} depth {i + 1}: {count:N0}", count == expected[i]);
    }
}

Perft("Starting position", BoardPosition.StartPosition(), 20, 400, 8902, 197281);
var kiwi = new BoardPosition();
string[] rows = { "r...k..r", "p.ppqpb.", "bn..pnp.", "...PN...", ".p..P...", "..N..Q.p", "PPPBBPPP", "R...K..R" };
for (int row = 0; row < 8; row++)
for (int col = 0; col < 8; col++)
{
    char piece = rows[row][col];
    int type = ".pnbrqk".IndexOf(char.ToLowerInvariant(piece));
    kiwi.Squares[BoardPosition.Square(col, 7 - row)] = char.IsUpper(piece) ? type : -type;
}
Perft("Kiwipete", kiwi, 48, 2039, 97862);

static BoardPosition EnPassantPosition(bool white, bool pinned)
{
    var p = new BoardPosition
    {
        WhiteToMove = white,
        WhiteCanCastleKingSide = false, WhiteCanCastleQueenSide = false,
        BlackCanCastleKingSide = false, BlackCanCastleQueenSide = false
    };
    int side = white ? 1 : -1;
    p.Squares[Vak(white ? "e1" : "e8")] = side * Piece.King;
    p.Squares[Vak(white ? "a8" : "a1")] = -side * Piece.King;
    if (pinned) p.Squares[Vak(white ? "e8" : "e1")] = -side * Piece.Rook;
    p.Squares[Vak(white ? "e5" : "e4")] = side * Piece.Pawn;
    p.Squares[Vak(white ? "d5" : "d4")] = -side * Piece.Pawn;
    p.EnPassantSquare = Vak(white ? "d6" : "d3");
    return p;
}

foreach (bool white in new[] { true, false })
foreach (bool pinned in new[] { true, false })
{
    var p = EnPassantPosition(white, pinned);
    var without = p.Copy();
    without.EnPassantSquare = -1;
    string name = (white ? "White" : "Black") + (pinned ? " pinned" : " unpinned");
    Check(name + " en passant legality", p.GetLegalMoves().Any(m => m.IsEnPassant) == !pinned);
    Check(name + " repetition key", (p.GetKey() == without.GetKey()) == pinned);
}

var match = new ChessMatch();
foreach (string move in new[] { "f2f3", "e7e5", "g2g4", "d8h4" })
{
    if (!match.FindMove(Vak(move[..2]), Vak(move[2..]), 0, out Move legal))
        throw new InvalidOperationException("Expected a legal move: " + move);
    match.PlayMove(legal);
}
Check("Fool's mate result and notation", match.Result == GameResult.BlackWins && match.Reason == EndReason.Checkmate && match.Notation.Last() == "Qh4#");
Check("Undo restores play", match.Undo() && match.Result == GameResult.Playing);
