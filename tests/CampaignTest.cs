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

    private static void Main()
    {
        CheckBonus();
        int total = 0;
        using (var file = File.OpenRead(@"tests\rotas.gz"))
        using (var gzip = new GZipStream(file, CompressionMode.Decompress))
        using (var reader = new StreamReader(gzip))
        {
            for (int level = 1; level <= 10000; level++)
            {
                var board = new Board(level);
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
        Console.WriteLine("10.000 fases concluídas. Jogadas verificadas = " + total);
    }
}
