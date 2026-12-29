using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

internal static class CampaignTest
{
    private static void CheckBonus()
    {
        var board = new Board(1);
        var source = board.a.First(a => a.special);
        var whites = board.a.Where(a => !a.special).OrderBy(a => board.Distance(source, a)).ToArray();
        whites[0].red = true;
        for (int i = 1; i <= whites.Length; i++)
        {
            var targets = board.Targets(source);
            int left = whites.Length - i;
            if (targets.Length < Math.Min(5, left) || targets.Length > Math.Min(8, left)
                || !targets.SequenceEqual(whites.Skip(i).Take(targets.Length)))
                throw new InvalidDataException("Alvos incorretos no bônus com " + left + " brancas.");
            if (left > 0) whites[i].gone = true;
        }
    }

    private static void CheckCorners(Board board, int id)
    {
        var exits = board.a.Where(q => board.Block(q) == 0).ToArray();
        if (exits.Length < 2 || exits.Length > 3)
            throw new InvalidDataException("Saídas " + id);
        int corners = 0;
        foreach (var first in exits)
        {
            int x = first.p[0] % board.w, y = first.p[0] / board.w;
            int corner = (x < board.w / 2 ? 1 : 2) << (y < board.h / 2 ? 0 : 2);
            if ((corners & corner) != 0 || Math.Min(x, board.w-1-x) > board.w/5
                || Math.Min(y, board.h-1-y) > board.h/5)
                throw new InvalidDataException("Cantos " + id);
            corners |= corner;
            first.gone = true;
            int taken = 1;
            foreach (var q in board.a)
            {
                if (q.gone || exits.Contains(q) || board.Block(q) != 0) continue;
                q.gone = true;
                if (++taken == 5) break;
            }
            if (taken < 5) throw new InvalidDataException("Frente curta " + id);
            foreach (var q in board.a) q.gone = false;

            // Confere uma vitória dentro do limite a partir de cada saída.
            first.gone = true;
            int moves = 1;
            foreach (var q in board.a)
            {
                if (q.gone) continue;
                if (board.Block(q) != 0) throw new InvalidDataException("Rota " + id);
                if (q.special) foreach (var t in board.Targets(q)) t.gone = true;
                q.gone = true;
                moves++;
            }
            if (moves > board.a.Count - board.goal) throw new InvalidDataException("Limite " + id);
            foreach (var q in board.a) q.gone = false;
        }
    }

    private static void CheckFree()
    {
        for (int mode = 1; mode <= 3; mode++)
        {
            var unique = new System.Collections.Generic.HashSet<string>();
            int min = int.MaxValue, max = 0;
            for (int id = 1; id <= 1500; id++)
            {
                var b = new Board(id, mode);
                CheckCorners(b, id);
                if (!unique.Add(string.Join(",", b.a.Select(q => q.p[0] + "/" + q.d))))
                    throw new InvalidDataException("Mapa repetido " + id);
                int openings = 0, depth = 0, moves = 0;
                foreach (var q in b.a)
                {
                    q.depth = 1;
                    for (int j = b.Step(q.p[0], q.d); j >= 0; j = b.Step(j, q.d))
                        q.depth = Math.Max(q.depth, b.grid[j].depth + 1);
                    depth = Math.Max(depth, q.depth);
                    if (q.depth == 1) openings++;
                    if (q.gone) continue;
                    if (b.Block(q) != 0) throw new InvalidDataException("Bloqueio " + id);
                    moves++;
                    if (q.special) foreach (var target in b.Targets(q)) target.gone = true;
                    q.gone = true;
                }
                if (moves > b.a.Count - b.goal || b.a.Any(q => !q.gone)
                    || mode == 3 && (depth < 150 || b.a.Count < 500)
                    || mode == 2 && (depth < 75 || depth > 120)
                    || mode == 1 && (depth > 38))
                    throw new InvalidDataException("Modo livre " + mode + " mapa " + id);
                min = Math.Min(depth, min);
                max = Math.Max(depth, max);
            }
            Console.WriteLine("Modo {0}: {1} mapas. Camadas {2} a {3}", mode, unique.Count, min, max);
        }
    }

    private static void Main()
    {
        CheckFree();
        CheckBonus();
        int total = 0,previous = 0;
        using (var file = File.OpenRead(@"tests\rotas.gz"))
        using (var gzip = new GZipStream(file, CompressionMode.Decompress))
        using (var reader = new StreamReader(gzip))
        {
            for (int level = 1; level <= 2000; level++)
            {
                var board = new Board(level);
                CheckCorners(board, level);
                if (level % 10 == 0)
                {
                    int rate = level == 2000 ? 16 : level % 1000 == 0 ? 12 : level % 100 == 0 ? 10 : level % 50 == 0 ? 9 : 8;
                    if (board.a.Count != (previous * rate + 2) / 4)
                        throw new InvalidDataException("Chefe " + level);
                }
                else
                {
                    if (board.a.Count < previous) throw new InvalidDataException("Progressão " + level);
                    previous = board.a.Count;
                }
                string line = reader.ReadLine();
                if (line == null || board.grid.Any(a => a == null))
                    throw new InvalidDataException("Mapa ou rota incompleta na fase " + level);

                int remaining = board.a.Count - board.goal;
                foreach (string token in line.Split(','))
                {
                    var arrow = board.a[int.Parse(token)];
                    if (arrow.gone || board.Block(arrow) != 0 || --remaining < 0)
                        throw new InvalidDataException("Jogada inválida na fase " + level);
                    if (arrow.special)
                        foreach (var target in board.Targets(arrow))
                            target.gone = true;
                    arrow.gone = true;
                    total++;
                }

                if (board.a.Any(a => !a.gone))
                    throw new InvalidDataException("Fase incompleta " + level);
            }
            if (reader.ReadLine() != null) throw new InvalidDataException("Rotas excedentes");
        }
        Console.WriteLine("2.000 fases concluídas. Jogadas verificadas = " + total);
    }
}