using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

internal static class CampaignTest
{
    private static void Main()
    {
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
