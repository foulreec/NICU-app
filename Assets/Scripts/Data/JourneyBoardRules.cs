using System;
using System.Collections.Generic;
using System.Linq;

namespace JourneyHome.Data
{
    public static class JourneyBoardRules
    {
        public const int LastSpace = 29;
        public static readonly int[] BridgeStarts = { 3, 11, 20 };
        public static readonly int[] BridgeEnds = { 9, 17, 25 };
        public static readonly int[] TrailStarts = { 8, 18, 26 };
        public static readonly int[] TrailEnds = { 4, 13, 22 };

        public static int Destination(int space)
        {
            for (int i = 0; i < BridgeStarts.Length; i++) if (space == BridgeStarts[i]) return BridgeEnds[i];
            for (int i = 0; i < TrailStarts.Length; i++) if (space == TrailStarts[i]) return TrailEnds[i];
            return space;
        }

        public static int Roll(JourneyProgress progress, int die)
        {
            if (die < 1 || die > 3) throw new ArgumentOutOfRangeException(nameof(die));
            if (progress.boardInterlude || progress.boardPosition == LastSpace) return progress.boardPosition;
            int landing = Math.Min(LastSpace, progress.boardPosition + die);
            progress.boardPosition = Destination(landing);
            progress.boardTurns = Math.Min(1000000, progress.boardTurns + 1);
            progress.boardInterlude = progress.boardPosition != LastSpace;
            return landing;
        }

        public static string CardKey(NicuContent card) => card.id + ":" + card.version;

        public static bool CanApply(NicuContent card, InfantRecord baby, JourneyProgress progress) =>
            card != null && !string.IsNullOrWhiteSpace(card.id) && card.version > 0 && card.published &&
            card.journeySteps != 0 && Math.Abs((long)card.journeySteps) <= 5 &&
            !string.IsNullOrWhiteSpace(card.journeyNote) && card.Matches(baby) &&
            progress.boardPosition < LastSpace && !progress.boardInterlude &&
            (progress.boardCards ?? Array.Empty<string>()).Length < 64 &&
            !(progress.boardCards ?? Array.Empty<string>()).Contains(CardKey(card));

        public static bool Apply(NicuContent card, InfantRecord baby, JourneyProgress progress)
        {
            if (!CanApply(card, baby, progress)) return false;
            // A content card moves directly: it never chains into another bridge or trail.
            progress.boardPosition = Math.Max(0, Math.Min(LastSpace, progress.boardPosition + card.journeySteps));
            progress.boardCards = (progress.boardCards ?? Array.Empty<string>()).Concat(new[] { CardKey(card) }).ToArray();
            progress.boardInterlude = progress.boardPosition != LastSpace;
            return true;
        }
    }

    // Tap adjacent cells to connect pairs. Each generated puzzle has a full-board solution.
    public sealed class JourneyFlowPuzzle
    {
        public const int Side = 5;
        public readonly int[] Endpoints = new int[25];
        public readonly List<int>[] Paths = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        public readonly int[] Solution = new int[25];
        public int Active { get; private set; } = -1;

        public JourneyFlowPuzzle(int variant)
        {
            int[] lengths = { 7, 6, 6, 6 };
            int cursor = 0;
            for (int color = 0; color < 4; color++)
                for (int j = 0; j < lengths[color]; j++)
                {
                    int row = cursor / Side, col = row % 2 == 0 ? cursor % Side : Side - 1 - cursor % Side;
                    if ((variant & 1) != 0) col = Side - 1 - col;
                    if ((variant & 2) != 0) row = Side - 1 - row;
                    if ((variant & 4) != 0) { int swap = col; col = row; row = swap; }
                    int cell = row * Side + col;
                    Solution[cursor++] = cell;
                    if (j == 0 || j == lengths[color] - 1) Endpoints[cell] = color + 1;
                }
        }

        public int Owner(int cell)
        {
            for (int color = 0; color < 4; color++) if (Paths[color].Contains(cell)) return color + 1;
            return 0;
        }

        public bool Touch(int cell)
        {
            if (cell < 0 || cell >= 25) return false;
            int endpoint = Endpoints[cell] - 1;
            // Selecting a fresh endpoint starts/restarts that pair; the matching endpoint completes it.
            if (endpoint >= 0 && (Active != endpoint || Paths[endpoint].Count == 0 ||
                !Adjacent(Paths[endpoint][Paths[endpoint].Count - 1], cell) || Paths[endpoint].Contains(cell)))
            {
                Active = endpoint; Paths[Active].Clear(); Paths[Active].Add(cell); return true;
            }
            if (Active < 0 || Paths[Active].Count == 0) return false;
            var path = Paths[Active];
            int existing = path.IndexOf(cell);
            if (existing >= 0)
            { path.RemoveRange(existing + 1, path.Count - existing - 1); return true; }
            int tail = path[path.Count - 1];
            if (!Adjacent(tail, cell) || (path.Count > 1 && Endpoints[tail] != 0) ||
                (endpoint >= 0 && endpoint != Active) || Owner(cell) != 0) return false;
            path.Add(cell); return true;
        }

        public bool Complete => Paths.Sum(path => path.Count) == 25 && Paths.Select((path, color) =>
            path.Count >= 2 && Endpoints[path[0]] == color + 1 && Endpoints[path[path.Count - 1]] == color + 1).All(done => done);
        private static bool Adjacent(int a, int b) => Math.Abs(a / Side - b / Side) + Math.Abs(a % Side - b % Side) == 1;
    }

    public sealed class JourneyCrossword
    {
        public sealed class Word
        {
            public readonly string Answer, Clue;
            public readonly int Row, Column;
            public readonly bool Down;
            public Word(string answer, string clue, int row, int column, bool down)
            { Answer = answer; Clue = clue; Row = row; Column = column; Down = down; }
            public int Cell(int offset) => (Row + (Down ? offset : 0)) * 7 + Column + (Down ? 0 : offset);
        }
        public readonly Word[] Words = {
            new Word("SUPPORT", "1 Across · Help from the people around you (7)", 3, 0, false),
            new Word("TUBE", "2 Down · Ask about a feeding ____ (4)", 2, 1, true),
            new Word("CPAP", "3 Down · A four-letter breathing-support term to ask your nurse about (4)", 0, 3, true),
            new Word("CARE", "4 Down · Ask how to take part in your baby's ____ (4)", 1, 5, true)
        };
        public readonly bool[] Solved = new bool[4];
        public bool Submit(int word, string answer)
        {
            if (word < 0 || word >= Words.Length || !string.Equals((answer ?? "").Trim(), Words[word].Answer, StringComparison.OrdinalIgnoreCase)) return false;
            Solved[word] = true; return true;
        }
        public char Letter(int cell)
        {
            for (int w = 0; w < Words.Length; w++)
                for (int i = 0; i < Words[w].Answer.Length; i++)
                    if (Words[w].Cell(i) == cell && Solved[w]) return Words[w].Answer[i];
            return ' ';
        }
        public bool Used(int cell) => Words.Any(word => Enumerable.Range(0, word.Answer.Length).Any(i => word.Cell(i) == cell));
        public bool Complete => Solved.All(done => done);
    }
}
